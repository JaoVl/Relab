using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace LabRelay
{
    // Até quando e até que velocidade é seguro acelerar
    static class WarpLimits
    {
        public const double Fast = 1000000, Stock = 100000;

        // Próximo evento que não pode ser pulado: manobra ou troca de astro da nave ativa, ou alarme do jogo
        public static double NextEvent(out string why)
        {
            why = null;
            double ut = double.PositiveInfinity;
            var alarm = AlarmClockScenario.Instance != null ? AlarmClockScenario.GetNextAlarm(Planetarium.GetUniversalTime()) : null;
            if (alarm != null && alarm.HaltWarp) { ut = alarm.ut - 5; why = Text.L("alarm", alarm.title); }
            var v = FlightGlobals.ActiveVessel;
            if (!HighLogic.LoadedSceneIsFlight || v == null || v.LandedOrSplashed || v.orbit == null) return ut;
            if (v.patchedConicSolver != null && v.patchedConicSolver.maneuverNodes.Count > 0 && v.patchedConicSolver.maneuverNodes[0].UT - 300 < ut)
            { ut = v.patchedConicSolver.maneuverNodes[0].UT - 300; why = Text.L("node"); }
            var e = v.orbit.patchEndTransition;
            if ((e == Orbit.PatchTransitionType.ENCOUNTER || e == Orbit.PatchTransitionType.ESCAPE) && v.orbit.EndUT - 300 < ut)
            { ut = v.orbit.EndUT - 300; why = Text.L("soi"); }
            return ut;
        }

        // O jogo só percebe a troca de astro a cada passo de tempo; acima de 100.000x uma nave poderia
        // atravessar um encontro sem ser notada. Se alguma nave pode ter encontro, fica no limite normal.
        public static double MaxRate()
        {
            foreach (var v in FlightGlobals.Vessels)
            {
                if (v == null || v.LandedOrSplashed || (HighLogic.LoadedSceneIsFlight && v == FlightGlobals.ActiveVessel)) continue;
                if (v.vesselType == VesselType.Debris || v.vesselType == VesselType.SpaceObject || v.vesselType == VesselType.Unknown || v.vesselType == VesselType.Flag) continue;
                if (CanChangeBody(v.orbit)) { Text.Log("limite 100.000x por causa de " + v.vesselName); return Stock; }
            }
            return Fast;
        }
        static bool CanChangeBody(Orbit o)
        {
            if (o == null || o.referenceBody == null) return false;
            if (o.eccentricity >= 1 || o.ApR > o.referenceBody.sphereOfInfluence) return true;
            foreach (var b in o.referenceBody.orbitingBodies)
                if (o.ApR >= b.orbit.PeR - b.sphereOfInfluence && o.PeR <= b.orbit.ApR + b.sphereOfInfluence) return true;
            return false;
        }
    }
}
