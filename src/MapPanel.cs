using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LabWarp
{
    // Linhas por cima da imagem do mapa (órbitas e pontos)
    class MapLines : MaskableGraphic
    {
        struct Seg { public Vector2 a, b; public Color32 c; public float w; }
        const float Soft = 1.3f; // largura da borda que some aos poucos
        readonly List<Seg> segs = new List<Seg>();
        public void Clear() { segs.Clear(); }
        public void Line(Vector2 a, Vector2 b, Color c, float w) { segs.Add(new Seg { a = a, b = b, c = c, w = w }); }
        public void Dot(Vector2 p, float r, Color c) { segs.Add(new Seg { a = p, b = p, c = c, w = r }); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (var s in segs)
            {
                var clear = s.c; clear.a = 0; int i = vh.currentVertCount;
                if (s.a == s.b) // ponto redondo
                {
                    const int N = 20; vh.AddVert(s.a, s.c, Vector2.zero);
                    for (int n = 0; n < N; n++)
                    {
                        float g = n * Mathf.PI * 2 / N; var dir = new Vector2(Mathf.Cos(g), Mathf.Sin(g)); int p = i + 1 + n * 2, q = i + 1 + (n + 1) % N * 2;
                        vh.AddVert(s.a + dir * (s.w - Soft / 2), s.c, Vector2.zero); vh.AddVert(s.a + dir * (s.w + Soft / 2), clear, Vector2.zero);
                        vh.AddTriangle(i, p, q); vh.AddTriangle(p, p + 1, q + 1); vh.AddTriangle(p, q + 1, q);
                    }
                    continue;
                }
                var d = s.b - s.a; if (d.sqrMagnitude < 1e-6f) continue;
                var side = new Vector2(-d.y, d.x).normalized; float inner = Mathf.Max(0, s.w - Soft) / 2, outer = (s.w + Soft) / 2;
                foreach (var e in new[] { s.a, s.b })
                { vh.AddVert(e - side * outer, clear, Vector2.zero); vh.AddVert(e - side * inner, s.c, Vector2.zero); vh.AddVert(e + side * inner, s.c, Vector2.zero); vh.AddVert(e + side * outer, clear, Vector2.zero); }
                for (int n = 0; n < 3; n++) { vh.AddTriangle(i + n, i + n + 1, i + n + 5); vh.AddTriangle(i + n, i + n + 5, i + n + 4); }
            }
        }
    }

    // Mapa pequeno: uma câmera própria olha os planetas em escala. Arrastar gira, a roda do mouse aproxima.
    class MapPanel : MonoBehaviour, IDragHandler, IScrollHandler
    {
        RectTransform rt; RenderTexture tex; Camera cam; Light lamp; MapLines lines; TextMeshProUGUI shipName, bodyName;
        readonly List<TextMeshProUGUI> moonNames = new List<TextMeshProUGUI>();
        readonly List<Globe> globes = new List<Globe>();
        Vessel vessel; CelestialBody body;
        float yaw, pitch = 25, dist = 300, minDist = 1, maxDist = 1e6f;
        double shownUT; bool dirty = true;

        public static MapPanel Create(Transform parent, float x, float y, float w, float h)
        {
            var shape = Ui.Round(parent, x, y, w, h, Color.white, false); shape.gameObject.AddComponent<Mask>().showMaskGraphic = false; // recorta com cantos redondos
            var img = Ui.Node("mapa", shape.transform, 0, 0, w, h, typeof(RawImage));
            var m = img.gameObject.AddComponent<MapPanel>(); m.rt = img;
            m.tex = new RenderTexture((int)w, (int)h, 24); m.tex.antiAliasing = 8; img.GetComponent<RawImage>().texture = m.tex;
            m.cam = new GameObject("LabWarpMapa", typeof(Camera)).GetComponent<Camera>(); m.cam.enabled = false; m.cam.targetTexture = m.tex; m.cam.fieldOfView = 40;
            m.cam.cullingMask = 1 << Globe.Layer; m.cam.renderingPath = RenderingPath.Forward; m.cam.clearFlags = CameraClearFlags.SolidColor; m.cam.backgroundColor = new Color32(6, 7, 11, 255); m.cam.aspect = w / h;
            m.lamp = new GameObject("luz").AddComponent<Light>(); m.lamp.transform.SetParent(m.cam.transform, false); m.lamp.transform.localRotation = Quaternion.Euler(12, 18, 0); m.lamp.type = LightType.Directional; m.lamp.cullingMask = m.cam.cullingMask; m.lamp.intensity = 1.35f; m.lamp.shadows = LightShadows.None; m.lamp.enabled = false;
            var l = Ui.Node("linhas", img, 0, 0, w, h, typeof(CanvasRenderer)); m.lines = l.gameObject.AddComponent<MapLines>(); m.lines.raycastTarget = false;
            m.bodyName = Ui.Txt(img, 0, 0, 260, 26, 17, Ui.Dim, ""); m.shipName = Ui.Txt(img, 0, 0, 320, 26, 18, Ui.Lime, "");
            Ui.Txt(img, w / 2 - 170, -h / 2 + 18, 320, 24, 14, Ui.Dim, Text.L("mapTip"), TextAlignmentOptions.Right);
            return m;
        }
        void OnDestroy() { Clear(); if (cam != null) { cam.targetTexture = null; Destroy(cam.gameObject); } if (tex != null) { tex.Release(); Destroy(tex); } }

        void Clear() { foreach (var g in globes) g.Destroy(); globes.Clear(); }

        public void Show(Vessel v)
        {
            if (v == vessel && (v == null || v.mainBody == body)) return;
            vessel = v; body = v == null ? null : v.mainBody; dirty = true;
            foreach (var t in moonNames) Destroy(t.gameObject);
            moonNames.Clear(); Clear();
            if (body == null || body.scaledBody == null) return;
            globes.Add(new Globe(body)); foreach (var m in body.orbitingBodies) if (m.scaledBody != null) globes.Add(new Globe(m));
            float inv = ScaledSpace.InverseScaleFactor, r = (float)body.Radius * inv;
            double far = v.LandedOrSplashed || v.orbit.eccentricity >= 1 ? body.Radius * 1.2 : v.orbit.ApR;
            minDist = r * 1.3f; maxDist = Math.Max(r * 60, (float)Math.Min(body.sphereOfInfluence, 1e12) * inv * 3);
            dist = Mathf.Clamp((float)far * inv * 3.3f, r * 3.6f, maxDist);
            // começa olhando o lado iluminado, um pouco de lado
            var star = Planetarium.fetch.Sun; var sun = star == body ? Vector3.forward : (Vector3)(star.position - body.position).normalized;
            yaw = Mathf.Atan2(sun.x, sun.z) * Mathf.Rad2Deg + 35; shownUT = Planetarium.GetUniversalTime();
            foreach (var m in body.orbitingBodies) moonNames.Add(Ui.Txt(rt, 0, 0, 160, 22, 14, Ui.Dim, m.displayName.LocalizeRemoveGender()));
            bodyName.text = body.displayName.LocalizeRemoveGender(); shipName.text = v.GetDisplayName();
        }
        public void OnDrag(PointerEventData e) { yaw += e.delta.x * 0.3f; pitch = Mathf.Clamp(pitch - e.delta.y * 0.3f, -88, 88); dirty = true; }
        public void OnScroll(PointerEventData e) { dist = Mathf.Clamp(dist * Mathf.Pow(0.88f, e.scrollDelta.y), minDist, maxDist); dirty = true; }

        void LateUpdate()
        {
            lines.Clear();
            if (body == null || body.scaledBody == null || vessel == null) { bodyName.text = shipName.text = ""; lines.SetVerticesDirty(); return; }
            var center = body.scaledBody.transform.position;
            var look = Quaternion.Euler(pitch, yaw + 180, 0); cam.transform.rotation = look; cam.transform.position = center - look * Vector3.forward * dist;
            cam.nearClipPlane = Mathf.Max(0.02f, dist * 0.005f); cam.farClipPlane = dist * 60 + 50000;
            // com o tempo muito acelerado o planeta piscaria: mantém a última imagem e move só as linhas
            if (dirty || (TimeWarp.CurrentRate <= 1000 && Time.frameCount % 2 == 0)) { Photo(center); dirty = false; }

            for (int n = 0; n < body.orbitingBodies.Count && n < moonNames.Count; n++)
            {
                var m = body.orbitingBodies[n]; Trace(m.orbit, new Color(0.6f, 0.62f, 0.7f, 0.55f), 1.5f);
                Vector2 p; bool seen = Visible(m.position - body.position, out p); moonNames[n].enabled = seen; if (!seen) continue;
                lines.Dot(p, 3, Ui.Dim); moonNames[n].rectTransform.anchoredPosition = p + new Vector2(0, 16);
            }
            Vector2 s; bool ok;
            if (vessel.LandedOrSplashed) ok = Visible(vessel.GetWorldPos3D() - body.position, out s);
            else
            {
                Trace(vessel.orbit, Ui.Lime, 2.5f);
                ok = Visible(vessel.orbit.getPositionAtUT(ShownTime()) - vessel.orbit.referenceBody.position, out s);
            }
            shipName.enabled = ok;
            if (ok) { lines.Dot(s, 6, Color.black); lines.Dot(s, 4.5f, Ui.Lime); shipName.rectTransform.anchoredPosition = s + new Vector2(0, 20); }
            Vector2 b; bodyName.enabled = Visible(new Vector3d(0, -body.Radius * 1.12, 0), out b); bodyName.rectTransform.anchoredPosition = b - new Vector2(0, 12);
            lines.SetVerticesDirty();
        }
        // No warp alto a nave daria várias voltas por quadro; o ponto anda no máximo uma volta a cada 3 segundos
        double ShownTime()
        {
            double now = Planetarium.GetUniversalTime(), period = vessel.orbit.eccentricity < 1 ? vessel.orbit.period : 0;
            if (period <= 0 || TimeWarp.CurrentRateIndex == 0) return shownUT = now;
            double step = period / 3 * Time.unscaledDeltaTime;
            return shownUT = now - shownUT > step * 2 ? shownUT + step : now;
        }
        bool Visible(Vector3d rel, out Vector2 p) { bool hidden; return Project(rel, out p, out hidden) && !hidden; }
        bool Project(Vector3d rel, out Vector2 p, out bool hidden)
        {
            Vector3 q = (Vector3)(rel * ScaledSpace.InverseScaleFactor), center = body.scaledBody.transform.position;
            var v = cam.WorldToViewportPoint(center + q); p = new Vector2((v.x - 0.5f) * rt.sizeDelta.x, (v.y - 0.5f) * rt.sizeDelta.y);
            // atrás do planeta?
            var o = cam.transform.position - center; var d = q - o; float len = d.magnitude; d /= len;
            float r = (float)body.Radius * ScaledSpace.InverseScaleFactor * 0.995f, b = Vector3.Dot(o, d), c = o.sqrMagnitude - r * r, k = b * b - c;
            float hit = k > 0 ? -b - Mathf.Sqrt(k) : -1;
            hidden = hit > 0 && hit < len - r * 0.01f;
            return v.z > 0;
        }
        void Trace(Orbit o, Color c, float w)
        {
            const int N = 160; bool closed = o.eccentricity < 1; Vector2 last = Vector2.zero; bool had = false; var origin = o.referenceBody.position;
            double now = Planetarium.GetUniversalTime(), end = Math.Min(o.EndUT, now + 86400 * 30);
            for (int n = 0; n <= N; n++)
            {
                var rel = (closed ? o.getPositionFromEccAnomaly(2 * Math.PI * n / N) : o.getPositionAtUT(now + (end - now) * n / N)) - origin;
                Vector2 p; bool hidden, ok = Project(rel, out p, out hidden);
                if (ok && had) { var k = c; if (hidden) k.a *= 0.18f; lines.Line(last, p, k, w); }
                last = p; had = ok;
            }
        }
        // Planetas próprios do mapa, ligados só durante a foto, com a luz vindo de perto da câmera: o lado visível aparece inteiro
        void Photo(Vector3 center)
        {
            foreach (var g in globes)
            {
                g.Paint(g.body == body);
                g.Place(center + (g.body == body ? Vector3.zero : (Vector3)((g.body.position - body.position) * ScaledSpace.InverseScaleFactor))); g.Show(true);
            }
            var mode = RenderSettings.ambientMode; var ambient = RenderSettings.ambientLight;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.3f, 0.3f, 0.33f); lamp.enabled = true;
            try { cam.Render(); }
            finally
            {
                lamp.enabled = false; RenderSettings.ambientMode = mode; RenderSettings.ambientLight = ambient;
                foreach (var g in globes) g.Show(false);
            }
        }
    }
}
