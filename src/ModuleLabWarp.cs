using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace LabWarp
{
    // Linha e botões no menu da peça
    public class ModuleLabWarp : PartModule
    {
        [KSPField(guiActive = true, guiName = "#LabWarp_name", groupName = "LabWarp", groupDisplayName = "LabWarp")]
        public string info = "";
        float next;

        [KSPEvent(guiActive = true, guiName = "#LabWarp_open", groupName = "LabWarp")]
        public void OpenWindow() { if (LabWarpAddon.Instance != null) LabWarpAddon.Instance.Open(); }

        [KSPEvent(guiActive = true, guiName = "#LabWarp_pawFull", groupName = "LabWarp")]
        public void WarpFull()
        {
            var i = Labs.Read(part);
            if (i != null && LabWarpAddon.Instance != null) LabWarpAddon.Instance.Begin(i, Goal.Full);
        }
        public void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight || Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.5f;
            if (UIPartActionController.Instance == null || !UIPartActionController.Instance.ItemListContains(part, false)) return;
            var i = Labs.Read(part);
            if (i == null) return;
            info = LabListWindow.Status(i);
            Events["WarpFull"].active = i.CanWork;
        }
    }
}
