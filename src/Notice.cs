using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Relab
{
    // Aviso por cima do mapa: só o motivo. Amarelo quando dá para resolver, vermelho quando acabou de vez. Clicar fecha.
    class Notice
    {
        readonly Button box; readonly RectTransform rt; readonly Image edge; readonly RawImage sign, cross; readonly TextMeshProUGUI text; object shown;
        public Notice(Transform p, float x, float y)
        {
            box = Ui.Btn(p, x, y, 420, 76, Ui.Card, Hide); rt = (RectTransform)box.transform;
            edge = Ui.Round(rt, 0, 0, 420, 76, Ui.Yellow, true); sign = Ui.Drawing(rt, -170, 0, 50, Icons.Warning()); cross = Ui.Drawing(rt, 182, 0, 22, Icons.Cross()); cross.color = Ui.Dim;
            text = Ui.Lcd(Ui.Txt(rt, 6, 0, 300, 46, 32, Ui.Bright, "")); text.enableWordWrapping = false; Hide();
        }
        void Hide() { box.gameObject.SetActive(false); }
        // "cause" é o trabalho que parou: cada um avisa uma vez só
        public void Set(object cause, bool on, string why, bool severe)
        {
            if (!on) { shown = null; Hide(); return; }
            if (shown == cause) return;
            shown = cause; text.text = why; edge.color = sign.color = text.color = severe ? Ui.Red : Ui.Yellow;
            // a caixa acompanha o tamanho do texto
            float w = Mathf.Clamp(text.preferredWidth, 160, 720); text.rectTransform.sizeDelta = new Vector2(w + 8, 44); rt.sizeDelta = edge.rectTransform.sizeDelta = new Vector2(w + 170, 76);
            sign.rectTransform.anchoredPosition = new Vector2(-w / 2 - 46, 0); cross.rectTransform.anchoredPosition = new Vector2(w / 2 + 50, 0);
            box.gameObject.SetActive(true); rt.SetAsLastSibling();
        }
    }
}
