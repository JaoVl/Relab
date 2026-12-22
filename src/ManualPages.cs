using System;
using System.Collections.Generic;
using UnityEngine;

namespace Relab
{
    // Onde uma página do manual é desenhada: no jogo (Manual.cs) ou na prévia fora dele (tools/manual). Centro no zero, y para cima, página de 1600 x 1200.
    abstract class Sheet
    {
        public enum Side { Left, Center, Right }
        public abstract string L(string key, params string[] a);
        public abstract string Experiment(string id);
        public abstract string Node { get; } // o nó da árvore onde está o Analisador
        public abstract Sheet Card(float x, float y, float w, float h, Color c); // recorta o que sai da borda
        public abstract void Frame(float x, float y, float w, float h, Color c);
        // Texto de uma linha fica no meio da altura; o de várias começa em cima
        public abstract void Text(float x, float y, float w, float h, float size, Color c, string s, Side side = Side.Left);
        public abstract void Icon(string file, float x, float y, float w, float h, Color c, float turn = 0);
        public abstract void Photo(string file, float w, float h); // cobre o cartão inteiro
        public abstract void Line(Vector2 a, Vector2 b, float w, Color c);
        public abstract void Arc(Vector2 center, float r, float from, float to, float w, Color c);
        public abstract void Dot(Vector2 p, float r, Color c);
    }

    // As páginas. "Pictures" = com fotos da janela do mod; sem ele, tudo é desenhado.
    static class ManualPages
    {
        public static bool Pictures = true;
        static readonly Color Space = C(8, 7, 12), Card = C(40, 38, 45), Track = C(63, 61, 68), Edge = C(84, 82, 90), Lime = C(190, 255, 0), Blue = C(77, 166, 255), Green = C(82, 178, 87), Orange = C(255, 146, 36), Yellow = C(255, 204, 64), Bright = C(236, 238, 242), Dim = C(158, 157, 168), Soft = C(204, 204, 212), Black = C(20, 22, 10);
        static Color C(byte r, byte g, byte b) { return new Color(r / 255f, g / 255f, b / 255f, 1); }
        static Color Fade(Color c, float a) { c.a = a; return c; }
        static Vector2 V(double x, double y) { return new Vector2((float)x, (float)y); }
        const float Wide = 1520;

