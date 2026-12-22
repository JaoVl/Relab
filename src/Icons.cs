using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Relab
{
    // Símbolos e planetas prontos na pasta Icons. Só planeta de outro mod é desenhado aqui, num quadro de 100 x 100 (y para cima):
    // C x y r = círculo, L = linha
    static class Icons
    {
        const int Size = 256; const float Pen = 2.1f;
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        // Parte do nome do experimento e o símbolo dele; o que não está aqui fica com o átomo
        static readonly string[] Experiments = { "crewReport", "eva", "goo", "temperature", "seismic", "barometer", "gravity", "materials", "atmosphere", "weather", "telescope", "magnetometer", "sample" };

        static Texture2D Symbol(string name) { return File("symbols/" + name); }
        public static Texture2D Corners(bool outward) { return Symbol(outward ? "cornersOut" : "cornersIn"); } // para fora: tela cheia; para dentro: janela
        public static Texture2D Warning() { return Symbol("warning"); }
        public static Texture2D Cross() { return Symbol("cross"); }
        public static Texture2D Dish() { return Symbol("antenna"); }
        public static Texture2D Beacon() { return Symbol("beacon"); }
        public static Texture2D Clock() { return Symbol("clock"); }
        public static Texture2D Bolt() { return Symbol("bolt"); }
        public static Texture2D Science() { return Symbol("science"); }
        public static Texture2D Box() { return Symbol("box"); }
        // Símbolos dos botões da lista, traçados aqui: L x y x y... = linha
        public static Texture2D Send() { return Get("botao:enviar", () => "L 12 54 90 86 62 12 46 42 12 54; L 46 42 90 86", 4.2f, 128); }
        public static Texture2D Check() { return Get("botao:marcar", () => "L 18 50 40 28 82 72", 5.2f, 128); }
        public static Texture2D Trash() { return Get("botao:descartar", () => "L 17 73 83 73; L 38 73 40 86 60 86 62 73; L 26 73 31 13 69 13 74 73; L 42 59 43 28; L 58 59 57 28", 4.2f, 128); }
        public static Texture2D Ship(bool lab) { return Symbol(lab ? "shipLab" : "shipProbe"); }
        public static Texture2D Experiment(string id)
        {
            if (id.IndexOf("pressure", StringComparison.OrdinalIgnoreCase) >= 0) return Symbol("barometer");
            return Symbol(Experiments.FirstOrDefault(k => id.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) ?? "science");
        }
        public static Texture2D Planet(string name) { return File("planets/" + name) ?? Get("p:" + name, () => Invent(name)); }
        public static Texture2D BigPlanet(string name) { return File("planets/" + name) ?? Get("grande:" + name, () => Invent(name), 0.8f, 512); } // maior e com traço mais fino

        // Desenho pronto da pasta Icons: branco com transparência, para receber qualquer cor
        public static Texture2D File(string name)
        {
            Texture2D t; if (cache.TryGetValue("arquivo:" + name, out t) && t != null) return t;
            var f = System.IO.Path.Combine(KSPUtil.ApplicationRootPath, "GameData/Relab/Icons/" + name + ".png"); if (!System.IO.File.Exists(f)) return null;
            t = new Texture2D(2, 2, TextureFormat.RGBA32, true); t.LoadImage(System.IO.File.ReadAllBytes(f)); t.filterMode = FilterMode.Trilinear; t.wrapMode = TextureWrapMode.Clamp; return cache["arquivo:" + name] = t;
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
        static Texture2D Get(string key, Func<string> art, float pen = Pen, int size = Size)
        {
            Texture2D t;
            if (!cache.TryGetValue(key, out t) || t == null) cache[key] = t = Draw(art(), pen, size);
            return t;
        }

        static Texture2D Draw(string art, float pen, int Size)
        {
            var a = new List<Vector2>(); var b = new List<Vector2>();
            foreach (var part in art.Split(';'))
            {
                var w = part.Trim().Split(' '); var v = w.Skip(1).Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
                if (w[0] == "L") for (int n = 0; n + 3 < v.Length; n += 2) { a.Add(new Vector2(v[n], v[n + 1])); b.Add(new Vector2(v[n + 2], v[n + 3])); }
                else
                {
                    float rx = v[2], ry = w[0] == "E" ? v[3] : rx, from = w[0] == "A" ? v[3] : 0, to = w[0] == "A" ? v[4] : 360, turn = w[0] == "E" ? v[4] : 0;
                    int steps = Mathf.Max(24, (int)(Mathf.Max(rx, ry) * 2.5f)); Vector2 last = Vector2.zero;
                    for (int n = 0; n <= steps; n++)
                    {
                        float g = Mathf.Lerp(from, to, n / (float)steps) * Mathf.Deg2Rad, x = Mathf.Cos(g) * rx, y = Mathf.Sin(g) * ry, c = Mathf.Cos(turn * Mathf.Deg2Rad), s = Mathf.Sin(turn * Mathf.Deg2Rad);
                        var p = new Vector2(v[0] + x * c - y * s, v[1] + x * s + y * c);
                        if (n > 0) { a.Add(last); b.Add(p); }
                        last = p;
                    }
                }
            }
            // distância de cada ponto até a linha mais próxima; a borda some aos poucos e não fica serrilhada
            float k = 100f / Size; int reach = (int)(pen / k) + 3; var best = new float[Size * Size];
            for (int n = 0; n < best.Length; n++) best[n] = 1e9f;
            for (int n = 0; n < a.Count; n++)
            {
                Vector2 d = b[n] - a[n]; float len = Mathf.Max(1e-6f, d.sqrMagnitude);
                int x0 = Mathf.Max(0, (int)(Mathf.Min(a[n].x, b[n].x) / k) - reach), x1 = Mathf.Min(Size - 1, (int)(Mathf.Max(a[n].x, b[n].x) / k) + reach);
                int y0 = Mathf.Max(0, (int)(Mathf.Min(a[n].y, b[n].y) / k) - reach), y1 = Mathf.Min(Size - 1, (int)(Mathf.Max(a[n].y, b[n].y) / k) + reach);
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                {
                    float qx = (x + 0.5f) * k - a[n].x, qy = (y + 0.5f) * k - a[n].y, u = Mathf.Clamp01((qx * d.x + qy * d.y) / len);
                    qx -= d.x * u; qy -= d.y * u; float q = qx * qx + qy * qy; if (q < best[y * Size + x]) best[y * Size + x] = q;
                }
            }
            var px = new Color32[Size * Size];
            for (int n = 0; n < px.Length; n++) px[n] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01((pen - Mathf.Sqrt(best[n])) / k + 0.5f)));
            var t = new Texture2D(Size, Size, TextureFormat.RGBA32, true); t.SetPixels32(px); t.Apply(true); t.filterMode = FilterMode.Trilinear; t.wrapMode = TextureWrapMode.Clamp; t.mipMapBias = -0.4f;
            return t;
        }
    }
}
