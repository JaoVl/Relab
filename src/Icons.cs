using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace LabWarp
{
    // Desenhos em linha dos experimentos e dos planetas, feitos por código num quadro de 100 x 100 (y para cima).
    // L x y x y ... = linha; C x y r = círculo; A x y r de até = arco em graus; E x y rx ry giro = elipse
    static class Icons
    {
        const int Size = 128; const float Pen = 2.1f;
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        static readonly string[,] Experiments =
        {
            { "crewReport", "C 50 57 38; L 27 62 27 48; A 39 48 12 180 270; L 39 36 61 36; A 61 48 12 270 360; L 73 48 73 62; A 50 62 23 0 180; C 39 60 10; C 61 60 10; C 41 59 1.2; C 59 59 1.2; A 50 55 13 220 320; L 26 25 20 8 80 8 74 25" },
            { "eva", "C 50 66 29; L 33 70 33 60; A 42 60 9 180 270; L 42 51 58 51; A 58 60 9 270 360; L 67 60 67 70; A 50 70 17 0 180; C 42 69 7; C 58 69 7; C 43 68 0.6; C 57 68 0.6; A 50 65 9 220 320; L 36 38 33 18 33 5 47 5 47 17 53 17 53 5 67 5 67 18 64 38; L 35 34 18 23 24 14 34 22; L 65 34 84 45 90 37 66 23" },
            { "goo", "A 50 74 21 0 180; L 29 74 71 74; L 29 74 29 26; L 71 74 71 26; L 29 66 71 66; L 29 34 71 34; L 29 26 71 26; L 29 26 36 12 64 12 71 26; L 50 66 50 34; L 43 55 43 45; L 57 55 57 45; L 29 62 20 62 20 38 29 38; L 71 62 80 62 80 38 71 38; L 42 74 42 93; L 58 74 58 93" },
            { "temperature", "A 50 24 16 -240 60; L 42 38 42 82; L 58 38 58 82; A 50 82 8 0 180; C 50 24 7; L 50 31 50 62; L 68 52 78 52; L 68 66 78 66; L 68 80 78 80" },
            { "seismic", "L 6 50 24 50 32 68 42 20 52 84 62 32 70 50 94 50" },
            { "barometer", "C 50 50 38; L 50 50 66 70; C 50 50 5; L 50 88 50 78; L 12 50 22 50; L 88 50 78 50; L 24 24 30 30; L 76 24 70 30" },
            { "pressure", "C 50 50 38; L 50 50 66 70; C 50 50 5; L 50 88 50 78; L 12 50 22 50; L 88 50 78 50; L 24 24 30 30; L 76 24 70 30" },
            { "gravity", "L 50 92 50 46; L 36 60 50 46 64 60; A 50 -34 66 48 132; L 24 80 24 62; L 76 80 76 62" },
            { "materials", "L 42 88 42 58 18 14 82 14 58 58 58 88; L 35 88 65 88; L 30 36 70 36; C 44 25 4; C 60 27 3" },
            { "atmosphere", "L 10 64 60 64; A 60 75 11 -90 150; L 10 48 76 48; A 76 37 11 -150 90; L 10 32 46 32; A 46 21 11 -150 90" },
            { "weather", "A 32 48 16 90 270; L 32 32 72 32; A 72 47 15 -90 85; A 52 61 20 5 170; L 36 22 31 9; L 53 22 48 9; L 70 22 65 9" },
            { "telescope", "L 34.6 42.7 78.7 66.1 70.3 82.0 26.1 58.6 34.6 42.7; L 80.4 63.0 91.8 69.2 80.1 91.2 68.6 85.1 80.4 63.0; L 19.7 38.7 32.9 45.8 27.8 55.5 14.5 48.4 19.7 38.7; L 12.6 37.2 18.7 40.5 15.5 46.7 9.3 43.4 12.6 37.2; C 47 47 3.5; L 45 44 27 6; L 47 43 47 6; L 49 44 67 6" },
            { "magnetometer", "L 24 86 24 46; A 50 46 26 180 360; L 76 86 76 46; L 42 86 42 46; A 50 46 8 180 360; L 58 86 58 46; L 24 86 42 86; L 58 86 76 86; L 24 70 42 70; L 58 70 76 70" },
            { "sample", "L 18 22 12 42 28 66 54 72 80 54 88 28 70 12 34 12 18 22; L 28 66 42 46 64 42 80 54; L 42 46 34 12; L 64 42 70 12" },
            { "", "C 50 50 6; E 50 50 40 15 0; E 50 50 40 15 60; E 50 50 40 15 120" }
        };
        static readonly string[,] Planets =
        {
            { "Sun", "C 50 50 21; L 50 80 50 94; L 50 20 50 6; L 80 50 94 50; L 20 50 6 50; L 71 71 81 81; L 29 29 19 19; L 71 29 81 19; L 29 71 19 81" },
            { "Kerbin", "C 50 50 40; L 14 66 26 62 34 68 46 64 50 54 40 48 38 36 28 32 24 42 11 46; L 60 88 58 78 68 70 80 76; L 89 56 76 56 66 46 70 34 78 32 82 26" },
            { "Mun", "C 50 50 40; C 36 64 10; C 64 52 7; C 44 32 8; C 66 74 4; C 24 44 3.5; C 68 28 4" },
            { "Minmus", "C 50 50 40; L 14 66 28 58 42 64 56 56 70 62 87 64; L 11 44 26 38 40 44 56 36 72 42 89 40; L 28 17 42 24 58 18 70 16" },
            { "Duna", "C 50 50 40; L 21 77 36 72 50 76 64 71 79 77; L 24 20 40 26 58 22 75 19; L 14 52 32 46 48 54 64 46 80 50; L 40 51 44 42 52 38" },
            { "Ike", "C 50 50 40; C 40 60 14; C 40 60 6; C 66 38 7; C 34 30 4; C 68 68 3.5" },
            { "Eve", "C 50 50 40; E 50 52 25 13 20; E 50 52 12 5 20; L 17 28 36 22 58 24; L 48 84 64 80 80 72" },
            { "Moho", "C 50 50 40; C 32 58 6; C 52 70 5; C 62 46 9; C 40 34 5; C 72 68 3; C 60 24 4; C 22 44 2.5" },
            { "Jool", "C 50 50 40; L 17 73 83 73; L 11 60 89 60; L 11 42 89 42; L 18 26 82 26; E 62 51 11 5 0" },
            { "Laythe", "C 50 50 40; C 36 62 7; C 60 68 4; C 66 46 6; L 16 40 24 44 32 40 40 44 48 40; L 34 26 42 30 50 26 58 30 66 26" },
            { "Vall", "C 50 50 40; L 24 80 34 62 28 46 42 32 38 12; L 34 62 56 58 66 74 62 88; L 56 58 70 42 88 40; L 42 32 58 28 68 16" },
            { "Tylo", "C 50 50 40; C 42 56 17; C 42 56 9; C 70 34 6; C 70 72 4" },
            { "Dres", "C 50 50 40; L 12 58 30 54 46 60 66 50 88 54; L 14 50 32 46 48 52 66 42 88 46; C 40 28 6; C 58 76 5" },
            { "Eeloo", "C 50 50 40; L 16 70 48 50 86 66; L 48 50 40 12; L 48 50 62 88; L 66 58 80 26" },
            { "Gilly", "L 22 34 16 54 32 74 50 70 72 82 86 60 74 44 78 26 54 18 36 26 22 34; C 42 52 6; C 64 58 4" },
            { "Bop", "L 24 24 14 48 24 72 50 84 76 74 86 50 72 38 74 20 48 14 24 24; C 40 56 9; C 62 62 5; C 48 30 5" },
            { "Pol", "L 26 22 14 46 28 60 26 78 48 84 58 74 78 76 86 50 76 36 78 20 52 16 26 22; L 38 34 44 46 50 34; L 56 46 62 58 68 46" }
        };

        public static Texture2D Experiment(string id)
        {
            string key = "";
            for (int n = 0; n < Experiments.GetLength(0) && key == ""; n++)
                if (Experiments[n, 0] != "" && id.IndexOf(Experiments[n, 0], StringComparison.OrdinalIgnoreCase) >= 0) key = Experiments[n, 0];
            return Get("e:" + key, () => Find(Experiments, key));
        }
        public static Texture2D Planet(string name) { return Get("p:" + name, () => Find(Planets, name) ?? Invent(name)); }

        static string Find(string[,] t, string key)
        {
            for (int n = 0; n < t.GetLength(0); n++) if (t[n, 0] == key) return t[n, 1];
            return null;
        }
        // Planeta de outro mod: crateras sorteadas pelo nome, sempre iguais para o mesmo planeta
        static string Invent(string name)
        {
            int seed = 17; foreach (char c in name) seed = unchecked(seed * 31 + c);
            var r = new System.Random(seed); string s = "C 50 50 40";
            for (int n = 0; n < 5; n++)
            {
                double a = (n + r.NextDouble()) * Math.PI * 2 / 5, d = 10 + r.NextDouble() * 14;
                s += string.Format(CultureInfo.InvariantCulture, "; C {0:F0} {1:F0} {2:F0}", 50 + Math.Cos(a) * d, 50 + Math.Sin(a) * d, 3 + r.Next(6));
            }
            return s;
        }
        static Texture2D Get(string key, Func<string> art)
        {
            Texture2D t;
            if (!cache.TryGetValue(key, out t) || t == null) cache[key] = t = Draw(art());
            return t;
        }

        static Texture2D Draw(string art)
        {
            var a = new List<Vector2>(); var b = new List<Vector2>();
            foreach (var part in art.Split(';'))
            {
                var w = part.Trim().Split(' '); var v = w.Skip(1).Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
                if (w[0] == "L") for (int n = 0; n + 3 < v.Length; n += 2) { a.Add(new Vector2(v[n], v[n + 1])); b.Add(new Vector2(v[n + 2], v[n + 3])); }
                else
                {
                    float rx = v[2], ry = w[0] == "E" ? v[3] : rx, from = w[0] == "A" ? v[3] : 0, to = w[0] == "A" ? v[4] : 360, turn = w[0] == "E" ? v[4] : 0;
                    int steps = Mathf.Max(10, (int)(Mathf.Max(rx, ry) * 1.2f)); Vector2 last = Vector2.zero;
                    for (int n = 0; n <= steps; n++)
                    {
                        float g = Mathf.Lerp(from, to, n / (float)steps) * Mathf.Deg2Rad, x = Mathf.Cos(g) * rx, y = Mathf.Sin(g) * ry, c = Mathf.Cos(turn * Mathf.Deg2Rad), s = Mathf.Sin(turn * Mathf.Deg2Rad);
                        var p = new Vector2(v[0] + x * c - y * s, v[1] + x * s + y * c);
                        if (n > 0) { a.Add(last); b.Add(p); }
                        last = p;
                    }
                }
            }
            var px = new Color32[Size * Size]; const float k = 100f / Size;
            for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++)
            {
                var p = new Vector2((x + 0.5f) * k, (y + 0.5f) * k); float best = 1e9f;
                for (int n = 0; n < a.Count; n++)
                {
                    Vector2 d = b[n] - a[n], q = p - a[n]; float u = Mathf.Clamp01(Vector2.Dot(q, d) / Mathf.Max(1e-6f, d.sqrMagnitude));
                    best = Mathf.Min(best, (q - d * u).sqrMagnitude);
                }
                px[y * Size + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01((Pen - Mathf.Sqrt(best)) / k + 0.5f)));
            }
            var t = new Texture2D(Size, Size, TextureFormat.RGBA32, true); t.SetPixels32(px); t.Apply(true); t.filterMode = FilterMode.Trilinear; t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }
    }
}
