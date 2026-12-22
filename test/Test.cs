using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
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
    static object P(object o, string n) { return o.GetType().GetProperty(n).GetValue(o, null); }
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
    // Passa o mouse na linha, marca, desmarca, envia so um e descarta outro
    static int Rows(object rp, string what) { return ((System.Collections.ICollection)rp.GetType().GetProperty(what, Any).GetValue(rp, null)).Count; }
    static string Free(object rp, int skip) { return ((System.Collections.IDictionary)F(rp, "rows")).Keys.Cast<string>().Where(k => !k.StartsWith("enviado")).Skip(skip).First(); }
    static string Word(object rp) { return ((TMPro.TextMeshProUGUI)F(rp, "sendText")).text.Split('\n')[0]; }
    static string Tip(object menu) { return ((TMPro.TextMeshProUGUI)F(menu, "tip")).text; }
    static void Point(object menu, string button, bool on) { var n = on ? "OnPointerEnter" : "OnPointerExit"; M(F(menu, "on" + char.ToUpper(button[0]) + button.Substring(1)), n, new object[] { null }); M(F(menu, button), n, new object[] { null }); }
    IEnumerator Hover(object rp)
    {
        var rows = (System.Collections.IDictionary)F(rp, "rows"); string id = Free(rp, 1); var menu = F(rows[id], "menu");
        T("OPCOES sem nada marcado: marcados=" + Rows(rp, "Marked") + " envia=" + Rows(rp, "Picked") + " botao=" + Word(rp));
        M(menu, "OnPointerEnter", new object[] { null }); yield return W(0.4f); Shot("h1_opcoes"); yield return W(0.4f);
        var only = (UnityEngine.UI.Button)F(menu, "only"); var mark = (UnityEngine.UI.Button)F(menu, "mark"); var drop = (UnityEngine.UI.Button)F(menu, "drop"); T("OPCOES aparecem=" + only.gameObject.activeInHierarchy + "/" + mark.gameObject.activeInHierarchy + "/" + drop.gameObject.activeInHierarchy + " pode=" + only.interactable + " nome sem botao=" + (Tip(menu) == ""));
        Point(menu, "only", true); yield return W(0.3f); Shot("h1b_enviar"); yield return W(0.4f); T("OPCOES nome=" + Tip(menu)); Point(menu, "only", false);
        mark.onClick.Invoke(); yield return W(0.4f); Shot("h2_marcado"); yield return W(0.4f); Point(menu, "mark", true); yield return W(0.2f); T("OPCOES marcados=" + Rows(rp, "Marked") + " envia=" + Rows(rp, "Picked") + " botao=" + Word(rp) + " opcao=" + Tip(menu)); Point(menu, "mark", false);
        mark.onClick.Invoke(); yield return W(0.3f); M(menu, "OnPointerExit", new object[] { null }); yield return W(0.3f); T("OPCOES fora: some=" + !only.gameObject.activeInHierarchy + " marcados=" + Rows(rp, "Marked"));
        M(menu, "OnPointerEnter", new object[] { null }); yield return W(0.3f); only.onClick.Invoke(); yield return W(0.5f); M(F(Scr(), "relay"), "Go"); var j = RelabAddon.Instance.Relay; yield return W(1); Shot("h3_so_este"); T("OPCOES so este: itens=" + (j == null ? -1 : ((System.Collections.ICollection)F(j, "Items")).Count) + " certo=" + (j != null && ((System.Collections.IEnumerable)F(j, "Items")).Cast<object>().All(x => (string)F(x, "key") == id)) + " opcoes durante=" + only.gameObject.activeInHierarchy);
        for (float w = 0; w < 40 && j != null && j.Running; w += Time.unscaledDeltaTime) yield return null; yield return W(0.6f); Shot("h4_depois"); T("OPCOES resultado " + (j == null ? "nada" : j.Result) + " sobram=" + Rows(rp, "Picked"));
        // descartar pede dois cliques
        var ship = (Vessel)F(rp, "ship"); string gone = Free(rp, 0); menu = F(rows[gone], "menu"); drop = (UnityEngine.UI.Button)F(menu, "drop"); int n0 = Count(ship), left = Rows(rp, "Picked");
        M(menu, "OnPointerEnter", new object[] { null }); Point(menu, "drop", true); yield return W(0.3f); drop.onClick.Invoke(); yield return W(0.3f); Shot("h5_descartar"); yield return W(0.4f); T("OPCOES primeiro clique: aviso=" + Tip(menu) + " sobram=" + Rows(rp, "Picked") + " na nave " + n0 + "->" + Count(ship));
        drop.onClick.Invoke(); yield return W(0.5f); Shot("h6_descartado"); yield return W(0.4f); T("OPCOES segundo clique: saiu=" + !rows.Contains(gone) + " sobram " + left + "->" + Rows(rp, "Picked") + " na nave " + n0 + "->" + Count(ship));
    }
    // Numero da ciencia e bateria, quadro a quadro, enquanto o warp trabalha
    IEnumerator Watch(string tag)
    {
        var lp = F(Scr(), "lab"); var sc = F(lp, "scene"); var en = F(lp, "energy"); double was = (double)P(F(sc, "tally"), "Sci"), jump = 0, low = 1, top = 0; int big = 0, n = 0, falls = 0, pics = 0; string line = "", real = "", sent = ""; float mark = 0, pic = 1; var job = F(lp, "job");
        for (float t = 0; RelabAddon.Instance.Busy || t < 2; t += Time.unscaledDeltaTime)
        {
            yield return null; if (Scr() == null) break; double v = (double)P(F(sc, "tally"), "Sci"), d = v - was, max = (double)F(en, "max"); was = v; n++; top = Math.Max(top, max); if (max > 0) low = Math.Min(low, (double)F(en, "amount") / max);
            if (d < -1) falls++; else { double r = d / Math.Max(1f, Time.unscaledDeltaTime * 60); jump = Math.Max(jump, r); if (r > 15) big++; }
            if (t >= mark) { mark += 0.5f; line += v.ToString("F0") + " "; real += ((double)P(job, "Science")).ToString("F0") + "/" + ((double)P(job, "Data")).ToString("F0") + "~" + ((double)P(F(sc, "tally"), "Data")).ToString("F0") + " "; sent += Up() ? (Sent() * 100).ToString("F0") + "%x" + TimeWarp.CurrentRate.ToString("F0") + " " : "- "; }
            if (t >= pic && pics < 30) { pic += 1.5f; Shot("w_" + tag + "_" + (pics++).ToString("00")); }
        }
        T("CONTAGEM " + tag + " quadros=" + n + " maior passo=" + jump.ToString("F1") + " passos>15=" + big + " zeradas=" + falls + " bateria minima=" + (low * 100).ToString("F0") + "% capacidade maxima=" + top.ToString("F0") + " : " + line); T("CONTAGEM real ciencia/dados~dados na tela : " + real); T("CONTAGEM antena : " + sent);
    }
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
    // ---- transmissao de verdade, pela antena do jogo, no tempo dela ----
    static float Sent() { var u = F(F(Scr(), "lab"), "upload"); return (float)u.GetType().GetProperty("Part").GetValue(u, null); }
    static bool Up() { var u = F(F(Scr(), "lab"), "upload"); return (bool)u.GetType().GetProperty("On").GetValue(u, null); }
    static string Spin() { var c = F(F(Scr(), "lab"), "scene"); return "enviado=" + (Sent() * 100).ToString("F1") + "% giro=" + ((float)F(c, "whirl")).ToString("F0") + " graus/s mola=" + ((float)F(c, "slip")).ToString("F1") + " fase=" + F(c, "turn"); }
    static void Power(Vessel v, bool on)
    {
        foreach (var sp in v.FindPartModulesImplementing<ModuleDeployableSolarPanel>()) { sp.isEnabled = on; sp.enabled = on; }
        foreach (var pt in v.parts) foreach (var rs in pt.Resources) if (rs.resourceName == "ElectricCharge") { rs.amount = on ? rs.maxAmount : 0; rs.flowState = on; }
    }
    // warp do jogo mais perto de x
    static void Warp(float x) { var w = TimeWarp.fetch.warpRates; int n = 0; while (n + 1 < w.Length && w[n + 1] <= x) n++; TimeWarp.SetRate(n, true); }
    // manda e acompanha ate "until" (de 0 a 1) ou ate acabar
    IEnumerator Follow(string tag, ModuleScienceLab ml, float until)
    {
        float t0 = Time.realtimeSinceStartup, next = 0, pic = 0; ml.TransmitScience(); yield return W(1.2f); Warp(10);
        for (float w = 0; w < 200; w = Time.realtimeSinceStartup - t0)
        {
            yield return null; if (w > 3 && !Up()) break; if (Up() && Sent() >= until) break;
            if (w >= next) { next = w + 1; T(tag + " " + w.ToString("F0") + "s " + Spin() + " ciencia no lab=" + ml.storedScience.ToString("F1") + " EC=" + Energy()[0].ToString("F0")); }
            if (Sent() >= pic) { Shot("e_" + tag + "_" + (pic * 100).ToString("F0")); pic += 0.24f; }
        }
        T(tag + " a " + TimeWarp.CurrentRate + "x parou de acompanhar em " + (Time.realtimeSinceStartup - t0).ToString("F1") + "s " + Spin());
    }
    // a mola: maior avanco e maior volta depois da falha
    IEnumerator Brake(string tag, ModuleScienceLab ml)
    {
        var c = F(F(Scr(), "lab"), "scene"); float hi = 0, lo = 0, end = -1, t0 = Time.realtimeSinceStartup; int had = (int)F(c, "failures"), pic = 0; float was = (float)F(c, "whirl");
        for (float w = 0; w < 4; w = Time.realtimeSinceStartup - t0)
        {
            yield return null; float x = (float)F(c, "slip"); hi = Mathf.Max(hi, x); lo = Mathf.Min(lo, x); if (end < 0) { if ((int)F(c, "failures") != had) end = w; else was = (float)F(c, "whirl"); }
            if (end >= 0 && pic < 4 && w - end > pic * 0.25f) Shot("e_" + tag + "_mola" + pic++);
        }
        T(tag + " falha vista em " + end.ToString("F2") + "s, girava a " + was.ToString("F0") + ", passou " + hi.ToString("F1") + " e voltou " + lo.ToString("F1") + " graus; agora " + Spin() + " ciencia no lab=" + ml.storedScience.ToString("F1")); TimeWarp.SetRate(0, true);
    }
    IEnumerator Envio(string nm, Vessel ship)
    {
        var ml = ship.FindPartModuleImplementing<ModuleScienceLab>(); var rd = ResearchAndDevelopment.Instance;
        foreach (var p in ship.parts) foreach (PartModule m in p.Modules) { var f = m.GetType().GetField("transmissionAutomationEnabled"); if (f != null) { f.SetValue(m, false); T("envio direto do Housekeeper desligado em " + p.partInfo.name); } } // senao ele entrega na hora, sem antena
        foreach (var a in ship.FindPartModulesImplementing<ModuleDataTransmitter>()) T("ANTENA " + a.part.partInfo.name + " pacote=" + a.packetSize + " a cada " + a.packetInterval + "s custo=" + a.packetResourceCost + " pode=" + a.CanTransmit());
        Refill(nm); Power(ship, true); RelabAddon.Instance.Open(); Call("Tab", 0); yield return W(3); Shot("e_0_janela");
        // 1. processa ate encher
        for (float w = 0; w < 15 && !Lab(nm).Reachable(Goal.Full); w += Time.unscaledDeltaTime) yield return null;
        RelabAddon.Instance.Begin(Lab(nm), Goal.Full); for (int k = 0; k < 40 && RelabAddon.Instance.Busy; k++) { yield return W(1.5f); if (k < 8) Shot("e_1_bolhas" + k); }
        yield return W(1.5f); Shot("e_1_encheu"); var sc = F(F(Scr(), "lab"), "scene"); T("ENCHEU " + RelabAddon.Instance.LastResult + " tela=" + ((double)P(F(sc, "tally"), "Sci")).ToString("F1") + " real=" + ml.storedScience.ToString("F1"));
        yield return W(9); Shot("e_1_final"); T("ULTIMA BOLHA tela=" + ((double)P(F(sc, "tally"), "Sci")).ToString("F1") + " real=" + ml.storedScience.ToString("F1") + " dados=" + ((double)P(F(sc, "tally"), "Part") * 100).ToString("F0") + "%");
        // 2. falta de energia no meio
        Power(ship, true); IEnumerator e = Follow("semEnergia", ml, 0.45f); while (e.MoveNext()) yield return e.Current; Power(ship, false); e = Brake("semEnergia", ml); while (e.MoveNext()) yield return e.Current;
        yield return W(3); Power(ship, true); yield return W(4);
        // 3. o jogador para a antena quase no fim
        e = Follow("parado", ml, 0.85f); while (e.MoveNext()) yield return e.Current; foreach (var a in ship.FindPartModulesImplementing<ModuleDataTransmitter>()) if (a.IsBusy()) a.StopTransmission(); e = Brake("parado", ml); while (e.MoveNext()) yield return e.Current;
        yield return W(4); Power(ship, true);
        // 4. envio inteiro
        float s0 = rd.Science, was = ml.storedScience; e = Follow("inteiro", ml, 2); while (e.MoveNext()) yield return e.Current;
        TimeWarp.SetRate(0, true); for (int k = 0; k < 6; k++) { Shot("e_inteiro_sai" + k); yield return W(0.35f); } yield return W(2); Shot("e_inteiro_fim"); T("INTEIRO tela=" + ((double)P(F(sc, "tally"), "Sci")).ToString("F1") + " ganhou " + (rd.Science - s0).ToString("F1") + " de " + was.ToString("F1") + " sobrou no lab=" + ml.storedScience.ToString("F1") + " " + Spin());
        // 5. o Relab sozinho: processa metade e manda pela antena
        ml.dataStored = 150; ml.storedScience = 0; Power(ship, true); yield return W(3); for (float w = 0; w < 20 && !Lab(nm).Reachable(Goal.Half); w += Time.unscaledDeltaTime) yield return null;
        s0 = rd.Science; RelabAddon.Instance.Begin(Lab(nm), Goal.Half); float t1 = Time.realtimeSinceStartup, nx = 0; bool pic = false, fast = false;
        while (RelabAddon.Instance.Busy && Time.realtimeSinceStartup - t1 < 240) { yield return null; float w = Time.realtimeSinceStartup - t1; if (Up() && Sent() > 0.02f && !fast) { fast = true; Warp(10); } else if (!Up() && fast) { fast = false; TimeWarp.SetRate(0, true); } if (w >= nx) { nx = w + 2; T("METADE " + w.ToString("F0") + "s " + Spin() + " | " + F(F(F(Scr(), "lab"), "job"), "Phase")); } if (!pic && Up() && Sent() > 0.6f) { pic = true; Shot("e_metade_envio"); } }
        yield return W(3); Shot("e_metade_fim"); T("METADE " + RelabAddon.Instance.LastResult + " em " + (Time.realtimeSinceStartup - t1).ToString("F0") + "s ganhou " + (rd.Science - s0).ToString("F1") + " esperado=375 dados=" + ml.dataStored.ToString("F1") + " sobrou=" + ml.storedScience.ToString("F1") + " falhas=" + F(F(F(Scr(), "lab"), "scene"), "failures")); yield return W(3);
        foreach (var p in ship.parts) foreach (PartModule m in p.Modules) { var f = m.GetType().GetField("transmissionAutomationEnabled"); if (f != null) f.SetValue(m, true); } Refill(nm); Power(ship, true); yield return W(1);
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
        if (System.IO.File.Exists(KSPUtil.ApplicationRootPath + "GameData/RelabTest/envio.txt"))
        {
            GamePersistence.SaveGame("persistent", "RelabTeste", SaveMode.OVERWRITE);
            FlightDriver.StartAndFocusVessel("persistent", HighLogic.CurrentGame.Updated().flightState.protoVessels.FindIndex(x => x.vesselName == nm)); yield return W(1);
            while (HighLogic.LoadedScene != GameScenes.FLIGHT || !FlightGlobals.ready || FlightGlobals.ActiveVessel == null) yield return null;
            yield return W(6); var ev = Envio(nm, FlightGlobals.ActiveVessel); while (ev.MoveNext()) yield return ev.Current; RelabAddon.Instance.StopOrClose(); T("FIM DO ENVIO"); yield return W(1);
        }
        yield return W(1); GamePersistence.SaveGame("persistent", "RelabTeste", SaveMode.OVERWRITE); HighLogic.CurrentGame = GamePersistence.LoadGame("persistent", "RelabTeste", true, false); HighLogic.CurrentGame.Start(); yield return W(1);
        while (HighLogic.LoadedScene != GameScenes.SPACECENTER || RelabAddon.Instance == null) yield return null; yield return W(6);
        RelabAddon.Instance.Open(); yield return W(1); Call("Tab", 1); yield return W(1); Shot("0_centro_relay"); yield return W(0.5f);
        {
            var a = V("Estacao Longe"); var b = V("Lab Baixo 71 km"); var mod = a.protoVessel.protoPartSnapshots.SelectMany(p => p.modules).First(m => m.moduleName == "ModuleScienceContainer");
            foreach (var id in new[] { "mysteryGoo@MunInSpaceLow", "evaReport@MunSrfLandedHighlands", "surfaceSample@DunaSrfLandedLowlands" }) new ScienceData(20, 1, 0, id, "teste " + id, false, 0).Save(mod.moduleValues.AddNode("ScienceData"));
            var rp = F(Scr(), "relay"); { var ck = ClickKsc(rp); while (ck.MoveNext()) yield return ck.Current; } M(rp, "Open", 2); yield return W(1); Shot("s0_quem"); yield return W(0.4f); M(rp, "From", a); yield return W(0.5f); M(rp, "Aim", b); yield return W(2.5f); Shot("s1_previa"); yield return W(0.4f);
            int a0 = Count(a), b1 = Count(b); System.Func<Vessel, double> ec = v => v.protoVessel.protoPartSnapshots.SelectMany(p => p.resources).Where(r => r.resourceName == "ElectricCharge").Sum(r => r.amount); double c0 = ec(a);
            { var op = Hover(rp); while (op.MoveNext()) yield return op.Current; }
            M(rp, "Send"); yield return W(0.6f); Shot("s1b_confirma"); yield return W(0.4f); M(rp, "Go"); var sj = RelabAddon.Instance.Relay; yield return W(1.5f); Shot("s2_envio"); yield return W(0.6f); Shot("s2b_envio"); for (float w = 0; w < 40 && sj != null && sj.Running; w += Time.unscaledDeltaTime) yield return null; yield return W(0.5f); Shot("s3_fim"); yield return W(0.4f);
            GamePersistence.SaveGame("persistent", "RelabTeste", SaveMode.OVERWRITE); var kept = HighLogic.CurrentGame.flightState.protoVessels.First(x => x.vesselName == "Estacao Longe").protoPartSnapshots;
            T("CENTRO carregadas=" + a.loaded + "/" + b.loaded + " " + (sj == null ? "nao enviou" : sj.Result + " " + sj.Phase + " feitos=" + sj.Done) + " aqui " + a0 + "->" + Count(a) + " la " + b1 + "->" + Count(b) + " EC " + c0.ToString("F0") + "->" + ec(a).ToString("F0") + " salvo=" + kept.SelectMany(p => p.resources).Where(r => r.resourceName == "ElectricCharge").Sum(r => r.amount).ToString("F0") + "/" + kept.SelectMany(p => p.modules).Sum(m => m.moduleValues.GetNodes("ScienceData").Length));
        }
        Call("Tab", 0); yield return W(1.5f); Shot("s4_lab"); yield return W(0.4f); { var cl = ClickLab("ksc"); while (cl.MoveNext()) yield return cl.Current; } RelabAddon.Instance.StopOrClose();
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
            M(pp, "Send"); M(pp, "Go"); var kj = RelabAddon.Instance.Relay; yield return W(1.6f); Shot("k2_envio"); yield return W(0.5f); Shot("k3_envio"); yield return W(0.5f); Shot("k4_envio"); for (float w = 0; w < 40 && kj != null && kj.Running; w += Time.unscaledDeltaTime) yield return null;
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
        { var cf = ClickFlight(F(Scr(), "relay")); while (cf.MoveNext()) yield return cf.Current; }
        { Call("Tab", 0); var cl = ClickLab("voo"); while (cl.MoveNext()) yield return cl.Current; Call("Tab", 1); yield return W(1); }
        var pg = F(Scr(), "relay"); M(pg, "Choose", true); yield return W(1); Shot("2_destinos"); T("LISTA " + string.Join(", ", ((System.Collections.IEnumerable)F(pg, "spots")).Cast<object>().Select(x => ((Vessel)F(x, "v")).vesselName).ToArray())); yield return W(0.4f);
        var far = V("Lab Baixo 71 km"); M(pg, "Aim", far); yield return W(2.5f); Shot("3_previa"); yield return W(0.4f); ((MonoBehaviour)F(Scr(), "sizeIcon")).GetComponentInParent<UnityEngine.UI.Button>().onClick.Invoke(); yield return W(0.5f); Shot("3b_cheia"); yield return W(0.4f); ((MonoBehaviour)F(Scr(), "sizeIcon")).GetComponentInParent<UnityEngine.UI.Button>().onClick.Invoke();
        {
            var mp = F(pg, "map"); var bf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic; var fp = mp.GetType().GetField("pitch", bf); var old = fp.GetValue(mp); mp.GetType().GetField("gliding", bf).SetValue(mp, false);
            foreach (var x in new[] { 88f, -88f, 0f }) { fp.SetValue(mp, x); yield return W(0.3f); Shot("t_angulo" + x); yield return W(0.4f); } fp.SetValue(mp, old);
        }
        var rt = F(pg, "route"); T("ROTA " + (rt == null ? "nenhuma" : F(rt, "signal") + " vazao=" + F(rt, "flow") + " total=" + rt.GetType().GetProperty("Flow").GetValue(rt, null) + " caminhos=" + (1 + ((System.Collections.ICollection)F(rt, "also")).Count) + " " + string.Join(" > ", ((System.Collections.IEnumerable)F(rt, "stops")).Cast<object>().Select(x => (string)x.GetType().GetProperty("Name").GetValue(x, null)).ToArray())));
        foreach (var pair in new[] { "Geo 3", "Geo 1", "Geo 3", "Geo 2", "" })
        {
            if (pair != "") { var hot = (System.Collections.IList)F(F(pg, "map"), "hot"); T("CLICAVEIS " + hot.Count); M(pg, "Toggle", V(pair)); } else { ((UnityEngine.UI.Button)F(pg, "auto")).onClick.Invoke(); M(pg, "Toggle", V("Geo 3")); }
            yield return W(1.5f); var rr = F(pg, "route"); T("ESCOLHA " + pair + " -> " + (rr == null ? "nenhuma" : string.Join(" + ", ((System.Collections.IEnumerable)rr.GetType().GetProperty("All").GetValue(rr, null)).Cast<object>().Select(o => string.Join(">", ((System.Collections.IEnumerable)F(o, "stops")).Cast<object>().Select(x => (string)x.GetType().GetProperty("Name").GetValue(x, null)).ToArray())).ToArray()) + " total=" + rr.GetType().GetProperty("Flow").GetValue(rr, null)));
            Shot("3c_escolha_" + pair.Replace(" ", "")); yield return W(0.4f);
        }
        T("REDE " + CommNet.CommNetScenario.CommNetEnabled);
        foreach (var sp in ship.FindPartModulesImplementing<ModuleDeployableSolarPanel>()) { sp.isEnabled = false; sp.enabled = false; }
        double b0 = Energy()[0]; yield return W(2); T("GASTO sem enviar em 2s: " + (b0 - Energy()[0]).ToString("F1"));
        int here = box.GetScienceCount(), there = Count(far); double e0 = Energy()[0]; M(pg, "Send"); M(pg, "Go"); var jb = RelabAddon.Instance.Relay; float t0 = Time.realtimeSinceStartup;
        for (int n = 0; n < 4; n++) { yield return W(1.1f); Shot("4_envio" + n); T("ENVIO " + jb.Phase + " " + jb.Progress.ToString("F2") + " vel=" + jb.Speed.ToString("F2") + " EC=" + Energy()[0].ToString("F0")); }
        foreach (var sp in ship.FindPartModulesImplementing<ModuleDeployableSolarPanel>()) { sp.isEnabled = true; sp.enabled = true; }
        for (float w = 0; w < 45 && jb.Running; w += Time.unscaledDeltaTime) yield return null;
        yield return W(1.2f); Shot("5_enviado"); yield return W(0.4f);
        T("SONS " + typeof(RelabAddon).Assembly.GetType("Relab.Sound").GetField("Played").GetValue(null));
        T("RELAY " + jb.Result + " feitos=" + jb.Done + " aqui " + here + "->" + box.GetScienceCount() + " la " + there + "->" + Count(far) + " s=" + (Time.realtimeSinceStartup - t0).ToString("F1") + " EC " + e0.ToString("F0") + "->" + Energy()[0].ToString("F0"));
        {
            box.AddData(new ScienceData(150, 1, 0, "surfaceSample@MunSrfLandedMidlands", "teste", false, 0)); yield return W(1.2f); M(pg, "Send"); M(pg, "Go"); jb = RelabAddon.Instance.Relay; yield return W(0.5f); var mp = F(pg, "map"); var snd = typeof(RelabAddon).Assembly.GetType("Relab.Sound").GetField("Played"); var bf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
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
        box.AddData(new ScienceData(60, 1, 0, "surfaceSample@MunSrfLandedPoles", "teste", false, 0)); M(pg, "Aim", V("Estacao Longe")); yield return W(2.5f); Shot("6_mun"); yield return W(0.4f); M(pg, "Send"); M(pg, "Go"); jb = RelabAddon.Instance.Relay; yield return W(1.5f); Shot("7_mun_envio"); yield return W(0.3f);
        TimeWarp.SetRate(2, true); yield return W(0.6f); double q = jb.Sent; yield return W(0.6f); T("WARP " + jb.Phase + " parado=" + (jb.Sent == q)); TimeWarp.SetRate(0, true); yield return W(0.5f);
        ship.rootPart.RequestResource(PartResourceLibrary.ElectricityHashcode, 1e6); foreach (var pt in ship.parts) foreach (var rs in pt.Resources) if (rs.resourceName == "ElectricCharge") { rs.amount = 0; rs.flowState = false; } yield return W(4); T("BATERIA " + jb.Result + " | " + jb.Phase + " aqui=" + box.GetScienceCount()); Shot("7b_aviso"); yield return W(0.4f);
        foreach (var pt in ship.parts) foreach (var rs in pt.Resources) if (rs.resourceName == "ElectricCharge") { rs.flowState = true; rs.amount = rs.maxAmount; } yield return W(0.4f);
        yield return W(1); for (float w = 0; w < 12 && F(pg, "route") == null; w += Time.unscaledDeltaTime) yield return null; M(pg, "Send"); M(pg, "Go"); jb = RelabAddon.Instance.Relay; yield return W(1); RelabAddon.Instance.StopRelay(); T("PARAR " + jb.Result + " prog=" + jb.Progress.ToString("F2") + " aqui=" + box.GetScienceCount() + " mun=" + Count(V("Estacao Longe")));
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
        y = ball.eulerAngles.y; RelabAddon.Instance.Begin(Lab(nm), Goal.Smart); StartCoroutine(Watch("otimizado")); int wrong = 0, jump = 0; float dt = 1, dt0 = 1, held = 0; string odd = ""; // o mapa gira 30 vezes por segundo: conta o tempo desde o ultimo passo
        for (float w = 0; w < 14; w += Time.unscaledDeltaTime) { yield return null; float dy = Mathf.DeltaAngle(y, ball.eulerAngles.y); y = ball.eulerAngles.y; sum += dy; nf++; dt = dt0; dt0 = Time.unscaledDeltaTime; if (nf < 3) continue; held += dt; if (dy == 0 && held < 0.1f) continue; float ve = Mathf.Abs(dy) / Mathf.Max(0.001f, held); held = 0; if (ve > 264 || dy * low < -0.01f) { jump++; odd += " " + nf + ":" + dy.ToString("F2") + "/" + (dt * 1000).ToString("F0") + "ms"; } if (dy * low < -0.01f) wrong++; big = Mathf.Max(big, ve); if (nf % 200 == 60 && nf < 700) Shot("9_warp" + nf / 200); }
        T("GIRO warp total=" + sum.ToString("F0") + " maior=" + big.ToString("F0") + " graus/s para tras=" + wrong + " quadros=" + nf + " saltos=" + jump + odd);
        for (float w = 0; w < 260 && RelabAddon.Instance.Busy; w += Time.unscaledDeltaTime) yield return null;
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
        rt = F(pg, "route"); T("DUNA " + (rt == null ? "sem rota" : F(rt, "signal") + " vazao=" + F(rt, "flow") + " " + string.Join(" > ", ((System.Collections.IEnumerable)F(rt, "stops")).Cast<object>().Select(x => (string)x.GetType().GetProperty("Name").GetValue(x, null)).ToArray())));
        vs = QualitySettings.vSyncCount; fr = Application.targetFrameRate; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; { float s1 = Time.realtimeSinceStartup; int f1 = Time.frameCount; yield return W(2); T("QUADRO duna " + ((Time.realtimeSinceStartup - s1) * 1000 / (Time.frameCount - f1)).ToString("F2") + " ms"); } QualitySettings.vSyncCount = vs; Application.targetFrameRate = fr;
        M(pg, "Send"); M(pg, "Go"); jb = RelabAddon.Instance.Relay; yield return W(1.5f); Shot("d2_envio"); for (float w = 0; w < 10 && jb.Done < 1; w += Time.unscaledDeltaTime) yield return null;
        yield return W(1); foreach (var x in FlightGlobals.Vessels.Where(x => x.vesselName.StartsWith("Forte Duna")).ToArray()) x.Die();
        foreach (var l in CommNet.CommNetNetwork.Instance.CommNet.Links.ToArray()) foreach (var nd in new[] { l.a, l.b }) if (nd.isHome) { nd.antennaRelay.power = 0; nd.antennaTransmit.power = 0; }
        for (float w = 0; w < 15 && jb.Running; w += Time.unscaledDeltaTime) yield return null;
        yield return W(1); Shot("d3_queda"); yield return W(0.4f); T("QUEDA " + jb.Result + " | " + jb.Phase + " feitos=" + jb.Done + " aqui=" + (db.GetScienceCount() - d0) + " la=" + (Count(home) - h0)); RelabAddon.Instance.StopOrClose();
    }
    // ---- escolher nave clicando no mapa ----
    static Vector2 HotAt(object mp, int n) { return ((System.Collections.Generic.List<Vector2>)F(mp, "hotAt"))[n]; }
    static System.Collections.Generic.List<Vessel> Hot(object mp) { return (System.Collections.Generic.List<Vessel>)F(mp, "hot"); }
    static bool HotShip(object mp, int n) { return ((System.Collections.Generic.List<bool>)F(mp, "hotShip"))[n]; }
    static bool Pinned(object mp, int n) { var s = ((RectTransform)F(mp, "rt")).sizeDelta; var p = HotAt(mp, n); return Mathf.Abs(p.x) > s.x / 2 - 45 || Mathf.Abs(p.y) > s.y / 2 - (p.y > 0 ? 85 : 45); }
    static int Find(object mp, bool ship, bool edge, Func<Vessel, bool> want) { for (int n = 0; n < Hot(mp).Count; n++) if (HotShip(mp, n) == ship && Pinned(mp, n) == edge && want(Hot(mp)[n])) return n; return -1; }
    static int Ship(object mp, Func<Vessel, bool> want) { int n = Find(mp, true, false, want); return n < 0 ? Find(mp, true, true, want) : n; }
    static void Hots(object mp, string tag) { T("CLIQUE " + tag + " hot=" + Hot(mp).Count + " : " + string.Join(", ", Enumerable.Range(0, Hot(mp).Count).Select(n => Hot(mp)[n].vesselName + (HotShip(mp, n) ? "" : " [sat]") + (Pinned(mp, n) ? " [borda]" : "") + " " + HotAt(mp, n).ToString("F0")).ToArray())); }
    static string Name(object v) { return v == null || (Vessel)v == null ? "nenhuma" : ((Vessel)v).vesselName; }
    static string Rota(object page) { var r = F(page, "route"); return r == null ? "nenhuma" : string.Join(" + ", ((System.Collections.IEnumerable)r.GetType().GetProperty("All").GetValue(r, null)).Cast<object>().Select(o => string.Join(">", ((System.Collections.IEnumerable)F(o, "stops")).Cast<object>().Select(x => (string)x.GetType().GetProperty("Name").GetValue(x, null)).ToArray())).ToArray()); }
    // clique como o do mouse: posicao de tela do ponto, o raio da interface e o OnPointerClick do mapa
    static void Click(object mp, int n)
    {
        var map = (MonoBehaviour)mp; var rt = (RectTransform)F(mp, "rt");
        var e = new PointerEventData(EventSystem.current) { position = rt.TransformPoint(HotAt(mp, n)) };
        var hits = new System.Collections.Generic.List<RaycastResult>(); EventSystem.current.RaycastAll(e, hits);
        var under = (int)mp.GetType().GetMethod("Under", Any).Invoke(mp, new object[] { e.position });
        T("CLIQUE em " + Hot(mp)[n].vesselName + (Pinned(mp, n) ? " [borda]" : "") + " tela=" + e.position.ToString("F0") + " topo=" + (hits.Count == 0 ? "nada" : hits[0].gameObject.name) + " no mapa=" + (hits.Count > 0 && hits[0].gameObject == map.gameObject) + " sob o ponto=" + (under < 0 ? "nada" : Hot(mp)[under].vesselName));
        ((IPointerClickHandler)map).OnPointerClick(e);
    }
    static void Check(string what, bool ok, string more) { T("CLIQUE " + (ok ? "ok " : "FALHA ") + what + " : " + more); }
    static System.Collections.Generic.List<ConfigNode> Give(Vessel v, string id) { var mod = v.protoVessel.protoPartSnapshots.SelectMany(p => p.modules).First(m => m.moduleName == "ModuleScienceContainer"); var n = mod.moduleValues.AddNode("ScienceData"); new ScienceData(5, 1, 0, id, "teste " + id, false, 0).Save(n); return new System.Collections.Generic.List<ConfigNode> { n }; }
    static void Take(Vessel v, System.Collections.Generic.List<ConfigNode> ns) { foreach (var m in v.protoVessel.protoPartSnapshots.SelectMany(p => p.modules).Where(m => m.moduleName == "ModuleScienceContainer")) foreach (var n in ns) m.moduleValues.RemoveNode(n); }
    // aproxima com a roda ate alguma nave ficar presa na borda
    IEnumerator ZoomOut(object mp, Func<Vessel, bool> want)
    {
        for (int k = 0; k < 6 && Find(mp, true, true, want) < 0; k++) { ((IScrollHandler)mp).OnScroll(new PointerEventData(EventSystem.current) { scrollDelta = new Vector2(0, 4) }); yield return W(0.5f); }
    }
    // Centro Espacial: primeiro quem envia, depois o destino
    IEnumerator ClickKsc(object rp)
    {
        var mp = F(rp, "map"); var na = V("Nave Duna"); var nb = V("Lab Baixo 71 km"); var ga = Give(na, "crewReport@DunaInSpaceHigh"); var gb = Give(nb, "crewReport@KerbinInSpaceLow");
        M(rp, "Open", 2); yield return W(2.5f); Shot("c1_ksc_quem"); yield return W(0.4f); Hots(mp, "ksc quem");
        Check("ksc sem quem envia tem naves", F(rp, "ship") == null && Hot(mp).Count > 0, "ship=" + Name(F(rp, "ship")) + " hot=" + Hot(mp).Count + " ghost=" + F(mp, "ghost"));
        int n = Ship(mp, v => v.vesselName == "Estacao Longe"); if (n < 0) n = Ship(mp, v => true);
        if (n >= 0) { var v = Hot(mp)[n]; Click(mp, n); yield return W(3); Shot("c2_ksc_origem"); yield return W(0.4f); Check("ksc clique escolhe quem envia", (Vessel)F(rp, "ship") == v, "clicada=" + v.vesselName + " ship=" + Name(F(rp, "ship")) + " dest=" + Name(F(rp, "dest")) + " lista=" + F(rp, "list")); }
        Hots(mp, "ksc destino"); var from = (Vessel)F(rp, "ship"); var had = (Vessel)F(rp, "dest");
        n = Find(mp, true, false, v => v != from); if (n < 0) n = Ship(mp, v => v != from);
        if (n >= 0) { var v = Hot(mp)[n]; Click(mp, n); yield return W(3); Shot("c3_ksc_destino"); yield return W(0.4f); Check("ksc segundo clique escolhe o destino", (Vessel)F(rp, "dest") == v && (Vessel)F(rp, "ship") == from, "antes=" + Name(had) + " clicada=" + v.vesselName + " dest=" + Name(F(rp, "dest")) + " ship=" + Name(F(rp, "ship")) + " rota=" + Rota(rp)); }
        else Check("ksc segundo clique escolhe o destino", false, "sem nave para clicar");
        var now = (Vessel)F(rp, "dest"); var zoom = ZoomOut(mp, v => v != from && v != now); while (zoom.MoveNext()) yield return zoom.Current;
        Hots(mp, "ksc borda"); Shot("c4_ksc_borda"); yield return W(0.4f); n = Find(mp, true, true, v => v != from && v != now);
        if (n >= 0) { var v = Hot(mp)[n]; Click(mp, n); yield return W(3); Shot("c4b_ksc_borda_escolhida"); yield return W(0.4f); Check("ksc nave presa na borda", (Vessel)F(rp, "dest") == v, "clicada=" + v.vesselName + " dest=" + Name(F(rp, "dest"))); }
        else Check("ksc nave presa na borda", false, "nenhuma na borda");
        Take(na, ga); Take(nb, gb);
    }
    // Voo: sem destino, com destino e um satelite
    IEnumerator ClickFlight(object rp)
    {
        var mp = F(rp, "map"); var me = FlightGlobals.ActiveVessel;
        rp.GetType().GetField("target", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, Guid.Empty); M(rp, "Choose", false); yield return W(3); Shot("c5_voo_sem_destino"); yield return W(0.4f); Hots(mp, "voo sem destino");
        int n = Find(mp, true, false, v => v.vesselName == "Estacao Longe"); if (n < 0) n = Ship(mp, v => v != me);
        if (n >= 0) { var v = Hot(mp)[n]; var had = (Vessel)F(rp, "dest"); Click(mp, n); yield return W(3); Shot("c6_voo_destino"); yield return W(0.4f); Check("voo sem destino: clique escolhe o destino", had == null && (Vessel)F(rp, "dest") == v && (Vessel)F(rp, "ship") == me, "antes=" + Name(had) + " clicada=" + v.vesselName + " dest=" + Name(F(rp, "dest"))); }
        else Check("voo sem destino: clique escolhe o destino", false, "sem nave para clicar");
        Hots(mp, "voo com destino"); var old = (Vessel)F(rp, "dest");
        n = Find(mp, true, false, v => v != old && v.vesselName == "Lab Baixo 71 km"); if (n < 0) n = Ship(mp, v => v != old && v != me);
        if (n >= 0) { var v = Hot(mp)[n]; Click(mp, n); yield return W(3); Shot("c7_voo_troca"); yield return W(0.4f); Check("voo com destino: clique troca o destino", (Vessel)F(rp, "dest") == v, "antes=" + Name(old) + " clicada=" + v.vesselName + " dest=" + Name(F(rp, "dest")) + " rota=" + Rota(rp)); }
        else Check("voo com destino: clique troca o destino", false, "sem nave para clicar");
        var dest = (Vessel)F(rp, "dest"); bool changed = false; Hots(mp, "voo satelites");
        foreach (var geo in new[] { "Geo 1", "Geo 2", "Geo 3" })
        {
            n = Find(mp, false, false, v => v.vesselName == geo); if (n < 0) { T("CLIQUE " + geo + " nao clicavel agora"); continue; }
            var before = Rota(rp); var id = Hot(mp)[n].id; Click(mp, n); yield return W(2); var on = (System.Collections.Generic.HashSet<Guid>)F(mp, "on");
            Check("voo " + geo + ": muda os satelites e nao o destino", (Vessel)F(rp, "dest") == dest && on != null, "dest=" + Name(F(rp, "dest")) + " ligado=" + (on != null && on.Contains(id)) + " rota " + before + " -> " + Rota(rp));
            if (Rota(rp) != before) { changed = true; Shot("c8_voo_geo"); yield return W(0.4f); break; }
        }
        Check("voo satelite muda a rota", changed, Rota(rp));
        ((UnityEngine.UI.Button)F(rp, "auto")).onClick.Invoke(); yield return W(2);
        dest = (Vessel)F(rp, "dest"); var zoom = ZoomOut(mp, v => v != me && v != dest); while (zoom.MoveNext()) yield return zoom.Current;
        Hots(mp, "voo borda"); Shot("c9_voo_borda"); yield return W(0.4f); n = Find(mp, true, true, v => v != me && v != dest);
        if (n >= 0) { var v = Hot(mp)[n]; Click(mp, n); yield return W(3); Shot("c9b_voo_borda_escolhida"); yield return W(0.4f); Check("voo nave presa na borda", (Vessel)F(rp, "dest") == v, "clicada=" + v.vesselName + " dest=" + Name(F(rp, "dest"))); }
        else Check("voo nave presa na borda", false, "nenhuma na borda");
    }
    // Aba Lab: clicar em outra nave com laboratorio mostra o laboratorio dela; outro clique volta
    IEnumerator ClickLab(string tag)
    {
        var lp = F(Scr(), "lab"); var mp = F(lp, "map"); yield return W(1); Hots(mp, "lab " + tag); var first = ((LabInfo)F(lp, "lab")).vessel;
        int n = Ship(mp, v => v != first);
        if (n < 0) { Check("lab " + tag + " troca de laboratorio", false, "sem nave para clicar"); yield break; }
        var other = Hot(mp)[n]; Click(mp, n); yield return W(2); Shot("c10_lab_" + tag); yield return W(0.4f);
        Check("lab " + tag + " troca de laboratorio", ((LabInfo)F(lp, "lab")).vessel == other, first.vesselName + " -> clicada " + other.vesselName + " mostra " + ((LabInfo)F(lp, "lab")).vessel.vesselName);
        Hots(mp, "lab " + tag + " volta"); n = Ship(mp, v => v == first);
        if (n < 0) { Check("lab " + tag + " volta", false, "a nave anterior nao esta clicavel"); yield break; }
        Click(mp, n); yield return W(1.5f); Check("lab " + tag + " volta", ((LabInfo)F(lp, "lab")).vessel == first, "mostra " + ((LabInfo)F(lp, "lab")).vessel.vesselName);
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
