using UnityEngine;

namespace Relab
{
    enum Tone { Send, Hop, Arrive, Done, Fail }

    // Dados passando: tiques minúsculos que aceleram ou freiam, quase imperceptíveis. Feitos na hora, seguem o volume da interface do jogo.
    static class Sound
    {
        // Cada som: altura (Hz), duração de um tique (s) e o instante de cada tique (s)
        static readonly float[][] Notes =
        {
            new[] { 2100, 0.0035f, 0, 0.034f, 0.062f, 0.084f, 0.101f, 0.114f },                                       // o pacote sai: acelera
            new[] { 2500, 0.0035f, 0, 0.022f },                                                                         // o satélite repassa
            new[] { 2100, 0.0035f, 0, 0.013f, 0.03f, 0.052f, 0.08f, 0.114f },                                          // o destino recebe: freia
            new[] { 2400, 0.0035f, 0, 0.03f, 0.055f, 0.075f, 0.092f, 0.106f, 0.118f, 0.128f, 0.137f, 0.145f },         // tudo entregue
            new[] { 700, 0.012f, 0, 0.07f, 0.14f }                                                                      // falhou: três, graves
        };
        static readonly AudioClip[] clips = new AudioClip[5]; static AudioSource source; static readonly float[] last = new float[5];
        public static int Played; // conta para o teste
        public static void Play(Tone tone, float strength = 1)
        {
            int k = (int)tone; if (Time.unscaledTime - last[k] < 0.08f && last[k] > 0) return;
            last[k] = Time.unscaledTime; if (clips[k] == null) clips[k] = Make(Notes[k]);
            if (source == null) { source = new GameObject("RelabSom").AddComponent<AudioSource>(); source.spatialBlend = 0; source.playOnAwake = false; source.bypassEffects = source.bypassReverbZones = true; }
            source.pitch = Random.Range(0.97f, 1.03f); // nunca dois toques idênticos
            source.PlayOneShot(clips[k], 0.02f * strength * GameSettings.UI_VOLUME); Played++;
        }
        static AudioClip Make(float[] notes)
        {
            const int rate = 44100; int n = (int)((notes[notes.Length - 1] + 0.03f) * rate), size = (int)(notes[1] * rate); var d = new float[n];
            for (int m = 2; m < notes.Length; m++)
                for (int k = 0; k < size; k++)
                {
                    float up = Mathf.Sin(Mathf.PI * k / (size - 1)); // cada tique abre e fecha macio
                    d[(int)(notes[m] * rate) + k] += Mathf.Sin(2 * Mathf.PI * notes[0] * (1 + 0.04f * ((m - 2) % 3)) * k / rate) * up * up * 0.8f;
                }
            var c = AudioClip.Create("Relab", n, 1, rate, false); c.SetData(d, 0); Object.DontDestroyOnLoad(c); return c;
        }
    }
}
