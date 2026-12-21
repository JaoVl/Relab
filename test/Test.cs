using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using LabRelay;
[KSPAddon(KSPAddon.Startup.MainMenu, true)]
public class LabRelayTest : MonoBehaviour
{
    static string dir;
    static void T(string s) { Debug.Log("[LWTEST] " + s); }
    void Start() { DontDestroyOnLoad(this); dir = KSPUtil.ApplicationRootPath + "LabRelayTeste"; Directory.CreateDirectory(dir); StartCoroutine(Guard()); }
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
        LabRelayAddon.Instance.Begin(i, g);
        yield return W(7); Shot(n + "_" + g + "_warp" + HighLogic.LoadedScene);
        float to = Time.realtimeSinceStartup + 420; float mx = 0;
        while (LabRelayAddon.Instance.Busy && Time.realtimeSinceStartup < to) { mx = Math.Max(mx, TimeWarp.CurrentRate); yield return null; }
        T("RESULT " + g + " " + S(Lab(n)) + " erroUT=" + (Planetarium.GetUniversalTime() - end).ToString("F0") + "s real=" + (Time.realtimeSinceStartup - r0).ToString("F0") + "s res=" + LabRelayAddon.Instance.LastResult + " ocupado=" + LabRelayAddon.Instance.Busy + " warpMax=" + mx);
        if (LabRelayAddon.Instance.Busy) LabRelayAddon.Instance.StopWarp();
    }
    IEnumerator Go()
    {
        yield return W(4); Shot("00_menu"); yield return W(0.5f);
        foreach (var x in FindObjectsOfType<TMPro.TMP_Text>()) if (x.isActiveAndEnabled) T("FONTE \"" + x.text.Replace("\n", " ") + "\" " + x.font.name + " mat=" + x.fontSharedMaterial.name + " shader=" + x.fontSharedMaterial.shader.name + " cor=" + x.color + " face=" + x.fontSharedMaterial.GetColor("_FaceColor") + " tam=" + x.fontSize);
        HighLogic.SaveFolder = "LabRelayTeste";
        var gp = GameParameters.GetDefaultParameters(Game.Modes.SCIENCE_SANDBOX, GameParameters.Preset.Easy);
        var game = GamePersistence.CreateNewGame("LabRelayTeste", Game.Modes.SCIENCE_SANDBOX, gp, "Squad/Flags/default", GameScenes.SPACECENTER, EditorFacility.VAB);
        HighLogic.CurrentGame = game; GamePersistence.SaveGame(game, "persistent", "LabRelayTeste", SaveMode.OVERWRITE); game.Start();
        while (HighLogic.LoadedScene != GameScenes.SPACECENTER) yield return null;
        yield return W(8);
        string nm = "Nave Gigantor"; var full = new[] { "Large.Crewed.Lab", "probeCoreOcto2.v2", "batteryBank", "largeSolarPanel", "largeSolarPanel", "mediumDishAntenna", "SurfAntenna" }; var ang = new float[] { 0, 0, 0, 0, 180, 90, 270 }; HighLogic.CurrentGame.Parameters.Difficulty.EnableCommNet = true;
        SpawnReal(nm, 400000, full, ang, 2, 0.5, "Mun"); SpawnReal("Estacao Longe", 900000, full, ang, 2, 2.9); var mo = FlightGlobals.Bodies.First(x => x.bodyName == "Mun").orbit; double ma = (mo.LAN + mo.argumentOfPeriapsis) * Math.PI / 180 + mo.TrueAnomalyAtUT(Planetarium.GetUniversalTime());
        T("MUN angulo=" + ma.ToString("F2")); SpawnReal("Lab Baixo 71 km", 71000, full, ang, 2, ma + Math.PI);
        for (int k = 0; k < 3; k++) SpawnReal("Geo " + (k + 1), 2863334, new[] { "probeCoreOcto2.v2", "batteryBank", "RelayAntenna5", "largeSolarPanel" }, new float[] { 0, 0, 90, 0 }, 1, ma + 0.9 + k * 2 * Math.PI / 3);
        yield return W(2); LabRelayAddon.Instance.Open(); yield return W(1); Call("Tab", 1); yield return W(1); Shot("0_centro_relay"); yield return W(0.5f); Call("Tab", 0); LabRelayAddon.Instance.StopOrClose();
        GamePersistence.SaveGame("persistent", "LabRelayTeste", SaveMode.OVERWRITE);
        FlightDriver.StartAndFocusVessel("persistent", HighLogic.CurrentGame.Updated().flightState.protoVessels.FindIndex(x => x.vesselName == nm));
        yield return W(1);
        while (HighLogic.LoadedScene != GameScenes.FLIGHT || !FlightGlobals.ready || FlightGlobals.ActiveVessel == null) yield return null;
        yield return W(4); Refill(nm);
        // ---- Relay ----
        var ship = FlightGlobals.ActiveVessel; var box = ship.FindPartModulesImplementing<ModuleScienceContainer>().First();
        foreach (var id in new[] { "mysteryGoo@MunInSpaceLow", "crewReport@KerbinInSpaceHigh", "temperatureScan@MinmusSrfLandedFlats", "evaReport@MunSrfLandedHighlands", "surfaceSample@DunaSrfLandedLowlands" }) box.AddData(new ScienceData(id.StartsWith("surf") ? 30 : 12, 1, 0, id, "teste " + id, false, 0));
        LabRelayAddon.Instance.Open(); Call("Tab", 1); yield return W(1.5f); Shot("1_relay"); yield return W(0.4f);
        var pg = F(Scr(), "relay"); M(pg, "Choose", true); yield return W(1); Shot("2_destinos"); yield return W(0.4f);
        var far = V("Lab Baixo 71 km"); M(pg, "Aim", far); yield return W(2.5f); Shot("3_previa"); yield return W(0.4f); ((MonoBehaviour)F(Scr(), "sizeIcon")).GetComponentInParent<UnityEngine.UI.Button>().onClick.Invoke(); yield return W(0.5f); Shot("3b_cheia"); yield return W(0.4f); ((MonoBehaviour)F(Scr(), "sizeIcon")).GetComponentInParent<UnityEngine.UI.Button>().onClick.Invoke();
        var rt = F(pg, "route"); T("ROTA " + (rt == null ? "nenhuma" : F(rt, "signal") + " fraco=" + F(rt, "weakest") + " bonus=" + rt.GetType().GetProperty("Bonus").GetValue(rt, null) + " " + string.Join(" > ", ((System.Collections.IEnumerable)F(rt, "stops")).Cast<object>().Select(x => (string)x.GetType().GetProperty("Name").GetValue(x, null)).ToArray())));
        T("REDE " + CommNet.CommNetScenario.CommNetEnabled);
        foreach (var sp in ship.FindPartModulesImplementing<ModuleDeployableSolarPanel>()) { sp.isEnabled = false; sp.enabled = false; }
        double b0 = Energy()[0]; yield return W(2); T("GASTO sem enviar em 2s: " + (b0 - Energy()[0]).ToString("F1"));
        int here = box.GetScienceCount(), there = Count(far); double e0 = Energy()[0]; M(pg, "Send"); var jb = LabRelayAddon.Instance.Relay; float t0 = Time.realtimeSinceStartup;
        for (int n = 0; n < 4; n++) { yield return W(1.1f); Shot("4_envio" + n); T("ENVIO " + jb.Phase + " " + jb.Progress.ToString("F2") + " vel=" + jb.Speed.ToString("F2") + " EC=" + Energy()[0].ToString("F0")); }
        foreach (var sp in ship.FindPartModulesImplementing<ModuleDeployableSolarPanel>()) { sp.isEnabled = true; sp.enabled = true; }
        for (float w = 0; w < 45 && jb.Running; w += Time.unscaledDeltaTime) yield return null;
        yield return W(1.2f); Shot("5_enviado"); yield return W(0.4f);
        T("RELAY " + jb.Result + " feitos=" + jb.Done + " aqui " + here + "->" + box.GetScienceCount() + " la " + there + "->" + Count(far) + " s=" + (Time.realtimeSinceStartup - t0).ToString("F1") + " EC " + e0.ToString("F0") + "->" + Energy()[0].ToString("F0"));
        // parar no meio nao perde; warp pausa; sem bateria espera
        box.AddData(new ScienceData(60, 1, 0, "surfaceSample@MunSrfLandedPoles", "teste", false, 0)); M(pg, "Aim", V("Estacao Longe")); yield return W(2.5f); Shot("6_mun"); yield return W(0.4f); M(pg, "Send"); jb = LabRelayAddon.Instance.Relay; yield return W(1.5f); Shot("7_mun_envio"); yield return W(0.3f);
        TimeWarp.SetRate(2, true); yield return W(0.6f); double q = jb.Sent; yield return W(0.6f); T("WARP " + jb.Phase + " parado=" + (jb.Sent == q)); TimeWarp.SetRate(0, true); yield return W(0.5f);
        ship.rootPart.RequestResource(PartResourceLibrary.ElectricityHashcode, 1e6); foreach (var pt in ship.parts) foreach (var rs in pt.Resources) if (rs.resourceName == "ElectricCharge") { rs.amount = 0; rs.flowState = false; } yield return W(0.5f); T("BATERIA " + jb.Phase + " " + jb.Running);
        foreach (var pt in ship.parts) foreach (var rs in pt.Resources) if (rs.resourceName == "ElectricCharge") { rs.flowState = true; rs.amount = rs.maxAmount; } yield return W(0.4f);
        LabRelayAddon.Instance.StopRelay(); T("PARAR " + jb.Result + " prog=" + jb.Progress.ToString("F2") + " aqui=" + box.GetScienceCount() + " mun=" + Count(V("Estacao Longe")));
        // ---- Lab ----
        Refill(nm); string r0 = Rates(); float s0 = ResearchAndDevelopment.Instance.Science; Call("Tab", 0); yield return W(1.2f); Shot("8_lab"); yield return W(0.4f);
        for (float w = 0; w < 15 && !Lab(nm).Reachable(Goal.Smart); w += Time.unscaledDeltaTime) yield return null;
        var ball = ((GameObject)F(((System.Collections.IList)F(F(F(Scr(), "lab"), "map"), "globes"))[0], "go")).transform; float y = ball.eulerAngles.y, big = 0, sum = 0, low = 0; int nf = 0; TimeWarp.SetRate(3, true);
        for (float w = 0; w < 2; w += Time.unscaledDeltaTime) { yield return null; float dy = Mathf.DeltaAngle(y, ball.eulerAngles.y); low += dy; y = ball.eulerAngles.y; } T("GIRO 50x " + low.ToString("F2") + " graus"); TimeWarp.SetRate(0, true); yield return W(1);
        y = ball.eulerAngles.y; LabRelayAddon.Instance.Begin(Lab(nm), Goal.Smart); int wrong = 0, jump = 0; float dt = 1, dt0 = 1; string odd = "";
        for (float w = 0; w < 14; w += Time.unscaledDeltaTime) { yield return null; float dy = Mathf.DeltaAngle(y, ball.eulerAngles.y); y = ball.eulerAngles.y; sum += dy; nf++; dt = dt0; dt0 = Time.unscaledDeltaTime; if (nf < 3) continue; float ve = Mathf.Abs(dy) / Mathf.Max(0.001f, dt); if (ve > 66 || dy * low < -0.01f) { jump++; odd += " " + nf + ":" + dy.ToString("F2") + "/" + (dt * 1000).ToString("F0") + "ms"; } if (dy * low < -0.01f) wrong++; big = Mathf.Max(big, ve); if (nf % 200 == 60 && nf < 700) Shot("9_warp" + nf / 200); }
        T("GIRO warp total=" + sum.ToString("F0") + " maior=" + big.ToString("F0") + " graus/s para tras=" + wrong + " quadros=" + nf + " saltos=" + jump + odd);
        for (float w = 0; w < 90 && LabRelayAddon.Instance.Busy; w += Time.unscaledDeltaTime) yield return null;
        T("TELA " + LabRelayAddon.Instance.LastResult + " " + Sum(nm, s0) + " esperado=3750 velocidades=" + (r0 == Rates()));
        var lp = F(Scr(), "lab"); for (int k = 0; k < 5 && ((LabInfo)F(lp, "lab")).vessel != V("Lab Baixo 71 km"); k++) { M(lp, "Step", 1); yield return null; }
        yield return W(0.5f); TimeWarp.SetRate(6, true); for (int k = 0; k < 4; k++) { yield return W(0.8f); Shot("a_giro" + k); } TimeWarp.SetRate(0, true); yield return W(3);
        LabRelayAddon.Instance.StopOrClose(); yield return W(1); T("lock=" + InputLockManager.GetControlLock("LabRelayScreen") + " telas=" + FindObjectsOfType<MonoBehaviour>().Count(x => x.GetType().Name == "LabScreen"));
    }
    const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
    static object Scr() { return FindObjectsOfType<MonoBehaviour>().First(x => x.GetType().Name == "LabScreen"); }
    static object F(object o, string n) { return o.GetType().GetField(n, Any).GetValue(o); }
    static void M(object o, string n, params object[] a) { o.GetType().GetMethod(n, Any).Invoke(o, a); }
    static void Call(string n, params object[] a) { M(Scr(), n, a); }
    static Vessel V(string n) { return FlightGlobals.Vessels.First(x => x.vesselName == n); }
    static int Count(Vessel v) { return v.loaded ? v.FindPartModulesImplementing<ModuleScienceContainer>().Sum(m => m.GetScienceCount()) : v.protoVessel.protoPartSnapshots.SelectMany(p => p.modules).Where(m => m.moduleName == "ModuleScienceContainer").Sum(m => m.moduleValues.GetNodes("ScienceData").Length); }
    static string Rates() { return string.Join(",", TimeWarp.fetch.warpRates.Select(x => x.ToString()).ToArray()); }
    static string Sum(string n, float s0) { var i = Lab(n); return "total=" + (ResearchAndDevelopment.Instance.Science - s0 + i.stored + i.data * 5).ToString("F1") + " | " + S(i); }
    static double minEC; static int shade, samples; static bool watch;
    static double[] Energy() { double a, m; FlightGlobals.ActiveVessel.GetConnectedResourceTotals(PartResourceLibrary.ElectricityHashcode, out a, out m); return new[] { a, m }; }
    static string EC() { var e = Energy(); return "EC=" + e[0].ToString("F0") + "/" + e[1].ToString("F0") + " paineis=" + string.Join(",", FlightGlobals.ActiveVessel.FindPartModulesImplementing<ModuleDeployableSolarPanel>().Select(x => x.deployState + ":" + x.flowRate.ToString("F1")).ToArray()); }
    static void Watch() { var e = Energy(); samples++; minEC = Math.Min(minEC, e[0] / e[1]); if (!FlightGlobals.ActiveVessel.directSunlight) shade++; }
    void LateUpdate() { if (watch) Watch(); }
    // As primeiras "stack" pecas depois do laboratorio vao empilhadas; o resto e preso na lateral, no angulo dado
    static void SpawnReal(string name, double alt, string[] parts, float[] angle, int stack, double phase = 0, string where = "Kerbin")
    {
        var g = HighLogic.CurrentGame; var body = FlightGlobals.Bodies.First(x => x.bodyName == where); double ut = Planetarium.GetUniversalTime();
        bool man = PartLoader.getPartInfoByName(parts[0]).partPrefab.CrewCapacity > 1; var crew = new ProtoCrewMember[man ? 2 : 0];
        for (int n = 0; n < crew.Length; n++) { crew[n] = g.CrewRoster.GetNewKerbal(ProtoCrewMember.KerbalType.Crew); KerbalRoster.SetExperienceTrait(crew[n], "Scientist"); crew[n].experienceLevel = 2; crew[n].rosterStatus = ProtoCrewMember.RosterStatus.Assigned; }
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
        g.AddVessel(ProtoVessel.CreateVesselNode(name, VesselType.Station, new Orbit(0, 0, body.Radius + alt, 0, 0, phase, ut, body), 0, nodes));
    }
}
