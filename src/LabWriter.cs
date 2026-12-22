using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Relab
{
    // Tudo que altera um laboratório ou entrega ciência
    static class LabWriter
    {
        static readonly FieldInfo Transmitting = typeof(ModuleScienceLab).GetField("transmittingData", BindingFlags.Instance | BindingFlags.NonPublic);

        public static ModuleScienceLab Lab(LabInfo i) { return i.conv.part.FindModuleImplementing<ModuleScienceLab>(); }

        // Em warp alto o jogo pode descartar parte de um passo de tempo por falta de bateria.
        // Completa com a mesma fórmula do laboratório e acerta o relógio dele.
        public static void Settle(LabInfo i, double expected)
        {
            var lab = Lab(i);
            double miss = Math.Min(lab.dataStored - expected, Math.Max(0, i.cap - lab.storedScience) / i.sciMult);
            if (miss > 0)
            {
                lab.dataStored -= (float)miss;
                lab.storedScience += (float)(miss * i.sciMult);
                if (miss > 0.1) Text.Log("completou " + miss.ToString("F2") + " de dados");
            }
            if (Labs.LastUpdate != null) Labs.LastUpdate.SetValue(i.conv, Planetarium.GetUniversalTime());
        }

        // Nave distante: processa e envia o período que passou direto no registro da nave
        public static void SettleRemote(LabInfo i, double target)
        {
            double now = Planetarium.GetUniversalTime();
            double left = Math.Max(Math.Min(i.data, target), LabMath.DataAfter(i.data, i.k, now - i.lastUpdate));
            double sci = i.stored + (i.data - left) * i.sciMult, whole = Math.Floor(sci);
            var c = CultureInfo.InvariantCulture;
            var lab = i.proto.FindModule("ModuleScienceLab").moduleValues;
            lab.SetValue("dataStored", left.ToString("R", c), true);
            lab.SetValue("storedScience", (sci - whole).ToString("R", c), true);
            i.proto.FindModule("ModuleScienceConverter").moduleValues.SetValue("lastUpdateTime", now.ToString("R", c), true);
            Reward(whole);
        }

        // Mesmo envio direto que o Automatic Lab Housekeeper já faz (exige sinal com Kerbin)
        public static void SendDirect(LabInfo i)
        {
            var lab = Lab(i);
            float n = Mathf.Floor(lab.storedScience);
            if (n < 1 || ResearchAndDevelopment.Instance == null) return;
            Reward(n);
            lab.storedScience -= n;
            Text.Log("enviada " + n);
        }
        static void Reward(double n)
        {
            if (n >= 1 && ResearchAndDevelopment.Instance != null) ResearchAndDevelopment.Instance.AddScience((float)n, TransactionReasons.ScienceTransmission);
        }

        // Segura o envio automático do Automatic Lab Housekeeper neste laboratório enquanto a antena manda: os dois juntos deixariam a ciência negativa
        static PartModule held;
        public static void Hold(ModuleScienceLab lab)
        {
            Release(); var m = lab.part.Modules.Contains(Labs.Housekeeper) ? lab.part.Modules[Labs.Housekeeper] : null; var f = m == null ? null : m.GetType().GetField("transmissionAutomationEnabled");
            if (f != null && (bool)f.GetValue(m)) { f.SetValue(m, false); held = m; }
        }
        public static void Release() { if (held != null) held.GetType().GetField("transmissionAutomationEnabled").SetValue(held, true); held = null; }

        // Envio de verdade pela antena, com o tempo acelerado: a antena do jogo conta o tempo do warp, e gasta a mesma energia por pacote.
        // Sem energia no meio, a antena para e a ciência continua no laboratório.
        public static IEnumerator SendByAntenna(ModuleScienceLab lab)
        {
            float before = lab.storedScience; string why; bool fast = WarpLimits.NextEvent(out why) > Planetarium.GetUniversalTime() + 1800;
            if (Transmitting != null) Transmitting.SetValue(lab, false);
            lab.TransmitScience();
            for (float quiet = 0; quiet < 4f; )
            {
                yield return new WaitForSecondsRealtime(0.2f);
                if (lab == null || lab.vessel == null || lab.storedScience < before - 0.5f) break;
                bool busy = lab.vessel.FindPartModulesImplementing<IScienceDataTransmitter>().Any(t => t.IsBusy()); quiet = busy ? 0 : quiet + 0.2f;
                if (busy && fast && TimeWarp.CurrentRateIndex == 0) { fast = false; Hurry(); }
            }
            if (TimeWarp.CurrentRateIndex > 0) TimeWarp.SetRate(0, true);
        }
        static void Hurry() { var w = TimeWarp.fetch.warpRates; int n = 0; while (n + 1 < w.Length && w[n + 1] <= 10) n++; TimeWarp.SetRate(n, false); }
        public static double Battery(Vessel v)
        {
            double amount, max;
            v.GetConnectedResourceTotals(PartResourceLibrary.ElectricityHashcode, out amount, out max);
            return max <= 0 ? 0 : amount / max;
        }
    }
}
