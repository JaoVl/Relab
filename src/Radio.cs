using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Relab
{
    // Valor que muda em curva suave (sai devagar, corre no meio e chega devagar), como uma curva de Bézier
    class Ease
    {
        readonly float time; float from, to, clock = 1; public float Now { get; private set; }
        public Ease(float seconds) { time = seconds; }
        public float Go(float target, float ignore = 0.0001f)
        {
            if (Mathf.Abs(target - to) > ignore) { from = Now; to = target; clock = 0; }
            clock = Mathf.Min(1, clock + Time.unscaledDeltaTime / time); float k = clock * clock * clock * (clock * (clock * 6 - 15) + 10); return Now = Mathf.Lerp(from, to, k);
        }
    }

    // Painel do envio, visto de trás da antena: o prato num canto, o planeta do destino no outro e as ondas indo até ele.
    // Os números ficam nos dois cantos que sobram.
    class Radio
    {
        const float W = Ui.RightW, H = 296, GlobeSize = 425, GlobeR = GlobeSize * 0.4f;
        const float Dish = 84, Flat = 0.6f, Deep = 88, Tilt = 36, Pen = 6.5f; // boca do prato, quanto dela aparece de lado, fundura, inclinação e traço
        static readonly Vector2 Hub = new Vector2(-520, -34), Globe = new Vector2(520, 132), Feed = At(Dish * (Flat + 0.52f), 0);
        readonly MapLines waves, dish; readonly RawImage planet; readonly TextMeshProUGUI sent, sentOf, signal, hops, speed, time, power, packs;
        readonly Ease pace = new Ease(1.6f), glow = new Ease(1.2f), lit = new Ease(1.2f); float turn; CelestialBody shown;

        public Radio(Transform p)
        {
            var card = Ui.Round(p, Ui.RightX, -354, W, H, Ui.Card, false); card.gameObject.AddComponent<Mask>().showMaskGraphic = true; var b = card.transform; // recorta a antena e o planeta nos cantos
            planet = Ui.Drawing(b, Globe.x, Globe.y, GlobeSize, null);
            waves = Lines(b); waves.rectTransform.sizeDelta = new Vector2(W, H);
            dish = Lines(b); dish.rectTransform.sizeDelta = new Vector2(W, H);
            Ui.Txt(b, -500, 124, 220, 24, 17, Ui.Dim, Text.L("rlData"), TextAlignmentOptions.Left); sent = Number(b, -555, 88, 110, 48); sentOf = Ui.Txt(b, -395, 124, 180, 24, 17, Ui.Dim, "", TextAlignmentOptions.Left);
            Ui.Txt(b, -230, 124, 160, 24, 17, Ui.Dim, Text.L("rlSignal"), TextAlignmentOptions.Left); signal = Number(b, -255, 88, 110, 48); hops = Ui.Txt(b, -125, 124, 260, 24, 17, Ui.Dim, "", TextAlignmentOptions.Left);
            speed = Number(b, 214, -80, 160, 34); time = Sign(b, Icons.Clock(), 318, -80, 90); power = Sign(b, Icons.Bolt(), 448, -80, 62); packs = Sign(b, Icons.Box(), 548, -80, 62);
        }
        static MapLines Lines(Transform b) { var l = Ui.Node("linhas", b, 0, 0, 10, 10, typeof(CanvasRenderer)).gameObject.AddComponent<MapLines>(); l.raycastTarget = false; return l; }
        static TextMeshProUGUI Sign(Transform b, Texture2D t, float x, float y, float w) { Ui.Drawing(b, x, y, 30, t).color = Ui.Dim; return Number(b, x + 22 + w / 2, y, w, 28); }
        static TextMeshProUGUI Number(Transform b, float x, float y, float w, float size)
        {
            var t = Ui.Lcd(Ui.Txt(b, x, y, w, size + 8, size, Ui.Bright, "", TextAlignmentOptions.Left)); t.enableAutoSizing = true; t.enableWordWrapping = false; t.fontSizeMin = 16; t.fontSizeMax = size; return t;
        }
        public void Numbers(string sent, string sentOf, string signal, string hops, string speed, string time, string power, string packs)
        {
            this.sent.text = sent; this.sentOf.text = sentOf; this.signal.text = signal; this.hops.text = hops; this.speed.text = speed; this.time.text = time; this.power.text = power; this.packs.text = packs;
        }
        // "rate" = ritmo das ondas; zero deixa parado. "to" = planeta onde está o destino
        public void Draw(CelestialBody to, bool live, float rate)
        {
            if (to != shown) { shown = to; planet.texture = to == null ? null : Icons.BigPlanet(to.name); planet.enabled = to != null; }
            float hot = glow.Go(live ? 1 : 0), on = lit.Go(rate > 0 ? 1 : 0); turn = (turn + pace.Go(rate, 0.08f) * Time.unscaledDeltaTime) % 1000;
            planet.color = speed.color = Color.Lerp(Ui.Dim, Ui.Bright, on);
            waves.Clear(); if (on > 0.01f) Waves(Color.Lerp(Ui.Dim, Ui.Orange, hot), on * Mathf.Lerp(0.5f, 1, hot)); waves.SetVerticesDirty();
            Plate(Color.Lerp(Color.Lerp(Ui.Dim, Ui.Bright, on), Ui.Orange, hot));
        }
        // Antena vista por trás, em forma cheia: as costas redondas, um vão escuro, a borda da boca, a haste com a ponta e o pé.
        void Plate(Color c)
        {
            dish.Clear(); const float floor = -132; float x = Hub.x - 10;
            dish.Face(new[] { new Vector2(x - 18, -90), new Vector2(x + 28, -90), new Vector2(x + 44, floor), new Vector2(x - 36, floor) }, c); dish.Line(new Vector2(x - 46, floor), new Vector2(x + 56, floor), c, 13); dish.Dot(new Vector2(x - 46, floor), 6.5f, c); dish.Dot(new Vector2(x + 56, floor), 6.5f, c);
            var mouth = Arc(0, Flat * Dish, -90, 90); var back = Arc(0, Deep, 90, 270);
            Path(back, Ui.Card, Pen * 3.2f); Path(mouth, Ui.Card, Pen * 2);
            dish.Line(At(0, 0), Feed, c, Pen * 1.5f); dish.Dot(Feed, Pen * 1.9f, c);
            dish.Face(mouth, c); Path(mouth, c, Pen); dish.Face(back, c); Path(back, c, Pen);
            Path(Arc(-Pen * 2.1f, Flat * Dish, -80, 80), Ui.Card, Pen * 0.8f); dish.SetVerticesDirty();
        }
        // "along" = para onde a antena aponta; "side" = atravessado
        static Vector2 At(float along, float side) { float a = Tilt * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return Hub + new Vector2(c * along - s * side, s * along + c * side); }
        static Vector2[] Arc(float along, float rx, float from, float to) { var p = new Vector2[41]; for (int n = 0; n < p.Length; n++) { float g = Mathf.Lerp(from, to, n / 40f) * Mathf.Deg2Rad; p[n] = At(along + rx * Mathf.Cos(g), Dish * Mathf.Sin(g)); } return p; }
        void Path(Vector2[] p, Color c, float w) { for (int n = 0; n < p.Length; n++) { if (n > 0) dish.Line(p[n - 1], p[n], c, w); dish.Dot(p[n], w / 2, c); } }
        void Waves(Color c, float strength)
        {
            var way = Globe - new Vector2(0, 52) - Feed; float aim = Mathf.Atan2(way.y, way.x), far = way.magnitude - GlobeR - 10; const int count = 8;
            for (int n = 0; n < count; n++)
            {
                float f = (turn * 0.4f + n / (float)count) % 1, r = Mathf.Lerp(24, far, f), open = Mathf.Asin(Mathf.Min(108, 10 + r * 0.09f + Mathf.Max(0, r - 228) * 0.2f) / r); // baixas enquanto passam sob os números, abertas depois
                c.a = strength * Mathf.Clamp01(f * 10) * Mathf.Clamp01((1 - f) * 6); var last = Vector2.zero;
                for (int k = 0; k <= 20; k++) { float a = aim + Mathf.Lerp(-open, open, k / 20f); var p = Feed + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; if (k > 0) waves.Line(last, p, c, 4); last = p; }
            }
        }
    }
}
