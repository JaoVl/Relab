using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace LabWarp
{
    // Leitura dos laboratórios: da nave carregada ou do registro de uma nave distante
    public static class Labs
    {
        public static readonly FieldInfo LastUpdate = typeof(BaseConverter).GetField("lastUpdateTime", BindingFlags.Instance | BindingFlags.NonPublic);
        const string Housekeeper = "Module_AutomaticLabHousekeeper";

        static double Num(ConfigNode n, string key, double def)
        {
            double v;
            return n != null && n.HasValue(key) && double.TryParse(n.GetValue(key), NumberStyles.Any, CultureInfo.InvariantCulture, out v) ? v : def;
        }
        static List<string> Subjects(ConfigNode n)
        {
            var r = new List<string>();
            foreach (ConfigNode c in n.GetNodes("EXPERIMENT_DATA")) r.AddRange(c.GetValues("experiment"));
            return r;
        }
        // "crewReport@MunSrfLandedMidlands" -> Mun; agrupa por astro
        public static string Origins(LabInfo i)
        {
            var count = new Dictionary<string, int>();
            foreach (var id in i.subjects)
            {
                int at = id.IndexOf('@');
                if (at < 0) continue;
                string rest = id.Substring(at + 1);
                var body = FlightGlobals.Bodies.Where(b => rest.StartsWith(b.name, StringComparison.Ordinal)).OrderByDescending(b => b.name.Length).FirstOrDefault();
                string key = body != null ? body.displayName.LocalizeRemoveGender() : "?";
                int c; count.TryGetValue(key, out c); count[key] = c + 1;
            }
            return string.Join(",  ", count.OrderByDescending(x => x.Value).Take(7).Select(x => x.Key + " " + x.Value).ToArray());
        }
        static bool HousekeeperOn()
        {
            foreach (var l in AssemblyLoader.loadedAssemblies)
            {
                if (l.name != "AutomaticLabHousekeeper") continue;
                try
                {
                    if (HighLogic.CurrentGame == null || HighLogic.CurrentGame.Mode == Game.Modes.SANDBOX) return false;
                    var t = l.assembly.GetType("ALH.ALHSettings");
                    var node = HighLogic.CurrentGame.Parameters.CustomParams(t);
                    return (bool)t.GetField("enableALH").GetValue(node);
                }
                catch (Exception) { return false; }
            }
            return false;
        }
        static double Scientists(IEnumerable<ProtoCrewMember> crew, float bonus)
        {
            double s = 0;
            foreach (var c in crew)
                if (c != null && c.HasEffect<Experience.Effects.ScienceSkill>()) s += 1.0 + bonus * c.experienceLevel;
            return s;
        }
        static bool Linked(Vessel v)
        {
            if (!CommNet.CommNetScenario.CommNetEnabled) return true;
            return v.Connection != null && v.Connection.IsConnectedHome;
        }

        public static LabInfo Read(Part p)
        {
            var lab = p.FindModuleImplementing<ModuleScienceLab>();
            var c = p.FindModuleImplementing<ModuleScienceConverter>();
            if (lab == null || c == null) return null;
            double sci = Scientists(p.protoModuleCrew, c.scientistBonus);
            bool send = false;
            if (p.Modules.Contains(Housekeeper))
            {
                var m = p.Modules[Housekeeper];
                var f = m.GetType().GetField("transmissionAutomationEnabled");
                send = f != null && (bool)f.GetValue(m) && HousekeeperOn() && Linked(p.vessel);
            }
            double last = LastUpdate == null ? 0 : (double)LastUpdate.GetValue(c);
            return new LabInfo
            {
                vessel = p.vessel, subjects = new List<string>(lab.ExperimentData), partTitle = p.partInfo.title, partId = p.flightID, conv = c,
                data = lab.dataStored, stored = lab.storedScience, cap = c.scienceCap, sciMult = c.scienceMultiplier,
                scientists = sci, k = LabMath.K(c.dataProcessingMultiplier, sci, c.researchTime),
                running = c.IsActivated, autoSend = send, canSend = Linked(p.vessel) && ScienceUtil.GetBestTransmitter(p.vessel) != null, lastUpdate = last > 0 ? last : Planetarium.GetUniversalTime()
            };
        }
        static LabInfo Read(Vessel v, ProtoPartSnapshot p)
        {
            if (p.partInfo == null || p.partInfo.partPrefab == null) return null;
            var c = p.partInfo.partPrefab.FindModuleImplementing<ModuleScienceConverter>();
            var labS = p.FindModule("ModuleScienceLab");
            var conS = p.FindModule("ModuleScienceConverter");
            if (c == null || labS == null || conS == null) return null;
            double sci = Scientists(p.protoModuleCrew, c.scientistBonus);
            var hk = p.FindModule(Housekeeper);
            bool send = hk != null && !string.Equals(hk.moduleValues.GetValue("transmissionAutomationEnabled"), "False", StringComparison.OrdinalIgnoreCase)
                        && HousekeeperOn() && Linked(v);
            double now = Planetarium.GetUniversalTime(), last = Num(conS.moduleValues, "lastUpdateTime", now);
            return new LabInfo
            {
                vessel = v, proto = p, subjects = Subjects(labS.moduleValues), partTitle = p.partInfo.title, partId = p.flightID,
                data = Num(labS.moduleValues, "dataStored", 0), stored = Num(labS.moduleValues, "storedScience", 0),
                cap = c.scienceCap, sciMult = c.scienceMultiplier, scientists = sci,
                k = LabMath.K(c.dataProcessingMultiplier, sci, c.researchTime),
                running = string.Equals(conS.moduleValues.GetValue("IsActivated"), "True", StringComparison.OrdinalIgnoreCase),
                autoSend = send, lastUpdate = last > 0 ? last : now
            };
        }
        public static List<LabInfo> All()
        {
            var r = new List<LabInfo>();
            if (FlightGlobals.Vessels == null) return r;
            foreach (var v in FlightGlobals.Vessels)
            {
                if (v == null) continue;
                try
                {
                    if (v.loaded) { foreach (var p in v.parts) { var i = Read(p); if (i != null) r.Add(i); } }
                    else if (v.protoVessel != null) { foreach (var p in v.protoVessel.protoPartSnapshots) { var i = Read(v, p); if (i != null) r.Add(i); } }
                }
                catch (Exception e) { Debug.LogError("[LabWarp] " + v.vesselName + ": " + e); }
            }
            return r.OrderByDescending(x => x.vessel == FlightGlobals.ActiveVessel).ThenBy(x => x.vessel.vesselName).ToList();
        }
        public static LabInfo Find(uint id) { return All().FirstOrDefault(x => x.partId == id); }
    }
}
