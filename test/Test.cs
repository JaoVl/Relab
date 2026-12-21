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
    static void Refill(string n) { var i = Lab(n); var l = i.conv.part.FindModuleImplementing<ModuleScienceLab>(); l.dataStored = 750; l.storedScience = 0; l.ExperimentData.Clear(); l.ExperimentData.AddRange(new[] { "crewReport@MunSrfLandedMidlands", "mysteryGoo@MunInSpaceLow", "temperatureScan@MinmusSrfLandedFlats", "crewReport@KerbinInSpaceHigh", "evaReport@MunSrfLandedHighlands", "deployedWeatherReport@DunaSrfLanded", "surfaceSample@MunSrfLandedMidlands", "mobileMaterialsLab@MunInSpaceHigh", "seismicScan@MunSrfLandedPoles", "barometerScan@KerbinFlyingLowShores", "mysteryGoo@MinmusInSpaceLow", "gravityScan@MinmusInSpaceHighGreaterFlats", "infraredTelescope@SunInSpaceHigh", "atmosphereAnalysis@DunaFlyingLow", "surfaceSample@MinmusSrfLandedFlats" }); if (!i.conv.IsActivated) i.conv.StartResourceConverter(); }
    IEnumerator WarpAndLog(string n, Goal g)
    {
        var i = Lab(n); double end = i.EndUT(g), t0 = i.Now; float r0 = Time.realtimeSinceStartup;
        T("INICIO " + g + " " + S(i) + " previsto=" + (end - t0).ToString("F0") + "s alvoDados=" + i.TargetData(g).ToString("F2") + " alcancavel=" + i.Reachable(g));
        LabWarpAddon.Instance.Begin(i, g);
        yield return W(7); Shot(n + "_" + g + "_warp" + HighLogic.LoadedScene);
        float to = Time.realtimeSinceStartup + 420; float mx = 0;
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
        string nm = "Nave Gigantor"; SpawnReal(nm, 700000, new[] { "Large.Crewed.Lab", "probeCoreOcto2.v2", "batteryBank", "largeSolarPanel", "largeSolarPanel", "mediumDishAntenna" }, new float[] { 0, 0, 0, 0, 180, 90 }, 2);
        yield return W(2); LabWarpAddon.Instance.Open(); yield return W(2); Shot("1_centro"); yield return W(1); LabWarpAddon.Instance.StopOrClose();
        GamePersistence.SaveGame("persistent", "LabWarpTeste", SaveMode.OVERWRITE);
        FlightDriver.StartAndFocusVessel("persistent", HighLogic.CurrentGame.Updated().flightState.protoVessels.FindIndex(x => x.vesselName == nm));
        yield return W(1);
        while (HighLogic.LoadedScene != GameScenes.FLIGHT || !FlightGlobals.ready || FlightGlobals.ActiveVessel == null) yield return null;
        yield return W(4); Refill(nm); string r0 = Rates(); float s0 = ResearchAndDevelopment.Instance.Science;
        LabWarpAddon.Instance.Open(); yield return W(2); Shot("2_nave"); yield return W(0.5f);
        // clica no botao de tela cheia, fotografa outros planetas no mapa e volta para a janela
        var ls = FindObjectsOfType<MonoBehaviour>().First(x => x.GetType().Name == "LabScreen"); var fl = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var sb = ((Component)ls.GetType().GetField("sizeIcon", fl).GetValue(ls)).GetComponentInParent<UnityEngine.UI.Button>(); sb.onClick.Invoke(); yield return W(1); Shot("2b_cheia"); yield return W(0.5f);
        yield return W(0.5f); sb.onClick.Invoke(); yield return W(0.5f); LabWarpAddon.Instance.StopOrClose(); yield return W(0.3f); LabWarpAddon.Instance.Open(); yield return W(1);
        LabWarpAddon.Instance.Begin(Lab(nm), Goal.Smart); yield return W(4); Shot("3_warp"); yield return W(4); ls = FindObjectsOfType<MonoBehaviour>().First(x => x.GetType().Name == "LabScreen"); sb = ((Component)ls.GetType().GetField("sizeIcon", fl).GetValue(ls)).GetComponentInParent<UnityEngine.UI.Button>(); sb.onClick.Invoke(); yield return W(6); Shot("4_warp"); yield return W(14); Shot("4b_warp");
        for (float w = 0; w < 90 && LabWarpAddon.Instance.Busy; w += Time.unscaledDeltaTime) yield return null;
        sb.onClick.Invoke(); var scr = FindObjectsOfType<MonoBehaviour>().First(x => x.GetType().Name == "LabScreen"); scr.GetType().GetMethod("Highlight").Invoke(scr, new object[] { "mysteryGoo@MunInSpaceLow" });
        scr.GetComponentInChildren<UnityEngine.UI.ScrollRect>().verticalNormalizedPosition = 0;
        var pe = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current); pe.delta = new Vector2(180, -90); pe.scrollDelta = new Vector2(0, -9);
        foreach (var h in scr.GetComponentsInChildren<UnityEngine.EventSystems.IScrollHandler>()) if (h.GetType().Name == "MapPanel") { ((UnityEngine.EventSystems.IDragHandler)h).OnDrag(pe); h.OnScroll(pe); }
        yield return W(1.5f); Shot("5_fim"); yield return W(1);
        T("TELA " + LabWarpAddon.Instance.LastResult + " " + Sum(nm, s0) + " esperado=3750 velocidades=" + (r0 == Rates()));
        // por ultimo: outros planetas no mapa (muda a orbita da nave)
        var mp = (MonoBehaviour)scr.GetType().GetField("map", fl).GetValue(scr); var ov = FlightGlobals.ActiveVessel; var od = ov.orbitDriver.referenceBody;
        foreach (var bn in new[] { "Duna", "Minmus", "Jool", "Sun", "Kerbin" })
        {
            var bd = FlightGlobals.Bodies.First(x => x.bodyName == bn); mp.enabled = false; ov.orbitDriver.orbit.referenceBody = bd; mp.GetType().GetMethod("Show").Invoke(mp, new object[] { ov });
            mp.GetType().GetField("dist", fl).SetValue(mp, (float)bd.Radius * ScaledSpace.InverseScaleFactor * 4.5f); mp.enabled = true; float q0 = Time.realtimeSinceStartup; yield return null; T("MAPA " + bn + " quadro=" + (Time.realtimeSinceStartup - q0).ToString("F2") + "s"); yield return null;
            var rtx = (RenderTexture)mp.GetType().GetField("tex", fl).GetValue(mp); var was = RenderTexture.active; RenderTexture.active = rtx; var tx = new Texture2D(rtx.width, rtx.height, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, rtx.width, rtx.height), 0, 0); tx.Apply(); RenderTexture.active = was;
            File.WriteAllBytes(dir + "/mapa_" + bn + ".png", tx.EncodeToPNG()); ov.orbitDriver.orbit.referenceBody = od;
        }
        LabWarpAddon.Instance.StopOrClose(); yield return W(1); T("lock=" + InputLockManager.GetControlLock("LabWarpScreen") + " telas=" + FindObjectsOfType<MonoBehaviour>().Count(x => x.GetType().Name == "LabScreen"));
    }
    static string Rates() { return string.Join(",", TimeWarp.fetch.warpRates.Select(x => x.ToString()).ToArray()); }
    static string Sum(string n, float s0) { var i = Lab(n); return "total=" + (ResearchAndDevelopment.Instance.Science - s0 + i.stored + i.data * 5).ToString("F1") + " | " + S(i); }
    static double minEC; static int shade, samples; static bool watch;
    static double[] Energy() { double a, m; FlightGlobals.ActiveVessel.GetConnectedResourceTotals(PartResourceLibrary.ElectricityHashcode, out a, out m); return new[] { a, m }; }
    static string EC() { var e = Energy(); return "EC=" + e[0].ToString("F0") + "/" + e[1].ToString("F0") + " paineis=" + string.Join(",", FlightGlobals.ActiveVessel.FindPartModulesImplementing<ModuleDeployableSolarPanel>().Select(x => x.deployState + ":" + x.flowRate.ToString("F1")).ToArray()); }
    static void Watch() { var e = Energy(); samples++; minEC = Math.Min(minEC, e[0] / e[1]); if (!FlightGlobals.ActiveVessel.directSunlight) shade++; }
    void LateUpdate() { if (watch) Watch(); }
    // As primeiras "stack" pecas depois do laboratorio vao empilhadas; o resto e preso na lateral, no angulo dado
    static void SpawnReal(string name, double alt, string[] parts, float[] angle, int stack)
    {
        var g = HighLogic.CurrentGame; var body = Planetarium.fetch.Home; double ut = Planetarium.GetUniversalTime();
        var crew = new ProtoCrewMember[2];
        for (int n = 0; n < 2; n++) { crew[n] = g.CrewRoster.GetNewKerbal(ProtoCrewMember.KerbalType.Crew); KerbalRoster.SetExperienceTrait(crew[n], "Scientist"); crew[n].experienceLevel = 2; crew[n].rosterStatus = ProtoCrewMember.RosterStatus.Assigned; }
        var nodes = new ConfigNode[parts.Length]; var pos = new Vector3[parts.Length];
        for (int n = 0; n < parts.Length; n++)
        {
            var info = PartLoader.getPartInfoByName(parts[n]); if (info == null) throw new Exception("peca nao existe: " + parts[n]);
            var pf = info.partPrefab; var rot = Quaternion.identity; int parent = n > 0 && n <= stack ? n - 1 : 0;
            var pn = ProtoVessel.CreatePartNode(parts[n], ShipConstruction.GetUniqueFlightID(g.flightState), n == 0 ? crew : new ProtoCrewMember[0]);
            pn.RemoveValues("attN");
            if (n < stack) pn.AddValue("attN", "top, " + (n + 1));
            if (n > 0 && n <= stack)
            {
                pn.AddValue("attN", "bottom, " + parent);
                pos[n] = pos[parent] + PartLoader.getPartInfoByName(parts[parent]).partPrefab.FindAttachNode("top").position - pf.FindAttachNode("bottom").position;
            }
            if (n > stack)
            {
                var side = Quaternion.AngleAxis(angle[n], Vector3.up) * Vector3.right; var s = pf.srfAttachNode;
                rot = Quaternion.FromToRotation(s.orientation, -side); pos[n] = side * 1.25f - rot * s.position;
                pn.SetValue("srfN", "srfAttach, 0", true);
            }
            pn.SetValue("parent", parent.ToString(), true); pn.SetValue("position", KSPUtil.WriteVector(pos[n]), true); pn.SetValue("rotation", KSPUtil.WriteQuaternion(rot), true);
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
