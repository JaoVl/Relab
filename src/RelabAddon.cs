using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Relab
{
    // A fonte do menu só existe enquanto o menu está aberto: guarda ela para a janela
    [KSPAddon(KSPAddon.Startup.MainMenu, true)]
    public class RelabFont : MonoBehaviour
    {
        void Start()
        {
            Ui.menuFont = Resources.FindObjectsOfTypeAll<TMPro.TMP_FontAsset>().FirstOrDefault(f => f.name == "JD-LCD_rounded SDF");
            if (Ui.menuFont == null) Text.Log("fonte do menu não encontrada");
        }
    }
    [KSPAddon(KSPAddon.Startup.FlightAndKSC, false)] public class RelabFlightAndKSC : RelabAddon { }
    [KSPAddon(KSPAddon.Startup.TrackingStation, false)] public class RelabTracking : RelabAddon { }

    // Botão na barra do jogo; liga o trabalho e a tela
    public class RelabAddon : MonoBehaviour
    {
        public static RelabAddon Instance;
        KSP.UI.Screens.ApplicationLauncherButton button;
        LabScreen screen;
        WarpJob job; Coroutine work, sending;
        public RelayJob Relay { get; private set; } // continua com a janela fechada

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
                GameDatabase.Instance.GetTexture("Relab/Icons/icon", false));
        }
        void RemoveButton(GameScenes s)
        {
            if (button != null && KSP.UI.Screens.ApplicationLauncher.Instance != null) KSP.UI.Screens.ApplicationLauncher.Instance.RemoveModApplication(button);
            button = null;
        }

        public void Open() { if (screen == null) screen = LabScreen.Open(this); if (button != null) button.SetTrue(false); }
        // Abre já na aba pedida: 0 = Lab, 1 = Relay. Durante o warp a janela fica no Lab
        public void OpenAt(int tab)
        {
            if (Busy) { Open(); return; }
            if (screen != null) { screen.Tab(tab); return; }
            LabScreen.First(tab); Open();
        }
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
            work = StartCoroutine(job.Run());
        }
        public void StopWarp()
        {
            if (!Busy) return;
            if (work != null) StopCoroutine(work);
            job.Cancel();
        }
        internal void BeginRelay(RelayJob j) { if (Relay != null && Relay.Running) return; Relay = j; sending = StartCoroutine(j.Run()); }
        public void StopRelay() { if (Relay == null || !Relay.Running) return; if (sending != null) StopCoroutine(sending); Relay.Cancel(); }
        public void StopOrClose() { if (Busy) StopWarp(); else CloseScreen(); }
        void CloseScreen() { if (screen != null) Destroy(screen.gameObject); screen = null; if (button != null) button.SetFalse(false); }
    }
}
