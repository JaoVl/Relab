using UnityEngine;

namespace Relab
{
    enum Tone { Send, Hop, Arrive, Done, Fail }

    // Bipes graves e quase no fundo de telemetria, feitos na hora, com um eco leve no fim. Seguem o volume da interface do jogo.
    static class Sound
    {
        // Cada nota: quando começa (s), altura (Hz), duração (s), força
        static readonly float[][] Notes =
        {
            new[] { 0, 494, 0.034f, 0.6f, 0.045f, 659, 0.034f, 0.7f, 0.09f, 554, 0.034f, 0.6f, 0.135f, 739, 0.034f, 0.7f }, // o pacote sai
            new[] { 0, 659, 0.03f, 0.55f, 0.05f, 494, 0.045f, 0.55f },                                                       // o satélite repassa
            new[] { 0, 415, 0.05f, 0.7f, 0.085f, 622, 0.11f, 0.7f },                                                          // o destino responde
            new[] { 0, 370, 0.06f, 0.8f, 0.09f, 466, 0.06f, 0.8f, 0.18f, 554, 0.06f, 0.8f, 0.27f, 739, 0.2f, 0.7f },        // tudo entregue
            new[] { 0, 247, 0.13f, 0.9f, 0.18f, 185, 0.24f, 0.9f }                                                             // falhou
        };
        static readonly AudioClip[] clips = new AudioClip[5]; static AudioSource source; static readonly float[] last = new float[5];
        public static int Played; // conta para o teste
        public static void Play(Tone tone, float strength = 1)
        {
            int k = (int)tone; if (Time.unscaledTime - last[k] < 0.08f && last[k] > 0) return;
            last[k] = Time.unscaledTime; if (clips[k] == null) clips[k] = Make(Notes[k]);
            if (source == null) { source = new GameObject("RelabSom").AddComponent<AudioSource>(); source.spatialBlend = 0; source.playOnAwake = false; source.bypassEffects = source.bypassReverbZones = true; }
            source.PlayOneShot(clips[k], 0.06f * strength * GameSettings.UI_VOLUME); Played++;
        }
        static AudioClip Make(float[] notes)
        {
            const int rate = 44100; int end = notes.Length - 4, n = (int)((notes[end] + notes[end + 2] + 0.75f) * rate), echo = rate * 14 / 100; var d = new float[n];
            for (int m = 0; m < notes.Length; m += 4)
            {
                int from = (int)(notes[m] * rate), len = (int)((notes[m + 2] + 0.03f) * rate);
                for (int k = 0; k < len && from + k < n; k++)
                {
                    float t = k / (float)rate, up = Mathf.Clamp01(t / 0.012f), down = Mathf.Clamp01((len - k) / (0.03f * rate)); double a = 2 * System.Math.PI * notes[m + 1] * t;
                    d[from + k] += (float)(System.Math.Sin(a) + 0.12 * System.Math.Sin(2 * a)) * up * up * (3 - 2 * up) * down * down * notes[m + 3];
                }
            }
            for (int k = echo; k < n; k++) d[k] += d[k - echo] * 0.24f; // cada volta do eco mais fraca
            var c = AudioClip.Create("Relab", n, 1, rate, false); c.SetData(d, 0); Object.DontDestroyOnLoad(c); return c;
        }
    }
}
