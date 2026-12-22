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
        public void OpenWindow() { if (RelabAddon.Instance != null) RelabAddon.Instance.Open(); }

        [KSPEvent(guiActive = true, guiName = "#Relab_pawFull", groupName = "Relab")]
        public void WarpFull()
        {
            var i = Labs.Read(part);
            if (i != null && RelabAddon.Instance != null) RelabAddon.Instance.Begin(i, Goal.Full);
        }
        public void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight || Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.5f;
            if (UIPartActionController.Instance == null || !UIPartActionController.Instance.ItemListContains(part, false)) return;
            var i = Labs.Read(part);
            if (i == null) return;
            info = i.Status;
            Events["WarpFull"].active = i.CanWork;
        }
    }
}
