using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using Relab;
[KSPAddon(KSPAddon.Startup.MainMenu, true)]
public class RelabTest : MonoBehaviour
{
    static string dir;
    static void T(string s) { Debug.Log("[LWTEST] " + s); }
    void Start() { DontDestroyOnLoad(this); dir = KSPUtil.ApplicationRootPath + "RelabTeste"; Directory.CreateDirectory(dir); StartCoroutine(Guard()); }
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
        RelabAddon.Instance.Begin(i, g);
        yield return W(7); Shot(n + "_" + g + "_warp" + HighLogic.LoadedScene);
        float to = Time.realtimeSinceStartup + 420; float mx = 0;
        while (RelabAddon.Instance.Busy && Time.realtimeSinceStartup < to) { mx = Math.Max(mx, TimeWarp.CurrentRate); yield return null; }
        T("RESULT " + g + " " + S(Lab(n)) + " erroUT=" + (Planetarium.GetUniversalTime() - end).ToString("F0") + "s real=" + (Time.realtimeSinceStartup - r0).ToString("F0") + "s res=" + RelabAddon.Instance.LastResult + " ocupado=" + RelabAddon.Instance.Busy + " warpMax=" + mx);
        if (RelabAddon.Instance.Busy) RelabAddon.Instance.StopWarp();
    }
    readonly System.Collections.Generic.List<int> shots = new System.Collections.Generic.List<int>();
    // warp do jogo muito rapido: a pesquisa acompanha?
    IEnumerator Fast(string nm, Vessel ship)
    {
            RelabAddon.Instance.StopOrClose(); for (float w = 0; w < 15 && !Lab(nm).Reachable(Goal.Smart); w += Time.unscaledDeltaTime) yield return null;
            var tw = TimeWarp.fetch; var oldR = (float[])tw.warpRates.Clone(); var mb = ship.mainBody; var oldL = (float[])mb.timeWarpAltitudeLimits.Clone(); for (int k = 0; k < oldL.Length; k++) mb.timeWarpAltitudeLimits[k] = 0;
            foreach (var rate in new[] { 100000f, 1000000f, 5000000f, 20000000f })
            {
                Refill(nm); var mc = Lab(nm).conv; var ml = mc.part.FindModuleImplementing<ModuleScienceLab>(); yield return W(0.5f); var i0 = Lab(nm); double u0 = Planetarium.GetUniversalTime(), k0 = i0.k, a0 = ml.dataStored;
                for (int k = 0; k < tw.warpRates.Length; k++) tw.warpRates[k] = Math.Min(oldR[k], rate); tw.warpRates[tw.warpRates.Length - 1] = rate; TimeWarp.SetRate(tw.warpRates.Length - 1, true); double lim = Math.Min(2.5, 6e6 / rate);
                for (float w = 0; w < lim; w += Time.unscaledDeltaTime) yield return null; float cur = TimeWarp.CurrentRate; double seen = ml.dataStored; TimeWarp.SetRate(0, true); yield return W(0.1f); double u1 = Planetarium.GetUniversalTime(), at0 = ml.dataStored; yield return W(4);
                double want = Math.Max(a0 * Math.Exp(-k0 * (u1 - u0)), a0 - ml.dataStorage); double top = a0 - ((ModuleScienceConverter)mc).scienceCap / ((ModuleScienceConverter)mc).scienceMultiplier;
                T("WARPJOGO " + rate + "x real=" + cur + " passou=" + ((u1 - u0) / 21600).ToString("F1") + " dias dados " + a0 + " -> " + at0.ToString("F2") + " e 4s depois " + ml.dataStored.ToString("F2") + " esperado=" + Math.Max(want, top).ToString("F2") + " cheio em=" + top.ToString("F1") + " bateria=" + (Energy()[0] / Energy()[1]).ToString("F2"));
            }
            tw.warpRates = oldR; mb.timeWarpAltitudeLimits = oldL; Refill(nm); yield return W(1);
    }
    IEnumerator Go()
    {
        yield return W(4); Shot("00_menu"); yield return W(0.5f);
        foreach (var x in FindObjectsOfType<TMPro.TMP_Text>()) if (x.isActiveAndEnabled) T("FONTE \"" + x.text.Replace("\n", " ") + "\" " + x.font.name + " mat=" + x.fontSharedMaterial.name + " shader=" + x.fontSharedMaterial.shader.name + " cor=" + x.color + " face=" + x.fontSharedMaterial.GetColor("_FaceColor") + " tam=" + x.fontSize);
        try { M(FindObjectOfType<KSPAssets.KSPedia.KSPediaSpawner>(), "ShowKSPedia", ""); } catch (System.Exception x) { T("abrir manual sem botao: " + x.GetType().Name); } yield return W(6); Shot("m0_manual"); yield return W(0.4f);
        { var kp = KSPAssets.KSPedia.KSPediaController.Instance; T("MANUAL " + (kp != null)); foreach (var x in new[] { "RelabRelay", "RelabLab" }) { T("MANUAL " + x + " " + kp.ShowScreen(x)); yield return W(1.5f); Shot("m_" + x); yield return W(0.4f); } try { KSPAssets.KSPedia.KSPediaSpawner.Hide(); } catch (System.Exception) { Destroy(kp.gameObject); } yield return W(1); }
        HighLogic.SaveFolder = "RelabTeste";
        var gp = GameParameters.GetDefaultParameters(Game.Modes.SCIENCE_SANDBOX, GameParameters.Preset.Easy);
        var game = GamePersistence.CreateNewGame("RelabTeste", Game.Modes.SCIENCE_SANDBOX, gp, "Squad/Flags/default", GameScenes.SPACECENTER, EditorFacility.VAB);
        HighLogic.CurrentGame = game; GamePersistence.SaveGame(game, "persistent", "RelabTeste", SaveMode.OVERWRITE); game.Start();
        while (HighLogic.LoadedScene != GameScenes.SPACECENTER) yield return null;
        yield return W(8);
        string nm = "Nave Gigantor"; var full = new[] { "Large.Crewed.Lab", "probeCoreOcto2.v2", "batteryBank", "largeSolarPanel", "largeSolarPanel", "mediumDishAntenna", "SurfAntenna" }; var ang = new float[] { 0, 0, 0, 0, 180, 90, 270 }; HighLogic.CurrentGame.Parameters.Difficulty.EnableCommNet = true;
        SpawnReal(nm, 400000, full, ang, 2, 0.5, "Mun"); SpawnReal("Estacao Longe", 900000, full, ang, 2, 2.9); var mo = FlightGlobals.Bodies.First(x => x.bodyName == "Mun").orbit; double ma = (mo.LAN + mo.argumentOfPeriapsis) * Math.PI / 180 + mo.TrueAnomalyAtUT(Planetarium.GetUniversalTime());
        T("MUN angulo=" + ma.ToString("F2")); SpawnReal("Lab Baixo 71 km", 71000, full, ang, 2, ma + Math.PI);
        for (int k = 0; k < 3; k++) SpawnReal("Geo " + (k + 1), 2863334, new[] { "probeCoreOcto2.v2", "batteryBank", "RelayAntenna5", "largeSolarPanel" }, new float[] { 0, 0, 90, 0 }, 1, ma + 0.9 + k * 2 * Math.PI / 3);
        SpawnReal("Destroco Velho", 800000, new[] { "batteryBank" }, new float[] { 0 }, 1, 1); FlightGlobals.Vessels.First(x => x.vesselName == "Destroco Velho").vesselType = VesselType.Debris;
        foreach (var x in FlightGlobals.Vessels) if (x.vesselName.StartsWith("Geo")) x.vesselType = VesselType.Relay;
        SpawnReal("Nave Duna", 300000, full, ang, 2, 0.3, "Duna"); foreach (var o in new[] { "Duna" }) for (int k = 0; k < 2; k++) { SpawnReal("Forte " + o + " " + (k + 1), 5000000 - (o == "Duna" ? 2500000 : 0), new[] { "probeCoreOcto2.v2", "batteryBank", "RelayAntenna100", "largeSolarPanel" }, new float[] { 0, 0, 90, 0 }, 1, 1 + k * Math.PI, o); FlightGlobals.Vessels.Last().vesselType = VesselType.Relay; }
        yield return W(1); GamePersistence.SaveGame("persistent", "RelabTeste", SaveMode.OVERWRITE); HighLogic.CurrentGame = GamePersistence.LoadGame("persistent", "RelabTeste", true, false); HighLogic.CurrentGame.Start(); yield return W(1);
        while (HighLogic.LoadedScene != GameScenes.SPACECENTER || RelabAddon.Instance == null) yield return null; yield return W(6);
        RelabAddon.Instance.Open(); yield return W(1); Call("Tab", 1); yield return W(1); Shot("0_centro_relay"); yield return W(0.5f);
        {
            var a = V("Estacao Longe"); var b = V("Lab Baixo 71 km"); var mod = a.protoVessel.protoPartSnapshots.SelectMany(p => p.modules).First(m => m.moduleName == "ModuleScienceContainer");
            foreach (var id in new[] { "mysteryGoo@MunInSpaceLow", "evaReport@MunSrfLandedHighlands", "surfaceSample@DunaSrfLandedLowlands" }) new ScienceData(20, 1, 0, id, "teste " + id, false, 0).Save(mod.moduleValues.AddNode("ScienceData"));
            var rp = F(Scr(), "relay"); M(rp, "Open", 2); yield return W(1); Shot("s0_quem"); yield return W(0.4f); M(rp, "From", a); yield return W(0.5f); M(rp, "Aim", b); yield return W(2.5f); Shot("s1_previa"); yield return W(0.4f);
            int a0 = Count(a), b1 = Count(b); System.Func<Vessel, double> ec = v => v.protoVessel.protoPartSnapshots.SelectMany(p => p.resources).Where(r => r.resourceName == "ElectricCharge").Sum(r => r.amount); double c0 = ec(a);
            M(rp, "Send"); var sj = RelabAddon.Instance.Relay; yield return W(1.5f); Shot("s2_envio"); yield return W(0.6f); Shot("s2b_envio"); for (float w = 0; w < 40 && sj != null && sj.Running; w += Time.unscaledDeltaTime) yield return null; yield return W(0.5f); Shot("s3_fim"); yield return W(0.4f);
            GamePersistence.SaveGame("persistent", "RelabTeste", SaveMode.OVERWRITE); var kept = HighLogic.CurrentGame.flightState.protoVessels.First(x => x.vesselName == "Estacao Longe").protoPartSnapshots;
            T("CENTRO carregadas=" + a.loaded + "/" + b.loaded + " " + (sj == null ? "nao enviou" : sj.Result + " " + sj.Phase + " feitos=" + sj.Done) + " aqui " + a0 + "->" + Count(a) + " la " + b1 + "->" + Count(b) + " EC " + c0.ToString("F0") + "->" + ec(a).ToString("F0") + " salvo=" + kept.SelectMany(p => p.resources).Where(r => r.resourceName == "ElectricCharge").Sum(r => r.amount).ToString("F0") + "/" + kept.SelectMany(p => p.modules).Sum(m => m.moduleValues.GetNodes("ScienceData").Length));
        }
        Call("Tab", 0); yield return W(1.5f); Shot("s4_lab"); yield return W(0.4f); RelabAddon.Instance.StopOrClose();
        GamePersistence.SaveGame("persistent", "RelabTeste", SaveMode.OVERWRITE);
        bool speed = System.IO.File.Exists(KSPUtil.ApplicationRootPath + "GameData/RelabTest/veloz.txt"); // so o warp
        bool quick = System.IO.File.Exists(KSPUtil.ApplicationRootPath + "GameData/RelabTest/curto.txt"); // rodada curta: so Relay
        // ---- saindo do KSC: foguete de verdade na plataforma ----
        var craft = KSPUtil.ApplicationRootPath + "Ships/VAB/Two-Stage Lander.craft"; var man = HighLogic.CurrentGame.CrewRoster.DefaultCrewForVessel(ConfigNode.Load(craft));
        if (!speed) {
        FlightDriver.StartWithNewLaunch(craft, "Squad/Flags/default", "LaunchPad", man); yield return W(1);
        while (HighLogic.LoadedScene != GameScenes.FLIGHT || !FlightGlobals.ready || FlightGlobals.ActiveVessel == null) yield return null;
        yield return W(5);
        {
            var pad = FlightGlobals.ActiveVessel; var pod = pad.FindPartModulesImplementing<ModuleScienceContainer>().First();
            foreach (var id in new[] { "mysteryGoo@KerbinSrfLandedLaunchPad", "crewReport@KerbinSrfLandedLaunchPad", "temperatureScan@KerbinSrfLandedLaunchPad" }) pod.AddData(new ScienceData(10, 1, 0, id, "teste", false, 0));
            RelabAddon.Instance.Open(); Call("Tab", 1); yield return W(1.5f); var pp = F(Scr(), "relay"); var to = V("Lab Baixo 71 km"); M(pp, "Aim", to); yield return W(2.5f); Shot("k1_previa"); yield return W(0.4f);
            var kr = F(pp, "route"); T("KSC rota " + (kr == null ? "nenhuma" : string.Join(" > ", ((System.Collections.IEnumerable)F(kr, "stops")).Cast<object>().Select(x => (string)x.GetType().GetProperty("Name").GetValue(x, null)).ToArray())));
            M(pp, "Send"); var kj = RelabAddon.Instance.Relay; yield return W(1.6f); Shot("k2_envio"); yield return W(0.5f); Shot("k3_envio"); yield return W(0.5f); Shot("k4_envio"); for (float w = 0; w < 40 && kj != null && kj.Running; w += Time.unscaledDeltaTime) yield return null;
            T("KSC " + (kj == null ? "nao enviou" : kj.Result + " feitos=" + kj.Done) + " aqui=" + pod.GetScienceCount() + " la=" + Count(to)); RelabAddon.Instance.StopOrClose();
        }
        }
        GamePersistence.SaveGame("persistent", "RelabTeste", SaveMode.OVERWRITE);
        FlightDriver.StartAndFocusVessel("persistent", HighLogic.CurrentGame.Updated().flightState.protoVessels.FindIndex(x => x.vesselName == nm));
        yield return W(1);
        while (HighLogic.LoadedScene != GameScenes.FLIGHT || !FlightGlobals.ready || FlightGlobals.ActiveVessel == null) yield return null;
        yield return W(4); Refill(nm);
        // ---- Relay ----
        var ship = FlightGlobals.ActiveVessel; if (speed) { var fast = Fast(nm, ship); while (fast.MoveNext()) yield return fast.Current; T("FIM"); yield return new WaitForSecondsRealtime(1); Application.Quit(); yield break; } var box = ship.FindPartModulesImplementing<ModuleScienceContainer>().First();
        foreach (var id in new[] { "mysteryGoo@MunInSpaceLow", "crewReport@KerbinInSpaceHigh", "temperatureScan@MinmusSrfLandedFlats", "evaReport@MunSrfLandedHighlands", "surfaceSample@DunaSrfLandedLowlands" }) box.AddData(new ScienceData(id.StartsWith("surf") ? 30 : 12, 1, 0, id, "teste " + id, false, 0));
        RelabAddon.Instance.Open(); Call("Tab", 1); yield return W(1.5f); Shot("1_relay"); yield return W(0.4f);
        var pg = F(Scr(), "relay"); M(pg, "Choose", true); yield return W(1); Shot("2_destinos"); T("LISTA " + string.Join(", ", ((System.Collections.IEnumerable)F(pg, "spots")).Cast<object>().Select(x => ((Vessel)F(x, "v")).vesselName).ToArray())); yield return W(0.4f);
        var far = V("Lab Baixo 71 km"); M(pg, "Aim", far); yield return W(2.5f); Shot("3_previa"); yield return W(0.4f); ((MonoBehaviour)F(Scr(), "sizeIcon")).GetComponentInParent<UnityEngine.UI.Button>().onClick.Invoke(); yield return W(0.5f); Shot("3b_cheia"); yield return W(0.4f); ((MonoBehaviour)F(Scr(), "sizeIcon")).GetComponentInParent<UnityEngine.UI.Button>().onClick.Invoke();
        {
            var mp = F(pg, "map"); var bf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic; var fp = mp.GetType().GetField("pitch", bf); var old = fp.GetValue(mp); mp.GetType().GetField("gliding", bf).SetValue(mp, false);
            foreach (var x in new[] { 88f, -88f, 0f }) { fp.SetValue(mp, x); yield return W(0.3f); Shot("t_angulo" + x); yield return W(0.4f); } fp.SetValue(mp, old);
        }
        var rt = F(pg, "route"); T("ROTA " + (rt == null ? "nenhuma" : F(rt, "signal") + " vazao=" + F(rt, "flow") + " total=" + rt.GetType().GetProperty("Flow").GetValue(rt, null) + " caminhos=" + (1 + ((System.Collections.ICollection)F(rt, "also")).Count) + " fraco=" + F(rt, "weakest") + " bonus=" + rt.GetType().GetProperty("Bonus").GetValue(rt, null) + " " + string.Join(" > ", ((System.Collections.IEnumerable)F(rt, "stops")).Cast<object>().Select(x => (string)x.GetType().GetProperty("Name").GetValue(x, null)).ToArray())));
        foreach (var pair in new[] { "Geo 3", "Geo 1", "Geo 3", "Geo 2", "" })
        {
            if (pair != "") { var hot = (System.Collections.IList)F(F(pg, "map"), "hot"); T("CLICAVEIS " + hot.Count); M(pg, "Toggle", V(pair)); } else { ((UnityEngine.UI.Button)F(pg, "auto")).onClick.Invoke(); M(pg, "Toggle", V("Geo 3")); }
            yield return W(1.5f); var rr = F(pg, "route"); T("ESCOLHA " + pair + " -> " + (rr == null ? "nenhuma" : string.Join(" + ", ((System.Collections.IEnumerable)rr.GetType().GetProperty("All").GetValue(rr, null)).Cast<object>().Select(o => string.Join(">", ((System.Collections.IEnumerable)F(o, "stops")).Cast<object>().Select(x => (string)x.GetType().GetProperty("Name").GetValue(x, null)).ToArray())).ToArray()) + " total=" + rr.GetType().GetProperty("Flow").GetValue(rr, null)));
            Shot("3c_escolha_" + pair.Replace(" ", "")); yield return W(0.4f);
        }
        T("REDE " + CommNet.CommNetScenario.CommNetEnabled);
        foreach (var sp in ship.FindPartModulesImplementing<ModuleDeployableSolarPanel>()) { sp.isEnabled = false; sp.enabled = false; }
        double b0 = Energy()[0]; yield return W(2); T("GASTO sem enviar em 2s: " + (b0 - Energy()[0]).ToString("F1"));
        int here = box.GetScienceCount(), there = Count(far); double e0 = Energy()[0]; M(pg, "Send"); var jb = RelabAddon.Instance.Relay; float t0 = Time.realtimeSinceStartup;
        for (int n = 0; n < 4; n++) { yield return W(1.1f); Shot("4_envio" + n); T("ENVIO " + jb.Phase + " " + jb.Progress.ToString("F2") + " vel=" + jb.Speed.ToString("F2") + " EC=" + Energy()[0].ToString("F0")); }
        foreach (var sp in ship.FindPartModulesImplementing<ModuleDeployableSolarPanel>()) { sp.isEnabled = true; sp.enabled = true; }
        for (float w = 0; w < 45 && jb.Running; w += Time.unscaledDeltaTime) yield return null;
        yield return W(1.2f); Shot("5_enviado"); yield return W(0.4f);
        T("SONS " + typeof(RelabAddon).Assembly.GetType("Relab.Sound").GetField("Played").GetValue(null));
        T("RELAY " + jb.Result + " feitos=" + jb.Done + " aqui " + here + "->" + box.GetScienceCount() + " la " + there + "->" + Count(far) + " s=" + (Time.realtimeSinceStartup - t0).ToString("F1") + " EC " + e0.ToString("F0") + "->" + Energy()[0].ToString("F0"));
        {
            box.AddData(new ScienceData(150, 1, 0, "surfaceSample@MunSrfLandedMidlands", "teste", false, 0)); yield return W(1.2f); M(pg, "Send"); jb = RelabAddon.Instance.Relay; yield return W(0.5f); var mp = F(pg, "map"); var snd = typeof(RelabAddon).Assembly.GetType("Relab.Sound").GetField("Played"); var bf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            var fy = mp.GetType().GetField("yaw", bf); var fp = mp.GetType().GetField("pitch", bf); var fd = mp.GetType().GetField("dist", bf); mp.GetType().GetField("touched", bf).SetValue(mp, true); mp.GetType().GetField("gliding", bf).SetValue(mp, false); float d0c = (float)fd.GetValue(mp), worst = 0, back = 0, was = 0; int p0 = (int)snd.GetValue(null), fr0 = 0; float[] fl = (float[])mp.GetType().GetField("flows", bf).GetValue(mp);
            for (float w = 0; w < 9; w += Time.unscaledDeltaTime)
            {
                yield return null; fr0++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); fy.SetValue(mp, (float)fy.GetValue(mp) + 500 * Time.unscaledDeltaTime); fp.SetValue(mp, 60 * Mathf.Sin(w * 3)); fd.SetValue(mp, d0c * (0.55f + 0.45f * Mathf.Cos(w * 2))); if (fl[0] < was) back++; was = fl[0];
                int sh = (int)(w / 1.5f); if (sh < 6 && !shots.Contains(sh)) { shots.Add(sh); Shot("c_camera" + sh); }
            }
            T("CAMERA sons=" + ((int)snd.GetValue(null) - p0) + " em 9 s, voltas=" + fl[0].ToString("F2") + " quadros=" + fr0 + " pior=" + (worst * 1000).ToString("F0") + "ms para tras=" + back);
            for (float w = 0; w < 25 && jb.Running; w += Time.unscaledDeltaTime) yield return null; T("CAMERA envio " + jb.Result);
        }
        // parar no meio nao perde; warp pausa; sem bateria espera
        box.AddData(new ScienceData(60, 1, 0, "surfaceSample@MunSrfLandedPoles", "teste", false, 0)); M(pg, "Aim", V("Estacao Longe")); yield return W(2.5f); Shot("6_mun"); yield return W(0.4f); M(pg, "Send"); jb = RelabAddon.Instance.Relay; yield return W(1.5f); Shot("7_mun_envio"); yield return W(0.3f);
        TimeWarp.SetRate(2, true); yield return W(0.6f); double q = jb.Sent; yield return W(0.6f); T("WARP " + jb.Phase + " parado=" + (jb.Sent == q)); TimeWarp.SetRate(0, true); yield return W(0.5f);
        ship.rootPart.RequestResource(PartResourceLibrary.ElectricityHashcode, 1e6); foreach (var pt in ship.parts) foreach (var rs in pt.Resources) if (rs.resourceName == "ElectricCharge") { rs.amount = 0; rs.flowState = false; } yield return W(4); T("BATERIA " + jb.Result + " | " + jb.Phase + " aqui=" + box.GetScienceCount()); Shot("7b_aviso"); yield return W(0.4f);
        foreach (var pt in ship.parts) foreach (var rs in pt.Resources) if (rs.resourceName == "ElectricCharge") { rs.flowState = true; rs.amount = rs.maxAmount; } yield return W(0.4f);
        yield return W(1); for (float w = 0; w < 12 && F(pg, "route") == null; w += Time.unscaledDeltaTime) yield return null; M(pg, "Send"); jb = RelabAddon.Instance.Relay; yield return W(1); RelabAddon.Instance.StopRelay(); T("PARAR " + jb.Result + " prog=" + jb.Progress.ToString("F2") + " aqui=" + box.GetScienceCount() + " mun=" + Count(V("Estacao Longe")));
        // ---- desempenho: tempo por quadro com a janela fechada, na aba Relay e na aba Lab ----
        int vs = QualitySettings.vSyncCount, fr = Application.targetFrameRate; if (!quick) {
        QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
        for (int turn = 0; turn < 2; turn++) for (int mode = 0; mode < 3; mode++)
        {
            if (mode == 0) RelabAddon.Instance.StopOrClose(); else { RelabAddon.Instance.Open(); Call("Tab", mode == 1 ? 1 : 0); }
            yield return W(1); float s1 = Time.realtimeSinceStartup; int f1 = Time.frameCount; yield return W(2.5f);
            T("QUADRO " + new[] { "fechada", "relay", "lab" }[mode] + " " + ((Time.realtimeSinceStartup - s1) * 1000 / (Time.frameCount - f1)).ToString("F2") + " ms");
        }
        QualitySettings.vSyncCount = vs; Application.targetFrameRate = fr;
        // ---- Lab ----
        {
            var ml = ship.FindPartModuleImplementing<ModuleScienceLab>(); ml.dataStored = 100; ml.ExperimentData.Clear(); ml.ExperimentData.Add("crewReport@MunSrfLandedMidlands"); foreach (var d in box.GetData()) box.DumpData(d); var mun = FlightGlobals.Bodies.First(x => x.bodyName == "Mun");
            foreach (var e in new[] { "mysteryGoo", "temperatureScan", "surfaceSample", "seismicScan" }) { var ex = ResearchAndDevelopment.GetExperiment(e); var sj = ResearchAndDevelopment.GetExperimentSubject(ex, ExperimentSituations.SrfLanded, mun, "Midlands", "Midlands"); box.AddData(new ScienceData(ex.baseValue * ex.dataScale, 1, 0, sj.id, "t", false, 0)); }
            box.AddData(new ScienceData(5, 1, 0, "crewReport@MunSrfLandedMidlands", "t", false, 0));
            RelabAddon.Instance.Open(); Call("Tab", 0); yield return W(1.5f); var it = F(F(F(Scr(), "lab"), "list"), "intake"); var al = ((System.Collections.IEnumerable)F(it, "all")).Cast<object>().ToArray();
            T("VIRAR " + string.Join(", ", al.Select(x => ((ScienceData)F(F(x, "item"), "data")).subjectID + "=" + F(x, "worth") + (((bool)F(x, "studied")) ? " estudado" : "")).ToArray()));
            foreach (var n in new[] { 0, 2, 4 }) M(it, "Toggle", F(F(al[n], "item"), "key")); yield return W(0.5f); Shot("8a_marcar"); yield return W(0.4f); double w0 = (float)F(al[0], "worth") + (float)F(al[2], "worth"); float ds = ml.dataStored; int c0 = box.GetScienceCount();
            ((UnityEngine.UI.Button)F(F(F(Scr(), "lab"), "list"), "process")).onClick.Invoke(); yield return W(0.3f); T("VIRAR dados " + ds.ToString("F1") + "->" + ml.dataStored.ToString("F1") + " esperado +" + w0 + " na nave " + c0 + "->" + box.GetScienceCount() + " no lab " + string.Join(",", ml.ExperimentData.ToArray())); yield return W(1.2f); Shot("8b_virou"); yield return W(0.4f);
            foreach (var d in box.GetData()) box.DumpData(d);
        }
        Refill(nm); string r0 = Rates(); float s0 = ResearchAndDevelopment.Instance.Science; Call("Tab", 0); yield return W(1.2f); Shot("8_lab"); yield return W(0.4f);
        for (float w = 0; w < 15 && !Lab(nm).Reachable(Goal.Smart); w += Time.unscaledDeltaTime) yield return null;
        var ball = ((GameObject)F(((System.Collections.IList)F(F(F(Scr(), "lab"), "map"), "globes"))[0], "go")).transform; float y = ball.eulerAngles.y, big = 0, sum = 0, low = 0; int nf = 0; TimeWarp.SetRate(3, true);
        for (float w = 0; w < 2; w += Time.unscaledDeltaTime) { yield return null; float dy = Mathf.DeltaAngle(y, ball.eulerAngles.y); low += dy; y = ball.eulerAngles.y; } T("GIRO 50x " + low.ToString("F2") + " graus"); TimeWarp.SetRate(0, true); yield return W(1);
        y = ball.eulerAngles.y; RelabAddon.Instance.Begin(Lab(nm), Goal.Smart); int wrong = 0, jump = 0; float dt = 1, dt0 = 1; string odd = "";
        for (float w = 0; w < 14; w += Time.unscaledDeltaTime) { yield return null; float dy = Mathf.DeltaAngle(y, ball.eulerAngles.y); y = ball.eulerAngles.y; sum += dy; nf++; dt = dt0; dt0 = Time.unscaledDeltaTime; if (nf < 3) continue; float ve = Mathf.Abs(dy) / Mathf.Max(0.001f, dt); if (ve > 264 || dy * low < -0.01f) { jump++; odd += " " + nf + ":" + dy.ToString("F2") + "/" + (dt * 1000).ToString("F0") + "ms"; } if (dy * low < -0.01f) wrong++; big = Mathf.Max(big, ve); if (nf % 200 == 60 && nf < 700) Shot("9_warp" + nf / 200); }
        T("GIRO warp total=" + sum.ToString("F0") + " maior=" + big.ToString("F0") + " graus/s para tras=" + wrong + " quadros=" + nf + " saltos=" + jump + odd);
        for (float w = 0; w < 90 && RelabAddon.Instance.Busy; w += Time.unscaledDeltaTime) yield return null;
        T("TELA " + RelabAddon.Instance.LastResult + " " + Sum(nm, s0) + " esperado=3750 velocidades=" + (r0 == Rates()));
        var lp = F(Scr(), "lab"); for (int k = 0; k < 5 && ((LabInfo)F(lp, "lab")).vessel != V("Lab Baixo 71 km"); k++) { M(lp, "Step", 1); yield return null; }
        yield return W(0.5f); TimeWarp.SetRate(6, true); for (int k = 0; k < 4; k++) { yield return W(0.8f); Shot("a_giro" + k); } TimeWarp.SetRate(0, true); yield return W(3);
        RelabAddon.Instance.StopOrClose(); yield return W(1); T("lock=" + InputLockManager.GetControlLock("RelabScreen") + " telas=" + FindObjectsOfType<MonoBehaviour>().Count(x => x.GetType().Name == "LabScreen"));
        } else RelabAddon.Instance.StopOrClose();
        // ---- outro planeta: Duna manda para Kerbin, depois o sinal cai ----
        GamePersistence.SaveGame("persistent", "RelabTeste", SaveMode.OVERWRITE);
        FlightDriver.StartAndFocusVessel("persistent", HighLogic.CurrentGame.Updated().flightState.protoVessels.FindIndex(x => x.vesselName == "Nave Duna")); yield return W(1);
        while (HighLogic.LoadedScene != GameScenes.FLIGHT || !FlightGlobals.ready || FlightGlobals.ActiveVessel == null) yield return null;
        yield return W(5); var du = FlightGlobals.ActiveVessel; var db = du.FindPartModulesImplementing<ModuleScienceContainer>().First(); int d0 = db.GetScienceCount();
        db.AddData(new ScienceData(12, 1, 0, "crewReport@DunaInSpaceLow", "teste", false, 0)); db.AddData(new ScienceData(400, 1, 0, "surfaceSample@DunaSrfLandedPoles", "teste", false, 0));
        RelabAddon.Instance.Open(); Call("Tab", 1); yield return W(2.5f); Shot("d0_duna"); yield return W(0.4f); pg = F(Scr(), "relay"); var home = V("Estacao Longe"); int h0 = Count(home); M(pg, "Aim", home); yield return W(2.5f); Shot("d1_previa"); yield return W(0.4f);
        rt = F(pg, "route"); T("DUNA " + (rt == null ? "sem rota" : F(rt, "signal") + " vazao=" + F(rt, "flow") + " bonus=" + rt.GetType().GetProperty("Bonus").GetValue(rt, null) + " " + string.Join(" > ", ((System.Collections.IEnumerable)F(rt, "stops")).Cast<object>().Select(x => (string)x.GetType().GetProperty("Name").GetValue(x, null)).ToArray())));
        vs = QualitySettings.vSyncCount; fr = Application.targetFrameRate; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; { float s1 = Time.realtimeSinceStartup; int f1 = Time.frameCount; yield return W(2); T("QUADRO duna " + ((Time.realtimeSinceStartup - s1) * 1000 / (Time.frameCount - f1)).ToString("F2") + " ms"); } QualitySettings.vSyncCount = vs; Application.targetFrameRate = fr;
        M(pg, "Send"); jb = RelabAddon.Instance.Relay; yield return W(1.5f); Shot("d2_envio"); for (float w = 0; w < 10 && jb.Done < 1; w += Time.unscaledDeltaTime) yield return null;
        yield return W(1); foreach (var x in FlightGlobals.Vessels.Where(x => x.vesselName.StartsWith("Forte Duna")).ToArray()) x.Die();
        foreach (var l in CommNet.CommNetNetwork.Instance.CommNet.Links.ToArray()) foreach (var nd in new[] { l.a, l.b }) if (nd.isHome) { nd.antennaRelay.power = 0; nd.antennaTransmit.power = 0; }
        for (float w = 0; w < 15 && jb.Running; w += Time.unscaledDeltaTime) yield return null;
        yield return W(1); Shot("d3_queda"); yield return W(0.4f); T("QUEDA " + jb.Result + " | " + jb.Phase + " feitos=" + jb.Done + " aqui=" + (db.GetScienceCount() - d0) + " la=" + (Count(home) - h0)); RelabAddon.Instance.StopOrClose();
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