        public static void Relay(Sheet p)
        {
            Head(p, "Relay", "symbols/antenna", "manRelay", "manRelaySub");
            if (Pictures)
            {
                var map = p.Card(-310, 235, 900, 454, Space); map.Photo("map.jpg", 900, 454); Mark(map, 1, -330, -189); Mark(map, 2, -374, 46); Mark(map, 3, 134, -189);
                p.Card(-310, -114, 900, 210, Card).Photo("signal.jpg", 900, 210); p.Card(-529, -409, 462, 346, Card).Photo("confirm.jpg", 462, 346);
                var ask = p.Card(-71, -409, 422, 346, Card); ask.Icon("symbols/antenna", 0, 108, 92, 92, Yellow); ask.Text(0, 28, 380, 48, 42, Yellow, p.L("manSignalT"), Sheet.Side.Center); ask.Text(0, -82, 382, 158, 29, Bright, p.L("manSignal"), Sheet.Side.Center);
                Step(p, 1, 460, 378, 608, 168, "manSend"); Step(p, 2, 460, 194, 608, 168, "manRoute"); Step(p, 3, 460, 10, 608, 168, "manGo");
                Tall(p, -209, "symbols/shipProbe", Orange, "manTwo"); Tall(p, -463, "symbols/bolt", Green, "manPower");
                return;
            }
            Map(p.Card(0, 252, Wide, 420, Space), p);
            Steps(p, -73, "manSend", "manRoute", "manGo", 210);
            Antenna(p.Card(-256, -308, 1008, 228, Card), p);
            var say = p.Card(512, -308, 496, 228, Card); say.Text(0, 72, 452, 48, 42, Yellow, p.L("manSignalT")); say.Text(0, -38, 452, 144, 29, Bright, p.L("manSignal"));
            Fact(p, -384, -512, 752, 148, "symbols/shipProbe", Orange, "manTwo"); Fact(p, 384, -512, 752, 148, "symbols/bolt", Green, "manPower");
        }
        public static void Lab(Sheet p)
        {
            Head(p, "Lab", "symbols/materials", "manLab", "manLabSub");
            if (Pictures)
            {
                var win = p.Card(-310, 214, 900, 496, Space); win.Photo("lab.jpg", 900, 496); Mark(win, 1, -392, -214); Mark(win, 2, 213, -18);
                var run = p.Card(-310, -148, 900, 210, Card); run.Photo("science.jpg", 900, 210); Mark(run, 3, -30, -60);
                Curve(p.Card(-310, -423, 900, 318, Card), p, 900, 318, false);
                Step(p, 1, 460, 378, 608, 168, "manData"); Step(p, 2, 460, 194, 608, 168, "manWarp"); Step(p, 3, 460, 10, 608, 168, "manFull");
                Fact(p, 460, -174, 608, 168, "symbols/clock", Lime, "manSmart"); Fact(p, 460, -341, 608, 134, "symbols/bolt", Green, "manBattery"); Fact(p, 460, -502, 608, 156, "symbols/warning", Orange, "manStop");
                return;
            }
            Flask(p.Card(0, 314, Wide, 296, Card), p);
            Steps(p, 43, "manData", "manWarp", "manFull", 210);
            Curve(p.Card(0, -248, Wide, 340, Card), p, Wide, 340, true);
            Fact(p, -384, -512, 752, 148, "symbols/bolt", Green, "manBattery"); Fact(p, 384, -512, 752, 148, "symbols/warning", Orange, "manStop");
        }
        public static void Analyzer(Sheet p)
        {
            Head(p, p.L("manPieceTab"), "symbols/sample", "manPieceT", "manPieceSub");
            if (Pictures) 
            {
                p.Card(0, 262, Wide, 400, Card).Photo("analyzer.jpg", Wide, 400); Steps(p, -43, "manUnlock", "manAttach", "manAnalyze", 178); Bars(p.Card(0, -297, Wide, 298, Card), p, 298);
                Fact(p, 0, -522, Wide, 120, "symbols/warning", Yellow, "manNote"); return;
            }
            Machine(p.Card(0, 300, Wide, 324, Card), p); Steps(p, 17, "manUnlock", "manAttach", "manAnalyze", 210); Bars(p.Card(0, -248, Wide, 296, Card), p, 296);
            Fact(p, 0, -497, Wide, 178, "symbols/warning", Yellow, "manNote");
        }

        // ---------- peças que se repetem
        // Igual ao alto da janela do mod: nome, aba acesa e título
        static void Head(Sheet p, string tab, string icon, string title, string sub)
        {
            p.Text(-600, 526, 320, 100, 96, Lime, "Relab"); var t = p.Card(-318, 526, 264, 82, Card); t.Icon(icon, -88, 0, 56, 56, Lime); t.Text(38, 0, 176, 50, 42, Lime, tab);
            p.Text(312, 548, 896, 60, 56, Bright, p.L(title)); p.Text(312, 496, 896, 38, 32, Dim, p.L(sub));
        }
        static void Mark(Sheet p, int n, float x, float y) { p.Dot(V(x, y), 31, Black); p.Dot(V(x, y), 26, Lime); p.Text(x + 1, y, 50, 44, 42, Black, n.ToString(), Sheet.Side.Center); }
        static void Steps(Sheet p, float y, string a, string b, string c, float h) { Step(p, 1, -512, y, 496, h, a); Step(p, 2, 0, y, 496, h, b); Step(p, 3, 512, y, 496, h, c); }
        static void Step(Sheet p, int n, float x, float y, float w, float h, string key)
        {
            var b = p.Card(x, y, w, h, Card); Mark(b, n, -w / 2 + 46, h / 2 - 42); b.Text(36, h / 2 - 42, w - 120, 48, 42, Bright, p.L(key + "T")); b.Text(0, -36, w - 44, h - 96, 29, Soft, p.L(key, p.Node));
        }
        static void Fact(Sheet p, float x, float y, float w, float h, string icon, Color c, string key)
        {
            var b = p.Card(x, y, w, h, Card); float s = Math.Min(84, h - 34), left = s + 52; b.Icon(icon, -w / 2 + 26 + s / 2, 0, s, s, c);
            b.Text(left / 2, h / 2 - 32, w - left - 24, 42, 36, c, p.L(key + "T")); b.Text(left / 2, -24, w - left - 24, h - 68, 28, Bright, p.L(key));
        }
        static void Tall(Sheet p, float y, string icon, Color c, string key)
        {
            var b = p.Card(460, y, 608, 238, Card); b.Icon(icon, -232, 0, 100, 100, c); b.Text(68, 84, 440, 48, 42, c, p.L(key + "T")); b.Text(68, -28, 440, 160, 30, Bright, p.L(key));
        }
        static void Dashes(Sheet p, Vector2 a, Vector2 b, float rise, Color c, float w)
        {
            var last = a; const int all = 200; float gone = 0;
            for (int n = 1; n <= all; n++) { float t = n / (float)all; var q = a + (b - a) * t + V(0, rise * 4 * t * (1 - t)); if (gone % 22 < 13) p.Line(last, q, w, c); gone += (q - last).magnitude; last = q; }
        }

