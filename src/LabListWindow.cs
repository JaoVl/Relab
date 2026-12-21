using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace LabWarp
{
    // Janela com a lista de laboratórios e os botões de cada um
    class LabListWindow
    {
        readonly LabWarpAddon addon;
        PopupDialog dialog;
        List<LabInfo> labs = new List<LabInfo>();
        float next;
        Vector2 pos = new Vector2(0.5f, 0.5f);

        public LabListWindow(LabWarpAddon a) { addon = a; }
        public void Show() { if (dialog != null) return; labs = Labs.All(); Spawn(); }
        public void Hide()
        {
            if (dialog == null) return;
            var rt = dialog.RTrf; // guarda a posição entre uma abertura e outra
            pos = new Vector2(rt.position.x / GameSettings.UI_SCALE / Screen.width + 0.5f, rt.position.y / GameSettings.UI_SCALE / Screen.height + 0.5f);
            dialog.Dismiss(); dialog = null;
        }
        public void Refresh()
        {
            if (dialog == null || Time.unscaledTime < next) return;
            next = Time.unscaledTime + 1f;
            var fresh = Labs.All();
            bool same = fresh.Select(x => x.partId).SequenceEqual(labs.Select(x => x.partId));
            labs = fresh;
            if (!same) { Hide(); Spawn(); }
        }

        public static string Status(LabInfo i)
        {
            if (i.scientists <= 0) return Text.L("noScientist");
            if (!i.running) return Text.L("stopped");
            if (i.data < LabMath.DoneData) return Text.L("noData");
            if (i.stored >= i.cap - 0.5 && !i.autoSend) return Text.L("full");
            double t = i.EndUT(Goal.Full) - i.Now;
            return Text.L(i.FillsUp ? "fillsIn" : "endsIn", Text.Time(t));
        }

        LabInfo Get(uint id) { return labs.FirstOrDefault(x => x.partId == id); }

        DialogGUIBase GoalButton(uint id, Goal g)
        {
            return new DialogGUIButton(() =>
            {
                var i = Get(id);
                if (i == null || !i.CanWork) return Text.L("goal" + g);
                string name = g == Goal.Full && !i.FillsUp ? Text.L("goalAll") : Text.L("goal" + g);
                return name + "\n<size=11>" + Text.ShortTime(i.EndUT(g) - i.Now) + "  +" + i.Science(g).ToString("N0") + " " + Text.L("science") + "</size>";
            }, () => { var i = Get(id); if (i != null) addon.Begin(i, g); },
            () => { var i = Get(id); return i != null && !addon.Busy && i.Reachable(g) && (g != Goal.Full || i.EndUT(g) - i.Now > 5); },
            143f, 40f, false, (UIStyle)null);
        }

        void Spawn()
        {
            var rows = new List<DialogGUIBase> { new DialogGUIContentSizer(UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained, UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize, true) };
            foreach (var l in labs)
            {
                uint id = l.partId;
                rows.Add(new DialogGUIBox("", 600f, 92f, null, new DialogGUIVerticalLayout(590f, 86f, 3f, new RectOffset(8, 8, 6, 6), TextAnchor.UpperLeft,
                    new DialogGUILabel("<b>" + l.vessel.GetDisplayName() + "</b> - " + l.partTitle, 580f, 16f),
                    new DialogGUILabel(() =>
                    {
                        var i = Get(id); if (i == null) return "";
                        return Text.L("line", i.data.ToString("N1"), i.stored.ToString("N1"), i.cap.ToString("N0")) + "   " + Status(i);
                    }, 580f, 16f),
                    new DialogGUIHorizontalLayout(GoalButton(id, Goal.Full), GoalButton(id, Goal.Half), GoalButton(id, Goal.Smart), GoalButton(id, Goal.All)))));
            }
            if (labs.Count == 0) rows.Add(new DialogGUILabel(Text.L("none"), 460f, 30f));
            float h = Mathf.Clamp(labs.Count * 98f + 12f, 50f, 366f);
            var list = new DialogGUIVerticalLayout(600f, 40f, 5f, new RectOffset(4, 18, 4, 4), TextAnchor.UpperLeft, rows.ToArray());
            var body = new List<DialogGUIBase>
            {
                new DialogGUIScrollList(new Vector2(630f, h), false, true, list),
                new DialogGUILabel(Text.L(HighLogic.LoadedSceneIsFlight ? "tipFlight" : "tipKSC"), 630f, 32f),
                new DialogGUIHorizontalLayout(
                    new DialogGUIButton(Text.L("stop"), addon.StopWarp, () => addon.Busy, 160f, 30f, false, (UIStyle)null),
                    new DialogGUIFlexibleSpace(),
                    new DialogGUIButton(Text.L("close"), addon.Dismiss, 120f, 30f, false, (UIStyle)null))
            };
            dialog = PopupDialog.SpawnPopupDialog(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new MultiOptionDialog("LabWarp", "", "LabWarp", HighLogic.UISkin, new Rect(pos.x, pos.y, 650f, -1f), body.ToArray()),
                false, HighLogic.UISkin, false);
        }

    }
}
