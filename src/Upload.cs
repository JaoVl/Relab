using System.Globalization;
using System.Linq;
using System.Reflection;

namespace Relab
{
    // Acompanha o envio da ciência de um laboratório pela antena do jogo: quanto já foi e se parou no meio
    class Upload
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly FieldInfo Stream = typeof(ModuleDataTransmitter).GetField("commStream", Hidden), Message = typeof(ModuleDataTransmitter).GetField("progressMessage", Hidden), Hold = typeof(ModuleDataTransmitter).GetField("xmitOnHold", Hidden);

        public bool On { get; private set; }
        public float Part { get; private set; } // de 0 a 1
        public int Failures { get; private set; } // sobe a cada envio que parou sem a ciência sair, ou que ficou esperando energia
        uint lab; float before, since; string old; bool held;

        public void Look(LabInfo i)
        {
            if (i == null || i.conv == null) { On = false; return; }
            if (i.partId != lab) { lab = i.partId; On = held = false; Part = 0; }
            var m = LabWriter.Lab(i); if (m == null) { On = false; return; }
            var busy = On || m.storedScience >= 1 ? i.vessel.FindPartModulesImplementing<IScienceDataTransmitter>().FirstOrDefault(t => t.IsBusy() && FromLab(t)) : null; var antenna = busy as ModuleDataTransmitter;
            if (busy == null)
            {
                if (On && !held && m.storedScience > before - 0.5f) Failures++;
                On = held = false; since = 0; return;
            }
            // um experimento comum passa um instante sem fluxo, ao começar e ao terminar: só conta o que dura
            if (!On && !LabWriter.Sending) { if (since == 0) since = UnityEngine.Time.unscaledTime; if (UnityEngine.Time.unscaledTime - since < 0.6f) return; }
            string text = Percent(antenna);
            if (!On) { On = true; before = m.storedScience; Part = 0; old = text; } // o texto do envio anterior ainda está lá
            if (text != old) { float n; old = null; if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out n)) Part = UnityEngine.Mathf.Clamp01(n / 100); }
            bool wait = antenna != null && Hold != null && (bool)Hold.GetValue(antenna); if (wait && !held) Failures++; held = wait;
        }
        // Um experimento comum abre um fluxo de ciência na antena, com o assunto dele; o envio do laboratório vai sem isso
        static bool FromLab(IScienceDataTransmitter t) { var s = t is ModuleDataTransmitter && Stream != null ? Stream.GetValue(t) as RnDCommsStream : null; return s == null; }
        // A antena só conta o progresso no aviso que mostra na tela: "... 40.00%"
        static string Percent(ModuleDataTransmitter a)
        {
            var s = a == null || Message == null ? null : Message.GetValue(a) as ScreenMessage; if (s == null || s.message == null || !s.message.EndsWith("%")) return "";
            var t = s.message.Substring(0, s.message.Length - 1); return t.Substring(t.LastIndexOf(' ') + 1).Replace(',', '.');
        }
        public bool Held { get { return held; } }
    }
}
