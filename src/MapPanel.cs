using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Relab
{
    // Linhas por cima da imagem do mapa (órbitas e pontos)
    class MapLines : MaskableGraphic
    {
        struct Seg { public Vector2 a, b; public Color32 c; public float w; public bool glow; public Vector2[] face; }
        const float Soft = 1.3f; // largura da borda que some aos poucos
        readonly List<Seg> segs = new List<Seg>();
        public void Clear() { segs.Clear(); }
        // Só entra o pedaço que cabe no quadro: perto da câmera uma linha pode ter milhares de pontos de comprimento
        public void Line(Vector2 a, Vector2 b, Color c, float w)
        {
            var half = rectTransform.sizeDelta / 2 + new Vector2(8, 8); float t0 = 0, t1 = 1; var d = b - a;
            if (!Cut(-d.x, a.x + half.x, ref t0, ref t1) || !Cut(d.x, half.x - a.x, ref t0, ref t1) || !Cut(-d.y, a.y + half.y, ref t0, ref t1) || !Cut(d.y, half.y - a.y, ref t0, ref t1)) return;
            segs.Add(new Seg { a = a + d * t0, b = a + d * t1, c = c, w = w });
        }
        static bool Cut(float p, float q, ref float t0, ref float t1)
        {
            if (p == 0) return q >= 0;
            float r = q / p; if (p < 0) { if (r > t1) return false; if (r > t0) t0 = r; } else { if (r < t0) return false; if (r < t1) t1 = r; }
            return true;
        }
        public void Dot(Vector2 p, float r, Color c) { segs.Add(new Seg { a = p, b = p, c = c, w = r }); }
        public void Glow(Vector2 p, float r, Color c) { segs.Add(new Seg { a = p, b = p, c = c, w = r, glow = true }); }
        // Forma cheia, sem reentrâncias; o contorno por cima deixa a borda macia
        public void Face(Vector2[] p, Color c) { segs.Add(new Seg { face = p, c = c }); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (var s in segs)
            {
                var clear = s.c; clear.a = 0; int i = vh.currentVertCount;
                if (s.face != null)
                {
                    foreach (var p in s.face) vh.AddVert(p, s.c, Vector2.zero);
                    for (int n = 2; n < s.face.Length; n++) vh.AddTriangle(i, i + n - 1, i + n);
                    continue;
                }
                if (s.a == s.b) // ponto redondo
                {
                    int N = Mathf.Clamp((int)(s.w * 0.8f), 20, 120); vh.AddVert(s.a, s.c, Vector2.zero);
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
    class MapPanel : MonoBehaviour, IDragHandler, IScrollHandler, IPointerClickHandler
    {
        const float Tan = 0.364f; // metade da altura da imagem, por unidade de distância
        RectTransform rt; RenderTexture tex; Camera cam; Light lamp; MapLines lines; TextMeshProUGUI shipName, destName, bodyName, otherName;
        readonly List<TextMeshProUGUI> moonNames = new List<TextMeshProUGUI>(), stopNames = new List<TextMeshProUGUI>();
        readonly List<Globe> globes = new List<Globe>(); readonly List<CelestialBody> solid = new List<CelestialBody>(); // "solid" = os que escondem linhas
        readonly List<CelestialBody> near = new List<CelestialBody>(); CelestialBody parent; // astros em volta que o mapa desenha
        static CelestialBody Root(CelestialBody b) { while (b.orbit != null && b.referenceBody != null && b.referenceBody != b && b.referenceBody != Planetarium.fetch.Sun) b = b.referenceBody; return b; }
        Vessel vessel, dest; CelestialBody body; Route route; bool follow, flowing, sending;
        float yaw, pitch = 25, dist = 300, minDist = 1, maxDist = 1e6f, wantYaw, wantPitch, wantDist; Vector3 focus; bool gliding;
        float hurry = 1; Vector3 wantOffset; bool touched; string fitted;
        double shipUT; bool dirty = true; readonly Dictionary<CelestialBody, double> spin = new Dictionary<CelestialBody, double>(), moonUT = new Dictionary<CelestialBody, double>(); // o tempo que o mapa mostra

        public static MapPanel Create(Transform parent, float x, float y, float w, float h)
        {
            var shape = Ui.Round(parent, x, y, w, h, Color.white, false); shape.gameObject.AddComponent<Mask>().showMaskGraphic = false; // recorta com cantos redondos
            var img = Ui.Node("mapa", shape.transform, 0, 0, w, h, typeof(RawImage));
            var m = img.gameObject.AddComponent<MapPanel>(); m.rt = img;
            m.tex = new RenderTexture((int)w, (int)h, 24); m.tex.antiAliasing = 8; img.GetComponent<RawImage>().texture = m.tex;
            m.cam = new GameObject("RelabMapa", typeof(Camera)).GetComponent<Camera>(); m.cam.enabled = false; m.cam.targetTexture = m.tex; m.cam.fieldOfView = 40;
            m.cam.cullingMask = 1 << Globe.Layer; m.cam.renderingPath = RenderingPath.Forward; m.cam.clearFlags = CameraClearFlags.SolidColor; m.cam.backgroundColor = new Color32(9, 8, 12, 255); m.cam.aspect = w / h;
            m.lamp = new GameObject("luz").AddComponent<Light>(); m.lamp.transform.SetParent(m.cam.transform, false); m.lamp.transform.localRotation = Quaternion.Euler(12, 18, 0);
            m.lamp.type = LightType.Directional; m.lamp.cullingMask = m.cam.cullingMask; m.lamp.intensity = 1.35f; m.lamp.shadows = LightShadows.None; m.lamp.enabled = false;
            var l = Ui.Node("linhas", img, 0, 0, w, h, typeof(CanvasRenderer)); m.lines = l.gameObject.AddComponent<MapLines>(); m.lines.raycastTarget = false;
            m.bodyName = Ui.Txt(img, 0, 0, 260, 26, 17, Ui.Dim, ""); m.otherName = Ui.Txt(img, 0, 0, 260, 26, 17, Ui.Dim, ""); m.shipName = Ui.Lcd(Ui.Txt(img, 0, 0, 460, 34, 26, Ui.Lime, "")); m.destName = Ui.Lcd(Ui.Txt(img, 0, 0, 460, 34, 26, Ui.Bright, ""));
            return m;
        }
        void OnDestroy() { Clear(); if (cam != null) { cam.targetTexture = null; Destroy(cam.gameObject); } if (tex != null) { tex.Release(); Destroy(tex); } }
        void Clear() { foreach (var g in globes) g.Destroy(); globes.Clear(); solid.Clear(); }

        static float Inv { get { return ScaledSpace.InverseScaleFactor; } }
        // Posição em escala, contada do centro do planeta da nave
        Vector3 At(Vector3d world) { return (Vector3)(Rel(world) * Inv); }

        // De um planeta a outro tudo viraria um ponto. Aí cada planeta cresce junto com os satélites dele, em volta do próprio centro,
        // e a distância entre os planetas continua a real. "grow" = quanto cresce, "edge" = até onde vai o sistema desenhado.
        double grow = 1, edge; CelestialBody here, there; Vector3d home;
        Vector3d Map(Vector3d w)
        {
            if (grow == 1) return w;
            for (int n = 0; n < 2; n++)
            {
                var r = n == 0 ? here : there; if (r == Planetarium.fetch.Sun) continue;
                var o = w - r.position; double far = o.magnitude; if (far < r.sphereOfInfluence) return r.position + o * (grow * Math.Min(1, edge / Math.Max(1, far)));
            }
            return w;
        }
        Vector3d Rel(Vector3d w) { return Map(w) - home; } // contado do planeta da nave
        double Rad(CelestialBody b) { if (grow == 1) return b.Radius; var r = Root(b); return (r == here || r == there) && r != Planetarium.fetch.Sun ? b.Radius * grow : b.Radius; }
        void Zoom()
        {
            grow = 1; home = body.position; here = Root(body); if (dest == null) return;
            there = Root(dest.mainBody); if (here == there) return;
            edge = 0; foreach (var r in new[] { here, there }) if (r != Planetarium.fetch.Sun)
            {
                edge = Math.Max(edge, r.Radius * 4);
                foreach (var v in relays) if (v != null) { double far = (v.GetWorldPos3D() - r.position).magnitude; if (far < r.Radius * 12) edge = Math.Max(edge, far); }
                if (route != null) foreach (var p in route.All.SelectMany(x => x.stops)) { double far = (p.Position - r.position).magnitude; if (far < r.sphereOfInfluence) edge = Math.Max(edge, far); }
            }
            if (edge > 0) grow = Math.Max(1, (vessel.GetWorldPos3D() - dest.GetWorldPos3D()).magnitude * 0.2 / edge);
            home = Map(body.position);
        }

        public void Show(Vessel v, bool followShip)
        {
            if (v == vessel && followShip == follow && (v == null || v.mainBody == body)) return;
            vessel = v; follow = followShip; body = v == null ? null : v.mainBody; dirty = true; dest = null; route = null; fitted = null; grow = 1; if (body != null) { home = body.position; here = there = Root(body); } gliding = false; focus = wantOffset = Vector3.zero;
            foreach (var t in moonNames) Destroy(t.gameObject);
            moonNames.Clear(); Clear();
            if (body == null || body.scaledBody == null) return;
            globes.Add(new Globe(body)); solid.Add(body); near.Clear(); near.AddRange(body.orbitingBodies); parent = follow && body.referenceBody != null && body.referenceBody != body && body.referenceBody != Planetarium.fetch.Sun ? body.referenceBody : null;
            if (parent != null) { near.Add(parent); near.AddRange(parent.orbitingBodies.Where(m => m != body)); solid.Add(parent); }
            foreach (var m in near) if (m.scaledBody != null) globes.Add(new Globe(m));
            float r = (float)body.Radius * Inv;
            double far = v.LandedOrSplashed || v.orbit.eccentricity >= 1 ? body.Radius * 1.2 : v.orbit.ApR;
            minDist = r * (follow ? 0.5f : 1.3f); maxDist = Math.Max(r * 60, (float)Math.Min(body.sphereOfInfluence, 1e12) * Inv * 3);
            dist = Mathf.Clamp((float)far * Inv * 3.3f, r * 3.6f, maxDist); if (follow) focus = At(v.GetWorldPos3D());
            // começa olhando o lado iluminado, um pouco de lado
            var star = Planetarium.fetch.Sun; var sun = star == body ? Vector3.forward : (Vector3)(star.position - body.position).normalized;
            yaw = Mathf.Atan2(sun.x, sun.z) * Mathf.Rad2Deg + 35; shipUT = Planetarium.GetUniversalTime(); spin.Clear(); moonUT.Clear();
            foreach (var m in near) moonNames.Add(Ui.Txt(rt, 0, 0, 160, 22, 14, Ui.Dim, m.displayName.LocalizeRemoveGender()));
            bodyName.text = body.displayName.LocalizeRemoveGender(); shipName.text = v.GetDisplayName();
        }
        // Destino e caminho do sinal; ao trocar de destino a câmera desliza até enquadrar as duas naves
        public void Aim(Vessel to, Route r)
        {
            route = r; if (body == null || body.scaledBody == null) return;
            if (to != null) Solid(to.mainBody);
            if (r != null) foreach (var p in r.All.SelectMany(x => x.stops)) if (p.vessel != null) Solid(p.vessel.mainBody); else Solid(Planetarium.fetch.Home);
            string path = to == null ? "sem " + relays.Count : to.id + (r == null ? "" : string.Join(">", r.All.SelectMany(x => x.stops).Select(p => p.Name).ToArray()));
            if (to != dest) { dest = to; touched = false; destName.text = to == null ? "" : to.GetDisplayName(); }
            if (path == fitted) return;
            fitted = path; Zoom(); dirty = true; if (follow && !touched) Fit();
        }
        // Câmera de lado para a linha entre as duas naves, no meio delas, longe o bastante para caber o caminho inteiro
        void Fit()
        {
            Vector3 a = At(vessel.GetWorldPos3D()), b = dest != null ? At(dest.GetWorldPos3D()) : parent != null ? At(parent.position) : Vector3.zero, mid = dest != null ? (a + b) / 2 : a, line = b - a, c = (a + b) / 2;
            var other = dest != null ? dest.mainBody : parent ?? body; if (dest == null && other == body && relays.Count == 0) line = Vector3.zero;
            float radius = (float)Rad(body) * Inv, size = line.magnitude;
            wantPitch = 38; wantYaw = yaw; line.y = 0;
            if (line.magnitude > size * 0.1f) { var side = Vector3.Cross(line, Vector3.up); if (Vector3.Dot(side, (a + b) / 2) < 0) side = -side; wantYaw = Mathf.Atan2(side.x, side.z) * Mathf.Rad2Deg; }
            var look = Quaternion.Euler(wantPitch, wantYaw + 180, 0); var back = Quaternion.Inverse(look); var must = new List<Vector3> { a, b };
            if (route != null) foreach (var path in route.All) for (int n = 0; n < path.stops.Count; n++)
            {
                var p = At(path.stops[n].Position); must.Add(p); if (n == 0) continue;
                var q = At(path.stops[n - 1].Position); must.Add((p + q) / 2 + look * Vector3.up * (p - q).magnitude * 0.25f); // topo do arco
            }
            // a rede de satélites em volta das duas pontas também entra na imagem
            foreach (var v in relays) if (v != null && (v.mainBody == body || v.mainBody == other) && v.orbit != null && v.orbit.radius < v.mainBody.Radius * 12) must.Add(At(v.GetWorldPos3D()));
            // o planeta de cada ponta também aparece inteiro, menos quando as duas naves estão bem perto uma da outra
            foreach (var w in new[] { body, other })
            {
                float big = (float)Rad(w) * Inv; if (size < big * 0.5f) continue;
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
        public void Flow(bool moving, bool active) { flowing = moving; if (active && !sending) for (int n = 0; n < 3; n++) { flows[n] = 0; befores[n] = -1; } sending = active; }
        public void OnDrag(PointerEventData e) { gliding = false; touched = true; yaw += e.delta.x * 0.3f; pitch = Mathf.Clamp(pitch - e.delta.y * 0.3f, -88, 88); dirty = true; }
        // Satélites que dá para ligar e desligar com um clique, e onde estão na tela
        public Action<Vessel> clicked; public HashSet<Guid> on; readonly List<Vessel> hot = new List<Vessel>(); readonly List<Vector2> hotAt = new List<Vector2>(); Vessel over;
        bool Pickable { get { return clicked != null && follow && dest != null && !choosing && !sending; } }
        Vessel Under(Vector2 screen)
        {
            Vector2 p; if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screen, null, out p)) return null;
            Vessel best = null; float near = 26; for (int n = 0; n < hot.Count; n++) { float d = Mathf.Min((hotAt[n] - p).magnitude, (hotAt[n] - new Vector2(0, 18) - p).magnitude); if (d < near) { near = d; best = hot[n]; } }
            return best;
        }
        public void OnPointerClick(PointerEventData e) { if (e.dragging || !Pickable) return; var v = Under(e.position); if (v != null) clicked(v); }
        // Bolinha com anel: laranja quando ligado, cinza quando desligado, clara com o mouse em cima
        void Knob(Vessel v, Vector2 p, bool lit)
        {
            hot.Add(v); hotAt.Add(p); var c = v == over ? Ui.Bright : lit ? Ui.Orange : Ui.Dim;
            lines.Dot(p, 10, c); lines.Dot(p, 8, Color.black); lines.Dot(p, 4.5f, lit ? Ui.Orange : c);
        }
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

        bool Inside(Vector3 eye) { foreach (var s in solid) if ((eye - (Vector3)(Where(s) * Inv)).magnitude < Rad(s) * Inv * 1.15f) return true; return false; }

        Quaternion shotLook; Vector3 shotEye;
        void LateUpdate()
        {
            over = Pickable ? Under(Input.mousePosition) : null; hot.Clear(); hotAt.Clear();
            lines.Clear(); foreach (var t in stopNames) t.enabled = false;
            if (dest == null) destName.enabled = false; otherName.enabled = false;
            if (body == null || body.scaledBody == null || vessel == null) { bodyName.text = shipName.text = ""; lines.SetVerticesDirty(); return; }
            home = Map(body.position); Glide(); bool chosen = follow && !choosing && route != null && dest != null; float faint = chosen ? 0.4f : 1; // rota escolhida: só o arco em destaque
            var center = body.scaledBody.transform.position;
            var look = Quaternion.Euler(pitch, yaw + 180, 0); cam.transform.rotation = look; var ahead = look * Vector3.forward; float away = dist;
            for (int k = 0; k < 80 && Inside(focus - ahead * away); k++) away *= 1.06f;
            cam.transform.position = center + focus - ahead * away;
            cam.nearClipPlane = Mathf.Max(0.02f, dist * 0.005f); cam.farClipPlane = dist * 60 + 50000;
            double now = Planetarium.GetUniversalTime(); bool moving = false;
            hurry = Mathf.Clamp(Mathf.Pow(2, Mathf.Log10(Mathf.Max(1, TimeWarp.CurrentRate)) - 3), 1, 4); // 1000x: normal, 10 mil: o dobro, 100 mil: o quádruplo
            foreach (var g in globes)
            {
                double u; var o = g.body;
                if (!spin.TryGetValue(o, out u)) u = now;
                spin[o] = u = o.inverseRotation || !o.rotates ? now : Chase(u, now, Math.Abs(o.rotationPeriod), 6 / hurry);
                g.Spin(u == now, 60 * hurry * Time.unscaledDeltaTime); moving |= u != now;
                if (o.referenceBody != body || o == body || follow) continue;
                if (!moonUT.TryGetValue(o, out u)) u = now;
                moonUT[o] = Chase(u, now, o.orbit.period, 4 / hurry);
            }
            if (cam.transform.rotation != shotLook || (cam.transform.position - center - shotEye).sqrMagnitude > dist * dist * 1e-8f) { dirty = true; shotLook = cam.transform.rotation; shotEye = cam.transform.position - center; } // a foto acompanha a câmera em todo quadro
            Prepare(center);
            if (dirty || moving || TimeWarp.CurrentRateIndex > 0 || Time.frameCount % 12 == 0) { Photo(center); dirty = false; }

            for (int n = 0; n < near.Count && n < moonNames.Count; n++)
            {
                var m = near[n]; Trace(m == parent ? body.orbit : m.orbit, new Color(0.6f, 0.62f, 0.7f, 0.55f * faint), 1.5f);
                Vector2 p; bool behind; if (!Project(Where(m), out p, out behind)) { moonNames[n].enabled = false; continue; }
                Fade(moonNames[n], Ui.Dim, behind ? 0 : 1); if (!behind && m != parent) lines.Dot(p, 3, Ui.Dim);
                if (m == parent && Project(Where(m) - new Vector3d(0, Rad(m) * 1.2, 0), out p, out behind)) p -= new Vector2(0, 28);
                moonNames[n].rectTransform.anchoredPosition = p + new Vector2(0, 16);
            }
            if (dest != null)
            {
                var a = Root(body); var b2 = Root(dest.mainBody);
                if (a != b2) { var o = new Color(0.6f, 0.62f, 0.7f, 0.5f * faint); if (a.orbit != null) Trace(a.orbit, o, 1.5f); if (b2.orbit != null) Trace(b2.orbit, o, 1.5f); } // outro planeta: as órbitas em volta do Sol
                if (!dest.LandedOrSplashed) Trace(dest.orbit, new Color(0.92f, 0.93f, 0.95f, 0.5f * faint), 1.5f);
                var w = dest.mainBody; Vector2 q; if (w != body && !near.Contains(w) && Visible(Where(w) - new Vector3d(0, Rad(w) * 1.12, 0), out q)) { otherName.enabled = true; otherName.text = w.displayName.LocalizeRemoveGender(); otherName.rectTransform.anchoredPosition = q - new Vector2(0, 12); }
            }
            if (!vessel.LandedOrSplashed) { var c = Ui.Lime; if (follow) c.a = 0.5f * faint; Trace(vessel.orbit, c, follow ? 1.5f : 2.5f); }
            names = 0; if (route != null && dest != null) { int lane = 0; lap = 0; foreach (var r in route.All) lap = Mathf.Max(lap, Lap(r)); foreach (var r in route.All) Path(r, lane++); }
            Satellites();
            Mark(shipName, Rel(vessel.LandedOrSplashed || follow ? vessel.GetWorldPos3D() : vessel.orbit.getPositionAtUT(ShownTime())), Ui.Lime);
            if (dest != null)
            {
                Mark(destName, Rel(dest.GetWorldPos3D()), Ui.Bright);
                // dois nomes no mesmo lugar: o do destino vai para baixo do ponto
                var gap = destName.rectTransform.anchoredPosition - shipName.rectTransform.anchoredPosition;
                if (Mathf.Abs(gap.y) < 26 && Mathf.Abs(gap.x) < (destName.preferredWidth + shipName.preferredWidth) / 2) destName.rectTransform.anchoredPosition -= new Vector2(0, 44);
            }
            Vector2 b; bodyName.enabled = Visible(new Vector3d(0, -Rad(body) * 1.12, 0), out b); bodyName.rectTransform.anchoredPosition = b - new Vector2(0, 12);
            lines.SetVerticesDirty();
        }
        // Atrás de um planeta o ponto some e o nome esmaece
        void Mark(TextMeshProUGUI name, Vector3d at, Color c)
        {
            Vector2 p; bool behind; if (!Project(at, out p, out behind)) { name.enabled = false; return; }
            Fade(name, c, behind ? 0.35f : 1); if (!behind) { lines.Dot(p, 6, Color.black); lines.Dot(p, 4.5f, c); }
            name.rectTransform.anchoredPosition = p + new Vector2(0, 22);
        }

        // Os outros satélites de retransmissão, para ver a rede inteira
        public List<Vessel> relays = new List<Vessel>(); public List<CommNet.CommNode> net = new List<CommNet.CommNode>(); readonly List<TextMeshProUGUI> relayNames = new List<TextMeshProUGUI>();
        void Satellites()
        {
            int used = 0; if (follow && (choosing || route == null || dest == null)) for (int n = 0; n + 1 < net.Count; n += 2) Straight(Rel(net[n].precisePosition), Rel(net[n + 1].precisePosition), new Color(0.62f, 0.66f, 0.78f, 0.3f), 1.5f);
            if (follow) foreach (var v in relays)
            {
                if (v == null || v == vessel || v == dest || (route != null && route.All.Any(x => x.stops.Exists(o => o.vessel == v)))) continue;
                Vector2 p; if (used >= 24 || !Visible(Rel(v.GetWorldPos3D()), out p)) continue;
                if (relayNames.Count == used) relayNames.Add(Ui.Lcd(Ui.Txt(rt, 0, 0, 320, 28, 20, Ui.Dim, "")));
                var t = relayNames[used++]; t.enabled = true; t.text = v.GetDisplayName(); t.rectTransform.anchoredPosition = p - new Vector2(0, 16);
                if (Pickable) { t.color = v == over ? Ui.Bright : Ui.Dim; Knob(v, p, on != null && on.Contains(v.id)); } else { t.color = Ui.Dim; lines.Dot(p, 4.5f, Color.black); lines.Dot(p, 3, Ui.Dim); }
            }
            for (int n = used; n < relayNames.Count; n++) relayNames[n].enabled = false;
        }

        void Straight(Vector3d a, Vector3d b, Color c, float w) { shape = Shape.Line; from = a; way = b - a; Stroke(24, c, w); }

        // A curva que está sendo desenhada: reta, arco do sinal ou órbita. "t" vai de 0 a 1.
        enum Shape { Line, Arc, Orbit }
        Shape shape; Vector3d from, way, rise; Orbit path; double start, end; bool closed;
        Vector3d Point(double t) { return shape == Shape.Line ? from + way * t : shape == Shape.Arc ? Bow(from, way, rise, t) : Spot(path, closed, start, end, t); }
        // Entre t0 e t1 a curva some atrás de um planeta (ou da câmera), ou reaparece: acha o último ponto visível, que é a borda exata
        Vector2 Edge(double t0, double t1, bool was, Vector2 seen)
        {
            for (int k = 0; k < 10; k++) { double m = (t0 + t1) / 2; Vector2 q; bool h; Project(Point(m), out q, out h); if (!h) seen = q; if (h == was) t0 = m; else t1 = m; }
            return seen;
        }
        void Stroke(int parts, Color c, float w)
        {
            Vector2 last = Vector2.zero; bool was = true;
            for (int n = 0; n <= parts; n++)
            {
                double t = n / (double)parts; Vector2 p; bool hidden; Project(Point(t), out p, out hidden);
                if (n > 0 && !(hidden && was))
                {
                    if (hidden != was) { var q = Edge((n - 1) / (double)parts, t, was, was ? p : last); if (was) last = q; else p = q; }
                    lines.Line(last, p, c, w);
                }
                last = p; was = hidden;
            }
        }
        // Nomes acendem e apagam aos poucos, em vez de piscar
        static void Fade(TextMeshProUGUI t, Color c, float to)
        {
            c.a = Mathf.MoveTowards(t.enabled ? t.color.a : 0, to, Time.unscaledDeltaTime * 4); t.color = c; t.enabled = c.a > 0.01f;
        }

        // Cada trecho do sinal é um pulo em arco. Prévia: pontilhado. Enviando: linha cheia com um cometa que vai da nave ao destino.
        readonly List<Vector2> pts = new List<Vector2>(); readonly List<float> run = new List<float>(); readonly List<bool> dim = new List<bool>(); readonly List<float> touch = new List<float>(), par = new List<float>(); // "par" = quanto do caminho já passou, de 0 a 1: não muda quando a câmera gira
        readonly float[] flows = new float[3], befores = { -1, -1, -1 }; int names; // um cometa por caminho
        public bool choosing; // com a lista de destinos aberta, a rede inteira aparece
        void Add(Vector2 p, double share, bool hidden)
        {
            run.Add(pts.Count == 0 ? 0 : run[run.Count - 1] + (hidden ? 0 : (p - pts[pts.Count - 1]).magnitude)); pts.Add(p); dim.Add(hidden); par.Add((float)share);
        }
        // Um trecho curtinho, como da plataforma até a antena do KSC, passa num instante
        static double Share(double leap, double longest) { return leap < longest * 0.03 ? leap : Math.Max(leap, longest * 0.3); }
        double Leap(Route r, int h) { return (Rel(r.stops[h + 1].Position) - Rel(r.stops[h].Position)).magnitude; }
        void Path(Route route, int lane)
        {
            pts.Clear(); run.Clear(); dim.Clear(); par.Clear(); touch.Clear(); touch.Add(0); const int N = 48; var up = new Vector3d(0, 1, 0); // o arco sobe sempre para o norte: a forma não muda com a câmera, e de cima ele é uma reta
            // tempo de cada trecho: pela distância, com um mínimo para os curtos
            double longest = 0, all = 0, done = 0; for (int h = 0; h < route.Jumps; h++) longest = Math.Max(longest, Leap(route, h));
            for (int h = 0; h < route.Jumps; h++) all += Share(Leap(route, h), longest);
            if (all <= 0) return;
            for (int h = 0; h < route.Jumps; h++)
            {
                if (route.stops[h].vessel == null && route.stops[h].node == null) return;
                Vector3d a = Rel(route.stops[h].Position), b = Rel(route.stops[h + 1].Position), d = b - a, mid = (a + b) / 2;
                double share = Share(Leap(route, h), longest) / all; var bend = up; double dd = d.sqrMagnitude; if (dd < 1) { done += share; touch.Add((float)done); continue; }
                bend -= d * (Vector3d.Dot(bend, d) / dd); if (bend.magnitude < 0.05) bend = new Vector3d(1, 0, 0) - d * (d.x / dd); bend = bend.normalized * Math.Sqrt(dd) * 0.22;
                // perto do chão a reta corta o planeta: levanta o arco para passar por cima dele
                for (int s = 0; s < spots.Count; s++) { var o = mid - spots[s]; double high = o.magnitude; if (high > 1 && high < radii[s] * 1.2) bend = o / high * Math.Min(Math.Sqrt(dd) * 0.6, Math.Max(Math.Sqrt(dd) * 0.1, radii[s] * 1.25 - high)); }
                shape = Shape.Arc; from = a; way = d; rise = bend; bool was = true;
                for (int n = h == 0 ? 0 : 1; n <= N; n++)
                {
                    double t = n / (double)N; Vector2 p; bool hidden; Project(Point(t), out p, out hidden); var last = pts.Count > 0 ? pts[pts.Count - 1] : p;
                    if (hidden) p = was ? last : Edge((n - 1) / (double)N, t, false, last); // o pedaço escondido não anda na tela
                    else if (was && n > 0) Add(Edge((n - 1) / (double)N, t, true, p), done + share * t, true);
                    Add(p, done + share * t, hidden && was); was = hidden;
                }
                if (h > 0) Label(++names, route.stops[h]);
                done += share; if (Leap(route, h) >= longest * 0.03) touch.Add((float)done);
            }
            float len = pts.Count < 2 ? 0 : run[run.Count - 1]; if (len < 1) return;
            if (!sending) Dashes(len); else Comet(lane);
        }
        // O tempo da volta vem da distância real, suavizada: perto 2 s, Mun 2,6 s, Duna 5 s. Vale o caminho mais longo, para os cometas saírem e chegarem juntos.
        float lap;
        static float Lap(Route r) { double way = 0; for (int h = 0; h < r.Jumps; h++) way += (r.stops[h + 1].Position - r.stops[h].Position).magnitude; return 1.8f + 0.7f * Mathf.Log10(1 + (float)(way / 1e6)); }
        Vector3d Bow(Vector3d a, Vector3d d, Vector3d bend, double t)
        {
            var p = a + d * t + bend * (4 * t * (1 - t)); if (t <= 0 || t >= 1) return p;
            // o arco nunca entra no chão: passa rente por cima
            double lift = 4 * t * (1 - t), long_ = d.magnitude; // nas pontas ele encosta no chão, sem degrau
            for (int s = 0; s < spots.Count; s++) { var o = p - spots[s]; double high = o.magnitude, least = radii[s] * (1 + 0.03 * lift * Math.Min(1, long_ / (radii[s] * 0.5))); if (high < least && high > 1) p = spots[s] + o * (least / high); }
            return p;
        }
        void Label(int n, Stop p)
        {
            while (stopNames.Count < n) stopNames.Add(Ui.Lcd(Ui.Txt(rt, 0, 0, 400, 30, 23, Ui.Bright, "")));
            Vector2 at; var t = stopNames[n - 1]; t.enabled = Visible(Rel(p.Position), out at); if (!t.enabled) return;
            if (Pickable && p.vessel != null) Knob(p.vessel, at, true); else { lines.Dot(at, 5, Color.black); lines.Dot(at, 3.5f, Ui.Orange); }
            t.text = p.Name; t.rectTransform.anchoredPosition = at - new Vector2(0, 18);
        }
        bool Outside(Vector2 a, Vector2 b) { var h = size / 2; return (a.x < -h.x && b.x < -h.x) || (a.x > h.x && b.x > h.x) || (a.y < -h.y && b.y < -h.y) || (a.y > h.y && b.y > h.y); }
        void Dashes(float len)
        {
            const float step = 16, dash = 9;
            for (int n = 1; n < pts.Count; n++)
                if (!dim[n] && !Outside(pts[n - 1], pts[n])) for (float x = Mathf.Floor(Mathf.Max(run[n - 1], run[n] - 6000) / step) * step; x < run[n]; x += step)
                {
                    float a = Mathf.Max(x, run[n - 1]), b = Mathf.Min(x + dash, run[n]); if (b <= a) continue;
                    float w = run[n] - run[n - 1]; var c = Ui.Orange;
                    lines.Line(Vector2.Lerp(pts[n - 1], pts[n], (a - run[n - 1]) / w), Vector2.Lerp(pts[n - 1], pts[n], (b - run[n - 1]) / w), c, 3);
                }
        }
        void Comet(int lane)
        {
            const float tail = 0.32f;
            if (flowing) flows[lane] += Time.unscaledDeltaTime / lap;
            for (int n = 1; n < pts.Count; n++) { if (dim[n]) continue; var c = Ui.Orange; c.a = 0.6f; lines.Line(pts[n - 1], pts[n], c, 2.5f); }
            if (!flowing || flows[lane] < 0) return;
            float head = flows[lane] % (1 + tail), before = befores[lane]; if (head < before) before = -1;
            if (lane == 0) for (int n = 0; n < touch.Count; n++) if (touch[n] > before && touch[n] <= head) Sound.Play(n == 0 ? Tone.Send : n == touch.Count - 1 ? Tone.Arrive : Tone.Hop);
            befores[lane] = head; var tip = new Color(1, 0.9f, 0.68f);
            // a cauda clareia e engrossa até a cabeça, em pedaços pequenos para o gradiente ficar liso
            const int parts = 70;
            for (int n = 0; n < parts; n++)
            {
                float x0 = head - tail + tail * n / parts, x1 = head - tail + tail * (n + 1) / parts, k = (n + 1f) / parts; if (x1 <= 0 || x0 >= 1 || dim[Leg((x0 + x1) / 2)]) continue;
                var c = Color.Lerp(Ui.Orange, tip, k * k); c.a = k * k; lines.Line(Along(x0), Along(x1), c, 2.5f + 5 * k * k);
            }
            if (head > 1 || dim[Leg(head)]) return;
            var p = Along(head); var halo = Ui.Orange; halo.a = 0.75f; lines.Glow(p, 26, halo); lines.Dot(p, 5.5f, tip); lines.Dot(p, 3, Color.white);
        }
        int Leg(float x) { int n = par.BinarySearch(x); if (n < 0) n = ~n; return Mathf.Clamp(n, 1, par.Count - 1); }
        Vector2 Along(float x)
        {
            x = Mathf.Clamp01(x); int n = Leg(x); float w = par[n] - par[n - 1]; return w <= 0 ? pts[n] : Vector2.Lerp(pts[n - 1], pts[n], (x - par[n - 1]) / w);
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
        double ShownTime() { return shipUT = Chase(shipUT, Planetarium.GetUniversalTime(), vessel.orbit.eccentricity < 1 ? vessel.orbit.period : 0, 3 / hurry); }
        // Lugar de um astro no mapa, contado do planeta da nave
        Vector3d Where(CelestialBody b)
        {
            double u; return b == body ? Vector3d.zero : Rel(moonUT.TryGetValue(b, out u) ? b.orbit.getPositionAtUT(u) : b.position);
        }
        // Contas da câmera feitas uma vez por quadro; cada ponto das linhas só usa o resultado
        Matrix4x4 view; Vector3 eye; Vector2 size; double inv; readonly List<Vector4> balls = new List<Vector4>(); readonly List<Vector3d> spots = new List<Vector3d>(); readonly List<double> radii = new List<double>();
        void Prepare(Vector3 center)
        {
            inv = Inv; size = rt.sizeDelta; eye = cam.transform.position - center; view = cam.projectionMatrix * cam.worldToCameraMatrix * Matrix4x4.Translate(center); balls.Clear(); spots.Clear(); radii.Clear();
            foreach (var s in solid) { var at = Where(s); double r = Rad(s); var o = eye - (Vector3)(at * inv); balls.Add(new Vector4(o.x, o.y, o.z, (float)(r * inv) * 0.998f)); spots.Add(at); radii.Add(r); }
        }
        bool Visible(Vector3d rel, out Vector2 p) { bool hidden; return Project(rel, out p, out hidden) && !hidden; }
        bool Project(Vector3d rel, out Vector2 p, out bool hidden)
        {
            float qx = (float)(rel.x * inv), qy = (float)(rel.y * inv), qz = (float)(rel.z * inv);
            float w = view.m30 * qx + view.m31 * qy + view.m32 * qz + view.m33; hidden = false; if (w < dist * 0.004f) { p = Vector2.zero; hidden = true; return false; } // atrás da câmera
            float k0 = 0.5f / w;
            p = new Vector2((view.m00 * qx + view.m01 * qy + view.m02 * qz + view.m03) * k0 * size.x, (view.m10 * qx + view.m11 * qy + view.m12 * qz + view.m13) * k0 * size.y);
            // atrás de algum planeta?
            var d = new Vector3(qx - eye.x, qy - eye.y, qz - eye.z); float len = d.magnitude; d /= len;
            for (int n = 0; n < balls.Count; n++)
            {
                var o = balls[n]; float r = o.w, b = o.x * d.x + o.y * d.y + o.z * d.z, c = o.x * o.x + o.y * o.y + o.z * o.z - r * r, k = b * b - c, hit = k > 0 ? -b - Mathf.Sqrt(k) : -1;
                if (hit > 0 && hit < len - r * 0.01f) { hidden = true; break; }
            }
            return true;
        }
        void Trace(Orbit o, Color c, float w)
        {
            shape = Shape.Orbit; path = o; closed = o.eccentricity < 1; start = Planetarium.GetUniversalTime(); end = Math.Min(o.EndUT, start + 86400 * 30); Stroke(160, c, w);
        }
        Vector3d Spot(Orbit o, bool closed, double now, double end, double t) { var w = closed ? o.getPositionFromEccAnomaly(2 * Math.PI * t) : o.getPositionAtUT(now + (end - now) * t); return o.referenceBody == Planetarium.fetch.Sun ? w - home : Rel(w); }
        // Planetas próprios do mapa, ligados só durante a foto, com a luz vindo de perto da câmera: o lado visível aparece inteiro
        void Photo(Vector3 center)
        {
            foreach (var g in globes) { g.Paint(solid.Contains(g.body)); g.Place(center + (Vector3)(Where(g.body) * Inv), (float)(Rad(g.body) / g.body.Radius)); g.Show(true); }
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
