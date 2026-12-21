using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LabWarp
{
    // Lista rolável à esquerda. Cor do contorno: verde = em pesquisa, branco = na fila, cinza = concluído
    class ExperimentList
    {
        const float RowH = 88, Gap = 8, W = 520;
        static readonly Color White = new Color32(232, 234, 240, 255), Gray = new Color32(72, 75, 87, 255), GrayText = new Color32(104, 108, 120, 255), Glow = new Color32(52, 55, 67, 255);

        class Row { public Experiment e; public RectTransform rt; public Image fill, edge, bar; public RawImage icon, planet; public TextMeshProUGUI title, place, state; public float y; }

        readonly RectTransform content;
        readonly TextMeshProUGUI count, empty;
        readonly Dictionary<string, Row> rows = new Dictionary<string, Row>();
        readonly float height;
        List<Experiment> all = new List<Experiment>();
        string key, selected;

        public ExperimentList(Transform parent, float x, float y, float h)
        {
            var panel = Ui.Round(parent, x, y, 560, h, Ui.Card, false).transform; height = h - 80;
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
            var b = Ui.Btn(content, 0, 0, W, RowH, new Color(0, 0, 0, 0.004f), () => Select(e.id)); r.rt = (RectTransform)b.transform; b.transition = Selectable.Transition.None;
            r.rt.anchorMin = r.rt.anchorMax = new Vector2(0.5f, 1f);
            r.fill = Ui.Round(r.rt, 0, 0, W, RowH, Color.clear, false); r.edge = Ui.Round(r.rt, 0, 0, W, RowH, White, true);
            r.icon = Drawing(r.rt, -W / 2 + 48, 60, Icons.Experiment(e.kind)); r.planet = Drawing(r.rt, W / 2 - 46, 56, e.body == "" ? null : Icons.Planet(e.body));
            r.title = Ui.Txt(r.rt, 2, 23, 336, 28, 20, White, e.title, TextAlignmentOptions.Left);
            r.place = Ui.Txt(r.rt, 2, -2, 336, 24, 16, White, e.place, TextAlignmentOptions.Left);
            r.state = Ui.Txt(r.rt, 2, -25, 336, 22, 15, White, "", TextAlignmentOptions.Left);
            r.bar = Ui.Box(r.rt, 0, 0, W, 3, Ui.Lime); r.bar.raycastTarget = false;
            r.bar.rectTransform.pivot = new Vector2(0, 0.5f); r.bar.rectTransform.anchoredPosition = new Vector2(-W / 2 + 20, -RowH / 2 + 5);
            return r;
        }
        static RawImage Drawing(Transform p, float x, float size, Texture2D t)
        {
            var i = Ui.Node("desenho", p, x, 0, size, size, typeof(RawImage)).GetComponent<RawImage>();
            i.texture = t; i.enabled = t != null; i.raycastTarget = false;
            return i;
        }
        void Paint(Row r)
        {
            bool sel = r.e.id == selected, done = r.e.stage == Stage.Done, active = r.e.stage == Stage.Active;
            var line = active ? Ui.Lime : !done ? White : sel ? Ui.Bright : Gray;
            r.edge.color = r.icon.color = r.planet.color = line; r.fill.color = sel ? Glow : Color.clear;
            r.title.color = done && !sel ? GrayText : Ui.Bright; r.place.color = done && !sel ? GrayText : Ui.Dim;
            r.state.color = active ? Ui.Lime : r.place.color;
            r.state.text = active ? Text.L("expActive", (r.e.progress * 100).ToString("N0")) : Text.L(done ? "expDone" : "expWait");
            r.bar.enabled = active; r.bar.rectTransform.sizeDelta = new Vector2((W - 40) * r.e.progress, 3);
        }
    }
}
