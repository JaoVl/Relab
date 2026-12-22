using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Relab
{
    // Quanto vale um experimento, pelas contas do próprio jogo. "keep" é a parte dos dados que chega, de 0 a 1.
    static class Worth
    {
        public static bool Counts { get { return ResearchAndDevelopment.Instance != null; } } // no modo livre não existe ciência
        static float Gain { get { return HighLogic.CurrentGame == null ? 1 : HighLogic.CurrentGame.Parameters.Career.ScienceGainMultiplier; } }

        static ScienceSubject Subject(string id)
        {
            var known = ResearchAndDevelopment.GetSubjectByID(id); if (known != null) return known;
            string kind, sit, biome; CelestialBody body; Experiments.Split(id, out kind, out body, out sit, out biome);
            var exp = ResearchAndDevelopment.GetExperiment(kind); if (exp == null || body == null || sit == "") return null;
            return new ScienceSubject(exp, (ExperimentSituations)Enum.Parse(typeof(ExperimentSituations), sit), body, biome, biome); // só para a conta, sem registrar no jogo
        }
        // Ciência que ele dá se for recuperado em Kerbin; -1 = o jogo não conhece
        public static double Science(ScienceData d, double keep = 1)
        {
            var s = Subject(d.subjectID); return s == null ? -1 : ResearchAndDevelopment.GetScienceValue((float)(d.dataAmount * keep), d.scienceValueRatio, s, 1) * Gain;
        }
        // Repetidos do mesmo assunto dividem o que ainda resta dele
        public static double Science(IEnumerable<ScienceData> all, Func<ScienceData, double> keep)
        {
            double sum = 0;
            foreach (var g in all.GroupBy(d => d.subjectID))
            {
                var s = Subject(g.Key); if (s == null) continue;
                sum += Math.Min(g.Sum(d => Math.Max(0, Science(d, keep(d)))), Math.Max(0, s.scienceCap - s.science) * Gain);
            }
            return sum;
        }
        public static ModuleScienceLab Lab(Vessel v)
        {
            if (v == null) return null;
            if (v.loaded) return v.FindPartModuleImplementing<ModuleScienceLab>();
            return v.protoVessel == null ? null : v.protoVessel.protoPartSnapshots.Where(p => p.partInfo != null && p.partInfo.partPrefab != null).Select(p => p.partInfo.partPrefab.FindModuleImplementing<ModuleScienceLab>()).FirstOrDefault(m => m != null);
        }
        // Ciência que cada dado vira no laboratório daquela nave
        public static double Yield(Vessel v) { var lab = Lab(v); var c = lab == null ? null : lab.GetComponent<ModuleScienceConverter>(); return c == null ? 0 : c.scienceMultiplier; }
        // Dados que o laboratório daquela nave tira dele: a mesma conta da janela de experimentos do jogo
        public static double LabData(Vessel v, ScienceData d, double keep)
        {
            var lab = Lab(v); var s = Subject(d.subjectID); if (lab == null || s == null) return 0;
            double r = ResearchAndDevelopment.GetReferenceDataValue((float)(d.dataAmount * keep), s) * Gain;
            if (v.Landed) r *= 1 + lab.SurfaceBonus;
            if (d.subjectID.Contains(v.mainBody.bodyName)) r *= 1 + lab.ContextBonus;
            if (v.LandedOrSplashed && v.mainBody == FlightGlobals.GetHomeBody()) r *= lab.homeworldMultiplier;
            return Math.Round(r);
        }
        public static string Num(double v) { return v < 0 ? "?" : v < 99.95 ? v.ToString("0.#") : v.ToString("N0"); }
        public static string Sci(double v) { return Num(v) + " " + Text.L("science"); }
        public static string Data(double v) { return Text.L("dataN", Num(v)); }
    }
}
