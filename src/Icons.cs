using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Relab
{
    // Desenhos em linha dos experimentos e dos planetas, feitos por código num quadro de 100 x 100 (y para cima).
    // L x y x y ... = linha; C x y r = círculo; A x y r de até = arco em graus; E x y rx ry giro = elipse
    static class Icons
    {
        const int Size = 256; const float Pen = 2.1f;
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        static readonly string[,] Experiments =
        {
            // capacete e traje traçados sobre o modelo do jogo
            { "crewReport", "L 30.5 27.5 29.5 28.0 28.2 28.6 26.7 29.4 25.0 30.2 23.4 31.3 21.9 32.4 20.6 33.6 19.3 35.0 18.0 36.4 16.7 38.0 15.6 39.7 14.6 41.5 13.7 43.4 12.9 45.5 12.2 47.7 11.6 49.9 11.2 52.1 11.0 54.3 10.9 56.5 11.1 58.7 11.4 61.0 11.9 63.2 12.6 65.5 13.4 67.8 14.4 70.1 15.6 72.6 17.0 75.0 18.5 77.4 20.2 79.7 21.9 81.8 23.9 83.7 26.0 85.5 28.3 87.2 30.6 88.6 33.0 89.9 35.4 90.9 37.7 91.6 40.1 92.0 42.6 92.2 45.1 92.2 47.5 92.2 50.0 92.1 52.5 92.2 54.9 92.2 57.4 92.2 59.9 92.0 62.3 91.6 64.6 90.9 67.0 89.9 69.4 88.6 71.7 87.2 74.0 85.5 76.1 83.7 78.1 81.8 79.8 79.7 81.5 77.4 83.0 75.0 84.4 72.6 85.6 70.1 86.6 67.8 87.4 65.5 88.1 63.2 88.6 61.0 88.9 58.7 89.1 56.5 89.0 54.3 88.8 52.1 88.4 49.9 87.8 47.7 87.1 45.5 86.3 43.4 85.4 41.5 84.4 39.7 83.3 38.0 82.0 36.4 80.7 35.0 79.4 33.6 78.1 32.4 76.6 31.3 75.0 30.2 73.3 29.4 71.8 28.6 70.5 28.0 69.5 27.5 30.5 27.5; L 25.6 40.9 25.1 41.5 24.4 42.3 23.5 43.3 22.6 44.4 21.9 45.6 21.3 47.0 20.9 48.5 20.6 50.2 20.4 52.0 20.3 54.0 20.4 56.0 20.7 58.0 21.2 60.1 21.9 62.4 22.8 64.8 23.8 67.1 24.9 69.4 26.2 71.4 27.6 73.3 29.2 75.2 30.9 77.0 32.7 78.6 34.6 80.0 36.6 81.2 38.6 82.1 40.8 82.7 43.1 83.2 45.4 83.4 47.7 83.6 50.0 83.6 52.3 83.6 54.6 83.4 56.9 83.2 59.2 82.7 61.4 82.1 63.4 81.2 65.4 80.0 67.3 78.6 69.1 77.0 70.8 75.2 72.4 73.3 73.8 71.4 75.1 69.4 76.2 67.1 77.2 64.8 78.1 62.4 78.8 60.1 79.3 58.0 79.6 56.0 79.7 54.0 79.6 52.0 79.4 50.2 79.1 48.5 78.7 47.0 78.1 45.6 77.4 44.4 76.5 43.3 75.6 42.3 74.9 41.5 74.4 40.9 71.7 41.2 68.1 41.7 63.7 42.3 59.0 42.8 54.3 43.2 50.0 43.3 45.7 43.2 41.0 42.8 36.3 42.3 31.9 41.7 28.3 41.2 25.6 40.9; L 87.8 66.5 93.9 62.9 95.1 47.0 86.6 43.3; L 12.2 66.5 6.1 62.9 4.9 47.0 13.4 43.3; L 30.5 27.5 31.7 22.0 68.3 22.0 69.5 27.5; L 33.0 21.0 31.8 20.6 30.0 20.1 27.9 19.4 25.8 18.7 23.7 17.9 22.0 17.0 20.5 16.0 19.2 14.9 17.9 13.7 16.8 12.4 15.8 11.2 15.0 10.0 14.4 8.8 13.9 7.4 13.6 6.1 13.3 4.8 13.2 3.8 13.0 3.0 87.0 3.0 86.8 3.8 86.7 4.8 86.4 6.1 86.1 7.4 85.6 8.8 85.0 10.0 84.2 11.2 83.2 12.4 82.1 13.7 80.8 14.9 79.5 16.0 78.0 17.0 76.3 17.9 74.2 18.7 72.1 19.4 70.0 20.1 68.2 20.6 67.0 21.0; L 56.0 75.0 56.8 74.6 57.9 74.1 59.2 73.4 60.6 72.7 61.9 71.9 63.0 71.0 63.9 69.9 64.7 68.6 65.4 67.2 66.1 65.9 66.6 64.8 67.0 64.0" },
            { "eva", "L 35.6 49.3 34.9 49.7 33.9 50.1 32.8 50.7 31.6 51.3 30.4 52.1 29.3 52.9 28.3 53.8 27.3 54.8 26.4 55.9 25.5 57.1 24.6 58.3 23.9 59.6 23.2 61.1 22.6 62.6 22.1 64.2 21.7 65.8 21.4 67.5 21.2 69.1 21.2 70.7 21.3 72.3 21.5 74.0 21.9 75.7 22.4 77.3 23.0 79.0 23.7 80.7 24.6 82.5 25.6 84.4 26.8 86.2 28.0 87.8 29.3 89.3 30.7 90.8 32.3 92.1 34.0 93.3 35.7 94.4 37.5 95.4 39.2 96.1 40.9 96.6 42.7 96.9 44.5 97.0 46.4 97.0 48.2 97.0 50.0 97.0 51.8 97.0 53.6 97.0 55.5 97.0 57.3 96.9 59.1 96.6 60.8 96.1 62.5 95.4 64.3 94.4 66.0 93.3 67.7 92.1 69.3 90.8 70.7 89.3 72.0 87.8 73.2 86.1 74.4 84.4 75.4 82.6 76.3 80.7 77.0 79.0 77.6 77.3 78.1 75.6 78.5 74.0 78.7 72.3 78.8 70.7 78.8 69.1 78.6 67.5 78.3 65.8 77.9 64.2 77.4 62.6 76.8 61.1 76.1 59.6 75.4 58.3 74.5 57.1 73.6 55.9 72.7 54.8 71.7 53.8 70.7 52.9 69.6 52.1 68.4 51.3 67.2 50.7 66.1 50.1 65.1 49.7 64.4 49.3 35.6 49.3; L 32.0 59.2 31.6 59.6 31.1 60.2 30.5 60.9 29.8 61.8 29.3 62.7 28.8 63.7 28.6 64.8 28.3 66.1 28.2 67.4 28.1 68.8 28.2 70.3 28.4 71.8 28.8 73.4 29.3 75.1 29.9 76.8 30.7 78.5 31.5 80.2 32.5 81.7 33.5 83.1 34.6 84.5 35.9 85.8 37.2 87.0 38.7 88.0 40.1 88.9 41.6 89.6 43.2 90.0 44.9 90.4 46.6 90.6 48.3 90.7 50.0 90.7 51.7 90.7 53.4 90.6 55.1 90.4 56.8 90.0 58.4 89.6 59.9 88.9 61.3 88.0 62.8 87.0 64.1 85.8 65.3 84.5 66.5 83.1 67.5 81.7 68.5 80.2 69.3 78.5 70.1 76.8 70.7 75.1 71.2 73.4 71.6 71.8 71.8 70.3 71.9 68.8 71.8 67.4 71.7 66.1 71.4 64.8 71.2 63.7 70.7 62.7 70.2 61.8 69.5 60.9 68.9 60.2 68.4 59.6 68.0 59.2 66.0 59.4 63.3 59.8 60.1 60.2 56.7 60.6 53.2 60.9 50.0 61.0 46.8 60.9 43.3 60.6 39.9 60.2 36.7 59.8 34.0 59.4 32.0 59.2; L 77.9 78.1 82.4 75.4 83.3 63.7 77.0 61.0; L 22.1 78.1 17.6 75.4 16.7 63.7 23.0 61.0; L 35.6 49 35 45 65 45 64.4 49; L 61.8 45.0 63.2 44.9 65.1 44.9 67.3 44.8 69.7 44.6 71.8 44.3 73.6 43.8 75.0 43.1 76.3 42.2 77.4 41.1 78.4 39.9 79.1 38.7 79.5 37.5 79.7 36.2 79.5 34.7 79.2 33.2 78.7 31.7 78.0 30.4 77.1 29.4 76.1 28.8 74.7 28.3 73.2 28.0 71.6 27.8 70.2 27.7 68.9 27.7 67.8 27.8 66.7 28.1 65.7 28.5 64.8 28.9 64.1 29.2 63.6 29.4 65.9 17.9 67.1 11.6 73.6 7.6 73.6 3.0 51.2 3.0 52.4 8.8 53.5 17.9 50.0 23.7; L 38.2 45.0 36.8 44.9 34.9 44.9 32.7 44.8 30.3 44.6 28.2 44.3 26.4 43.8 25.0 43.1 23.7 42.2 22.6 41.1 21.6 39.9 20.9 38.7 20.5 37.5 20.3 36.2 20.5 34.7 20.8 33.2 21.3 31.7 22.0 30.4 22.9 29.4 23.9 28.8 25.3 28.3 26.8 28.0 28.4 27.8 29.8 27.7 31.1 27.7 32.2 27.8 33.3 28.1 34.3 28.5 35.2 28.9 35.9 29.2 36.4 29.4 34.1 17.9 32.9 11.6 26.4 7.6 26.4 3.0 48.8 3.0 47.6 8.8 46.5 17.9 50.0 23.7" },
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

        // cantos para fora: tela cheia; para dentro: janela
        public static Texture2D Corners(bool outward)
        {
            return Get("cantos" + outward, () => outward ? "L 18 40 18 18 40 18; L 60 18 82 18 82 40; L 82 60 82 82 60 82; L 40 82 18 82 18 60"
                                                         : "L 18 38 38 38 38 18; L 62 18 62 38 82 38; L 82 62 62 62 62 82; L 38 82 38 62 18 62", 4);
        }

        public static Texture2D Warning() { return Get("aviso", () => "L 50 86 8 16 92 16 50 86; L 50 62 50 40; C 50 29 2", 5); }
        public static Texture2D Cross() { return Get("x", () => "L 24 24 76 76; L 24 76 76 24", 7); }
        public static Texture2D Dish() { return Get("antena", () => "A 56 56 34 135 315; L 32 80 80 32; L 56 56 70 70; C 74 74 5; L 34 30 28 10; L 12 10 50 10", 3); }
        public static Texture2D Beacon() { return Get("antena de lado", () => "A 64 56 32 105 255; L 56 87 56 25; L 33 56 62 56; C 66 56 4; L 40 34 32 10; L 14 10 50 10", 2.4f); }
        public static Texture2D Clock() { return Get("relogio", () => "C 50 50 38; L 50 50 50 74; L 50 50 67 41", 4); }
        public static Texture2D Bolt() { return Get("raio", () => "L 58 92 26 46 48 46 40 8 74 56 52 56 58 92", 4); }
        public static Texture2D Science() { return Get("ciencia", () => "C 50 50 6; E 50 50 40 15 0; E 50 50 40 15 60; E 50 50 40 15 120", 3.4f); }
        public static Texture2D Ship(bool lab)
        {
            return lab ? Get("nave lab", () => "L 36 30 36 70 64 70 64 30 36 30; L 40 70 44 82 56 82 60 70; L 40 30 44 18 56 18 60 30; L 36 50 24 50; L 64 50 76 50; L 4 38 24 38 24 62 4 62 4 38; L 76 38 96 38 96 62 76 62 76 38; L 14 38 14 62; L 86 38 86 62; C 50 50 6")
                       : Get("nave", () => "L 38 34 38 66 62 66 62 34 38 34; L 38 50 26 50; L 62 50 74 50; L 4 38 26 38 26 62 4 62 4 38; L 74 38 96 38 96 62 74 62 74 38; L 15 38 15 62; L 85 38 85 62; A 50 92 18 215 325; L 50 66 50 74; L 44 34 50 24 56 34");
        }

        public static Texture2D Experiment(string id)
        {
            string key = "";
            for (int n = 0; n < Experiments.GetLength(0) && key == ""; n++)
                if (Experiments[n, 0] != "" && id.IndexOf(Experiments[n, 0], StringComparison.OrdinalIgnoreCase) >= 0) key = Experiments[n, 0];
            return Get("e:" + key, () => Find(Experiments, key));
        }
        // O mesmo desenho, para aparecer grande: mais pontos e traço mais fino
        public static Texture2D BigPlanet(string name) { return File("planets/" + name) ?? Get("grande:" + name, () => Find(Planets, name) ?? Invent(name), 0.8f, 512); }
        public static Texture2D Box() { return Get("pacote", () => "L 50 92 14 74 14 30 50 10 86 30 86 74 50 92; L 14 74 50 54 86 74; L 50 54 50 10", 4); }
        public static Texture2D Planet(string name) { return File("planets/" + name) ?? Get("p:" + name, () => Find(Planets, name) ?? Invent(name)); }

        // Desenho pronto da pasta Icons: branco com transparência, para receber qualquer cor
        public static Texture2D File(string name)
        {
            Texture2D t; if (cache.TryGetValue("arquivo:" + name, out t) && t != null) return t;
            var f = System.IO.Path.Combine(KSPUtil.ApplicationRootPath, "GameData/Relab/Icons/" + name + ".png"); if (!System.IO.File.Exists(f)) return null;
            t = new Texture2D(2, 2, TextureFormat.RGBA32, true); t.LoadImage(System.IO.File.ReadAllBytes(f)); t.filterMode = FilterMode.Trilinear; t.wrapMode = TextureWrapMode.Clamp; return cache["arquivo:" + name] = t;
        }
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
