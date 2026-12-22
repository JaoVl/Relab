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
        struct Seg { public Vector2 a, b; public Color32 c; public float w; public bool glow; public Vector2[] face; public float r, from, to; }
        const float Soft = 1.3f; // largura da borda que some aos poucos
        List<Seg> segs = new List<Seg>(), built = new List<Seg>(); // o que está sendo desenhado, e o que está na tela
        public void Clear() { segs.Clear(); }
        // Só refaz o desenho se algo mudou o bastante para se ver
        public void Done()
        {
            bool same = segs.Count == built.Count; for (int n = 0; same && n < segs.Count; n++) same = Same(segs[n], built[n]);
            if (same) return;
            var t = built; built = segs; segs = t; SetVerticesDirty();
        }
        static bool Near(float a, float b, float room) { float d = a - b; return d < room && d > -room; }
        static bool Same(Seg a, Seg b)
        {
            const float Px = 0.12f; float turn = a.r > 0 ? Px / a.r : 1;
            return a.face == null && b.face == null && a.glow == b.glow && a.c.r == b.c.r && a.c.g == b.c.g && a.c.b == b.c.b && a.c.a == b.c.a && (a.a == a.b) == (b.a == b.b) && Near(a.a.x, b.a.x, Px) && Near(a.a.y, b.a.y, Px) && Near(a.b.x, b.b.x, Px) && Near(a.b.y, b.b.y, Px)
                && Near(a.w, b.w, 0.06f) && Near(a.r, b.r, Px) && Near(a.from, b.from, turn) && Near(a.to, b.to, turn);
        }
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
        // Arco de um círculo numa faixa só, com as pontas redondas
        public void Arc(Vector2 center, float r, float from, float to, float w, Color c) { segs.Add(new Seg { a = center, r = r, from = from, to = to, w = w, c = c }); }
        // Forma cheia, sem reentrâncias; o contorno por cima deixa a borda macia
        public void Face(Vector2[] p, Color c) { segs.Add(new Seg { face = p, c = c }); }
        static Vector2 Dir(float a) { return new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
        // Direções de um círculo de N lados, feitas uma vez só
        static readonly Vector2[][] rings = new Vector2[121][];
        static Vector2[] Ring(int N) { if (rings[N] == null) { var r = rings[N] = new Vector2[N]; for (int n = 0; n < N; n++) r[n] = Dir(n * Mathf.PI * 2 / N); } return rings[N]; }
        protected override void UpdateGeometry()
        {
            Brush.Begin(); for (int n = 0; n < built.Count; n++) Shape(built[n]);
            Brush.End(canvasRenderer, false);
        }
        static void Shape(Seg s)
        {
            var clear = s.c; clear.a = 0; int i = Brush.Count; float x = s.a.x, y = s.a.y;
            if (s.face != null)
            {
                if (!Brush.Room(s.face.Length, s.face.Length)) return;
                foreach (var p in s.face) Brush.Point(p.x, p.y, s.c);
                for (int n = 2; n < s.face.Length; n++) Brush.Tri(i, i + n - 1, i + n);
                return;
            }
            if (s.r > 0)
            {
                // pedaços do tamanho que o olho pede: arco pequeno não precisa de muitos
                const int Cap = 8; float angle = s.to - s.from, half = Mathf.Max(0, s.w - Soft) / 2, edge = (s.w + Soft) / 2; int N = Mathf.Clamp((int)(Mathf.Abs(angle) * s.r / 7), 8, 140);
                if (!Brush.Room((N + 1) * 4 + 2 * (Cap * 2 + 3), N * 6 + Cap * 6)) return;
                float r0 = s.r - edge, r1 = s.r - half, r2 = s.r + half, r3 = s.r + edge, cs = Mathf.Cos(angle / N), sn = Mathf.Sin(angle / N); var d = Dir(s.from);
                for (int n = 0; n <= N; n++)
                {
                    Brush.Point(x + d.x * r0, y + d.y * r0, clear); Brush.Point(x + d.x * r1, y + d.y * r1, s.c); Brush.Point(x + d.x * r2, y + d.y * r2, s.c); Brush.Point(x + d.x * r3, y + d.y * r3, clear);
                    if (n < N) Strip(i + n * 4); d = new Vector2(d.x * cs - d.y * sn, d.x * sn + d.y * cs);
                }
                if (Mathf.Abs(angle) < Mathf.PI * 2 - 0.001f) for (int e = 0; e < 2; e++) // meia-volta em cada ponta; a volta inteira não tem ponta
                {
                    float at = e == 0 ? s.from : s.to, turn = e == 0 ? -Mathf.PI : Mathf.PI; var mid = s.a + Dir(at) * s.r; int v = Brush.Count; Brush.Point(mid.x, mid.y, s.c);
                    for (int n = 0; n <= Cap; n++) { d = Dir(at + turn * n / Cap); Brush.Point(mid.x + d.x * half, mid.y + d.y * half, s.c); Brush.Point(mid.x + d.x * edge, mid.y + d.y * edge, clear); }
                    for (int n = 0; n < Cap; n++) { int p = v + 1 + n * 2; Brush.Tri(v, p, p + 2); Brush.Tri(p, p + 1, p + 3); Brush.Tri(p, p + 3, p + 2); }
                }
                return;
            }
            if (s.a == s.b) // ponto redondo
            {
                int N = Mathf.Clamp((int)(s.w * 0.8f), s.w < 6 ? 12 : 20, 120); if (!Brush.Room(1 + N * 2, N * 3)) return;
                var ring = Ring(N); var mid = s.c; if (s.glow) mid.a = (byte)(mid.a * 0.3f); float inner = s.glow ? s.w * 0.4f : s.w - Soft / 2, outer = s.w + Soft / 2; Brush.Point(x, y, s.c);
                for (int n = 0; n < N; n++)
                {
                    var d = ring[n]; int p = i + 1 + n * 2, q = n == N - 1 ? i + 1 : p + 2;
                    Brush.Point(x + d.x * inner, y + d.y * inner, mid); Brush.Point(x + d.x * outer, y + d.y * outer, clear);
                    Brush.Tri(i, p, q); Brush.Tri(p, p + 1, q + 1); Brush.Tri(p, q + 1, q);
                }
                return;
            }
            var way = s.b - s.a; if (way.sqrMagnitude < 1e-6f || !Brush.Room(8, 6)) return;
            var side = new Vector2(-way.y, way.x).normalized; var near = side * (Mathf.Max(0, s.w - Soft) / 2); var far = side * ((s.w + Soft) / 2);
            Brush.Point(x - far.x, y - far.y, clear); Brush.Point(x - near.x, y - near.y, s.c); Brush.Point(x + near.x, y + near.y, s.c); Brush.Point(x + far.x, y + far.y, clear); x = s.b.x; y = s.b.y;
            Brush.Point(x - far.x, y - far.y, clear); Brush.Point(x - near.x, y - near.y, s.c); Brush.Point(x + near.x, y + near.y, s.c); Brush.Point(x + far.x, y + far.y, clear); Strip(i);
        }
        // Os seis triângulos entre uma fileira de quatro pontos e a seguinte
        static void Strip(int v) { for (int k = 0; k < 3; k++) { Brush.Tri(v + k, v + k + 1, v + k + 5); Brush.Tri(v + k, v + k + 5, v + k + 4); } }
    }

    // Mapa pequeno: uma câmera própria olha os planetas em escala. Arrastar gira, a roda do mouse aproxima.
    // Na aba Relay ele segue a nave, enquadra as duas quando há destino e desenha o caminho do sinal.
    class MapPanel : MonoBehaviour, IDragHandler, IScrollHandler, IPointerClickHandler
    {
        const float Tan = 0.364f; // metade da altura da imagem, por unidade de distância
        RectTransform rt, labels; RenderTexture tex; Camera cam; Light lamp; MapLines lines; TextMeshProUGUI shipName, destName, bodyName, otherName;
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
            m.tex = new RenderTexture((int)w, (int)h, 24); m.tex.antiAliasing = Ui.Weak ? 2 : 4; img.GetComponent<RawImage>().texture = m.tex;
            m.cam = new GameObject("RelabMapa", typeof(Camera)).GetComponent<Camera>(); m.cam.enabled = false; m.cam.targetTexture = m.tex; m.cam.fieldOfView = 40;
            m.cam.cullingMask = 1 << Globe.Layer; m.cam.renderingPath = RenderingPath.Forward; m.cam.clearFlags = CameraClearFlags.SolidColor; m.cam.backgroundColor = new Color32(9, 8, 12, 255); m.cam.aspect = w / h;
            m.lamp = new GameObject("luz").AddComponent<Light>(); m.lamp.transform.SetParent(m.cam.transform, false); m.lamp.transform.localRotation = Quaternion.Euler(12, 18, 0);
            m.lamp.type = LightType.Directional; m.lamp.cullingMask = m.cam.cullingMask; m.lamp.intensity = 1.35f; m.lamp.shadows = LightShadows.None; m.lamp.enabled = false;
            var l = Ui.Node("linhas", img, 0, 0, w, h, typeof(CanvasRenderer)); m.lines = l.gameObject.AddComponent<MapLines>(); m.lines.raycastTarget = false; Ui.Layer(l);
            m.labels = Ui.Node("nomes", img, 0, 0, w, h); Ui.Layer(m.labels); img = m.labels;
            m.bodyName = Ui.Txt(img, 0, 0, 300, 30, 25, Ui.Dim, ""); m.otherName = Ui.Txt(img, 0, 0, 300, 30, 25, Ui.Dim, ""); m.shipName = Ui.Txt(img, 0, 0, 460, 34, 31, Ui.Lime, ""); m.destName = Ui.Txt(img, 0, 0, 460, 34, 31, Ui.Bright, "");
            return m;
        }
        void OnDisable() { if (tex != null) tex.Release(); dirty = true; } // a aba escondida não segura memória da placa de vídeo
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
            moonNames.Clear(); seat.Clear(); Clear();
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
            foreach (var m in near) moonNames.Add(Ui.Txt(labels, 0, 0, 200, 28, 23, Ui.Dim, m.displayName.LocalizeRemoveGender()));
            bodyName.text = body.displayName.LocalizeRemoveGender(); shipName.text = v.GetDisplayName();
        }
        readonly HashSet<Vessel> along = new HashSet<Vessel>(); // naves do caminho do sinal
        // Destino e caminho do sinal; ao trocar de destino a câmera desliza até enquadrar as duas naves
        public void Aim(Vessel to, Route r)
        {
            route = r; along.Clear(); if (r != null) foreach (var p in r.All.SelectMany(x => x.stops)) if (p.vessel != null) along.Add(p.vessel); if (body == null || body.scaledBody == null) return;
            if (to != null) Solid(to.mainBody);
            if (r != null) foreach (var p in r.All.SelectMany(x => x.stops)) if (p.vessel != null) Solid(p.vessel.mainBody); else Solid(Planetarium.fetch.Home);
            string path = to == null ? "sem " + relays.Count + " " + ships.Count : to.id + (r == null ? "" : string.Join(">", r.All.SelectMany(x => x.stops).Select(p => p.Name).ToArray()));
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
            if (dest == null) foreach (var v in ships) if (v != null && v.mainBody == body && v.orbit != null && v.orbit.radius < body.Radius * 12) must.Add(At(v.GetWorldPos3D())); // para escolher, as naves em volta aparecem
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
        int Under(Vector2 screen)
        {
            Vector2 p; if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screen, null, out p)) return -1;
            int best = -1; float near = 26; for (int n = 0; n < hot.Count; n++) { float d = Mathf.Min((hotAt[n] - p).magnitude, Named(n, p) ? 9 : 1e9f); if (d < near) { near = d; best = n; } }
            return best;
        }
        public void OnPointerClick(PointerEventData e) { if (e.dragging) return; int n = Under(e.position); if (n < 0) return; if (hotShip[n]) chose(hot[n]); else clicked(hot[n]); }
        // O nome também recebe o clique, na largura toda dele
        bool Named(int n, Vector2 p) { var b = hotName[n]; return Mathf.Abs(p.x - b.x) < b.z + 6 && Mathf.Abs(p.y - b.y) < 14; }
        // Bolinha com anel: laranja quando ligado, cinza quando desligado, clara com o mouse em cima
        void Knob(Vessel v, Vector2 p, bool lit)
        {
            hot.Add(v); hotAt.Add(p); hotShip.Add(false); hotName.Add(new Vector3(p.x, p.y - 17, 45)); var c = v == over ? Ui.Bright : lit ? Ui.Orange : Ui.Dim;
            lines.Dot(p, 10, c); lines.Dot(p, 8, Color.black); lines.Dot(p, 4.5f, lit ? Ui.Orange : c);
        }
        public void OnScroll(PointerEventData e) { gliding = false; touched = true; dist = Mathf.Clamp(dist * Mathf.Pow(0.88f, e.scrollDelta.y), minDist, maxDist); dirty = true; }

        void Glide()
        {
            if (!follow) return;
            float k = 1 - Mathf.Exp(-5 * dt); var want = At(vessel.GetWorldPos3D()); if (dest != null) want = (want + At(dest.GetWorldPos3D())) / 2 + wantOffset;
            if ((want - focus).magnitude > dist * 0.001f) dirty = true;
            focus = Vector3.Lerp(focus, want, gliding && wantDist < dist ? 1 - Mathf.Exp(-14 * dt) : k); if (!gliding) return; // ao se aproximar, mira antes de chegar perto, para o mapa não ficar vazio no caminho
            yaw = Mathf.LerpAngle(yaw, wantYaw, k); pitch = Mathf.Lerp(pitch, wantPitch, k); dist = Mathf.Lerp(dist, wantDist, k); dirty = true;
            if (Mathf.Abs(dist - wantDist) < wantDist * 0.002f && Mathf.Abs(Mathf.DeltaAngle(yaw, wantYaw)) < 0.1f) gliding = false;
        }

        bool Inside(Vector3 eye) { foreach (var s in solid) if ((eye - (Vector3)(Where(s) * Inv)).magnitude < Rad(s) * Inv * 1.15f) return true; return false; }

        Quaternion shotLook; Vector3 shotEye;
        float dt, shotAt; bool fading; // tempo desde a última conta
        void LateUpdate()
        {
            // com tudo parado as naves mal andam na tela: basta refazer 30 vezes por segundo
            dt += Time.unscaledDeltaTime; bool lively = dirty || gliding || fading || sending || TimeWarp.CurrentRateIndex > 0; if (!lively && dt < Ui.Beat) return;
            fading = false; Refresh(); dt = 0;
        }
        void Refresh()
        {
            int under = Under(Ui.Mouse); over = under < 0 ? null : hot[under]; hot.Clear(); hotAt.Clear(); hotShip.Clear(); hotName.Clear();
            lines.Clear(); bool named = false;
            if (dest == null) destName.enabled = false;
            if (body == null || body.scaledBody == null || vessel == null) { bodyName.text = shipName.text = ""; otherName.enabled = false; Off(relayNames, 0); Off(fleetNames, 0); Off(stopNames, 0); lines.Done(); return; }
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
                g.Spin(u == now, 60 * hurry * dt); moving |= u != now;
                if (o.referenceBody != body || o == body || follow) continue;
                if (!moonUT.TryGetValue(o, out u)) u = now;
                moonUT[o] = Chase(u, now, o.orbit.period, 4 / hurry);
            }
            if (cam.transform.rotation != shotLook || (cam.transform.position - center - shotEye).sqrMagnitude > dist * dist * 1e-8f) { dirty = true; shotLook = cam.transform.rotation; shotEye = cam.transform.position - center; } // a foto acompanha a câmera em todo quadro
            Prepare(center);
            // a foto é o que mais pesa: só com a câmera andando ela sai em todo quadro
            float since = Time.unscaledTime - shotAt; if (dirty || since > (moving || TimeWarp.CurrentRateIndex > 0 ? Ui.Beat : 0.2f)) { Photo(center); dirty = false; shotAt = Time.unscaledTime; }

            for (int n = 0; n < near.Count && n < moonNames.Count; n++)
            {
                var m = near[n]; Trace(m == parent ? body.orbit : m.orbit, new Color(0.6f, 0.62f, 0.7f, 0.55f * faint), 1.5f);
                Vector2 p; bool behind; if (!Project(Where(m), out p, out behind)) { moonNames[n].enabled = false; continue; }
                Fade(moonNames[n], Ui.Dim, behind ? 0 : 1); if (!behind && m != parent) lines.Dot(p, 3, Ui.Dim);
                if (m == parent && Project(Where(m) - new Vector3d(0, Rad(m) * 1.2, 0), out p, out behind)) p -= new Vector2(0, 28);
                seat[moonNames[n]] = p + new Vector2(0, 16);
            }
            if (dest != null)
            {
                var a = Root(body); var b2 = Root(dest.mainBody);
                if (a != b2) { var o = new Color(0.6f, 0.62f, 0.7f, 0.5f * faint); if (a.orbit != null) Trace(a.orbit, o, 1.5f); if (b2.orbit != null) Trace(b2.orbit, o, 1.5f); } // outro planeta: as órbitas em volta do Sol
                if (!dest.LandedOrSplashed) Trace(dest.orbit, new Color(0.92f, 0.93f, 0.95f, 0.5f * faint), 1.5f);
                var w = dest.mainBody; Vector2 q; if (w != body && !near.Contains(w) && Visible(Where(w) - new Vector3d(0, Rad(w) * 1.12, 0), out q)) { named = otherName.enabled = true; otherName.text = Text.Name(w); seat[otherName] = q - new Vector2(0, 12); }
            }
            if (!named) otherName.enabled = false;
            if (!vessel.LandedOrSplashed) { var c = ghost ? Ui.Dim : Ui.Lime; if (follow) c.a = 0.5f * faint; Trace(vessel.orbit, c, follow ? 1.5f : 2.5f); }
            names = 0; if (route != null && dest != null) { int lane = 0; lap = 0; foreach (var r in route.All) lap = Mathf.Max(lap, Lap(r)); foreach (var r in route.All) Path(r, lane++); }
            Off(stopNames, names);
            Satellites();
            if (ghost) shipName.enabled = false;
            else Mark(shipName, Rel(vessel.LandedOrSplashed || follow ? vessel.GetWorldPos3D() : vessel.orbit.getPositionAtUT(ShownTime())), Ui.Lime);
            if (dest != null && senders && Choosable && ships.Contains(dest)) destName.enabled = false; // aí ele é uma das naves para escolher
            else if (dest != null)
            {
                Mark(destName, Rel(dest.GetWorldPos3D()), Ui.Bright);
                // dois nomes no mesmo lugar: o do destino vai para baixo do ponto
                var gap = At(destName) - At(shipName);
                if (Mathf.Abs(gap.y) < 30 && Mathf.Abs(gap.x) < (destName.preferredWidth + shipName.preferredWidth) / 2) seat[destName] = At(destName) - new Vector2(0, 44);
            }
            // nome de satélite em cima do nome de uma das pontas: sobe para a linha de cima
            foreach (var t in stopNames) for (int k = 0; k < 2; k++)
            {
                var o = k == 0 ? shipName : destName; if (!t.enabled || !o.enabled) continue;
                var gap = At(t) - At(o);
                if (Mathf.Abs(gap.y) < 28 && Mathf.Abs(gap.x) < (t.preferredWidth + o.preferredWidth) / 2) seat[t] = At(t) + new Vector2(0, 30 - gap.y);
            }
            Fleet();
            Vector2 b; bodyName.enabled = Visible(new Vector3d(0, -Rad(body) * 1.12, 0), out b); seat[bodyName] = b - new Vector2(0, 12);
            Seat(); lines.Done();
        }
        Vector2 At(TextMeshProUGUI t) { Vector2 p; return seat.TryGetValue(t, out p) ? p : t.rectTransform.anchoredPosition; }
        // Atrás de um planeta o ponto some e o nome esmaece
        void Mark(TextMeshProUGUI name, Vector3d at, Color c)
        {
            Vector2 p; bool behind; if (!Project(at, out p, out behind)) { name.enabled = false; return; }
            Fade(name, c, behind ? 0.35f : 1); if (!behind) { lines.Dot(p, 6, Color.black); lines.Dot(p, 4.5f, c); }
            seat[name] = p + new Vector2(0, 22);
        }

        // Os outros satélites de retransmissão, para ver a rede inteira
        public List<Vessel> relays = new List<Vessel>(); public List<CommNet.CommNode> net = new List<CommNet.CommNode>(); readonly List<TextMeshProUGUI> relayNames = new List<TextMeshProUGUI>();
        void Satellites()
        {
            int used = 0; if (follow && (choosing || route == null || dest == null)) for (int n = 0; n + 1 < net.Count; n += 2) Straight(Rel(net[n].precisePosition), Rel(net[n + 1].precisePosition), new Color(0.62f, 0.66f, 0.78f, 0.3f), 1.5f);
            if (follow) foreach (var v in relays)
            {
                if (v == null || v == vessel || v == dest || (Choosable && ships.Contains(v)) || along.Contains(v)) continue;
                Vector2 p; if (used >= 24 || !Visible(Rel(v.GetWorldPos3D()), out p)) continue;
                if (relayNames.Count == used) relayNames.Add(Ui.Txt(labels, 0, 0, 360, 32, 27, Ui.Dim, ""));
                var t = relayNames[used++]; t.enabled = true; t.text = Text.Name(v); seat[t] = p - new Vector2(0, 16);
                if (Pickable) { t.color = v == over ? Ui.Bright : Ui.Dim; Knob(v, p, on != null && on.Contains(v.id)); } else { t.color = Ui.Dim; lines.Dot(p, 4.5f, Color.black); lines.Dot(p, 3, Ui.Dim); }
            }
            Off(relayNames, used);
        }

        // Naves que dá para escolher com um clique. As que estão fora do quadro ficam presas na borda, na direção delas
        public List<Vessel> ships = new List<Vessel>(); public Action<Vessel> chose; public bool locked, ghost; // "ghost" = a nave do centro é só o ponto de vista, ninguém foi escolhido ainda
        readonly List<bool> hotShip = new List<bool>(); readonly List<Vector3> hotName = new List<Vector3>(); // centro e meia largura do nome
        public bool senders; // escolhendo quem envia: o destino também pode ser clicado
        readonly List<TextMeshProUGUI> fleetNames = new List<TextMeshProUGUI>(); readonly List<Vector2> taken = new List<Vector2>(), dots = new List<Vector2>();
        public bool Choosable { get { return chose != null && !locked && !sending && TimeWarp.CurrentRate <= 100; } }
        void Fleet()
        {
            if (!Choosable) { Off(fleetNames, 0); return; }
            int used = 0; taken.Clear(); dots.Clear(); Take(shipName); Take(destName); foreach (var t in stopNames) Take(t); foreach (var t in relayNames) Take(t);
            foreach (var v in ships)
            {
                if (v == null || (v == dest && !senders) || (v == vessel && !ghost) || used >= 24) continue;
                Vector2 p; bool hidden, pinned = Pin(Rel(v.GetWorldPos3D()), out p, out hidden); float side = p.y < 0 ? 1 : -1;
                if (fleetNames.Count == used) fleetNames.Add(Ui.Txt(labels, 0, 0, 460, 34, 29, Ui.Bright, ""));
                var t = fleetNames[used++]; t.enabled = true; t.text = v.mainBody == body ? Text.Name(v) : Text.Name(v) + "  (" + Text.Name(v.mainBody) + ")";
                float half = t.preferredWidth / 2, room = Mathf.Max(0, size.x / 2 - half - 14); var at = Vector2.zero;
                for (int k = 0; k < 10; k++)
                {
                    at = p + new Vector2(0, pinned ? side * 24 : -24 - k * 26); at.x = Mathf.Clamp(at.x, -room, room);
                    if (!Crowded(at, half) && !(pinned && Close(p))) break;
                    if (!pinned) continue;
                    if (Mathf.Abs(p.x) > size.x / 2 - 50) p.y += side * 52; else p.x += (p.x > 0 ? -1 : 1) * (half + 100); // anda pela borda, na direção do meio
                }
                taken.Add(at); dots.Add(p); seat[t] = at;
                var c = v == over ? Ui.Lime : Ui.Bright; c.a = hidden && v != over ? 0.45f : 1; t.color = c;
                hot.Add(v); hotAt.Add(p); hotShip.Add(true); hotName.Add(new Vector3(at.x, at.y, half)); lines.Dot(p, 11, c); lines.Dot(p, 8.5f, Color.black); lines.Dot(p, 5, c);
                if (!pinned) continue;
                var d = p.normalized; var n = new Vector2(-d.y, d.x); lines.Line(p + d * 24, p + d * 17 + n * 7, c, 3); lines.Line(p + d * 24, p + d * 17 - n * 7, c, 3); // seta para fora do quadro
            }
            Off(fleetNames, used);
        }
        void Take(TextMeshProUGUI t) { if (t.enabled) taken.Add(At(t)); }
        bool Crowded(Vector2 at, float half) { foreach (var o in taken) if (Mathf.Abs(o.y - at.y) < 29 && Mathf.Abs(o.x - at.x) < half + 90) return true; return false; }
        bool Close(Vector2 p) { foreach (var o in dots) if ((o - p).magnitude < 34) return true; return false; }
        bool Pin(Vector3d rel, out Vector2 p, out bool hidden)
        {
            if (!Project(rel, out p, out hidden))
            {
                var q = (Vector3)(rel * inv); // atrás da câmera: vale só a direção
                p = new Vector2((view.m00 * q.x + view.m01 * q.y + view.m02 * q.z + view.m03) * size.x, (view.m10 * q.x + view.m11 * q.y + view.m12 * q.z + view.m13) * size.y).normalized * 1e5f; if (p == Vector2.zero) p = new Vector2(1e5f, 0);
            }
            float x = size.x / 2 - 44, y = size.y / 2 - (p.y > 0 ? 84 : 44), k = Mathf.Min(1, Mathf.Min(x / Mathf.Max(1, Mathf.Abs(p.x)), y / Mathf.Max(1, Mathf.Abs(p.y))));
            if (k >= 1) return false;
            p *= k; hidden = false; return true;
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
            Vector2 last = Vector2.zero, seen = last; bool was = true, straight = shape == Shape.Line;
            for (int n = 0; n <= parts; n++)
            {
                double t = n / (double)parts; Vector2 p; bool hidden; Project(Point(t), out p, out hidden);
                if (n > 0 && !(hidden && was))
                {
                    if (straight && !hidden && !was && n < parts) { seen = p; continue; } // a reta é um traço só, de uma ponta visível à outra
                    if (hidden != was) { var q = Edge((n - 1) / (double)parts, t, was, was ? p : straight ? seen : last); if (was) last = q; else p = q; }
                    if (straight && was && n < parts) { was = false; seen = p; continue; }
                    lines.Line(last, p, c, w);
                }
                last = seen = p; was = hidden;
            }
        }
        // Lugar de cada nome neste quadro; só vai para a tela no fim, e só se andou
        readonly Dictionary<TextMeshProUGUI, Vector2> seat = new Dictionary<TextMeshProUGUI, Vector2>();
        void Seat() { foreach (var s in seat) if (s.Key.enabled && (s.Key.rectTransform.anchoredPosition - s.Value).sqrMagnitude > 0.015f) s.Key.rectTransform.anchoredPosition = s.Value; }
        static void Off(List<TextMeshProUGUI> l, int from) { for (int n = from; n < l.Count; n++) l[n].enabled = false; }
        // Nomes acendem e apagam aos poucos, em vez de piscar
        void Fade(TextMeshProUGUI t, Color c, float to)
        {
            c.a = Mathf.MoveTowards(t.enabled ? t.color.a : 0, to, dt * 4); fading |= c.a != to; t.color = c; t.enabled = c.a > 0.01f;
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
            while (stopNames.Count < n) stopNames.Add(Ui.Txt(labels, 0, 0, 440, 34, 29, Ui.Bright, ""));
            Vector2 at; var t = stopNames[n - 1]; t.enabled = Visible(Rel(p.Position), out at) && !(Choosable && ships.Contains(p.vessel)); if (!t.enabled) return;
            if (Pickable && p.vessel != null) Knob(p.vessel, at, true); else { lines.Dot(at, 5, Color.black); lines.Dot(at, 3.5f, Ui.Orange); }
            t.text = p.Name; seat[t] = at - new Vector2(0, 18);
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
            if (flowing) flows[lane] += dt / lap;
            for (int n = 1; n < pts.Count; n++) { if (dim[n]) continue; var c = Ui.Orange; c.a = 0.6f; lines.Line(pts[n - 1], pts[n], c, 2.5f); }
            if (!flowing || flows[lane] < 0) return;
            float head = flows[lane] % (1 + tail), before = befores[lane]; if (head < before) before = -1;
            if (lane == 0) for (int n = 0; n < touch.Count; n++) if (touch[n] > before && touch[n] <= head) Sound.Play(n == 0 ? Tone.Send : n == touch.Count - 1 ? Tone.Arrive : Tone.Hop, (int)(flows[lane] / (1 + tail)));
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
        double Chase(double shown, double now, double period, double turn)
        {
            double step = period / turn * dt; if (!(period > 0) || double.IsInfinity(period)) return now;
            if (TimeWarp.CurrentRate * dt >= step) return shown + step;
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
            shape = Shape.Orbit; path = o; closed = o.eccentricity < 1; start = Planetarium.GetUniversalTime(); end = Math.Min(o.EndUT, start + 86400 * 30);
            // a elipse sai de três pontos dela: perguntar ao jogo por cada um dos 160 custa bem mais
            if (closed) { Vector3d a = o.getPositionFromEccAnomaly(0), b = o.getPositionFromEccAnomaly(Math.PI); ovalMid = (a + b) / 2; ovalX = (a - b) / 2; ovalY = o.getPositionFromEccAnomaly(Math.PI / 2) - ovalMid; }
            Stroke(Turns, c, w);
        }
        const int Turns = 160; static Vector2d[] circle; Vector3d ovalMid, ovalX, ovalY;
        Vector3d Oval(double t)
        {
            if (circle == null) { circle = new Vector2d[Turns + 1]; for (int k = 0; k <= Turns; k++) circle[k] = new Vector2d(Math.Cos(2 * Math.PI * k / Turns), Math.Sin(2 * Math.PI * k / Turns)); }
            double at = t * Turns; int n = (int)(at + 0.5); var c = Math.Abs(at - n) < 1e-9 ? circle[n] : new Vector2d(Math.Cos(2 * Math.PI * t), Math.Sin(2 * Math.PI * t)); return ovalMid + ovalX * c.x + ovalY * c.y;
        }
        Vector3d Spot(Orbit o, bool closed, double now, double end, double t) { var w = closed ? Oval(t) : o.getPositionAtUT(now + (end - now) * t); return o.referenceBody == Planetarium.fetch.Sun ? w - home : Rel(w); }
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
