using System;
using System.Collections.Generic;
using System.Linq;

namespace Relab
{
    // Um experimento guardado na nave
    class CargoItem
    {
        public string key; public IScienceDataContainer box; public ScienceData data; public Experiment info; public bool sent;
        public bool Exists { get { var m = box as PartModule; return m != null && m.vessel != null && box.GetData().Contains(data); } }

        public static List<CargoItem> On(Vessel v)
        {
            var r = new List<CargoItem>(); if (v == null || !v.loaded) return r;
            foreach (var b in v.FindPartModulesImplementing<IScienceDataContainer>())
                foreach (var d in b.GetData())
                {
                    if (d == null) continue;
                    string k = ((PartModule)b).part.flightID + "/" + ((PartModule)b).part.Modules.IndexOf((PartModule)b) + "/" + d.subjectID; int n = r.Count(x => x.key.StartsWith(k + "#", StringComparison.Ordinal));
                    r.Add(new CargoItem { key = k + "#" + n, box = b, data = d, info = Experiments.Read(d.subjectID) });
                }
            return r;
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
