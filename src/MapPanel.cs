using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LabRelay
{
    // Linhas por cima da imagem do mapa (órbitas e pontos)
    class MapLines : MaskableGraphic
    {
        struct Seg { public Vector2 a, b; public Color32 c; public float w; public bool glow; }
        const float Soft = 1.3f; // largura da borda que some aos poucos
        readonly List<Seg> segs = new List<Seg>();
        public void Clear() { segs.Clear(); }
        public void Line(Vector2 a, Vector2 b, Color c, float w) { segs.Add(new Seg { a = a, b = b, c = c, w = w }); }
        public void Dot(Vector2 p, float r, Color c) { segs.Add(new Seg { a = p, b = p, c = c, w = r }); }
        public void Glow(Vector2 p, float r, Color c) { segs.Add(new Seg { a = p, b = p, c = c, w = r, glow = true }); }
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
                        var mid = s.c; if (s.glow) mid.a = (byte)(mid.a * 0.3f); vh.AddVert(s.a + dir * (s.glow ? s.w * 0.4f : s.w - Soft / 2), mid, Vector2.zero); vh.AddVert(s.a + dir * (s.w + Soft / 2), clear, Vector2.zero);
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
    // Na aba Relay ele segue a nave, enquadra as duas quando há destino e desenha o caminho do sinal.
    class MapPanel : MonoBehaviour, IDragHandler, IScrollHandler
    {
        const float Tan = 0.364f; // metade da altura da imagem, por unidade de distância
        RectTransform rt; RenderTexture tex; Camera cam; Light lamp; MapLines lines; TextMeshProUGUI shipName, destName, bodyName;
        readonly List<TextMeshProUGUI> moonNames = new List<TextMeshProUGUI>(), stopNames = new List<TextMeshProUGUI>();
        readonly List<Globe> globes = new List<Globe>(); readonly List<CelestialBody> solid = new List<CelestialBody>(); // "solid" = os que escondem linhas
        Vessel vessel, dest; CelestialBody body; Route route; bool follow, flowing, sending;
        float yaw, pitch = 25, dist = 300, minDist = 1, maxDist = 1e6f, wantYaw, wantPitch, wantDist, flow; Vector3 focus; bool gliding;
        Vector3 wantOffset; bool touched; string fitted;
        double shipUT; bool dirty = true; readonly Dictionary<CelestialBody, double> spin = new Dictionary<CelestialBody, double>(), moonUT = new Dictionary<CelestialBody, double>(); // o tempo que o mapa mostra

        public static MapPanel Create(Transform parent, float x, float y, float w, float h)
        {
            var shape = Ui.Round(parent, x, y, w, h, Color.white, false); shape.gameObject.AddComponent<Mask>().showMaskGraphic = false; // recorta com cantos redondos
            var img = Ui.Node("mapa", shape.transform, 0, 0, w, h, typeof(RawImage));
            var m = img.gameObject.AddComponent<MapPanel>(); m.rt = img;
            m.tex = new RenderTexture((int)w, (int)h, 24); m.tex.antiAliasing = 8; img.GetComponent<RawImage>().texture = m.tex;
            m.cam = new GameObject("LabRelayMapa", typeof(Camera)).GetComponent<Camera>(); m.cam.enabled = false; m.cam.targetTexture = m.tex; m.cam.fieldOfView = 40;
            m.cam.cullingMask = 1 << Globe.Layer; m.cam.renderingPath = RenderingPath.Forward; m.cam.clearFlags = CameraClearFlags.SolidColor; m.cam.backgroundColor = new Color32(9, 8, 12, 255); m.cam.aspect = w / h;
            m.lamp = new GameObject("luz").AddComponent<Light>(); m.lamp.transform.SetParent(m.cam.transform, false); m.lamp.transform.localRotation = Quaternion.Euler(12, 18, 0);
            m.lamp.type = LightType.Directional; m.lamp.cullingMask = m.cam.cullingMask; m.lamp.intensity = 1.35f; m.lamp.shadows = LightShadows.None; m.lamp.enabled = false;
            var l = Ui.Node("linhas", img, 0, 0, w, h, typeof(CanvasRenderer)); m.lines = l.gameObject.AddComponent<MapLines>(); m.lines.raycastTarget = false;
            m.bodyName = Ui.Txt(img, 0, 0, 260, 26, 17, Ui.Dim, ""); m.shipName = Ui.Txt(img, 0, 0, 320, 26, 18, Ui.Lime, ""); m.destName = Ui.Txt(img, 0, 0, 320, 26, 18, Ui.Bright, "");
            Ui.Txt(img, w / 2 - 170, -h / 2 + 18, 320, 24, 14, Ui.Dim, Text.L("mapTip"), TextAlignmentOptions.Right);
            return m;
        }
        void OnDestroy() { Clear(); if (cam != null) { cam.targetTexture = null; Destroy(cam.gameObject); } if (tex != null) { tex.Release(); Destroy(tex); } }
        void Clear() { foreach (var g in globes) g.Destroy(); globes.Clear(); solid.Clear(); }

        static float Inv { get { return ScaledSpace.InverseScaleFactor; } }
        // Posição em escala, contada do centro do planeta da nave
        Vector3 At(Vector3d world) { return (Vector3)((world - body.position) * Inv); }

        public void Show(Vessel v, bool followShip)
        {
            if (v == vessel && followShip == follow && (v == null || v.mainBody == body)) return;
            vessel = v; follow = followShip; body = v == null ? null : v.mainBody; dirty = true; dest = null; route = null; fitted = null; gliding = false; focus = wantOffset = Vector3.zero;
            foreach (var t in moonNames) Destroy(t.gameObject);
            moonNames.Clear(); Clear();
            if (body == null || body.scaledBody == null) return;
            globes.Add(new Globe(body)); solid.Add(body); foreach (var m in body.orbitingBodies) if (m.scaledBody != null) globes.Add(new Globe(m));
            float r = (float)body.Radius * Inv;
            double far = v.LandedOrSplashed || v.orbit.eccentricity >= 1 ? body.Radius * 1.2 : v.orbit.ApR;
            minDist = r * (follow ? 0.5f : 1.3f); maxDist = Math.Max(r * 60, (float)Math.Min(body.sphereOfInfluence, 1e12) * Inv * 3);
            dist = Mathf.Clamp((float)far * Inv * 3.3f, r * 3.6f, maxDist); if (follow) focus = At(v.GetWorldPos3D());
            // começa olhando o lado iluminado, um pouco de lado
            var star = Planetarium.fetch.Sun; var sun = star == body ? Vector3.forward : (Vector3)(star.position - body.position).normalized;
            yaw = Mathf.Atan2(sun.x, sun.z) * Mathf.Rad2Deg + 35; shipUT = Planetarium.GetUniversalTime(); spin.Clear(); moonUT.Clear();
            foreach (var m in body.orbitingBodies) moonNames.Add(Ui.Txt(rt, 0, 0, 160, 22, 14, Ui.Dim, m.displayName.LocalizeRemoveGender()));
            bodyName.text = body.displayName.LocalizeRemoveGender(); shipName.text = v.GetDisplayName();
        }
        // Destino e caminho do sinal; ao trocar de destino a câmera desliza até enquadrar as duas naves
        public void Aim(Vessel to, Route r)
        {
            route = r; if (body == null || body.scaledBody == null) return;
            if (to != null) Solid(to.mainBody);
            if (r != null) foreach (var p in r.stops) if (p.vessel != null) Solid(p.vessel.mainBody); else Solid(Planetarium.fetch.Home);
            string path = to == null ? "" : to.id + (r == null ? "" : string.Join(">", r.stops.Select(p => p.Name).ToArray()));
            if (to != dest) { dest = to; touched = false; destName.text = to == null ? "" : to.GetDisplayName(); }
            if (path == fitted) return;
            fitted = path; if (to != null && !touched) Fit();
        }
        // Câmera de lado para a linha entre as duas naves, no meio delas, longe o bastante para caber o caminho inteiro
        void Fit()
        {
            Vector3 a = At(vessel.GetWorldPos3D()), b = At(dest.GetWorldPos3D()), mid = (a + b) / 2, line = b - a, c = mid; float radius = (float)body.Radius * Inv, size = line.magnitude;
            wantPitch = 38; wantYaw = yaw; line.y = 0;
            if (line.magnitude > size * 0.1f) { var side = Vector3.Cross(line, Vector3.up); if (Vector3.Dot(side, mid) < 0) side = -side; wantYaw = Mathf.Atan2(side.x, side.z) * Mathf.Rad2Deg; }
            var look = Quaternion.Euler(wantPitch, wantYaw + 180, 0); var back = Quaternion.Inverse(look); var must = new List<Vector3> { a, b };
            if (route != null) for (int n = 0; n < route.stops.Count; n++)
            {
                var p = At(route.stops[n].Position); must.Add(p); if (n == 0) continue;
                var q = At(route.stops[n - 1].Position); must.Add((p + q) / 2 + look * Vector3.up * (p - q).magnitude * 0.25f); // topo do arco
            }
            // o planeta de cada ponta também aparece inteiro, menos quando as duas naves estão bem perto uma da outra
            foreach (var w in new[] { body, dest.mainBody })
            {
                float big = (float)w.Radius * Inv; if (size < big * 0.5f) continue;
                foreach (var d in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right }) must.Add(At(w.position) + look * d * big);
            }
            float wide = Tan * cam.aspect * 0.8f, high = Tan * 0.74f;
            for (int k = 0; k < 4; k++)
            {
                wantDist = radius * 0.6f; foreach (var p in must) { var q = back * (p - c); wantDist = Mathf.Max(wantDist, Mathf.Max(Mathf.Abs(q.x) / wide, Mathf.Abs(q.y) / high) - q.z); }
                float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
                foreach (var p in must) { var q = back * (p - c); float z = wantDist / Mathf.Max(wantDist * 0.05f, wantDist + q.z); x0 = Mathf.Min(x0, q.x * z); x1 = Mathf.Max(x1, q.x * z); y0 = Mathf.Min(y0, q.y * z); y1 = Mathf.Max(y1, q.y * z); }
                if (k < 3) c += look * new Vector3((x0 + x1) / 2, (y0 + y1) / 2, 0);
            }
            if (mid.magnitude < radius * 3) wantDist = Mathf.Max(wantDist, radius * 1.5f / Tan);
            maxDist = Mathf.Max(maxDist, wantDist * 3); wantDist = Mathf.Clamp(wantDist, minDist, maxDist); wantOffset = c - mid; gliding = true;
        }
        void Solid(CelestialBody b)
        {
            if (b == null || b.scaledBody == null || solid.Contains(b)) return;
            solid.Add(b); if (!globes.Exists(g => g.body == b)) globes.Add(new Globe(b)); dirty = true;
        }
        public void Flow(bool moving, bool active) { flowing = moving; if (active && !sending) flow = 0; sending = active; }
        public void OnDrag(PointerEventData e) { gliding = false; touched = true; yaw += e.delta.x * 0.3f; pitch = Mathf.Clamp(pitch - e.delta.y * 0.3f, -88, 88); dirty = true; }
        public void OnScroll(PointerEventData e) { gliding = false; touched = true; dist = Mathf.Clamp(dist * Mathf.Pow(0.88f, e.scrollDelta.y), minDist, maxDist); dirty = true; }

        void Glide()
        {
            if (!follow) return;
            float k = 1 - Mathf.Exp(-5 * Time.unscaledDeltaTime); var want = At(vessel.GetWorldPos3D()); if (dest != null) want = (want + At(dest.GetWorldPos3D())) / 2 + wantOffset;
            if ((want - focus).magnitude > dist * 0.001f) dirty = true;
            focus = Vector3.Lerp(focus, want, k); if (!gliding) return;
            yaw = Mathf.LerpAngle(yaw, wantYaw, k); pitch = Mathf.Lerp(pitch, wantPitch, k); dist = Mathf.Lerp(dist, wantDist, k); dirty = true;
            if (Mathf.Abs(dist - wantDist) < wantDist * 0.002f && Mathf.Abs(Mathf.DeltaAngle(yaw, wantYaw)) < 0.1f) gliding = false;
        }

        void LateUpdate()
        {
            lines.Clear(); foreach (var t in stopNames) t.enabled = false;
            destName.enabled = false;
            if (body == null || body.scaledBody == null || vessel == null) { bodyName.text = shipName.text = ""; lines.SetVerticesDirty(); return; }
            Glide();
            var center = body.scaledBody.transform.position;
            var look = Quaternion.Euler(pitch, yaw + 180, 0); cam.transform.rotation = look; cam.transform.position = center + focus - look * Vector3.forward * dist;
            cam.nearClipPlane = Mathf.Max(0.02f, dist * 0.005f); cam.farClipPlane = dist * 60 + 50000;
            double now = Planetarium.GetUniversalTime(); bool moving = false;
            foreach (var g in globes)
            {
                double u; var o = g.body;
                if (!spin.TryGetValue(o, out u)) u = now;
                spin[o] = u = o.inverseRotation || !o.rotates ? now : Chase(u, now, Math.Abs(o.rotationPeriod), 6);
                g.Spin(u == now, 60 * Time.unscaledDeltaTime); moving |= u != now;
                if (o.referenceBody != body || o == body || follow) continue;
                if (!moonUT.TryGetValue(o, out u)) u = now;
                moonUT[o] = Chase(u, now, o.orbit.period, 4);
            }
            if (dirty || moving || TimeWarp.CurrentRateIndex > 0 || Time.frameCount % 2 == 0) { Photo(center); dirty = false; }

            for (int n = 0; n < body.orbitingBodies.Count && n < moonNames.Count; n++)
            {
                var m = body.orbitingBodies[n]; Trace(m.orbit, new Color(0.6f, 0.62f, 0.7f, 0.55f), 1.5f);
                Vector2 p; bool seen = Visible(Where(m), out p); moonNames[n].enabled = seen; if (!seen) continue;
                lines.Dot(p, 3, Ui.Dim); moonNames[n].rectTransform.anchoredPosition = p + new Vector2(0, 16);
            }
            if (dest != null)
            {
                if (dest.mainBody == body.referenceBody && body.orbit != null) Trace(body.orbit, new Color(0.6f, 0.62f, 0.7f, 0.55f), 1.5f);
                if (!dest.LandedOrSplashed) Trace(dest.orbit, new Color(0.92f, 0.93f, 0.95f, 0.5f), 1.5f);
            }
            if (!vessel.LandedOrSplashed) { var c = Ui.Lime; if (follow) c.a = 0.4f; Trace(vessel.orbit, c, follow ? 1.5f : 2.5f); }
            if (route != null && dest != null) Path();
            Vector2 s; bool ok = Visible(vessel.LandedOrSplashed || follow ? vessel.GetWorldPos3D() - body.position : vessel.orbit.getPositionAtUT(ShownTime()) - body.position, out s);
            Mark(shipName, ok, s, Ui.Lime);
            // o destino aparece apagado quando está atrás de um planeta
            if (dest != null) { bool behind; ok = Project(dest.GetWorldPos3D() - body.position, out s, out behind); var c = Ui.Bright; if (behind) c.a = 0.55f; Mark(destName, ok, s, c); destName.color = c; }
            Vector2 b; bodyName.enabled = Visible(new Vector3d(0, -body.Radius * 1.12, 0), out b); bodyName.rectTransform.anchoredPosition = b - new Vector2(0, 12);
            lines.SetVerticesDirty();
        }
        void Mark(TextMeshProUGUI name, bool on, Vector2 p, Color c)
        {
            name.enabled = on; if (!on) return;
            lines.Dot(p, 6, Color.black); lines.Dot(p, 4.5f, c); name.rectTransform.anchoredPosition = p + new Vector2(0, 20);
        }

        // Cada trecho do sinal é um pulo em arco. Prévia: pontilhado. Enviando: linha cheia com um cometa que vai da nave ao destino.
        readonly List<Vector2> pts = new List<Vector2>(); readonly List<float> run = new List<float>(); readonly List<bool> dim = new List<bool>();
        void Path()
        {
            pts.Clear(); run.Clear(); dim.Clear(); float len = 0; const int N = 48; var up = (Vector3d)cam.transform.up;
            for (int h = 0; h + 1 < route.stops.Count; h++)
            {
                if (route.stops[h].vessel == null && route.stops[h].node == null) return;
                Vector3d a = route.stops[h].Position - body.position, b = route.stops[h + 1].Position - body.position, d = b - a, mid = (a + b) / 2;
                var bend = up + mid.normalized * 0.6; double dd = d.sqrMagnitude; if (dd < 1) continue;
                bend -= d * (Vector3d.Dot(bend, d) / dd); bend = bend.normalized * Math.Sqrt(dd) * 0.22;
                for (int n = h == 0 ? 0 : 1; n <= N; n++)
                {
                    double t = n / (double)N; Vector2 p; bool hidden; if (!Project(a + d * t + bend * (4 * t * (1 - t)), out p, out hidden)) return;
                    if (pts.Count > 0) len += (p - pts[pts.Count - 1]).magnitude;
                    pts.Add(p); run.Add(len); dim.Add(hidden);
                }
                if (h > 0) Label(h, route.stops[h]);
            }
            if (pts.Count < 2 || len < 1) return;
            if (!sending) Dashes(len); else Comet(len);
        }
        void Label(int n, Stop p)
        {
            while (stopNames.Count < n) stopNames.Add(Ui.Txt(rt, 0, 0, 320, 22, 16, Ui.Bright, ""));
            Vector2 at; var t = stopNames[n - 1]; t.enabled = Visible(p.Position - body.position, out at); if (!t.enabled) return;
            lines.Dot(at, 5, Color.black); lines.Dot(at, 3.5f, Ui.Orange); t.text = p.Name; t.rectTransform.anchoredPosition = at - new Vector2(0, 18);
        }
        void Dashes(float len)
        {
            const float step = 16, dash = 9;
            for (int n = 1; n < pts.Count; n++)
                for (float x = Mathf.Floor(run[n - 1] / step) * step; x < run[n]; x += step)
                {
                    float a = Mathf.Max(x, run[n - 1]), b = Mathf.Min(x + dash, run[n]); if (b <= a) continue;
                    float w = run[n] - run[n - 1]; var c = Ui.Orange; c.a = dim[n] ? 0.35f : 1;
                    lines.Line(Vector2.Lerp(pts[n - 1], pts[n], (a - run[n - 1]) / w), Vector2.Lerp(pts[n - 1], pts[n], (b - run[n - 1]) / w), c, 3);
                }
        }
        void Comet(float len)
        {
            float tail = Mathf.Clamp(len * 0.38f, 40, 300), speed = Mathf.Max(260, len / 2.6f);
            if (flowing) flow += speed * Time.unscaledDeltaTime;
            float head = flow % (len + tail); var tip = new Color(1, 0.9f, 0.68f);
            for (int n = 1; n < pts.Count; n++) { var c = Ui.Orange; c.a = dim[n] ? 0.25f : 0.6f; lines.Line(pts[n - 1], pts[n], c, 2.5f); }
            if (!flowing) return;
            // a cauda clareia e engrossa até a cabeça, em pedaços pequenos para o gradiente ficar liso
            const int parts = 70;
            for (int n = 0; n < parts; n++)
            {
                float x0 = head - tail + tail * n / parts, x1 = head - tail + tail * (n + 1) / parts, k = (n + 1f) / parts; if (x1 <= 0 || x0 >= len) continue;
                var c = Color.Lerp(Ui.Orange, tip, k * k); c.a = k * k; lines.Line(Along(x0), Along(x1), c, 2.5f + 5 * k * k);
            }
            if (head > len) return;
            var p = Along(head); var halo = Ui.Orange; halo.a = 0.75f; lines.Glow(p, 26, halo); lines.Dot(p, 5.5f, tip); lines.Dot(p, 3, Color.white);
        }
        Vector2 Along(float x)
        {
            x = Mathf.Clamp(x, 0, run[run.Count - 1]); int n = run.BinarySearch(x); if (n < 0) n = ~n; n = Mathf.Clamp(n, 1, run.Count - 1);
            float w = run[n] - run[n - 1]; return w <= 0 ? pts[n] : Vector2.Lerp(pts[n - 1], pts[n], (x - run[n - 1]) / w);
        }

        // No warp alto as coisas dariam várias voltas por quadro e pareceriam pular. Aqui uma volta leva pelo menos "turn" segundos,
        // e quando o tempo volta ao normal o que ficou para trás segue até o lugar certo, sempre para a frente.
        static double Chase(double shown, double now, double period, double turn)
        {
            double step = period / turn * Time.unscaledDeltaTime; if (!(period > 0) || double.IsInfinity(period)) return now;
            if (TimeWarp.CurrentRate * Time.unscaledDeltaTime >= step) return shown + step;
            double left = (now - shown) % period; if (left < 0) left += period;
            return left <= step || left > period * 0.98 ? now : now - left + step;
        }
        double ShownTime() { return shipUT = Chase(shipUT, Planetarium.GetUniversalTime(), vessel.orbit.eccentricity < 1 ? vessel.orbit.period : 0, 3); }
        // Lugar de um astro no mapa, contado do planeta da nave
        Vector3d Where(CelestialBody b)
        {
            double u; return b == body ? Vector3d.zero : (moonUT.TryGetValue(b, out u) ? b.orbit.getPositionAtUT(u) : b.position) - body.position;
        }
        bool Visible(Vector3d rel, out Vector2 p) { bool hidden; return Project(rel, out p, out hidden) && !hidden; }
        bool Project(Vector3d rel, out Vector2 p, out bool hidden)
        {
            Vector3 q = (Vector3)(rel * Inv), eye = cam.transform.position - body.scaledBody.transform.position;
            var v = cam.WorldToViewportPoint(body.scaledBody.transform.position + q); p = new Vector2((v.x - 0.5f) * rt.sizeDelta.x, (v.y - 0.5f) * rt.sizeDelta.y);
            // atrás de algum planeta?
            hidden = false; var d = q - eye; float len = d.magnitude; d /= len;
            foreach (var s in solid)
            {
                var o = s == body ? eye : eye - (Vector3)(Where(s) * Inv);
                float r = (float)s.Radius * Inv * 0.995f, b = Vector3.Dot(o, d), c = o.sqrMagnitude - r * r, k = b * b - c, hit = k > 0 ? -b - Mathf.Sqrt(k) : -1;
                if (hit > 0 && hit < len - r * 0.01f) hidden = true;
            }
            return v.z > 0;
        }
        void Trace(Orbit o, Color c, float w)
        {
            const int N = 160; bool closed = o.eccentricity < 1; Vector2 last = Vector2.zero; bool had = false;
            double now = Planetarium.GetUniversalTime(), end = Math.Min(o.EndUT, now + 86400 * 30);
            for (int n = 0; n <= N; n++)
            {
                var rel = (closed ? o.getPositionFromEccAnomaly(2 * Math.PI * n / N) : o.getPositionAtUT(now + (end - now) * n / N)) - body.position;
                Vector2 p; bool hidden, ok = Project(rel, out p, out hidden);
                if (ok && had) { var k = c; if (hidden) k.a *= 0.18f; lines.Line(last, p, k, w); }
                last = p; had = ok;
            }
        }
        // Planetas próprios do mapa, ligados só durante a foto, com a luz vindo de perto da câmera: o lado visível aparece inteiro
        void Photo(Vector3 center)
        {
            foreach (var g in globes) { g.Paint(solid.Contains(g.body)); g.Place(center + (Vector3)(Where(g.body) * Inv)); g.Show(true); }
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