        // ---------- desenhos
        static void Map(Sheet m, Sheet p)
        {
            Vector2 kerbin = V(-300, -36), mun = V(560, 26), lab = V(-404, -92), ship = V(610, -46), one = V(-20, 96), two = V(-610, 40), three = V(-150, -138);
            m.Arc(kerbin, (mun - kerbin).magnitude, -0.6f, 0.9f, 2.5f, Fade(Dim, 0.35f)); m.Arc(kerbin, 116, 0, 6.2832f, 2.5f, Fade(Dim, 0.35f));
            m.Dot(kerbin, 73, Space); m.Icon("planets/Kerbin", kerbin.x, kerbin.y, 180, 180, Dim); m.Icon("planets/Mun", mun.x, mun.y, 96, 96, Dim);
            Dashes(m, ship, one, 84, Orange, 5); Dashes(m, one, lab, 46, Orange, 5); Dashes(m, ship, two, 176, C(150, 88, 28), 5); Dashes(m, two, lab, 34, C(150, 88, 28), 5);
            Sat(m, one, Orange, "Geo 1"); Sat(m, two, Orange, "Geo 2"); Sat(m, three, Dim, "Geo 3");
            m.Dot(lab, 8, Bright); m.Text(lab.x, lab.y - 34, 260, 34, 30, Bright, "Kerbin Lab", Sheet.Side.Center); m.Dot(ship, 8, Lime); m.Text(ship.x + 6, ship.y - 34, 260, 34, 30, Lime, "Mun Station", Sheet.Side.Center);
            m.Text(-430, 180, 600, 34, 28, Dim, p.L("rlHint"));
            var send = m.Card(576, -156, 324, 76, Track); send.Text(0, 0, 300, 44, 38, Lime, p.L("rlSendAll"), Sheet.Side.Center);
            Mark(m, 1, lab.x - 104, lab.y - 30); Mark(m, 2, one.x + 62, one.y - 6); Mark(m, 3, 376, -156);
        }
        static void Sat(Sheet m, Vector2 at, Color c, string name) { m.Dot(at, 15, Space); m.Arc(at, 13, 0, 6.2832f, 3.5f, c); m.Dot(at, 5.5f, c); m.Text(at.x, at.y - 36, 160, 32, 27, c == Dim ? Dim : Bright, name, Sheet.Side.Center); }
        // O painel do envio: antena, ondas e planeta, com 84% de sinal
        static void Antenna(Sheet b, Sheet p)
        {
            Vector2 hub = V(-460, -128), globe = V(382, 124), aim = (globe - hub).normalized; const float w = 278, h = 301, reach = 165, r = 136; float turn = (float)(Math.Atan2(aim.y, aim.x) * 180 / Math.PI);
            var feed = hub + aim * reach; float far = (globe - feed).magnitude - r - 10, at = (float)Math.Atan2(aim.y, aim.x);
            for (int n = 0; n < 7; n++) { float d = 24 + (far - 24) * (n + 0.6f) / 7, open = (float)Math.Asin(Math.Min(d * 0.5f, Math.Min(34 + d * 0.07f, 84)) / d); b.Arc(feed, d, at - open, at + open, 8, Fade(Orange, Math.Min(1, (7 - n) / 2.5f))); }
            var foot = hub + aim * (reach - w / 2); b.Icon("dish", foot.x, foot.y, w, h, Orange, turn); b.Icon("tip", foot.x, foot.y, w, h, Orange, turn); b.Icon("planets/Kerbin", globe.x, globe.y, 340, 340, Orange);
            b.Text(-370, 84, 220, 34, 30, Dim, p.L("rlSignal")); b.Text(-370, 44, 220, 54, 48, Yellow, "84%");
        }
        // O painel do laboratório: frasco, bolhas e átomo
        static readonly float[] Bubbles = { -556, 42, 9, -544, 20, 6, -524, 34, 14, -492, 22, 8, -470, 40, 6, -430, 24, 13, -384, 34, 7, -350, 18, 10, -302, 30, 16, -254, 16, 7, -222, 34, 11, -170, 22, 18, -118, 36, 8, -78, 20, 12, -22, 32, 19, 36, 44, 9, 86, 34, 14, 150, 52, 21, 226, 56, 11, 288, 74, 17, 356, 84, 10 };
        static void Flask(Sheet b, Sheet p)
        {
            for (int n = 0; n < Bubbles.Length; n += 3) b.Dot(V(Bubbles[n], Bubbles[n + 1]), Bubbles[n + 2], Lime);
            b.Icon("flask", -640, -38, 240, 220, Lime); b.Icon("symbols/science", 625, 112, 300, 300, Lime); b.Arc(V(625, 112), 172, 0, 6.2832f, 8, Fade(Lime, 0.45f)); b.Arc(V(625, 112), 204, 0, 6.2832f, 8, Fade(Lime, 0.18f));
            b.Text(-585, 124, 300, 34, 30, Dim, p.L("scrData")); b.Text(-585, 84, 300, 56, 48, Bright, "64%"); b.Text(-200, 124, 300, 34, 30, Dim, p.L("scrLab")); b.Text(-200, 84, 300, 56, 48, Bright, "468");
            var e = b.Card(388, -112, 690, 38, Track); e.Card(-46, 0, 590, 30, Green); e.Text(-190, 0, 280, 30, 26, Black, p.L("manEnergy")); b.Text(180, -66, 90, 40, 34, Bright, "10x"); b.Icon("symbols/clock", 258, -66, 30, 30, Dim); b.Text(330, -66, 100, 40, 32, Bright, "357d");
        }
        // Ciência feita ao longo do tempo: a mesma conta do laboratório, com 750 dados
        static void Curve(Sheet b, Sheet p, float w, float h, bool list)
        {
            float x0 = -w / 2 + 84, y0 = -h / 2 + 56, cw = list ? 720 : w - 130, ch = h - 122; const double k = 6.62;
            Func<double, Vector2> at = t => V(x0 + cw * t, y0 + ch * (1 - Math.Exp(-k * t)));
            Vector2 half = at(Math.Log(2) / k), smart = at(-Math.Log(0.15) / k), end = at(1);
            for (int n = 0; n < 60; n++) { double t = -Math.Log(0.15) / k * (n + 0.5) / 60; var q = at(t); b.Line(V(q.x, y0), q, cw * 0.287f / 60 + 1.5f, Fade(Lime, 0.13f)); } // o trecho que vale a pena
            b.Line(V(x0, y0), V(x0 + cw + 12, y0), 3, Edge); b.Line(V(x0, y0), V(x0, y0 + ch + 14), 3, Edge);
            var last = at(0); for (int n = 1; n <= 90; n++) { var q = at(n / 90.0); b.Line(last, q, 7, q.x <= smart.x + 1 ? Lime : Dim); last = q; }
            b.Line(V(smart.x, y0), smart, 3, Fade(Lime, 0.6f)); b.Dot(half, 10, Bright); b.Dot(smart, 14, Lime); b.Dot(end, 10, Bright);
            b.Text(half.x + 66, half.y - 14, 100, 36, 31, Bright, "50%"); b.Text(smart.x + 72, smart.y - 30, 110, 44, 40, Lime, "85%"); b.Text(end.x - 50, end.y - 34, 100, 36, 31, Bright, "100%", Sheet.Side.Right);
            b.Text(x0 + cw - 130, y0 - 30, 260, 34, 28, Dim, p.L("manTime"), Sheet.Side.Right); b.Text(x0 + 116, y0 + ch + 28, 220, 34, 28, Dim, p.L("scienceT"));
            if (!list) return;
            float x = 440, y = h / 2 - 42; b.Text(x, y, 560, 48, 42, Lime, p.L("manSmartT")); b.Text(x, y - 78, 560, 100, 29, Bright, p.L("manSmart")); y -= 158;
            string[] keys = { "goalFull", "goalHalf", "goalSmart", "goalAll" };
            for (int n = 0; n < 4; n++) { bool on = n == 2; var c = b.Card(x - 142 + n % 2 * 284, y - n / 2 * 70, 272, 58, Track); if (on) b.Frame(x - 142 + n % 2 * 284, y - n / 2 * 70, 272, 58, Lime); c.Text(0, 0, 250, 36, 29, on ? Lime : Bright, p.L(keys[n]), Sheet.Side.Center); }
        }
        // A amostra entra, o carrossel gira e sai a anotação
        static void Machine(Sheet b, Sheet p)
        {
            var o = V(0, 24); Dashes(b, V(-400, 24), V(-160, 24), 0, Dim, 6); Dashes(b, V(160, 24), V(400, 24), 0, Lime, 6); b.Line(V(388, 38), V(404, 24), 6, Lime); b.Line(V(388, 10), V(404, 24), 6, Lime);
            b.Dot(o, 128, Track); b.Dot(o, 104, Space); b.Arc(o, 104, 0, 6.2832f, 5, Fade(Lime, 0.6f)); for (int n = 0; n < 8; n++) { double a = Math.PI / 8 + n * Math.PI / 4; b.Dot(o + V(Math.Cos(a), Math.Sin(a)) * 116, 5, Dim); }
            var paint = new[] { Lime, Blue, Lime, Orange, Lime, Blue }; for (int n = 0; n < 6; n++) { double a = Math.PI / 2 - n * Math.PI / 3; var d = V(Math.Cos(a), Math.Sin(a)); b.Line(o + d * 48, o + d * 82, 30, paint[n]); }
            b.Dot(o, 16, Dim); b.Icon("symbols/goo", -600, 24, 116, 116, Blue); b.Icon("symbols/sample", -476, 24, 116, 116, Blue); b.Icon("symbols/antenna", 486, 24, 132, 132, Lime); b.Icon("symbols/crewReport", 620, 24, 104, 104, Lime);
            b.Text(-538, -122, 420, 40, 34, Bright, p.L("manIn"), Sheet.Side.Center); b.Text(0, -134, 420, 40, 34, Bright, p.L("anBusy"), Sheet.Side.Center); b.Text(546, -122, 420, 40, 34, Lime, p.L("manOut"), Sheet.Side.Center);
        }
        // Quanto chega sem a peça
        static readonly string[] Ids = { "crewReport", "evaReport", "atmosphereAnalysis", "temperatureScan", "barometerScan", "seismicScan", "gravityScan", "mobileMaterialsLab", "mysteryGoo", "surfaceSample" }; static readonly int[] Parts = { 100, 100, 60, 50, 50, 45, 40, 35, 30, 25 };
        static void Bars(Sheet b, Sheet p, float h)
        {
            b.Text(-356, h / 2 - 38, 760, 48, 40, Bright, p.L("manWithout")); b.Text(560, h / 2 - 38, 360, 40, 30, Lime, p.L("manWith"), Sheet.Side.Right); float step = (h - 82) / 5;
            for (int n = 0; n < 10; n++)
            {
                float x = n < 5 ? -380 : 380, y = h / 2 - 82 - step * (n % 5) - 14; var c = Parts[n] == 100 ? Lime : Parts[n] >= 45 ? Yellow : Orange; string id = Ids[n];
                b.Icon("symbols/" + (id == "surfaceSample" ? "sample" : id == "mysteryGoo" ? "goo" : id == "mobileMaterialsLab" ? "materials" : id == "evaReport" ? "eva" : id.Replace("Analysis", "").Replace("Scan", "")), x - 338, y, 38, 38, c);
                b.Text(x - 146, y, 330, 36, 28, Bright, p.Experiment(id)); b.Line(V(x + 44, y), V(x + 254, y), 16, Track); b.Line(V(x + 44, y), V(x + 44 + 210 * Parts[n] / 100f, y), 16, c); b.Text(x + 314, y, 90, 36, 32, c, Parts[n] + "%", Sheet.Side.Right);
            }
        }
    }
}
