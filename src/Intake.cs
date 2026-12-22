using System;
using System.Collections.Generic;
using System.Linq;

namespace Relab
{
    // Experimentos guardados na nave do laboratório. Nada vira dado sozinho: o jogador marca quais.
    class Intake
    {
        public class Entry { public CargoItem item; public float worth; public bool studied, on; }
        public readonly List<Entry> all = new List<Entry>(); readonly HashSet<string> marked = new HashSet<string>(); ModuleScienceLab lab; string key;

        public string Read(LabInfo i)
        {
            lab = i == null || i.conv == null ? null : LabWriter.Lab(i);
            var items = lab == null || !lab.vessel.loaded ? new List<CargoItem>() : CargoItem.On(lab.vessel);
            string k = lab == null ? "" : lab.part.flightID + string.Join("|", items.Select(x => x.key).ToArray()) + "/" + lab.ExperimentData.Count; if (k == key) return key;
            key = k; all.Clear(); var seen = new HashSet<string>(); if (lab != null) foreach (var s in lab.ExperimentData) seen.Add(s);
            foreach (var x in items) { var e = new Entry { item = x, worth = Value(x.data), studied = !seen.Add(x.data.subjectID) }; e.on = !e.studied && marked.Contains(x.key); all.Add(e); }
            marked.Clear(); foreach (var e in all) if (e.on) marked.Add(e.item.key);
            return key;
        }
        // Quantos dados o jogo daria por ele: a conta é a da própria janela de experimentos do jogo, feita numa cópia
        float Value(ScienceData d)
        {
            if (Worth.Counts && ResearchAndDevelopment.GetSubjectByID(d.subjectID) == null) return (float)Worth.LabData(lab.vessel, d, 1); // assunto que o jogo ainda não registrou: a janela dele daria 1
            try
            {
                var c = ScienceData.CopyOf(d); Callback<ScienceData> none = x => { };
                return new ExperimentResultDialogPage(lab.part, c, c.baseTransmitValue, c.transmitBonus, false, "", false, new ScienceLabSearch(lab.vessel, c), none, none, none, none).UpdatePageLabValue();
            }
            catch (Exception e) { Text.Log("valor de " + d.subjectID + ": " + e.Message); return 0; }
        }
        public float Marked { get { return all.Where(e => e.on).Sum(e => e.worth); } }
        public float Room { get { return lab == null ? 0 : lab.dataStorage - lab.dataStored - Marked; } }
        public double Yield { get { var c = lab == null ? null : lab.part.FindModuleImplementing<ModuleScienceConverter>(); return c == null ? 0 : c.scienceMultiplier; } } // ciência que cada dado vira
        public bool Staffed { get { return lab != null && lab.IsOperational(); } }
        public bool Can(Entry e) { return e.on || (!e.studied && e.worth > 0 && e.worth <= Room); }
        public void Toggle(string k)
        {
            var e = all.FirstOrDefault(x => x.item.key == k); if (e == null || !Can(e)) return;
            e.on = !e.on; if (e.on) marked.Add(k); else marked.Remove(k);
        }
        // Mesmo caminho do jogo: entra no laboratório e só depois sai de onde estava
        public void Process()
        {
            if (!Staffed) return;
            foreach (var e in all.Where(x => x.on && x.item.Exists).ToList())
            {
                e.item.data.labValue = e.worth; if (!lab.IsStorable(e.item.data)) continue;
                lab.StartCoroutine(lab.ProcessData(e.item.data, null)); if (!lab.ExperimentData.Contains(e.item.data.subjectID)) continue;
                var own = lab.part.FindModuleImplementing<ModuleRelab>(); if (own != null) own.Note(e.item.data.subjectID, e.worth, lab.ExperimentData);
                e.item.Remove(); marked.Remove(e.item.key); Text.Log("virou dado: " + e.item.data.subjectID + " +" + e.worth);
            }
            key = null;
        }
    }
}
