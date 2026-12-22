using System;
using System.Collections.Generic;
using System.Linq;

namespace Relab
{
    // Um experimento guardado na nave
    class CargoItem
    {
        public string key; public IScienceDataContainer box; public ScienceData data; public Experiment info; public bool sent; public double kept = 1; // "kept" = parte que chegou ao destino
        double science = double.NaN; public double Science { get { if (double.IsNaN(science)) science = Worth.Science(data); return science; } } // a lista é refeita a cada segundo, e o valor junto
        ProtoPartSnapshot part; ProtoPartModuleSnapshot store; ConfigNode node; // só em nave distante
        public bool Exists { get { if (node != null) return store.moduleValues.GetNodes(node.name).Contains(node); var m = box as PartModule; return m != null && m.vessel != null && box.GetData().Contains(data); } }
        public bool Same(CargoItem o) { return o == this || (node != null ? node == o.node : data == o.data); }

        public static List<CargoItem> On(Vessel v)
        {
            var r = new List<CargoItem>(); if (v == null) return r;
            if (!v.loaded)
            {
                if (v.protoVessel != null) foreach (var p in v.protoVessel.protoPartSnapshots) for (int m = 0; m < p.modules.Count; m++)
                    foreach (var kind in new[] { "ScienceData", "CommsData" }) foreach (var n in p.modules[m].moduleValues.GetNodes(kind))
                        if (!string.IsNullOrEmpty(n.GetValue("subjectID"))) Add(r, p.flightID, m, new CargoItem { part = p, store = p.modules[m], node = n, data = new ScienceData(n) });
                return r;
            }
            foreach (var b in v.FindPartModulesImplementing<IScienceDataContainer>())
                foreach (var d in b.GetData()) if (d != null) Add(r, ((PartModule)b).part.flightID, ((PartModule)b).part.Modules.IndexOf((PartModule)b), new CargoItem { box = b, data = d });
            return r;
        }
        static void Add(List<CargoItem> r, uint part, int module, CargoItem i)
        {
            string k = part + "/" + module + "/" + i.data.subjectID; int n = r.Count(x => x.key.StartsWith(k + "#", StringComparison.Ordinal));
            i.key = k + "#" + n; i.info = Experiments.Read(i.data.subjectID); r.Add(i);
        }
        // Tira o experimento da nave, depois que ele chegou inteiro no destino
        public void Remove()
        {
            if (node == null) { box.DumpData(data); return; }
            store.moduleValues.RemoveNode(node); if (store.moduleName != "ModuleScienceExperiment") return;
            // o aparelho volta a funcionar, ou fica usado se só serve uma vez: igual ao jogo
            var like = part.partInfo == null || part.partInfo.partPrefab == null ? null : part.partInfo.partPrefab.FindModuleImplementing<ModuleScienceExperiment>(); bool spent = like != null && !like.rerunnable;
            store.moduleValues.SetValue("Deployed", spent.ToString(), true); store.moduleValues.SetValue("Inoperable", spent.ToString(), true);
        }
    }

    // A bateria de uma nave, carregada ou distante
    static class Battery
    {
        // Gasta e diz que parte conseguiu, de 0 a 1
        public static double Draw(Vessel v, IScienceDataTransmitter antenna, double cost)
        {
            if (cost <= 1e-9) return 1;
            if (v.loaded) return ((PartModule)antenna).part.RequestResource(PartResourceLibrary.ElectricityHashcode, cost) / cost;
            double left = cost;
            foreach (var p in v.protoVessel.protoPartSnapshots) foreach (var r in p.resources)
            {
                if (r.resourceName != "ElectricCharge" || !r.flowState || left <= 0) continue;
                double take = Math.Min(left, r.amount); r.amount -= take; left -= take;
            }
            return 1 - left / cost;
        }
    }

    // Recipientes de ciência de outra nave, carregada ou distante
    static class Storage
    {
        const string Box = "ModuleScienceContainer";
        // Naves, estações, sondas e satélites; destroços, bandeiras, asteroides e kerbals a pé ficam de fora
        public static bool Craft(Vessel v)
        {
            if (v == null || v.isEVA) return false;
            var t = v.vesselType; return t == VesselType.Probe || t == VesselType.Relay || t == VesselType.Rover || t == VesselType.Lander || t == VesselType.Ship || t == VesselType.Plane || t == VesselType.Station || t == VesselType.Base;
        }
        public static bool Has(Vessel v)
        {
            if (!Craft(v)) return false;
            if (v.loaded) return v.FindPartModulesImplementing<ModuleScienceContainer>().Any(m => m.dataIsStorable);
            return v.protoVessel != null && v.protoVessel.protoPartSnapshots.Any(p => { var m = Prefab(p); return m != null && m.dataIsStorable && p.FindModule(Box) != null; });
        }
        static ModuleScienceContainer Prefab(ProtoPartSnapshot p) { return p.partInfo == null || p.partInfo.partPrefab == null ? null : p.partInfo.partPrefab.FindModuleImplementing<ModuleScienceContainer>(); }
        static bool Fits(ModuleScienceContainer rules, IEnumerable<string> inside, string subject)
        {
            if (!rules.dataIsStorable) return false;
            int n = 0; foreach (var s in inside) { n++; if (s == subject && !rules.allowRepeatedSubjects) return false; }
            return rules.capacity == 0 || n < rules.capacity;
        }
        // Guarda uma cópia na outra nave. Falso quando não cabe ou ela já tem esse experimento. Com "write" falso só pergunta.
        public static bool Store(Vessel v, ScienceData d, bool write)
        {
            if (v == null) return false;
            if (v.loaded)
            {
                foreach (var m in v.FindPartModulesImplementing<ModuleScienceContainer>())
                    if (Fits(m, m.GetData().Select(x => x.subjectID), d.subjectID)) return !write || m.AddData(ScienceData.CopyOf(d));
                return false;
            }
            if (v.protoVessel == null) return false;
            foreach (var p in v.protoVessel.protoPartSnapshots)
            {
                var rules = Prefab(p); var m = rules == null ? null : p.FindModule(Box); if (m == null) continue;
                string kind = rules.dataIsRecoverable ? "ScienceData" : "CommsData";
                if (!Fits(rules, m.moduleValues.GetNodes(kind).Select(x => x.GetValue("subjectID")), d.subjectID)) continue;
                if (write) { var c = ScienceData.CopyOf(d); c.container = p.flightID; c.Save(m.moduleValues.AddNode(kind)); }
                return true;
            }
            return false;
        }
    }
}
