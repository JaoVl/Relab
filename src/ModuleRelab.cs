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
