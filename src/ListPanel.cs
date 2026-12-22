using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Relab
{
    class Row { public RectTransform rt; public Image fill, edge, bar; public RawImage icon, side; public TextMeshProUGUI title, place, state; public float y = float.NaN; public RowMenu menu; public CanvasGroup group; }

    // Botões que aparecem por cima da linha, escurecida, com o mouse nela
    class RowMenu : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public CanvasGroup layer; public Button only, mark, drop; public PointerOver onOnly, onMark, onDrop; public RawImage onlySign, markSign, dropSign; public TextMeshProUGUI tip; public float armed; // até quando o segundo clique descarta
        public bool Over { get; private set; } public bool Armed { get { return Time.unscaledTime < armed; } }
        public void OnPointerEnter(PointerEventData e) { Over = true; }
        public void OnPointerExit(PointerEventData e) { Over = false; armed = 0; }
        void OnDisable() { Over = false; armed = 0; if (layer != null) { layer.alpha = 0; layer.gameObject.SetActive(false); } }
    }

    // O mouse está em cima deste botão?
    class PointerOver : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public bool Over { get; private set; }
        public void OnPointerEnter(PointerEventData e) { Over = true; }
        public void OnPointerExit(PointerEventData e) { Over = false; }
        void OnDisable() { Over = false; }
    }

    // Painel rolável da esquerda, com linhas de contorno arredondado. As duas abas usam o mesmo.
    class ListPanel
    {
        const float RowH = 88, Gap = 8, W = 520;
        public static readonly Color White = new Color32(232, 234, 240, 255), Gray = new Color32(84, 82, 92, 255);
        static readonly Color GrayText = new Color32(118, 116, 126, 255), Glow = new Color32(62, 61, 68, 255);
        // véu da linha com o mouse, e o verde e o azul dos botões dele com o mouse em cima e apertados
        static readonly Color Shade = new Color32(20, 18, 24, 140), Clear = new Color32(63, 61, 68, 0), Pink = new Color32(255, 124, 120, 255), LimeOver = new Color32(218, 255, 110, 255), LimeDown = new Color32(142, 191, 0, 255), BlueOver = new Color32(134, 196, 255, 255), BlueDown = new Color32(52, 122, 196, 255);

        public readonly TextMeshProUGUI title, count, empty;
        public void Show(bool on) { root.gameObject.SetActive(on); }
        readonly Transform root; readonly RectTransform content, window; readonly float full; float height;

        public ListPanel(Transform parent, float x, float y, float h)
        {
            var panel = root = Ui.Round(parent, x, y, 560, h, Ui.Card, false).transform; full = height = h - 80;
            title = Ui.Lcd(Ui.Txt(panel, -90, h / 2 - 34, 340, 40, 31, Ui.Bright, "", TextAlignmentOptions.Left));
            count = Ui.Txt(panel, 130, h / 2 - 34, 260, 32, 21, Ui.Dim, "", TextAlignmentOptions.Right);
            var view = Ui.Box(panel, 0, -28, 536, height, new Color(0, 0, 0, 0.004f)); view.gameObject.AddComponent<RectMask2D>(); window = view.rectTransform;
            content = Ui.Node("content", view.transform, 0, 0, 536, height);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 1f); content.anchoredPosition = Vector2.zero;
            var track = Ui.Box(panel, 272, -28, 6, height, Ui.Track); var handle = Ui.Box(track.transform, 0, 0, 0, 0, Ui.Dim);
            handle.rectTransform.anchorMin = Vector2.zero; handle.rectTransform.anchorMax = Vector2.one; handle.rectTransform.offsetMin = handle.rectTransform.offsetMax = Vector2.zero;
            var sb = track.gameObject.AddComponent<Scrollbar>(); sb.handleRect = handle.rectTransform; sb.targetGraphic = handle; sb.direction = Scrollbar.Direction.BottomToTop;
            var sr = view.gameObject.AddComponent<ScrollRect>(); sr.viewport = view.rectTransform; sr.content = content; sr.horizontal = false; sr.scrollSensitivity = 45;
            sr.movementType = ScrollRect.MovementType.Clamped; sr.verticalScrollbar = sb; sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            empty = Ui.Txt(panel, 0, 60, 460, 90, 23, Ui.Dim, "");
        }

        // Reserva o pé da lista para um botão: as linhas não passam por baixo dele
        public void Foot(float room) { height = full - room; window.sizeDelta = new Vector2(536, height); window.anchoredPosition = new Vector2(0, -28 + room / 2); }

        public Row Add(Texture2D icon, Texture2D side, string name, string place, UnityEngine.Events.UnityAction click)
        {
            var r = new Row(); var b = Ui.Btn(content, 0, 0, W, RowH, Color.clear, click); r.rt = (RectTransform)b.transform;
            b.transition = Selectable.Transition.None; b.targetGraphic.canvasRenderer.SetColor(Color.white); b.targetGraphic.color = new Color(0, 0, 0, 0.004f);
            r.rt.anchorMin = r.rt.anchorMax = new Vector2(0.5f, 1f);
            r.group = r.rt.gameObject.AddComponent<CanvasGroup>(); r.group.alpha = 0; // só aparece depois de pintada, já no lugar
            r.fill = Ui.Round(r.rt, 0, 0, W, RowH, Color.clear, false); 
            // o andamento enche a linha inteira de cor; a máscara segura o canto redondo do lado esquerdo
            var hole = Ui.Round(r.rt, 0, 0, W, RowH, Color.white, false); hole.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            r.bar = Ui.Box(hole.transform, 0, 0, W, RowH, Ui.Lime); r.bar.raycastTarget = false; r.bar.enabled = false; r.bar.rectTransform.pivot = new Vector2(0, 0.5f); r.bar.rectTransform.anchoredPosition = new Vector2(-W / 2, 0);
            r.edge = Ui.Round(r.rt, 0, 0, W, RowH, White, true);
            r.icon = Ui.Drawing(r.rt, -W / 2 + 48, 0, 60, icon); r.side = Ui.Drawing(r.rt, W / 2 - 46, 0, 56, side);
            r.title = Ui.Lcd(Ui.Txt(r.rt, 2, 24, 336, 34, 26, White, name, TextAlignmentOptions.Left)); r.title.enableAutoSizing = true; r.title.fontSizeMin = 17; r.title.fontSizeMax = 26;
            r.place = Ui.Txt(r.rt, 2, -3, 336, 28, 19, White, place, TextAlignmentOptions.Left);
            r.state = Ui.Txt(r.rt, 2, -27, 336, 28, 18, White, "", TextAlignmentOptions.Left);
            r.state.enableAutoSizing = true; r.state.fontSizeMin = 13; r.state.fontSizeMax = 18; r.state.enableWordWrapping = false; return r;
        }
        public void Menu(Row r, UnityEngine.Events.UnityAction send, UnityEngine.Events.UnityAction mark, UnityEngine.Events.UnityAction discard)
        {
            var m = r.menu = r.rt.gameObject.AddComponent<RowMenu>();
            var box = Ui.Node("menu", r.rt, 0, 0, W, RowH); m.layer = box.gameObject.AddComponent<CanvasGroup>(); m.layer.alpha = 0;
            Ui.Round(box, 0, 0, W - 5, RowH - 5, Shade, false); // por dentro do contorno, que continua à vista; o nome do experimento ainda se lê
            var bar = Ui.Round(box, 157, 0, 186, 68, Ui.Track, false); bar.pixelsPerUnitMultiplier = 1.2f; bar.raycastTarget = true; // a cápsula segura os três, e clicar entre eles não marca a linha
            m.only = Tool(box, 97, send, "send", out m.onOnly, out m.onlySign); m.only.colors = Ui.Colors(Ui.Lime, LimeOver, LimeDown);
            m.mark = Tool(box, 157, mark, "check", out m.onMark, out m.markSign);
            m.drop = Tool(box, 217, () => { if (m.Armed) { m.armed = 0; discard(); } else m.armed = Time.unscaledTime + 3; }, "trash", out m.onDrop, out m.dropSign);
            m.tip = Ui.Txt(box, -41, -27, 250, 28, 19, Ui.Bright, "", TextAlignmentOptions.Left); m.tip.enableAutoSizing = true; m.tip.fontSizeMin = 14; m.tip.fontSizeMax = 19; m.tip.enableWordWrapping = false;
            box.gameObject.SetActive(false);
        }
        static Button Tool(Transform p, float x, UnityEngine.Events.UnityAction click, string symbol, out PointerOver over, out RawImage sign)
        {
            var b = Ui.Btn(p, x, 0, 54, 60, Clear, click); ((Image)b.targetGraphic).pixelsPerUnitMultiplier = 1.5f;
            over = b.gameObject.AddComponent<PointerOver>(); sign = Ui.Drawing(b.transform, 0, 0, 34, Icons.File(symbol)); return b;
        }
        // Chamado a cada quadro. "can": o experimento ainda pode ser mexido; "ready": há destino, rota e antena
        public void Options(Row r, bool can, bool ready, bool marked)
        {
            var m = r.menu; if (m == null) return;
            bool show = can && m.Over; if (!show) m.armed = 0;
            float a = show ? Mathf.MoveTowards(m.layer.alpha, 1, Time.unscaledDeltaTime / 0.12f) : can ? Mathf.MoveTowards(m.layer.alpha, 0, Time.unscaledDeltaTime / 0.12f) : 0;
            m.layer.alpha = a; m.layer.blocksRaycasts = show; m.layer.gameObject.SetActive(show || a > 0);
            if (!m.layer.gameObject.activeSelf) { r.state.enabled = true; return; }
            bool armed = m.Armed;
            m.only.interactable = ready; m.onlySign.color = ready ? Ui.Back : new Color(Ui.Bright.r, Ui.Bright.g, Ui.Bright.b, 0.45f);
            m.mark.colors = marked ? Ui.Colors(Ui.Blue, BlueOver, BlueDown) : Ui.Colors(Clear, Ui.Over, Ui.Down); m.markSign.color = marked ? Ui.Back : Ui.Bright;
            m.drop.colors = armed ? Ui.Colors(Ui.Red, Ui.Red, Ui.CloseOver) : Ui.Colors(Clear, Ui.CloseBack, Ui.CloseDown); m.dropSign.color = m.onDrop.Over && !armed ? Pink : Ui.Bright;
            var on = !show ? null : m.onOnly.Over ? m.onOnly : m.onMark.Over ? m.onMark : m.onDrop.Over ? m.onDrop : null;
            m.tip.text = on == null ? "" : Text.L(on == m.onOnly ? "rlOnly" : on == m.onMark ? marked ? "rlUnmark" : "rlMark" : armed ? "rlSure" : "rlDiscard");
            m.tip.color = on == m.onOnly ? Ui.Lime : on == m.onDrop ? Pink : Ui.Bright; r.state.enabled = on == null; // o nome do botão entra no lugar da última linha
        }
        public void Remove(Row r) { Object.Destroy(r.rt.gameObject); }
        public void Fit(int rows, bool top) { content.sizeDelta = new Vector2(536, Mathf.Max(height, rows * (RowH + Gap))); if (top) content.anchoredPosition = Vector2.zero; }
        // Desliza até a posição nova
        public void Place(Row r, int n)
        {
            float target = -(RowH + Gap) * n - RowH / 2;
            r.y = float.IsNaN(r.y) ? target : Mathf.Lerp(r.y, target, 1 - Mathf.Exp(-9 * Time.unscaledDeltaTime)); r.rt.anchoredPosition = new Vector2(-4, r.y);
        }
        public void Paint(Row r, Color line, bool glow, bool dim, string state, float progress)
        {
            bool active = progress >= 0; r.group.alpha = 1;
            r.edge.color = r.icon.color = r.side.color = line; r.fill.color = glow ? Glow : Color.clear;
            r.title.color = dim ? GrayText : Ui.Bright; r.place.color = dim ? GrayText : Ui.Dim; r.state.color = active ? line : r.place.color; r.state.text = state;
            r.bar.enabled = active; r.bar.color = new Color(line.r, line.g, line.b, 0.24f); r.bar.rectTransform.sizeDelta = new Vector2(W * Mathf.Max(0, progress), RowH);
        }
    }
}
