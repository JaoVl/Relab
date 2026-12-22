using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Relab
{
    // Envio de experimentos para outra nave, em 1x. Cada um só sai daqui depois de chegar inteiro lá, então parar no meio não perde nada.
    public class RelayJob
    {
        internal readonly Vessel From, To; internal readonly List<CargoItem> Items; internal Route Path; readonly HashSet<Guid> on; // os satélites escolhidos; nulo = o jogo escolhe
        public bool Running = true; public string Phase = "", Result = ""; public int Done, Current, Packet, Packets; public double Speed;
        public double Analysis = -1; // de 0 a 1 enquanto a peça analisa a amostra, antes de enviar
        readonly double total; double before, now, landed; // "landed" = quanto dos dados chegou de verdade

        internal RelayJob(Vessel from, Vessel to, List<CargoItem> items, HashSet<Guid> on) { this.on = on == null ? null : new HashSet<Guid>(on); From = from; To = to; Items = items; foreach (var i in items) total += i.data.dataAmount; }

        public double Total { get { return total; } }
        public double Sent { get { return before + now; } }
        public float Progress { get { return total <= 0 ? 1 : (float)Math.Min(1, Sent / total); } }
        internal float ProgressOf(CargoItem i) { return Running && Analysis >= 0 && Current < Items.Count && Items[Current] == i ? (float)Analysis : Running && Current < Items.Count && Items[Current] == i ? (float)Math.Min(1, now / Math.Max(0.001, i.data.dataAmount)) : -1; }

        // Sinal fraco deixa o envio mais lento e perde parte dos dados (Route.Keep); 100% é a velocidade cheia da antena, sem perda
        internal static double Rate(IScienceDataTransmitter t, Route r) { return t == null || r == null ? 0 : Math.Min(t.DataRate * Signals.Pass(r.first), r.Flow); }
        // A antena aberta mais rápida. A escolha do jogo não serve: ela exige ligação com Kerbin, e aqui basta alcançar a outra nave.
        internal static IScienceDataTransmitter Antenna(Vessel v)
        {
            if (v == null) return null;
            // nave distante: os números da antena vêm do modelo da peça; antena dobrável só vale aberta
            if (!v.loaded) return v.protoVessel == null ? null : v.protoVessel.protoPartSnapshots.Where(Unfolded).SelectMany(p => p.partInfo.partPrefab.FindModulesImplementing<ModuleDataTransmitter>())
                .Where(t => t.antennaType != AntennaType.INTERNAL).OrderByDescending(t => t.DataRate).ThenBy(t => t.DataResourceCost).FirstOrDefault();
            return v.FindPartModulesImplementing<ModuleDataTransmitter>().Where(t => t.antennaType != AntennaType.INTERNAL && t.CanComm()).OrderByDescending(t => t.DataRate).ThenBy(t => t.DataResourceCost).FirstOrDefault();
        }

        static bool Unfolded(ProtoPartSnapshot p)
        {
            if (p.partInfo == null || p.partInfo.partPrefab == null) return false;
            var m = p.FindModule("ModuleDeployableAntenna"); return m == null || m.moduleValues.GetValue("deployState") == "EXTENDED";
        }
        void Finish(string result, string text) { Analysis = -1; Result = result; Phase = text; Running = false; Speed = 0; Text.Show(text); }
        public void Cancel() { if (Running) Finish("parado", Text.L("rlStopped")); }

        // Espera um pouco antes de desistir: a energia ou o sinal podem voltar sozinhos
        static bool Late(ref float stuck) { stuck += Time.fixedDeltaTime; return stuck > 3; }
        public bool Failed { get { return !Running && Result != "ok" && Result != "parado"; } }

        public IEnumerator Run()
        {
            if (TimeWarp.CurrentRateIndex > 0) TimeWarp.SetRate(0, true);
            bool near = From.loaded; float look = 0, stuck = 0; IScienceDataTransmitter antenna = null; int stay = 0;
            for (Current = 0; Current < Items.Count; Current++)
            {
                var item = Items[Current]; now = 0; double size = Math.Max(0.001, item.data.dataAmount), good = 0; var lab = Analyzer.On(From); double pass = Analyzer.Share(item.data, lab), whole = Analyzer.Seconds(item.data, lab), left = whole;
                while (now < size)
                {
                    yield return new WaitForFixedUpdate();
                    if (From == null || From.loaded != near || To == null || From.state == Vessel.State.DEAD || To.state == Vessel.State.DEAD) { Finish("sumiu", Text.L("rlStopLost")); yield break; }
                    if (Time.unscaledTime >= look) { look = Time.unscaledTime + 1; antenna = Antenna(From); Path = Signals.Pick(From, To, on); }
                    double want = Rate(antenna, Path); Speed = 0;
                    if (TimeWarp.CurrentRateIndex > 0 && TimeWarp.WarpMode == TimeWarp.Modes.HIGH) { Phase = Text.L("rlPaused"); continue; }
                    if (antenna == null) { Phase = Text.L("rlNoAntenna"); if (Late(ref stuck)) { Finish("antena", Text.L("rlNoAntenna")); yield break; } continue; }
                    if (Path == null) { Phase = Text.L("rlNoSignal"); if (Late(ref stuck)) { Finish("sinal", Text.L("rlNoSignal")); yield break; } continue; }
                    if (left > 0)
                    {
                        if (near && lab == null) { Finish("peca", Text.L("anLost")); yield break; } // a peça foi destruída no meio
                        double need = Math.Min(left, TimeWarp.fixedDeltaTime), had = Math.Max(0, Math.Min(1, Battery.Draw(From, antenna, need * lab.power))); left -= need * had; if (left < 1e-4) left = 0;
                        if (near && had >= 0.05) lab.Work(); Analysis = left > 0 ? 1 - left / whole : -1;
                        Phase = had < 0.05 ? Text.L("rlNoPower") : Text.L("anBusy"); if (had >= 0.05) stuck = 0; else if (Late(ref stuck)) { Finish("energia", Text.L("rlStopPower")); yield break; }
                        continue;
                    }
                    double step = Math.Min(want * TimeWarp.fixedDeltaTime, size - now), cost = step * antenna.DataResourceCost;
                    double got = Battery.Draw(From, antenna, cost);
                    double moved = step * Math.Max(0, Math.Min(1, got)); now += moved; good += moved * Path.Keep * pass; if (size - now < 1e-4) now = size;
                    Speed = want * got; double packet = Math.Max(0.1, ((ModuleDataTransmitter)antenna).packetSize); Packets = (int)Math.Ceiling(total / packet); Packet = Math.Min(Packets, (int)(Sent / packet) + 1);
                    Phase = got < 0.05 ? Text.L("rlNoPower") : Text.L("rlSending") + "  -  " + Text.L("rlPacket", Packet.ToString("N0"), Packets.ToString("N0"));
                    if (got >= 0.05) stuck = 0; else if (Late(ref stuck)) { Finish("energia", Text.L("rlStopPower")); yield break; }
                }
                before += size; now = 0; var copy = ScienceData.CopyOf(item.data); double kept = Math.Round(Math.Min(1, good / size), 3); copy.dataAmount = (float)(item.data.dataAmount * kept);
                if (item.Exists && Storage.Store(To, copy, true)) { item.Remove(); item.sent = true; item.kept = kept; landed += copy.dataAmount; Done++; }
                else stay++;
            }
            double went = Items.Where(i => i.sent).Sum(i => i.data.dataAmount); string share = (went <= 0 ? 100 : 100 * landed / went).ToString("N0"); Text.Log("enviados " + Done + ", mantidos " + stay + ", chegou " + share + "%");
            Finish(stay == 0 ? "ok" : "parte", stay == 0 ? Text.Count("rlDone", Done) + (share == "100" ? "" : "  -  " + share + "%") : Text.L("rlKept", Done.ToString(), stay.ToString()));
        }
    }
}
