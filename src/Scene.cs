using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Relab
{
    // Quadro com um desenho vivo, a velocidade embaixo dele e dois números marcados só por símbolos.
    // O frasco borbulha, mais depressa quanto maior o warp.
    class Scene
    {
        readonly MapLines lines; readonly RawImage main; readonly TextMeshProUGUI speed, time, extra; float turn; readonly Ease ease = new Ease(1.6f);
        const float X = -122, Y = 26;

        public Scene(Transform p, Texture2D sign)
        {
            var b = Ui.Round(p, 614, -320, 632, 228, Ui.Card, false).transform;
            var l = Ui.Node("ondas", b, 0, 0, 624, 220, typeof(CanvasRenderer)); lines = l.gameObject.AddComponent<MapLines>(); lines.raycastTarget = false;
            main = Ui.Drawing(b, X, Y, 132, Icons.Experiment("mobileMaterialsLab"));
            speed = Ui.Lcd(Ui.Txt(b, X, -76, 330, 46, 40, Ui.Bright, ""));
            Ui.Box(b, 66, 0, 2, 164, Ui.Track);
            Ui.Drawing(b, 116, 46, 48, Icons.Clock()).color = Ui.Dim; time = Ui.Lcd(Ui.Txt(b, 224, 46, 150, 44, 34, Ui.Bright, "", TextAlignmentOptions.Left));
            Ui.Drawing(b, 116, -46, 48, sign).color = Ui.Dim; extra = Ui.Lcd(Ui.Txt(b, 224, -46, 150, 44, 34, Ui.Bright, "", TextAlignmentOptions.Left));
            foreach (var t in new[] { time, extra }) { t.enableAutoSizing = true; t.enableWordWrapping = false; t.fontSizeMin = 16; t.fontSizeMax = 34; }
        }
        // "pace" = voltas por segundo do desenho; zero deixa parado
        public void Set(Color c, bool live, float pace, string speedText, string timeText, string extraText)
        {
            speed.text = speedText; time.text = timeText; extra.text = extraText; main.color = live ? c : pace > 0 ? Ui.Bright : Ui.Dim;
            turn = (turn + ease.Go(pace, 0.05f) * Time.unscaledDeltaTime) % 1000; lines.Clear();
            if (pace > 0) Bubbles(c, live ? 1 : 0.55f);
            lines.SetVerticesDirty();
        }
        void Bubbles(Color c, float strength)
        {
            // Nas medidas do desenho (100 x 100): o líquido vai até 36, o frasco afina até 58 e o gargalo acaba em 88. A bolha sobe sempre entre as paredes.
            const float unit = 1.32f;
            for (int n = 0; n < 6; n++)
            {
                float f = (turn * 0.9f + n / 6f) % 1, high = Mathf.Lerp(41, 82, f), size = 2 + n % 3 * 0.8f, wall = 8 + Mathf.Max(0, 58 - high) * 24 / 44 - 3.6f - size / unit;
                float y = (high - 50) * unit, x = Mathf.Clamp(Mathf.Sin(n * 2.4f) * 0.8f + Mathf.Sin(f * 9 + n) * 0.2f, -1, 1) * wall * unit; c.a = strength * Mathf.Clamp01(f * 8) * Mathf.Clamp01((1 - f) * 4);
                lines.Dot(new Vector2(X + x, Y + y), size, c);
            }
        }
    }
}
