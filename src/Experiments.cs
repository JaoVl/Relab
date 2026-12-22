using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Relab
{
    enum Stage { Active, Waiting, Done }

    // Um experimento colocado no laboratório
    class Experiment
    {
        public string id, kind, body = "", title, place;
        public double weight, left; public bool sure; // dados que ele rende, e os que ainda restam; "sure" = anotado ao entrar, senão é estimativa
        public Stage stage;
        public float progress;     // só vale para o que está em pesquisa
    }

    // O jogo junta todos os dados do laboratório num número só e não guarda qual experimento já foi usado.
    // Aqui eles são consumidos na ordem em que entraram: o que ainda resta de dados pertence aos últimos.
    static class Experiments
    {
        public static List<Experiment> From(LabInfo i) { var r = i.subjects.Distinct().Select(Read).ToList(); foreach (var e in r) { double w; if (i.worth.TryGetValue(e.id, out w) && w > 0) { e.weight = w; e.sure = true; } } return r; }

        public static Experiment Read(string id)
        {
            string kind, sit, biome; CelestialBody body; string rest = Split(id, out kind, out body, out sit, out biome); var exp = ResearchAndDevelopment.GetExperiment(kind);
            string place = body == null ? rest : body.displayName.LocalizeRemoveGender();
            if (biome != "") place += " - " + ScienceUtil.GetBiomedisplayName(body, biome);
            if (sit != "") place += " - " + Text.L("sit" + sit);
            return new Experiment { id = id, kind = kind, body = body == null ? "" : body.name, title = exp != null ? exp.experimentTitle.Replace("\u2122", "") : kind, place = place, weight = Weight(exp, body, sit) };
        }
        // "experimento@AstroSituaçãoBioma" em partes; devolve o que vem depois do @
        public static string Split(string id, out string kind, out CelestialBody body, out string sit, out string biome)
        {
            int at = id.IndexOf('@'); string rest = at < 0 ? "" : id.Substring(at + 1), all = rest; kind = at < 0 ? id : id.Substring(0, at);
            body = FlightGlobals.Bodies.Where(b => rest.StartsWith(b.name, StringComparison.Ordinal)).OrderByDescending(b => b.name.Length).FirstOrDefault();
            sit = biome = "";
            if (body != null)
            {
                rest = rest.Substring(body.name.Length);
                foreach (var s in Enum.GetNames(typeof(ExperimentSituations)))
                    if (rest.StartsWith(s, StringComparison.Ordinal)) { sit = s; biome = rest.Substring(s.Length); break; }
            }
            return all;
        }
        static double Weight(ScienceExperiment exp, CelestialBody b, string sit)
        {
            double v = exp != null ? exp.baseValue : 5, m = 1;
            if (b != null && b.scienceValues != null)
            {
                var s = b.scienceValues;
                m = sit == "SrfLanded" ? s.LandedDataValue * 1.1 : sit == "SrfSplashed" ? s.SplashedDataValue * 1.1 : sit == "FlyingLow" ? s.FlyingLowDataValue
                  : sit == "FlyingHigh" ? s.FlyingHighDataValue : sit == "InSpaceLow" ? s.InSpaceLowDataValue : s.InSpaceHighDataValue;
                if (b.isHomeWorld) m *= 0.1;
            }
            return Math.Max(0.1, v * m);
        }

        // Marca o estado de cada um e devolve na ordem da tela: em pesquisa, fila, concluídos (o mais recente primeiro)
        public static List<Experiment> Sort(List<Experiment> all, double data)
        {
            double left = data; int active = all.Count; foreach (var e in all) e.left = e.weight;
            if (left >= LabMath.DoneData)
                for (int n = all.Count - 1; n >= 0; n--)
                {
                    active = n;
                    if (left <= all[n].weight || n == 0) { all[n].progress = Mathf.Clamp01((float)(1 - left / all[n].weight)); all[n].left = left; break; }
                    left -= all[n].weight;
                }
            for (int n = 0; n < all.Count; n++) all[n].stage = n < active ? Stage.Done : n == active ? Stage.Active : Stage.Waiting;
            var r = all.Skip(active).ToList();
            r.AddRange(all.Take(active).Reverse());
            return r;
        }
    }
}
