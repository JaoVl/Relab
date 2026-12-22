using System;
using System.Collections.Generic;
using System.Linq;
using KSP.Localization;
using UnityEngine;

namespace Relab
{
    // Regra ligada nas opções da partida: amostras só vão inteiras pelo rádio se a nave tiver o Analisador de Amostras
    public class RelabRules : GameParameters.CustomParameterNode
    {
        public override string Title { get { return Localizer.Format("#Relab_anTitle"); } }
        public override string Section { get { return "Relab"; } }
        public override string DisplaySection { get { return "Relab"; } }
        public override int SectionOrder { get { return 1; } }
        public override GameParameters.GameMode GameMode { get { return GameParameters.GameMode.ANY; } }
        public override bool HasPresets { get { return false; } }

        [GameParameters.CustomParameterUI("#Relab_optAnalyzer", toolTip = "#Relab_optAnalyzerTip")]
        public bool analyzer = true;

        public static bool Needed { get { var r = HighLogic.CurrentGame == null ? null : HighLogic.CurrentGame.Parameters.CustomParams<RelabRules>(); return r == null || r.analyzer; } }
    }

    // A peça. Enquanto o Relay analisa, o carrossel gira e as luzes ficam mais fortes
    public class ModuleRelabAnalyzer : PartModule
    {
        [KSPField] public double rate = 2.5;  // quanto analisa por segundo, na parte que não passaria pelo rádio
        [KSPField] public double power = 5;   // energia por segundo
        [KSPField(guiActive = true, guiName = "#Relab_anTitle", groupName = "Relab", groupDisplayName = "Relab")] public string status = "";
        Transform rotor; readonly List<Material> looks = new List<Material>(); float until, speed, light = -1; string ready, busy;

        public override void OnStart(StartState state)
        {
            ready = Text.L("anReady"); busy = Text.L("anBusy"); status = ready; rotor = part.FindModelTransform("Rotor");
            foreach (var r in part.FindModelComponents<MeshRenderer>()) if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_EmissiveColor")) looks.Add(r.material);
        }
        // A miniatura da lista de peças não tem transparência: ali o vidro viraria um disco opaco na frente das amostras
        public override void OnIconCreate() { var g = part.FindModelTransform("Glass"); if (g != null) DestroyImmediate(g.gameObject); }
        [KSPEvent(guiActive = true, guiName = "#Relab_pawSend", groupName = "Relab")]
        public void OpenRelay() { if (RelabAddon.Instance != null) RelabAddon.Instance.OpenAt(1); }
        [KSPEvent(active = false, guiActive = true, guiName = "#Relab_pawStop", groupName = "Relab")]
        public void StopRelay() { if (RelabAddon.Instance != null) RelabAddon.Instance.StopRelay(); }
        float next;
        public void Work() { until = Time.time + 0.3f; }
        public void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight) return;
            if (Time.unscaledTime >= next) { next = Time.unscaledTime + 0.5f; if (ModuleRelab.Watched(part)) { var a = RelabAddon.Instance; Events["StopRelay"].active = a != null && a.Relay != null && a.Relay.Running; } }
            if (looks.Count == 0) return;
            bool on = Time.time < until; status = on ? busy : ready; speed = Mathf.MoveTowards(speed, on ? 220 : 0, 160 * Time.deltaTime);
            if (rotor != null && speed > 0) rotor.Rotate(0, 0, speed * Time.deltaTime, Space.Self);
            float want = 0.55f + 0.65f * speed / 220; if (Mathf.Abs(want - light) < 0.004f) return;
            light = want; var c = new Color(want, want, want, 1); foreach (var m in looks) m.SetColor("_EmissiveColor", c);
        }
        public void OnDestroy() { foreach (var m in looks) Destroy(m); }
        public override string GetModuleDisplayName() { return Localizer.Format("#Relab_anTitle"); }
        public override string GetInfo() { return Localizer.Format("#Relab_anInfo", power.ToString("0.#")); }
    }

    // Quanto de cada experimento passa pelo rádio. Sem a peça vale a taxa de transmissão que o próprio jogo dá a ele
    static class Analyzer
    {
        // O da nave: na nave distante, o modelo da peça, que tem os mesmos números
        public static ModuleRelabAnalyzer On(Vessel v)
        {
            if (v == null) return null;
            if (v.loaded) return v.FindPartModuleImplementing<ModuleRelabAnalyzer>();
            return v.protoVessel == null ? null : v.protoVessel.protoPartSnapshots.Where(p => p.partInfo != null && p.partInfo.partPrefab != null).Select(p => p.partInfo.partPrefab.FindModuleImplementing<ModuleRelabAnalyzer>()).FirstOrDefault(m => m != null);
        }
        static double Radio(ScienceData d) { return Math.Max(0, Math.Min(1, d.baseTransmitValue)); }
        public static double Share(ScienceData d, ModuleRelabAnalyzer on) { return on != null || !RelabRules.Needed ? 1 : Radio(d); }
        // Tempo de análise antes de enviar; o que já passaria inteiro não precisa
        public static double Seconds(ScienceData d, ModuleRelabAnalyzer on) { return on == null || !RelabRules.Needed ? 0 : (1 - Radio(d)) * d.dataAmount / Math.Max(0.01, on.rate); }
    }
}
