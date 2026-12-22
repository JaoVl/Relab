using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Relab
{
    // Em cima, os experimentos guardados na nave, para marcar quais viram dado; embaixo, os que já estão no laboratório.
    // Cor do contorno: verde = em pesquisa, branco = na fila, cinza = concluído
    class ExperimentList
    {
        readonly ListPanel panel; readonly Dictionary<string, Row> rows = new Dictionary<string, Row>();
        List<Experiment> all = new List<Experiment>(); string key, selected; double yield; readonly Intake intake = new Intake(); readonly Button process; readonly TextMeshProUGUI processText;

        public ExperimentList(Transform parent, float x, float y, float h, Action changed)
        {
            panel = new ListPanel(parent, x, y, h); panel.title.text = Text.L("expTitle");
            process = Ui.Btn(parent, x, y - h / 2 + 50, 520, 72, Ui.Track, () => { intake.Process(); changed(); }); processText = Ui.Txt(process.transform, 0, 0, 500, 44, 36, Ui.Blue, "");
        }

        public void SetLab(LabInfo i)
        {
            yield = i == null ? 0 : i.sciMult; string k = i == null ? "" : i.partId + ":" + string.Join("|", i.subjects.ToArray());
            k += "/" + intake.Read(i);
            if (k == key) return;
            panel.empty.text = i == null ? Text.L("none") : i.subjects.Count == 0 && intake.all.Count == 0 ? Text.L("expNone") : "";
            key = k; selected = null; soon = 0; shown.Clear();
            foreach (var r in rows.Values) panel.Remove(r);
            rows.Clear(); all = i == null ? new List<Experiment>() : Experiments.From(i);
            foreach (var e in all) { string id = e.id; rows[id] = panel.Add(Icons.Experiment(e.kind), e.body == "" ? null : Icons.Planet(e.body), e.title, e.place, () => Select(id)); }
            foreach (var e in intake.all) { string id = e.item.key; rows["nave " + id] = panel.Add(Icons.Experiment(e.item.info.kind), e.item.info.body == "" ? null : Icons.Planet(e.item.info.body), e.item.info.title, e.item.info.place, () => intake.Toggle(id)); }
            process.gameObject.SetActive(intake.all.Count > 0); panel.Foot(intake.all.Count > 0 ? 88 : 0); panel.Fit(rows.Count, true);
        }
        readonly List<Row> shown = new List<Row>(); float soon; bool was; // na ordem da tela
        public void Update(double data, bool busy)
        {
            // as linhas deslizam a cada quadro; textos e cores não precisam
            if (Time.unscaledTime < soon && busy == was) { for (int n = 0; n < shown.Count; n++) panel.Place(shown[n], n); return; }
            soon = Time.unscaledTime + Ui.Beat; was = busy; shown.Clear();
            int first = intake.all.Count, on = intake.all.Count(e => e.on); bool staffed = intake.Staffed;
            for (int n = 0; n < first; n++)
            {
                var e = intake.all[n]; var r = rows["nave " + e.item.key]; bool can = intake.Can(e); panel.Place(r, n); shown.Add(r);
                panel.Paint(r, e.on ? Ui.Blue : can ? ListPanel.White : ListPanel.Gray, e.on, !can, e.studied ? Text.L("inStudied") : Makes(e.worth, true) + (e.on || can ? "" : "  -  " + Text.L("inFull")), -1);
            }
            process.interactable = on > 0 && staffed && !busy; processText.color = process.interactable ? Ui.Blue : Ui.Dim;
            processText.text = !staffed ? Text.L("noScientist") : on == 0 ? Text.L("inProcess") : Text.L("inProcess") + "  +" + intake.Marked.ToString("N0");
            var order = Experiments.Sort(all, data);
            for (int n = 0; n < order.Count; n++)
            {
                var e = order[n]; var r = rows[e.id]; bool sel = e.id == selected, done = e.stage == Stage.Done, active = e.stage == Stage.Active;
                panel.Place(r, first + n); shown.Add(r);
                panel.Paint(r, active ? Ui.Lime : !done ? ListPanel.White : sel ? Ui.Bright : ListPanel.Gray, sel, done && !sel,
                    active ? (e.progress * 100).ToString("N0") + "%  -  " + Makes(e.left, e.sure) : done ? Text.L("expDone") + (Worth.Counts ? "  -  " + (e.sure ? "" : "~") + Worth.Sci(Math.Round(e.weight * yield)) : "") : Makes(e.left, e.sure) + "  -  " + Text.L("expWait"), active ? e.progress : -1);
            }
            int over = order.Count(x => x.stage == Stage.Done);
            panel.count.text = order.Count == 0 ? "" : Text.L("expCount", (order.Count - over).ToString(), over.ToString());
        }
        // Dados que ele tem e a ciência que o laboratório ainda tira deles; "~" = estimativa, porque o jogo não guarda por experimento
        string Makes(double data, bool sure) { return (sure ? "" : "~") + Worth.Data(Math.Round(data)) + (Worth.Counts ? "  -  " + Worth.Sci(Math.Round(data * yield)) : ""); }
        // Clicar acende o item sem mudar a posição dele
        public void Select(string id) { selected = selected == id ? null : id; }
    }
}
