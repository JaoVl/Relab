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
        const float W = Ui.RightW, H = 296, Dish = 190, Flat = 0.86f, GlobeSize = 425, GlobeR = GlobeSize * 0.4f; // "Flat" = o prato um pouco inclinado
        static readonly Vector2 Hub = new Vector2(-566, -152), Globe = new Vector2(520, 132), Aim = (Globe - Hub).normalized, Feed = Hub + Aim * (Dish * Flat + 74);
        readonly MapLines waves, dish; readonly RawImage planet; readonly TextMeshProUGUI sent, sentOf, signal, hops, speed, time, power, packs;
        readonly Ease pace = new Ease(1.6f), glow = new Ease(1.2f), lit = new Ease(1.2f); float turn; CelestialBody shown;

        public Radio(Transform p)
        {
            var card = Ui.Round(p, Ui.RightX, -354, W, H, Ui.Card, false); card.gameObject.AddComponent<Mask>().showMaskGraphic = true; var b = card.transform; // recorta a antena e o planeta nos cantos
            planet = Ui.Drawing(b, Globe.x, Globe.y, GlobeSize, null);
            waves = Lines(b); waves.rectTransform.sizeDelta = new Vector2(W, H);
            // o prato é desenhado de frente e depois girado e achatado, tudo junto
            dish = Lines(b); var rt = dish.rectTransform; rt.sizeDelta = new Vector2(900, 900); rt.anchoredPosition = Hub; rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(Aim.y, Aim.x) * Mathf.Rad2Deg); rt.localScale = new Vector3(Flat, 1, 1);
            Ui.Txt(b, -500, 124, 220, 24, 17, Ui.Dim, Text.L("rlData"), TextAlignmentOptions.Left); sent = Number(b, -555, 88, 110, 48); sentOf = Ui.Txt(b, -415, 83, 160, 24, 17, Ui.Dim, "", TextAlignmentOptions.Left);
            Ui.Txt(b, -230, 124, 160, 24, 17, Ui.Dim, Text.L("rlSignal"), TextAlignmentOptions.Left); signal = Number(b, -255, 88, 110, 48); hops = Ui.Txt(b, -85, 83, 220, 24, 17, Ui.Dim, "", TextAlignmentOptions.Left);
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
        // As costas do prato: borda, dois aros e nervuras saindo do miolo, que fica mais perto de quem olha. Os braços e a ponta aparecem por trás da borda.
        void Plate(Color c)
        {
            var thin = Color.Lerp(Ui.Track, c, 0.4f); var tip = new Vector2(Dish + 74 / Flat, 0); dish.Clear();
            foreach (float a in new[] { 20f, -20f, 4f }) dish.Line(Round(a, Dish), tip, a == 4f ? thin : c, 4);
            dish.Dot(tip, 15, c); dish.Dot(tip, 10.5f, Ui.Card); dish.Dot(tip, 4.5f, c);
            dish.Dot(Vector2.zero, Dish + 2.5f, c); dish.Dot(Vector2.zero, Dish - 2.5f, Ui.Edge);
            var near = new Vector2(-34, 0); for (int n = 0; n < 24; n++) dish.Line(near + Round(n * 15, 40), Round(n * 15, Dish - 3), thin, 2.2f);
            Ring(new Vector2(-9, 0), Dish * 0.74f, thin, 2.6f); Ring(new Vector2(-21, 0), Dish * 0.48f, thin, 2.6f); dish.Dot(near, 42, c); dish.Dot(near, 38, Ui.Track); dish.SetVerticesDirty();
        }
        static Vector2 Round(float degrees, float r) { float a = degrees * Mathf.Deg2Rad; return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }
        void Ring(Vector2 at, float r, Color c, float w) { var last = at + Round(0, r); for (int n = 1; n <= 90; n++) { var p = at + Round(n * 4, r); dish.Line(last, p, c, w); last = p; } }
        void Waves(Color c, float strength)
        {
            var way = Globe - Feed; float aim = Mathf.Atan2(way.y, way.x), far = way.magnitude - GlobeR - 14; const int count = 9;
            for (int n = 0; n < count; n++)
            {
                float f = (turn * 0.4f + n / (float)count) % 1, r = Mathf.Lerp(24, far, f), open = Mathf.Lerp(31, 6.5f, Mathf.Sqrt(f)) * Mathf.Deg2Rad; c.a = strength * Mathf.Clamp01(f * 10) * Mathf.Clamp01((1 - f) * 6); var last = Vector2.zero;
                for (int k = 0; k <= 20; k++) { float a = aim + Mathf.Lerp(-open, open, k / 20f); var p = Feed + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; if (k > 0) waves.Line(last, p, c, 4); last = p; }
            }
        }
    }
}
