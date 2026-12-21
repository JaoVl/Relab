using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace LabRelay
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

        // Envio normal pela antena, em 1x. Sem energia no meio, a antena para e a ciência continua no laboratório.
        public static IEnumerator SendByAntenna(ModuleScienceLab lab)
        {
            float before = lab.storedScience;
            if (Transmitting != null) Transmitting.SetValue(lab, false);
            lab.TransmitScience();
            for (float quiet = 0; quiet < 4f; )
            {
                yield return new WaitForSecondsRealtime(0.5f);
                if (lab == null || lab.vessel == null || lab.storedScience < before - 0.5f) yield break;
                quiet = lab.vessel.FindPartModulesImplementing<IScienceDataTransmitter>().Any(t => t.IsBusy()) ? 0 : quiet + 0.5f;
            }
        }
        public static double Battery(Vessel v)
        {
            double amount, max;
            v.GetConnectedResourceTotals(PartResourceLibrary.ElectricityHashcode, out amount, out max);
            return max <= 0 ? 0 : amount / max;
        }
    }
}
