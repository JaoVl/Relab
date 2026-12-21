using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace LabWarp
{
    [KSPAddon(KSPAddon.Startup.FlightAndKSC, false)] public class LabWarpFlightAndKSC : LabWarpAddon { }
    [KSPAddon(KSPAddon.Startup.TrackingStation, false)] public class LabWarpTracking : LabWarpAddon { }

    // Botão na barra do jogo; liga o trabalho e a tela
    public class LabWarpAddon : MonoBehaviour
    {
        public static LabWarpAddon Instance;
        KSP.UI.Screens.ApplicationLauncherButton button;
        LabScreen screen;
        WarpJob job;

        public bool Busy { get { return job != null && job.Running; } }
        public string LastResult { get { return job == null ? "" : job.Result; } }

        void Awake()
        {
            Instance = this;
            GameEvents.onGUIApplicationLauncherReady.Add(AddButton);
            GameEvents.onGUIApplicationLauncherUnreadifying.Add(RemoveButton);
        }
        void Start() { AddButton(); }
        void OnDestroy()
        {
            GameEvents.onGUIApplicationLauncherReady.Remove(AddButton);
            GameEvents.onGUIApplicationLauncherUnreadifying.Remove(RemoveButton);
            if (Busy) job.Abandon();
            CloseScreen();
            RemoveButton(HighLogic.LoadedScene);
            if (Instance == this) Instance = null;
        }
        void AddButton()
        {
            if (button != null || !KSP.UI.Screens.ApplicationLauncher.Ready || KSP.UI.Screens.ApplicationLauncher.Instance == null) return;
            button = KSP.UI.Screens.ApplicationLauncher.Instance.AddModApplication(Open, Dismiss, null, null, null, null,
                KSP.UI.Screens.ApplicationLauncher.AppScenes.FLIGHT | KSP.UI.Screens.ApplicationLauncher.AppScenes.MAPVIEW | KSP.UI.Screens.ApplicationLauncher.AppScenes.SPACECENTER | KSP.UI.Screens.ApplicationLauncher.AppScenes.TRACKSTATION,
                GameDatabase.Instance.GetTexture("LabWarp/Icons/icon", false));
        }
        void RemoveButton(GameScenes s)
        {
            if (button != null && KSP.UI.Screens.ApplicationLauncher.Instance != null) KSP.UI.Screens.ApplicationLauncher.Instance.RemoveModApplication(button);
            button = null;
        }

        public void Open() { if (screen == null) screen = LabScreen.Open(this); if (button != null) button.SetTrue(false); }
        public void Dismiss() { if (Busy) StopWarp(); CloseScreen(); }

        public void Begin(LabInfo i, Goal g)
        {
            if (Busy) { Text.Show(Text.L("busy")); return; }
            if (!i.Reachable(g)) { Text.Show(i.Status); return; }
            var v = FlightGlobals.ActiveVessel;
            if (HighLogic.LoadedSceneIsFlight && v != null && (v.situation == Vessel.Situations.FLYING || v.situation == Vessel.Situations.SUB_ORBITAL))
            { Text.Show(Text.L("flying")); return; }
            Open();
            job = new WarpJob(i, g); screen.Follow(job);
            StartCoroutine(job.Run());
        }
        public void StopWarp()
        {
            if (!Busy) return;
            StopAllCoroutines();
            job.Cancel();
        }
        public void StopOrClose() { if (Busy) StopWarp(); else CloseScreen(); }
        void CloseScreen() { if (screen != null) Destroy(screen.gameObject); screen = null; if (button != null) button.SetFalse(false); }
    }
}
