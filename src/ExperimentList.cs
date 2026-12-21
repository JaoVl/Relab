using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LabRelay
{
    // Experimentos do laboratório. Cor do contorno: verde = em pesquisa, branco = na fila, cinza = concluído
    class ExperimentList
    {
        readonly ListPanel panel; readonly Dictionary<string, Row> rows = new Dictionary<string, Row>();
        List<Experiment> all = new List<Experiment>(); string key, selected;

        public ExperimentList(Transform parent, float x, float y, float h) { panel = new ListPanel(parent, x, y, h); panel.title.text = Text.L("expTitle"); }

        public void SetLab(LabInfo i)
        {
            string k = i == null ? "" : i.partId + ":" + string.Join("|", i.subjects.ToArray());
            if (k == key) return;
            panel.empty.text = i == null ? Text.L("none") : i.subjects.Count == 0 ? Text.L("expNone") : "";
            key = k; selected = null;
            foreach (var r in rows.Values) panel.Remove(r);
            rows.Clear(); all = i == null ? new List<Experiment>() : Experiments.From(i);
            foreach (var e in all) { string id = e.id; rows[id] = panel.Add(Icons.Experiment(e.kind), e.body == "" ? null : Icons.Planet(e.body), e.title, e.place, () => Select(id)); }
            panel.Fit(rows.Count, true);
        }
        public void Update(double data)
        {
            var order = Experiments.Sort(all, data);
            for (int n = 0; n < order.Count; n++)
            {
                var e = order[n]; var r = rows[e.id]; bool sel = e.id == selected, done = e.stage == Stage.Done, active = e.stage == Stage.Active;
                panel.Place(r, n);
                panel.Paint(r, active ? Ui.Lime : !done ? ListPanel.White : sel ? Ui.Bright : ListPanel.Gray, sel, done && !sel,
                    active ? Text.L("expActive", (e.progress * 100).ToString("N0")) : Text.L(done ? "expDone" : "expWait"), active ? e.progress : -1);
            }
            int over = order.Count(x => x.stage == Stage.Done);
            panel.count.text = order.Count == 0 ? "" : Text.L("expCount", (order.Count - over).ToString(), over.ToString());
        }
        // Clicar acende o item sem mudar a posição dele
        public void Select(string id) { selected = selected == id ? null : id; }
    }
}
