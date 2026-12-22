using UnityEngine;

namespace Relab
{
    enum Tone { Send, Hop, Arrive, Done, Fail }

    // Rádio de missão: o chiado abre, passam os dados e vem o tom de controle. Os arquivos ficam em GameData/Relab/Sounds e seguem o volume da interface do jogo.
    static class Sound
    {
        static readonly string[] Files = { "send", "hop", "arrive", "done", "fail" };
        static AudioSource source; static readonly float[] last = new float[5];
        public static int Played; // conta para o teste

        // "lap" = volta do pacote no mapa: cada saída leva outros dados, e as voltas vão ficando mais baixas para não cansar
        public static void Play(Tone tone, int lap = 0)
        {
            int k = (int)tone; if (Time.unscaledTime - last[k] < 0.08f && last[k] > 0) return;
            var clip = GameDatabase.Instance.GetAudioClip("Relab/Sounds/" + Files[k] + (tone == Tone.Send ? (lap % 3 + 1).ToString() : "")); if (clip == null) return;
            last[k] = Time.unscaledTime;
            if (source == null) { source = new GameObject("RelabSom").AddComponent<AudioSource>(); source.spatialBlend = 0; source.playOnAwake = false; source.bypassEffects = source.bypassReverbZones = true; }
            source.PlayOneShot(clip, 0.35f * Mathf.Max(0.35f, 1 - 0.25f * lap) * GameSettings.UI_VOLUME); Played++;
        }
    }
}
