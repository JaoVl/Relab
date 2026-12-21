using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LabWarp
{
    // Lista rolável à esquerda: verde = em pesquisa, branco = na fila, cinza = concluído
    class ExperimentList
    {
        const float RowH = 88, Gap = 8, W = 520;
        static readonly Color White = new Color32(232, 234, 240, 255), Dark = new Color32(20, 22, 28, 255), Gray = new Color32(38, 40, 48, 255),
                              GrayLit = new Color32(74, 78, 92, 255), GrayText = new Color32(112, 116, 128, 255);

        class Row { public Experiment e; public RectTransform rt; public Image back, edge, bar; public RawImage photo; public TextMeshProUGUI title, place, state; public float y; }

        readonly RectTransform content;
        readonly TextMeshProUGUI count, empty;
        readonly Dictionary<string, Row> rows = new Dictionary<string, Row>();
        readonly float height;
        List<Experiment> all = new List<Experiment>();
        string key, selected;

        public ExperimentList(Transform parent, float x, float y, float h)
        {
            var panel = Ui.Box(parent, x, y, 560, h, Ui.Card).transform; height = h - 80;
            Ui.Txt(panel, -90, h / 2 - 34, 340, 36, 26, Ui.Bright, Text.L("expTitle"), TextAlignmentOptions.Left);
            count = Ui.Txt(panel, 130, h / 2 - 34, 260, 30, 17, Ui.Dim, "", TextAlignmentOptions.Right);
            var view = Ui.Box(panel, 0, -28, 536, height, new Color(0, 0, 0, 0.004f)); view.gameObject.AddComponent<RectMask2D>();
            content = Ui.Node("content", view.transform, 0, 0, 536, height);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 1f); content.anchoredPosition = Vector2.zero;
            var track = Ui.Box(panel, 272, -28, 6, height, Ui.Track); var handle = Ui.Box(track.transform, 0, 0, 0, 0, Ui.Dim);
            handle.rectTransform.anchorMin = Vector2.zero; handle.rectTransform.anchorMax = Vector2.one; handle.rectTransform.offsetMin = handle.rectTransform.offsetMax = Vector2.zero;
            var sb = track.gameObject.AddComponent<Scrollbar>(); sb.handleRect = handle.rectTransform; sb.targetGraphic = handle; sb.direction = Scrollbar.Direction.BottomToTop;
            var sr = view.gameObject.AddComponent<ScrollRect>(); sr.viewport = view.rectTransform; sr.content = content; sr.horizontal = false; sr.scrollSensitivity = 45;
            sr.movementType = ScrollRect.MovementType.Clamped; sr.verticalScrollbar = sb; sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            empty = Ui.Txt(panel, 0, 60, 460, 90, 20, Ui.Dim, "");
        }

        public void SetLab(LabInfo i)
        {
            string k = i == null ? "" : i.partId + ":" + string.Join("|", i.subjects.ToArray());
            if (k == key) return;
            empty.text = i == null ? Text.L("none") : i.subjects.Count == 0 ? Text.L("expNone") : "";
            key = k; selected = null;
            foreach (var r in rows.Values) Object.Destroy(r.rt.gameObject);
            rows.Clear();
            all = i == null ? new List<Experiment>() : Experiments.From(i);
            foreach (var e in all) rows[e.id] = Make(e);
            content.sizeDelta = new Vector2(536, Mathf.Max(height, rows.Count * (RowH + Gap))); content.anchoredPosition = Vector2.zero;
        }
        public void Update(double data)
        {
            var order = Experiments.Sort(all, data);
            for (int n = 0; n < order.Count; n++)
            {
                var r = rows[order[n].id]; float target = -(RowH + Gap) * n - RowH / 2;
                r.y = float.IsNaN(r.y) ? target : Mathf.Lerp(r.y, target, 1 - Mathf.Exp(-9 * Time.unscaledDeltaTime)); // desliza até a posição nova
                r.rt.anchoredPosition = new Vector2(-4, r.y);
                Paint(r);
            }
            int done = order.Count(x => x.stage == Stage.Done);
            count.text = order.Count == 0 ? "" : Text.L("expCount", (order.Count - done).ToString(), done.ToString());
        }
        // Clicar acende o item sem mudar a posição dele
        public void Select(string id) { selected = selected == id ? null : id; }

        Row Make(Experiment e)
        {
            var r = new Row { e = e, y = float.NaN };
            var b = Ui.Btn(content, 0, 0, W, RowH, Color.white, () => Select(e.id)); r.back = b.GetComponent<Image>(); r.rt = r.back.rectTransform;
            r.rt.anchorMin = r.rt.anchorMax = new Vector2(0.5f, 1f);
            var cs = b.colors; cs.normalColor = cs.highlightedColor = Color.white; cs.colorMultiplier = 1; b.colors = cs;
            r.edge = Ui.Box(r.rt, -W / 2 + 3, 0, 6, RowH, Ui.Lime); r.edge.raycastTarget = false;
            var sq = Ui.Box(r.rt, -W / 2 + 52, 0, 72, 72, Ui.Card); sq.raycastTarget = false;
            var tex = PartPhoto.Get(e.kind);
            if (tex == null) Ui.Txt(sq.transform, 0, 0, 70, 40, 26, Ui.Dim, e.title.Length > 1 ? e.title.Substring(0, 2).ToUpper() : e.title);
            r.photo = Ui.Node("foto", sq.transform, 0, 0, 68, 68, typeof(RawImage)).GetComponent<RawImage>(); r.photo.texture = tex; r.photo.enabled = tex != null; r.photo.raycastTarget = false;
            r.title = Ui.Txt(r.rt, 44, 24, 408, 28, 20, Dark, e.title, TextAlignmentOptions.Left);
            r.place = Ui.Txt(r.rt, 44, -1, 408, 24, 16, Dark, e.place, TextAlignmentOptions.Left);
            r.state = Ui.Txt(r.rt, 44, -25, 408, 22, 15, Dark, "", TextAlignmentOptions.Left);
            r.bar = Ui.Box(r.rt, 0, 0, W, 4, new Color(0, 0, 0, 0.55f)); r.bar.raycastTarget = false;
            r.bar.rectTransform.pivot = new Vector2(0, 0.5f); r.bar.rectTransform.anchoredPosition = new Vector2(-W / 2, -RowH / 2 + 2);
            return r;
        }
        void Paint(Row r)
        {
            bool sel = r.e.id == selected, done = r.e.stage == Stage.Done, active = r.e.stage == Stage.Active;
            r.back.color = active ? Ui.Lime : !done ? White : sel ? GrayLit : Gray;
            r.edge.enabled = sel; r.edge.color = active ? Dark : done ? Ui.Lime : Ui.Blue;
            r.title.color = r.place.color = r.state.color = !done ? Dark : sel ? Ui.Bright : GrayText;
            r.photo.color = done && !sel ? new Color(0.45f, 0.45f, 0.45f) : Color.white;
            r.state.text = active ? Text.L("expActive", (r.e.progress * 100).ToString("N0")) : Text.L(done ? "expDone" : "expWait");
            r.bar.enabled = active; r.bar.rectTransform.sizeDelta = new Vector2(W * r.e.progress, 4);
        }
    }
}
