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
            for (int n = 0; n < 9; n++)
            {
                float f = (turn * (0.8f + n % 3 * 0.2f) + n * 0.377f) % 1, y = Mathf.Lerp(-34, 80, f), wide = Mathf.Lerp(30, 6, Mathf.Clamp01(f * 2)); // o frasco afina até o gargalo
                float x = Mathf.Sin(n * 2.4f) * wide + Mathf.Sin(f * 9 + n) * 3; c.a = strength * Mathf.Clamp01(f * 8) * Mathf.Clamp01((1 - f) * 4);
                lines.Dot(new Vector2(X + x, Y + y), 2.5f + n % 3 * 1.3f, c);
            }
        }
    }
}
