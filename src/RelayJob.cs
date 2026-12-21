using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LabRelay
{
    // Envio de experimentos para outra nave, em 1x. Cada um só sai daqui depois de chegar inteiro lá, então parar no meio não perde nada.
    public class RelayJob
    {
        internal readonly Vessel From, To; internal readonly List<CargoItem> Items; internal Route Path;
        public bool Running = true; public string Phase = "", Result = ""; public int Done, Current; public double Speed;
        readonly double total; double before, now;

        internal RelayJob(Vessel from, Vessel to, List<CargoItem> items) { From = from; To = to; Items = items; foreach (var i in items) total += i.data.dataAmount; }

        public double Total { get { return total; } }
        public double Sent { get { return before + now; } }
        public float Progress { get { return total <= 0 ? 1 : (float)Math.Min(1, Sent / total); } }
        internal float ProgressOf(CargoItem i) { return Running && Current < Items.Count && Items[Current] == i ? (float)Math.Min(1, now / Math.Max(0.001, i.data.dataAmount)) : -1; }

        // Sinal fraco deixa o envio mais lento, mas não estraga os dados; uma rede toda forte ganha bônus
        internal static double Rate(IScienceDataTransmitter t, Route r) { return t == null || r == null ? 0 : t.DataRate * (0.1 + 0.9 * r.signal) * r.Bonus; }
        // A antena aberta mais rápida. A escolha do jogo não serve: ela exige ligação com Kerbin, e aqui basta alcançar a outra nave.
        internal static IScienceDataTransmitter Antenna(Vessel v)
        {
            if (v == null || !v.loaded) return null;
            return v.FindPartModulesImplementing<ModuleDataTransmitter>().Where(t => t.antennaType != AntennaType.INTERNAL && t.CanComm()).OrderByDescending(t => t.DataRate).ThenBy(t => t.DataResourceCost).FirstOrDefault();
        }

        void Finish(string result, string text) { Result = result; Phase = text; Running = false; Speed = 0; Text.Show(text); }
        public void Cancel() { if (Running) Finish("parado", Text.L("rlStopped")); }

        public IEnumerator Run()
        {
            if (TimeWarp.CurrentRateIndex > 0) TimeWarp.SetRate(0, true);
            float look = 0; IScienceDataTransmitter antenna = null; int kept = 0;
            for (Current = 0; Current < Items.Count; Current++)
            {
                var item = Items[Current]; now = 0; double size = Math.Max(0.001, item.data.dataAmount);
                while (now < size)
                {
                    yield return new WaitForFixedUpdate();
                    if (From == null || !From.loaded || To == null || From.state == Vessel.State.DEAD || To.state == Vessel.State.DEAD) { Finish("sumiu", Text.L("rlStopped")); yield break; }
                    if (Time.unscaledTime >= look) { look = Time.unscaledTime + 1; Path = new Signals(From).To(To); antenna = Antenna(From); }
                    double want = Rate(antenna, Path); Speed = 0;
                    if (TimeWarp.CurrentRateIndex > 0 && TimeWarp.WarpMode == TimeWarp.Modes.HIGH) { Phase = Text.L("rlPaused"); continue; }
                    if (antenna == null) { Phase = Text.L("rlNoAntenna"); continue; }
                    if (Path == null) { Phase = Text.L("rlNoSignal"); continue; }
                    double step = Math.Min(want * TimeWarp.fixedDeltaTime, size - now), cost = step * antenna.DataResourceCost;
                    double got = cost <= 1e-9 ? 1 : ((PartModule)antenna).part.RequestResource(PartResourceLibrary.ElectricityHashcode, cost) / cost;
                    now += step * Math.Max(0, Math.Min(1, got)); if (size - now < 1e-4) now = size;
                    Speed = want * got; Phase = Text.L(got < 0.05 ? "rlNoPower" : "rlSending", To.GetDisplayName());
                }
                before += size; now = 0;
                if (item.Exists && Storage.Store(To, item.data, true)) { item.box.DumpData(item.data); item.sent = true; Done++; }
                else kept++;
            }
            Text.Log("enviados " + Done + ", mantidos " + kept);
            Finish(kept == 0 ? "ok" : "parte", kept == 0 ? Text.L("rlDone", Done.ToString(), To.GetDisplayName()) : Text.L("rlKept", Done.ToString(), kept.ToString()));
        }
    }
}
