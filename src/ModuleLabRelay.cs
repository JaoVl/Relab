using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace LabRelay
{
    // Linha e botões no menu da peça
    public class ModuleLabRelay : PartModule
    {
        [KSPField(guiActive = true, guiName = "#LabRelay_name", groupName = "LabRelay", groupDisplayName = "LabRelay")]
        public string info = "";
        float next;

        [KSPEvent(guiActive = true, guiName = "#LabRelay_open", groupName = "LabRelay")]
        public void OpenWindow() { if (LabRelayAddon.Instance != null) LabRelayAddon.Instance.Open(); }

        [KSPEvent(guiActive = true, guiName = "#LabRelay_pawFull", groupName = "LabRelay")]
        public void WarpFull()
        {
            var i = Labs.Read(part);
            if (i != null && LabRelayAddon.Instance != null) LabRelayAddon.Instance.Begin(i, Goal.Full);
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
