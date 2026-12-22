using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Relab
{
    // Linha e botões no menu da peça
    public class ModuleRelab : PartModule
    {
        [KSPField(guiActive = true, guiName = "#Relab_name", groupName = "Relab", groupDisplayName = "Relab")]
        public string info = "";
        float next;
        // Dados que cada experimento rendeu ao entrar no laboratório ("assunto:dados|..."): o jogo só guarda a soma de todos
        [KSPField(isPersistant = true)] public string worth = "";
        public static Dictionary<string, double> Worths(string s)
        {
            var r = new Dictionary<string, double>(); if (string.IsNullOrEmpty(s)) return r;
            foreach (var p in s.Split('|')) { int at = p.LastIndexOf(':'); double v; if (at > 0 && double.TryParse(p.Substring(at + 1), NumberStyles.Any, CultureInfo.InvariantCulture, out v)) r[p.Substring(0, at)] = v; }
            return r;
        }
        public void Note(string subject, double data, List<string> inside)
        {
            var r = Worths(worth); r[subject] = data;
            worth = string.Join("|", r.Where(p => inside.Contains(p.Key)).Select(p => p.Key + ":" + p.Value.ToString("0.##", CultureInfo.InvariantCulture)).ToArray());
        }

        [KSPEvent(guiActive = true, guiName = "#Relab_open", groupName = "Relab")]
        public void OpenWindow() { if (RelabAddon.Instance != null) RelabAddon.Instance.OpenAt(0); }
        [KSPEvent(active = false, guiActive = true, guiName = "#Relab_goalFull", groupName = "Relab")] public void WarpFull() { Warp(Goal.Full); }
        [KSPEvent(active = false, guiActive = true, guiName = "#Relab_goalHalf", groupName = "Relab")] public void WarpHalf() { Warp(Goal.Half); }
        [KSPEvent(active = false, guiActive = true, guiName = "#Relab_goalSmart", groupName = "Relab")] public void WarpSmart() { Warp(Goal.Smart); }
        [KSPEvent(active = false, guiActive = true, guiName = "#Relab_goalAll", groupName = "Relab")] public void WarpAll() { Warp(Goal.All); }
        [KSPEvent(active = false, guiActive = true, guiName = "#Relab_stop", groupName = "Relab")]
        public void WarpStop() { if (RelabAddon.Instance != null) RelabAddon.Instance.StopWarp(); }
        [KSPEvent(guiActive = true, guiName = "#Relab_pawSend", groupName = "Relab")]
        public void OpenRelay() { if (RelabAddon.Instance != null) RelabAddon.Instance.OpenAt(1); }

        void Warp(Goal g) { var i = Labs.Read(part); if (i != null && RelabAddon.Instance != null) RelabAddon.Instance.Begin(i, g); }
        static readonly Goal[] Goals = { Goal.Full, Goal.Half, Goal.Smart, Goal.All };
        // O menu da peça está aberto? Só aí vale a pena ler o laboratório
        internal static bool Watched(Part p) { return UIPartActionController.Instance != null && UIPartActionController.Instance.ItemListContains(p, false); }
        public void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight || Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.5f; if (!Watched(part)) return;
            var i = Labs.Read(part); if (i == null) return;
            bool busy = RelabAddon.Instance != null && RelabAddon.Instance.Busy; info = i.Status;
            // as mesmas metas da janela, com o tempo que cada uma leva; some a que não dá para fazer agora
            foreach (var g in Goals)
            {
                double left = i.CanWork ? i.EndUT(g) - i.Now : 0; var e = Events["Warp" + g]; e.active = !busy && i.Reachable(g) && (g != Goal.Full || left > 5);
                if (e.active) e.guiName = Text.L("pawWarp", Text.L(g == Goal.Full && !i.FillsUp ? "goalAll" : "goal" + g), Text.ShortTime(left));
            }
            if (!i.FillsUp && Events["WarpFull"].active) Events["WarpAll"].active = false; // aí as duas são a mesma coisa
            Events["WarpStop"].active = busy;
        }
    }
}
