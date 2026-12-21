using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using LabWarp;
[KSPAddon(KSPAddon.Startup.MainMenu, true)]
public class LabWarpTest : MonoBehaviour
{
    static string dir;
    static void T(string s) { Debug.Log("[LWTEST] " + s); }
    void Start() { DontDestroyOnLoad(this); dir = KSPUtil.ApplicationRootPath + "LabWarpTeste"; Directory.CreateDirectory(dir); StartCoroutine(Guard()); }
    IEnumerator Guard()
    {
        var e = Go();
        while (true)
        {
            object cur;
            try { if (!e.MoveNext()) break; cur = e.Current; } catch (Exception x) { T("EXC " + x); break; }
            yield return cur;
        }
        T("FIM"); yield return new WaitForSecondsRealtime(1); Application.Quit();
    }
    void Update()
    {
        foreach (var m in FindObjectsOfType<MonoBehaviour>()) { var n = m.GetType().FullName; if (n == "ClickThroughFix.OneTimePopup" || n == "ToolbarControl_NS.IntroWindowClass" || n == "ToolbarControl_NS.BlizzyOptions") Destroy(m); }
    }
    static object W(float s) { return new WaitForSecondsRealtime(s); }
    static void Shot(string n) { ScreenCapture.CaptureScreenshot(dir + "/" + n + ".png"); }
    static string S(LabInfo i) { return i == null ? "null" : string.Format("{0}: dados={1:F3} ciencia={2:F3} cap={3} cient={4} on={5} auto={6} UT={7:F0} last={8:F0} carregada={9}", i.vessel.vesselName, i.data, i.stored, i.cap, i.scientists, i.running, i.autoSend, i.Now, i.lastUpdate, i.conv != null); }
    static LabInfo Lab(string n) { return Labs.All().FirstOrDefault(x => x.vessel.vesselName == n); }
    static void Spawn(string name, string part, double alt)
    {
        var g = HighLogic.CurrentGame; var body = Planetarium.fetch.Home; double ut = Planetarium.GetUniversalTime();
        var crew = new ProtoCrewMember[2];
        for (int n = 0; n < 2; n++) { crew[n] = g.CrewRoster.GetNewKerbal(ProtoCrewMember.KerbalType.Crew); KerbalRoster.SetExperienceTrait(crew[n], "Scientist"); crew[n].experienceLevel = 2; crew[n].rosterStatus = ProtoCrewMember.RosterStatus.Assigned; }
        var pn = ProtoVessel.CreatePartNode(part, ShipConstruction.GetUniqueFlightID(g.flightState), crew);
        foreach (var pm in PartLoader.getPartInfoByName(part).partPrefab.Modules)
        {
            var m = new ConfigNode("MODULE"); m.AddValue("name", pm.moduleName); m.AddValue("isEnabled", "True");
            if (pm is ModuleScienceLab) { m.AddValue("dataStored", "750"); m.AddValue("storedScience", "0"); }
            if (pm is ModuleScienceConverter) { m.AddValue("IsActivated", "True"); m.AddValue("lastUpdateTime", ut.ToString("R")); }
            pn.AddNode(m);
        }
        foreach (var r in PartLoader.getPartInfoByName(part).partPrefab.Resources) { var c = new ConfigNode("RESOURCE"); c.AddValue("name", r.resourceName); c.AddValue("amount", r.amount.ToString("R")); c.AddValue("maxAmount", r.maxAmount.ToString("R")); c.AddValue("flowState", "True"); pn.AddNode(c); }
        var orb = new Orbit(0, 0, body.Radius + alt, 0, 0, 0, ut, body);
        var vn = ProtoVessel.CreateVesselNode(name, VesselType.Station, orb, 0, new[] { pn });
        g.AddVessel(vn);
    }
    static void Refill(string n) { var i = Lab(n); var l = i.conv.part.FindModuleImplementing<ModuleScienceLab>(); l.dataStored = 750; l.storedScience = 0; l.ExperimentData.Clear(); l.ExperimentData.AddRange(new[] { "crewReport@MunSrfLandedMidlands", "mysteryGoo@MunInSpaceLow", "temperatureScan@MinmusSrfLandedFlats", "crewReport@KerbinInSpaceHigh" }); if (!i.conv.IsActivated) i.conv.StartResourceConverter(); }
    IEnumerator WarpAndLog(string n, Goal g)
    {
        var i = Lab(n); double end = i.EndUT(g), t0 = i.Now; float r0 = Time.realtimeSinceStartup;
        T("INICIO " + g + " " + S(i) + " previsto=" + (end - t0).ToString("F0") + "s alvoDados=" + i.TargetData(g).ToString("F2") + " alcancavel=" + i.Reachable(g));
        LabWarpAddon.Instance.Begin(i, g);
        yield return W(7); Shot(n + "_" + g + "_warp" + HighLogic.LoadedScene);
        float to = Time.realtimeSinceStartup + 100; float mx = 0;
        while (LabWarpAddon.Instance.Busy && Time.realtimeSinceStartup < to) { mx = Math.Max(mx, TimeWarp.CurrentRate); yield return null; }
        T("RESULT " + g + " " + S(Lab(n)) + " erroUT=" + (Planetarium.GetUniversalTime() - end).ToString("F0") + "s real=" + (Time.realtimeSinceStartup - r0).ToString("F0") + "s res=" + LabWarpAddon.Instance.LastResult + " ocupado=" + LabWarpAddon.Instance.Busy + " warpMax=" + mx);
        if (LabWarpAddon.Instance.Busy) LabWarpAddon.Instance.StopWarp();
    }
    IEnumerator Go()
    {
        yield return W(3);
        HighLogic.SaveFolder = "LabWarpTeste";
        var gp = GameParameters.GetDefaultParameters(Game.Modes.SCIENCE_SANDBOX, GameParameters.Preset.Easy);
        var game = GamePersistence.CreateNewGame("LabWarpTeste", Game.Modes.SCIENCE_SANDBOX, gp, "Squad/Flags/default", GameScenes.SPACECENTER, EditorFacility.VAB);
        HighLogic.CurrentGame = game; GamePersistence.SaveGame(game, "persistent", "LabWarpTeste", SaveMode.OVERWRITE); game.Start();
        while (HighLogic.LoadedScene != GameScenes.SPACECENTER) yield return null;
        yield return W(8);
        string nm = "Estacao Real"; string r0 = Rates();
        SpawnReal(nm, 700000);
        yield return W(3);
        GamePersistence.SaveGame("persistent", "LabWarpTeste", SaveMode.OVERWRITE);
        FlightDriver.StartAndFocusVessel("persistent", HighLogic.CurrentGame.Updated().flightState.protoVessels.FindIndex(x => x.vesselName == nm));
        yield return W(1);
        while (HighLogic.LoadedScene != GameScenes.FLIGHT || !FlightGlobals.ready || FlightGlobals.ActiveVessel == null) yield return null;
        yield return W(5); var v = FlightGlobals.ActiveVessel; r0 = Rates();
        float s0; Refill(nm); var lab = v.rootPart.FindModuleImplementing<ModuleScienceLab>();
        // 4. antena com bateria quase vazia
        var hm = v.rootPart.Modules["Module_AutomaticLabHousekeeper"]; hm.GetType().GetField("transmissionAutomationEnabled").SetValue(hm, false);
        lab.dataStored = 120; lab.storedScience = 499; s0 = ResearchAndDevelopment.Instance.Science;
        yield return StartCoroutine(WarpAndLog(nm, Goal.Half)); T("ANTENA " + Sum(nm, s0) + " esperado=1099 " + EC() + " velocidades=" + (r0 == Rates())); Shot("antena"); yield return W(1);
        LabWarpAddon.Instance.StopOrClose(); yield return W(1); T("lock=" + InputLockManager.GetControlLock("LabWarpScreen"));
    }
    static string Rates() { return string.Join(",", TimeWarp.fetch.warpRates.Select(x => x.ToString()).ToArray()); }
    static string Sum(string n, float s0) { var i = Lab(n); return "total=" + (ResearchAndDevelopment.Instance.Science - s0 + i.stored + i.data * 5).ToString("F1") + " | " + S(i); }
    static double minEC; static int shade, samples; static bool watch;
    static double[] Energy() { double a, m; FlightGlobals.ActiveVessel.GetConnectedResourceTotals(PartResourceLibrary.ElectricityHashcode, out a, out m); return new[] { a, m }; }
    static string EC() { var e = Energy(); return "EC=" + e[0].ToString("F0") + "/" + e[1].ToString("F0") + " paineis=" + string.Join(",", FlightGlobals.ActiveVessel.FindPartModulesImplementing<ModuleDeployableSolarPanel>().Select(x => x.deployState + ":" + x.flowRate.ToString("F1")).ToArray()); }
    static void Watch() { var e = Energy(); samples++; minEC = Math.Min(minEC, e[0] / e[1]); if (!FlightGlobals.ActiveVessel.directSunlight) shade++; }
    void LateUpdate() { if (watch) Watch(); }
    static void SpawnReal(string name, double alt)
    {
        var g = HighLogic.CurrentGame; var body = Planetarium.fetch.Home; double ut = Planetarium.GetUniversalTime();
        var crew = new ProtoCrewMember[2];
        for (int n = 0; n < 2; n++) { crew[n] = g.CrewRoster.GetNewKerbal(ProtoCrewMember.KerbalType.Crew); KerbalRoster.SetExperienceTrait(crew[n], "Scientist"); crew[n].experienceLevel = 2; crew[n].rosterStatus = ProtoCrewMember.RosterStatus.Assigned; }
        string[] parts = { "Large.Crewed.Lab", "probeStackLarge", "batteryBankLarge", "largeSolarPanel", "largeSolarPanel", "commDish" };
        string[] at = { "0,0,0", "0,2.015,0", "0,2.347,0", "1.25,0,0", "-1.25,0,0", "0,0,1.25" };
        string[] rot = { "0,0,0,1", "0,0,0,1", "0,0,0,1", "0,1,0,0", "0,0,0,1", "0.7071068,0,0,0.7071068" };
        int[] parent = { 0, 0, 1, 0, 0, 0 };
        var nodes = new ConfigNode[parts.Length];
        for (int n = 0; n < parts.Length; n++)
        {
            var pf = PartLoader.getPartInfoByName(parts[n]).partPrefab;
            var pn = ProtoVessel.CreatePartNode(parts[n], ShipConstruction.GetUniqueFlightID(g.flightState), n == 0 ? crew : new ProtoCrewMember[0]);
            pn.SetValue("parent", parent[n].ToString(), true); pn.SetValue("position", at[n], true); pn.SetValue("rotation", rot[n], true); pn.RemoveValues("attN");
            if (n == 0) pn.AddValue("attN", "top, 1"); if (n == 1) { pn.AddValue("attN", "bottom, 0"); pn.AddValue("attN", "top, 2"); } if (n == 2) pn.AddValue("attN", "bottom, 1");
            if (n > 2) pn.SetValue("srfN", "srfAttach, 0", true);
            pn.RemoveNodes("MODULE"); pn.RemoveNodes("RESOURCE");
            foreach (var pm in pf.Modules)
            {
                var m = new ConfigNode("MODULE"); m.AddValue("name", pm.moduleName); m.AddValue("isEnabled", "True");
                if (pm is ModuleScienceLab) { m.AddValue("dataStored", "750"); m.AddValue("storedScience", "0"); }
                if (pm is ModuleScienceConverter) { m.AddValue("IsActivated", "True"); m.AddValue("lastUpdateTime", ut.ToString("R")); }
                if (pm is ModuleDeployablePart) m.AddValue("deployState", "EXTENDED");
                pn.AddNode(m);
            }
            foreach (var r in pf.Resources) { var c = new ConfigNode("RESOURCE"); c.AddValue("name", r.resourceName); c.AddValue("amount", r.amount.ToString("R")); c.AddValue("maxAmount", r.maxAmount.ToString("R")); c.AddValue("flowState", "True"); pn.AddNode(c); }
            nodes[n] = pn;
        }
        g.AddVessel(ProtoVessel.CreateVesselNode(name, VesselType.Station, new Orbit(0, 0, body.Radius + alt, 0, 0, 0, ut, body), 0, nodes));
    }
}
