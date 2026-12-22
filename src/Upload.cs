using System.Globalization;
using System.Linq;
using System.Reflection;

namespace Relab
{
    // Acompanha o envio da ciência de um laboratório pela antena do jogo: quanto já foi e se parou no meio
    class Upload
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly FieldInfo Transmitting = typeof(ModuleScienceLab).GetField("transmittingData", Hidden), Message = typeof(ModuleDataTransmitter).GetField("progressMessage", Hidden), Hold = typeof(ModuleDataTransmitter).GetField("xmitOnHold", Hidden);

        public bool On { get; private set; }
        public float Part { get; private set; } // de 0 a 1
        public int Failures { get; private set; } // sobe a cada envio que parou sem a ciência sair, ou que ficou esperando energia
        uint lab; float before; string old; bool held;

        public void Look(LabInfo i)
        {
            if (i == null || i.conv == null || Transmitting == null) { On = false; return; }
            if (i.partId != lab) { lab = i.partId; On = held = false; Part = 0; }
            var m = LabWriter.Lab(i); if (m == null) { On = false; return; }
            var busy = (bool)Transmitting.GetValue(m) ? i.vessel.FindPartModulesImplementing<IScienceDataTransmitter>().FirstOrDefault(t => t.IsBusy()) : null; var antenna = busy as ModuleDataTransmitter;
            if (busy == null)
            {
                if (On && !held && m.storedScience > before - 0.5f) Failures++;
                On = held = false; return;
            }
            string text = Percent(antenna);
            if (!On) { On = true; before = m.storedScience; Part = 0; old = text; } // o texto do envio anterior ainda está lá
            if (text != old) { float n; old = null; if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out n)) Part = UnityEngine.Mathf.Clamp01(n / 100); }
            bool wait = antenna != null && Hold != null && (bool)Hold.GetValue(antenna); if (wait && !held) Failures++; held = wait;
        }
        // A antena só conta o progresso no aviso que mostra na tela: "... 40.00%"
        static string Percent(ModuleDataTransmitter a)
        {
            var s = a == null || Message == null ? null : Message.GetValue(a) as ScreenMessage; if (s == null || s.message == null || !s.message.EndsWith("%")) return "";
            var t = s.message.Substring(0, s.message.Length - 1); return t.Substring(t.LastIndexOf(' ') + 1).Replace(',', '.');
        }
        public bool Held { get { return held; } }
    }
}
