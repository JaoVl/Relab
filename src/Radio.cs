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
        const float DishW = 404.0f, DishH = 376, Reach = 262; // tamanho da antena no quadro e distância do pé dela até o fim da bola
        // A haste e as ondas ficam na linha que vai da antena até o centro do planeta
        static readonly Vector2 Hub = new Vector2(-585, -178), Globe = new Vector2(500, 170), Aim = (Globe - Hub).normalized, Feed = Hub + Aim * Reach;
        readonly MapLines waves; readonly RawImage planet, dish; readonly TextMeshProUGUI sent, sentOf, signal, hops, speed, time, power, packs;
        readonly Ease pace = new Ease(1.6f), glow = new Ease(1.2f), lit = new Ease(1.2f); float turn; CelestialBody shown;

        public Radio(Transform p)
        {
            var card = Ui.Round(p, Ui.RightX, -354, W, H, Ui.Card, false); card.gameObject.AddComponent<Mask>().showMaskGraphic = true; var b = card.transform; // recorta a antena e o planeta nos cantos
            planet = Ui.Drawing(b, Globe.x, Globe.y, GlobeSize, null);
            waves = Lines(b); waves.rectTransform.sizeDelta = new Vector2(W, H);
            dish = Ui.Drawing(b, 0, 0, 10, Icons.File("dish")); var rt = dish.rectTransform; rt.sizeDelta = new Vector2(DishW, DishH); rt.anchoredPosition = Hub + Aim * (Reach - DishW / 2); rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(Aim.y, Aim.x) * Mathf.Rad2Deg);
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
            dish.color = (Color.Lerp(Color.Lerp(Ui.Dim, Ui.Bright, on), Ui.Orange, hot));
        }
        void Waves(Color c, float strength)
        {
            var way = Globe - Feed; float aim = Mathf.Atan2(way.y, way.x), far = way.magnitude - GlobeR - 10; const int count = 8;
            for (int n = 0; n < count; n++)
            {
                float f = (turn * 0.4f + n / (float)count) % 1, r = Mathf.Lerp(24, far, f), open = Mathf.Asin(Mathf.Min(r * 0.5f, 40 + r * 0.11f, 105) / r);
                c.a = strength * Mathf.Clamp01(f * 10) * Mathf.Clamp01((1 - f) * 6); var last = Vector2.zero;
                for (int k = 0; k <= 20; k++) { float a = aim + Mathf.Lerp(-open, open, k / 20f); var p = Feed + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; if (k > 0) waves.Line(last, p, c, 4); last = p; }
            }
        }
    }
}
