using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace LabRelay
{
    // Troca as velocidades de warp do jogo enquanto o LabRelay trabalha e devolve as originais no fim
    class WarpBoost
    {
        public const double StretchSeconds = 4; // duração real de cada trecho
        TimeWarp warp; CelestialBody body;
        float[] rates, limits;
        double max;

        public void Apply()
        {
            if (rates != null || TimeWarp.fetch == null) return;
            warp = TimeWarp.fetch; rates = (float[])warp.warpRates.Clone(); max = WarpLimits.MaxRate();
            var v = FlightGlobals.ActiveVessel;
            // órbita fechada e fora da atmosfera/relevo: a altitude não precisa limitar o warp
            if (!HighLogic.LoadedSceneIsFlight || v == null || v.orbit == null || v.LandedOrSplashed) return;
            var cb = v.mainBody;
            double floor = Math.Max(cb.atmosphere ? cb.atmosphereDepth : 0, 12000);
            if (v.orbit.eccentricity >= 1 || v.orbit.PeA < floor || cb.timeWarpAltitudeLimits == null) return;
            body = cb; limits = (float[])cb.timeWarpAltitudeLimits.Clone();
            for (int n = 0; n < cb.timeWarpAltitudeLimits.Length; n++) cb.timeWarpAltitudeLimits[n] = 0;
        }
        // O jogo só tem degraus de 10x; ajusta o último para o trecho durar poucos segundos
        public void Pace(double span)
        {
            if (rates == null || warp == null) return;
            var w = warp.warpRates;
            float want = (float)Math.Max(50, Math.Min(max, span / (StretchSeconds * 1.02)));
            for (int n = 0; n < w.Length; n++) w[n] = Math.Min(n < rates.Length ? rates[n] : want, want);
            w[w.Length - 1] = want;
        }
        public void Restore()
        {
            if (rates != null && warp != null) warp.warpRates = rates;
            if (limits != null && body != null) body.timeWarpAltitudeLimits = limits;
            rates = limits = null; warp = null; body = null;
        }
    }
}
