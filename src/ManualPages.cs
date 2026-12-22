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
        public abstract void Line(Vector2 a, Vector2 b, float w, Color c);
        public abstract void Arc(Vector2 center, float r, float from, float to, float w, Color c);
        public abstract void Dot(Vector2 p, float r, Color c);
    }

    // As páginas. "Pictures" = com fotos da janela do mod; sem ele, tudo é desenhado.
    static class ManualPages
    {
        static readonly Color Space = C(8, 7, 12), Card = C(40, 38, 45), Track = C(63, 61, 68), Edge = C(84, 82, 90), Lime = C(190, 255, 0), Blue = C(77, 166, 255), Green = C(82, 178, 87), Orange = C(255, 146, 36), Yellow = C(255, 204, 64), Bright = C(236, 238, 242), Dim = C(158, 157, 168), Soft = C(204, 204, 212), Black = C(20, 22, 10);
        static Color C(byte r, byte g, byte b) { return new Color(r / 255f, g / 255f, b / 255f, 1); }
        static Color Fade(Color c, float a) { c.a = a; return c; }
        static Vector2 V(double x, double y) { return new Vector2((float)x, (float)y); }
        public static float Phase = 0; // de 0 a 1, um ciclo do movimento: só a prévia animada (tools/manual) muda. No jogo a página fica parada
        const float Wide = 1520, Read = 36; // letra dos textos corridos

        public static void Relay(Sheet p)
        {
            Head(p, "Relay", "symbols/antenna", "manRelay", "manRelaySub");
            Map(p.Card(0, 262, Wide, 400, Space), p);
            Steps(p, -72, "manSend", "manRoute", "manGo", 236);
            Antenna(p.Card(-320, -311, 880, 210, Card), p);
            var say = p.Card(448, -311, 624, 210, Card); Bold(say, 0, 68, 580, 52, 46, Yellow, p.L("manSignalT"), Fat); say.Text(0, -32, 580, 126, Read, Bright, p.L("manSignal"));
            Fact(p, -384, -511, 752, 158, "symbols/shipProbe", Orange, "manTwo"); Fact(p, 384, -511, 752, 158, "symbols/bolt", Green, "manPower");
        }
        public static void Lab(Sheet p)
        {
            Head(p, "Lab", "symbols/materials", "manLab", "manLabSub");
            Flask(p.Card(0, 314, Wide, 296, Card), p);
            Steps(p, 38, "manData", "manWarp", "manFull", 224);
            Curve(p.Card(0, -254, Wide, 328, Card), p, Wide, 328);
            Fact(p, -384, -511, 752, 158, "symbols/bolt", Green, "manBattery"); Fact(p, 384, -511, 752, 158, "symbols/warning", Orange, "manStop");
        }
        public static void Analyzer(Sheet p)
        {
            Head(p, p.L("manPieceTab"), "symbols/sample", "manPieceT", "manPieceSub");
            Machine(p.Card(0, 298, Wide, 328, Card), p); Steps(p, 6, "manUnlock", "manAttach", "manAnalyze", 224); Bars(p.Card(0, -270, Wide, 296, Card), p, 296);
            Fact(p, 0, -511, Wide, 154, "symbols/warning", Yellow, "manNote");
        }

        // ---------- peças que se repetem
        // Igual ao alto da janela do mod: nome, aba acesa e título
        static void Head(Sheet p, string tab, string icon, string title, string sub)
        {
            p.Text(-600, 526, 320, 100, 96, Lime, "Relab"); var t = p.Card(-318, 526, 264, 82, Card); t.Icon(icon, -88, 0, 56, 56, Lime); t.Text(38, 0, 176, 50, 42, Lime, tab);
            Bold(p, 312, 552, 896, 64, 60, Bright, p.L(title), Fat * 1.2f); p.Text(312, 498, 896, 44, 37, Soft, p.L(sub));
        }
        // A letra do jogo é feita de pontinhos: cópias um pouco deslocadas fecham os vãos e engrossam o traço
        static void Bold(Sheet p, float x, float y, float w, float h, float size, Color c, string s, float grow, Sheet.Side side = Sheet.Side.Left)
        {
            for (int n = 0; n < 4; n++) p.Text(x + (n % 2 == 0 ? grow : -grow), y + (n < 2 ? grow : -grow), w, h, size, c, s, side);
        }
        const float Fat = 1.1f;
        // O número é desenhado com traço cheio: em pontinhos, desse tamanho, não dava para ler
        static void Mark(Sheet p, int n, float x, float y)
        {
            const float w = 6; var o = V(x, y); p.Dot(o, 33, Black); p.Dot(o, 28, Lime);
            if (n == 1) { p.Line(o + V(-5.5, 8.5), o + V(1.5, 13.5), w, Black); p.Line(o + V(1.5, 13.5), o + V(1.5, -13.5), w, Black); }
            else if (n == 2) { p.Arc(o + V(0, 5.5), 8, -0.6f, 2.9f, w, Black); p.Line(o + V(6.6, 1), o + V(-8, -13.5), w, Black); p.Line(o + V(-8, -13.5), o + V(8.5, -13.5), w, Black); }
            else { p.Arc(o + V(-0.5, 7.2), 6.6f, -1.6f, 2.7f, w, Black); p.Arc(o + V(-0.5, -6.6), 7.3f, -2.7f, 1.6f, w, Black); }
        }
        static void Steps(Sheet p, float y, string a, string b, string c, float h) { Step(p, 1, -512, y, 496, h, a); Step(p, 2, 0, y, 496, h, b); Step(p, 3, 512, y, 496, h, c); }
        static void Step(Sheet p, int n, float x, float y, float w, float h, string key)
        {
            var b = p.Card(x, y, w, h, Card); Mark(b, n, -w / 2 + 46, h / 2 - 42); Bold(b, 36, h / 2 - 42, w - 120, 52, 46, Lime, p.L(key + "T"), Fat); b.Text(0, -37, w - 40, h - 90, 40, Bright, p.L(key, p.Node));
        }
        static void Fact(Sheet p, float x, float y, float w, float h, string icon, Color c, string key)
        {
            var b = p.Card(x, y, w, h, Card); float s = Math.Min(84, h - 34), left = s + 52; b.Icon(icon, -w / 2 + 26 + s / 2, 0, s, s, c);
            Bold(b, left / 2, h / 2 - 34, w - left - 24, 48, 42, c, p.L(key + "T"), Fat); b.Text(left / 2, -26, w - left - 24, h - 66, Read, Bright, p.L(key));
        }
        static void Dashes(Sheet p, Vector2 a, Vector2 b, float rise, Color c, float w)
        {
            var last = a; const int all = 200; float gone = 0;
            for (int n = 1; n <= all; n++) { float t = n / (float)all; var q = a + (b - a) * t + V(0, rise * 4 * t * (1 - t)); if (gone % 22 < 13) p.Line(last, q, w, c); gone += (q - last).magnitude; last = q; }
        }

        // ---------- desenhos
        // Só o Geo 1 está na rota; os outros dois ficam apagados. No GIF a rota alterna: tracejada, o botão acende, e aí a linha cheia com o cometa do envio
        static void Map(Sheet m, Sheet p)
        {
            const float geo = 280; Vector2 kerbin = V(-400, -8), mun = V(562, -2), lab = kerbin + V(102, 0), ship = mun - V(88, 0), one = kerbin + V(geo * 0.88, geo * 0.475), two = kerbin + V(geo * 0.88, -geo * 0.475), three = kerbin - V(geo, 0);
            var ring = Fade(Dim, 0.35f); m.Arc(kerbin, geo, 2.55f, 8.55f, 2.5f, ring); /* aberta atrás da frase de cima */ m.Arc(kerbin, 102, 0, 6.2832f, 2.5f, ring); m.Arc(kerbin, (mun - kerbin).magnitude, -0.4f, 0.4f, 2.5f, ring);
            m.Arc(mun, 88, 0, 6.2832f, 4, Fade(Lime, 0.75f)); // a órbita da nave que envia fica verde, como no mapa do mod
            m.Icon("planets/Kerbin", kerbin.x, kerbin.y, 156, 156, Dim); m.Dot(mun, 46, Space); m.Icon("planets/Mun", mun.x, mun.y, 96, 96, Dim);
            float full = Math.Min(Step(0.42f, 0.47f), 1 - Step(0.93f, 0.98f)); var way = new List<Vector2>(); Hop(way, ship, one, 84); Hop(way, one, lab, 20);
            if (full > 0) Trail(m, way, Color.Lerp(Space, Orange, full * 0.6f), false); if (full < 1) Trail(m, way, Color.Lerp(Orange, Space, full * 0.4f), true); // os traços chegam à cor da linha: a rota nunca some
            if (Phase > 0.47f && Phase < 0.93f) Comet(m, way, (Phase - 0.47f) / 0.46f * 1.32f); // por baixo das bolinhas
            Sat(m, one, Orange, "Geo 1", 62, -34); Flash(m, one, Ago(way, 200), 14); Sat(m, two, Dim, "Geo 2", 62, 34); Sat(m, three, Dim, "Geo 3", 62, 0);
            m.Dot(lab, 9, Bright); Flash(m, lab, Ago(way, 400), 9); m.Text(lab.x + 172, lab.y, 300, 42, 38, Bright, "Kerbin Lab"); m.Dot(ship, 9, Lime); m.Text(ship.x - 172, ship.y, 300, 42, 38, Lime, "Mun Station", Sheet.Side.Right);
            m.Text(-330, 172, 800, 42, 34, Soft, p.L("rlHint"));
            float press = Math.Min(Step(0.37f, 0.40f), 1 - Step(0.44f, 0.50f)); var send = m.Card(576, -150, 324, 72, Color.Lerp(Track, Lime, press)); send.Text(0, 0, 300, 50, 44, press > 0.4f ? Space : Lime, p.L("rlSendAll"), Sheet.Side.Center);
        }
        // Quando o cometa passa, o ponto acende e solta um anel: sem isso ele parecia ignorar o satélite
        static float Ago(List<Vector2> way, int stop) { float all = 0, gone = 0; for (int n = 1; n < way.Count; n++) { all += (way[n] - way[n - 1]).magnitude; if (n == stop) gone = all; } return Phase < 0.47f ? -1 : (Phase - 0.47f) / 0.46f * 1.32f - gone / all + 0.015f; }
        static void Flash(Sheet m, Vector2 at, float ago, float r)
        {
            const float lasts = 0.30f; if (ago <= 0 || ago >= lasts) return;
            float f = ago / lasts, lit = Math.Min(1, f * 8) * (1 - f) * (1 - f); var tip = C(255, 230, 173);
            for (int n = 0; n < 7; n++) m.Dot(at, r + 34 - n * 5, Fade(Orange, 0.16f * lit));
            m.Arc(at, r + 4 + 34 * (1 - (1 - f) * (1 - f)), 0, 6.2832f, 4, Fade(tip, lit)); m.Arc(at, r, 0, 6.2832f, 4.5f, Fade(tip, Math.Min(1, lit * 1.4f))); m.Dot(at, r * 0.62f, Fade(tip, Math.Min(1, lit * 1.4f)));
        }
        static float Step(float a, float b) { return Math.Max(0, Math.Min(1, (Phase - a) / (b - a))); }
        static void Hop(List<Vector2> way, Vector2 a, Vector2 b, float rise) { for (int n = way.Count == 0 ? 0 : 1; n <= 200; n++) { float t = n / 200f; way.Add(a + (b - a) * t + V(0, rise * 4 * t * (1 - t))); } }
        static void Trail(Sheet m, List<Vector2> way, Color c, bool dashed)
        {
            float gone = 0; for (int n = 1; n < way.Count; n++) { if (!dashed || gone % 22 < 13) m.Line(way[n - 1], way[n], 5, c); gone += (way[n] - way[n - 1]).magnitude; }
        }
        static Vector2 On(List<Vector2> way, float t)
        {
            float all = 0, gone = 0; for (int n = 1; n < way.Count; n++) all += (way[n] - way[n - 1]).magnitude; t = Math.Max(0, Math.Min(1, t)) * all;
            for (int n = 1; n < way.Count; n++) { float d = (way[n] - way[n - 1]).magnitude; if (gone + d >= t) return way[n - 1] + (way[n] - way[n - 1]) * ((t - gone) / d); gone += d; }
            return way[way.Count - 1];
        }
        static void Comet(Sheet m, List<Vector2> way, float head)
        {
            var tip = C(255, 230, 173); const float tail = 0.32f; const int parts = 60;
            for (int n = 0; n < parts; n++) { float x0 = head - tail + tail * n / parts, x1 = x0 + tail / parts, k = (n + 1f) / parts; if (x1 > 0 && x0 < 1) m.Line(On(way, x0), On(way, x1), 5 + 7 * k * k, Color.Lerp(Color.Lerp(Space, Orange, 0.6f), tip, k * k)); }
            if (head > 1) return;
            var p = On(way, head); for (int n = 0; n < 6; n++) m.Dot(p, 32 - n * 4, Fade(Orange, 0.13f)); m.Dot(p, 10, tip); m.Dot(p, 6, Color.white);
        }
        static void Sat(Sheet m, Vector2 at, Color c, string name, float dx, float dy) { m.Dot(at, 17, Space); m.Arc(at, 14, 0, 6.2832f, 3.5f, c); m.Dot(at, 6, c); m.Text(at.x + dx, at.y + dy, 100, 38, 34, c == Dim ? Dim : Bright, name, Sheet.Side.Center); }
        // O painel do envio: antena, ondas e planeta, com 84% de sinal
        static void Antenna(Sheet b, Sheet p)
        {
            Vector2 hub = V(-398, -120), globe = V(330, 116), aim = (globe - hub).normalized; const float w = 278, h = 301, reach = 165, r = 136; float turn = (float)(Math.Atan2(aim.y, aim.x) * 180 / Math.PI);
            var feed = hub + aim * reach; float far = (globe - feed).magnitude - r - 10, at = (float)Math.Atan2(aim.y, aim.x);
            for (int n = 0; n < 7; n++) { float at7 = (n + 0.6f + Phase * 7) % 7, d = 24 + (far - 24) * at7 / 7, open = (float)Math.Asin(Math.Min(d * 0.5f, Math.Min(34 + d * 0.07f, 84)) / d); b.Arc(feed, d, at - open, at + open, 8, Fade(Orange, Math.Min(1, at7 / 0.6f) * Math.Min(1, (7 - at7) / 2.5f))); }
            var foot = hub + aim * (reach - w / 2); b.Icon("dish", foot.x, foot.y, w, h, Orange, turn); b.Icon("tip", foot.x, foot.y, w, h, Orange, turn); b.Icon("planets/Kerbin", globe.x, globe.y, 340, 340, Orange);
            b.Text(-330, 72, 180, 40, 36, Soft, p.L("rlSignal")); b.Text(-196, 74, 150, 58, 52, Yellow, "84%");
        }
        // O painel do laboratório: frasco, bolhas e átomo
        // o caminho começa dentro do líquido, sobe pelo gargalo, sai pela boca do frasco e chega ao átomo
        static readonly Vector2[] Path = { V(-700, -92), V(-664, -58), V(-624, -14), V(-592, 27), V(-548, 54), V(-486, 50), V(-396, 26), V(-250, 8), V(-50, 6), V(150, 28), V(310, 66), V(432, 104) };
        static readonly float[] Bubbles = { 0.00f, 0, 15, 0.034f, -13, 7, 0.062f, 9, 10, 0.112f, -5, 18, 0.156f, 14, 6, 0.190f, -10, 12, 0.236f, 6, 8, 0.272f, -6, 16, 0.326f, 13, 9, 0.360f, -12, 6, 0.398f, 3, 13, 0.446f, 14, 7 }; // onde está, quanto sai do meio, raio; repete a cada meio caminho
        static Vector2 Along(float t)
        {
            float all = 0, gone = 0; for (int n = 1; n < Path.Length; n++) all += (Path[n] - Path[n - 1]).magnitude;
            for (int n = 1; n < Path.Length; n++)
            {
                float d = (Path[n] - Path[n - 1]).magnitude, k = (t * all - gone) / d; gone += d; if (k > 1 && n < Path.Length - 1) continue;
                Vector2 p0 = Path[Math.Max(0, n - 2)], p1 = Path[n - 1], p2 = Path[n], p3 = Path[Math.Min(Path.Length - 1, n + 1)]; // curva que passa por todos os pontos
                return (p1 * 2 + (p2 - p0) * k + (p0 * 2 - p1 * 5 + p2 * 4 - p3) * (k * k) + (p1 * 3 - p0 - p2 * 3 + p3) * (k * k * k)) * 0.5f;
            }
            return Path[0];
        }
        static void Flask(Sheet b, Sheet p)
        {
            for (int n = 0; n < Bubbles.Length * 2; n += 3)
            {
                int q = n % Bubbles.Length; float t = (Bubbles[q] + (n >= Bubbles.Length ? 0.5f : 0) + Phase) % 1; var way = (Along(Math.Min(1, t + 0.004f)) - Along(Math.Max(0, t - 0.004f))).normalized;
                float open = Math.Min(1, Math.Max(0, (t - 0.12f) / 0.12f)), size = Bubbles[q + 2] * (0.6f + 0.4f * open) * Math.Min(1, t / 0.03f) * Math.Min(1, (1 - t) / 0.05f); // miúdas e juntas no gargalo, somem no átomo
                if (size > 0.5f) b.Dot(Along(t) + V(-way.y, way.x) * (Bubbles[q + 1] * (0.55f + 0.45f * open)), size, Lime);
            }
            b.Icon("flask", -640, -38, 240, 220, Lime); // como no mod: o átomo incha a cada bolha que chega e solta ondas
            float big = 0; for (int n = 0; n < Bubbles.Length * 2; n += 3) { int q = n % Bubbles.Length; float ago = (Bubbles[q] + (n >= Bubbles.Length ? 0.5f : 0) + Phase) % 1 * 8.4f; big += Bubbles[q + 2] / 18 * (float)(Math.Exp(-ago * 5) * Math.Sin(ago * 11)); }
            for (int n = 0; n < 2; n++) { float f = (n * 0.5f + 0.25f + Phase * 5) % 1; b.Arc(V(602, 112), 162 + 78 * f, 0, 6.2832f, 8, Fade(Lime, 0.6f * Math.Min(1, f * 6) * (float)Math.Pow(1 - f, 0.8))); }
            float atom = 292 * (1 + 0.13f * big); b.Icon("symbols/science", 602, 112, atom, atom, Lime);
            b.Text(-545, 118, 380, 40, 36, Soft, p.L("scrData")); b.Text(-545, 74, 380, 60, 52, Bright, "64%"); b.Text(-110, 118, 400, 40, 36, Soft, p.L("scrLab")); b.Text(-110, 74, 400, 60, 52, Bright, "468");
            var e = b.Card(388, -112, 690, 38, Track); e.Card(-46, 0, 590, 30, Green); e.Text(-120, 0, 420, 34, 30, Black, p.L("manEnergy")); b.Text(170, -66, 100, 46, 40, Bright, "10x"); b.Icon("symbols/clock", 256, -66, 34, 34, Soft); b.Text(346, -66, 130, 46, 40, Bright, "357d");
        }
        // Ciência feita ao longo do tempo: a mesma conta do laboratório, com 750 dados
        static void Curve(Sheet b, Sheet p, float w, float h)
        {
            float x0 = -w / 2 + 84, y0 = -h / 2 + 56, cw = 690, ch = h - 122; const double k = 6.62;
            Func<double, Vector2> at = t => V(x0 + cw * t, y0 + ch * (1 - Math.Exp(-k * t)));
            Vector2 half = at(Math.Log(2) / k), smart = at(-Math.Log(0.15) / k), end = at(1);
            for (int n = 0; n < 60; n++) { double t = -Math.Log(0.15) / k * (n + 0.5) / 60; var q = at(t); b.Line(V(q.x, y0), q, cw * 0.287f / 60 + 1.5f, Fade(Lime, 0.13f)); } // o trecho que vale a pena
            b.Line(V(x0, y0), V(x0 + cw + 12, y0), 3, Edge); b.Line(V(x0, y0), V(x0, y0 + ch + 14), 3, Edge);
            var last = at(0); for (int n = 1; n <= 90; n++) { var q = at(n / 90.0); b.Line(last, q, 7, q.x <= smart.x + 1 ? Lime : Dim); last = q; }
            b.Line(V(smart.x, y0), smart, 3, Fade(Lime, 0.6f)); b.Dot(half, 10, Bright); b.Dot(smart, 14, Lime); b.Dot(end, 10, Bright);
            b.Text(half.x + 78, half.y - 18, 120, 42, 38, Bright, "50%"); b.Text(smart.x + 84, smart.y - 34, 130, 52, 48, Lime, "85%"); b.Text(end.x - 60, end.y - 38, 120, 42, 38, Bright, "100%", Sheet.Side.Right);
            b.Text(x0 + cw - 130, y0 - 28, 260, 40, 36, Soft, p.L("manTime"), Sheet.Side.Right); b.Text(x0 + 130, y0 + ch + 26, 260, 40, 36, Soft, p.L("scienceT"));
            float x = 428, y = h / 2 - 38; Bold(b, x, y, 620, 52, 46, Lime, p.L("manSmartT"), Fat); b.Text(x, y - 82, 620, 100, Read, Bright, p.L("manSmart")); y -= 172;
            string[] keys = { "goalFull", "goalHalf", "goalSmart", "goalAll" };
            for (int n = 0; n < 4; n++) { bool on = n == 2; var c = b.Card(x - 158 + n % 2 * 316, y - n / 2 * 68, 304, 58, Track); if (on) b.Frame(x - 158 + n % 2 * 316, y - n / 2 * 68, 304, 58, Lime); c.Text(0, 0, 290, 42, Read, on ? Lime : Bright, p.L(keys[n]), Sheet.Side.Center); }
        }
        // A amostra entra na peça e sai a anotação.
        static void Machine(Sheet b, Sheet p)
        {
            const float y = 26; Dashes(b, V(-422, y), V(-226, y), 0, Dim, 6); Dashes(b, V(226, y), V(422, y), 0, Lime, 6); b.Line(V(408, y + 15), V(425, y), 6, Lime); b.Line(V(408, y - 15), V(425, y), 6, Lime);
            const float k = 262; b.Icon("analyzer", 0, 28, 1.32f * k, 0.88f * k, Lime);
            for (int n = 0; n < 6; n++) { double a = Math.PI / 2 - (n + Phase * 4) * Math.PI / 3; var d = V(Math.Cos(a) * 0.951, Math.Sin(a) * 0.961 - Math.Cos(a) * 0.085) * k; var o = V(-0.190 * k, 28 - 0.1612 * k); b.Line(o + d * 0.048f, o + d * 0.082f, 9, Lime); } // as amostras na janela
            b.Icon("symbols/goo", -636, y, 116, 116, Blue); b.Icon("symbols/sample", -506, y, 116, 116, Blue); b.Icon("symbols/antenna", 506, y, 132, 132, Lime); b.Icon("symbols/crewReport", 640, y, 104, 104, Lime);
            b.Text(-566, -122, 380, 48, 40, Bright, p.L("manIn"), Sheet.Side.Center); b.Text(0, -122, 420, 48, 40, Bright, p.L("anBusy"), Sheet.Side.Center); b.Text(566, -122, 380, 48, 40, Lime, p.L("manOut"), Sheet.Side.Center);
        }
        // Quanto chega sem a peça
        static readonly string[] Ids = { "crewReport", "evaReport", "atmosphereAnalysis", "temperatureScan", "barometerScan", "seismicScan", "gravityScan", "mobileMaterialsLab", "mysteryGoo", "surfaceSample" }; static readonly int[] Parts = { 100, 100, 60, 50, 50, 45, 40, 35, 30, 25 };
        static void Bars(Sheet b, Sheet p, float h)
        {
            Bold(b, -286, h / 2 - 36, 900, 52, 46, Bright, p.L("manWithout"), Fat); b.Text(510, h / 2 - 36, 460, 48, 40, Lime, p.L("manWith"), Sheet.Side.Right); float step = (h - 74) / 5;
            for (int n = 0; n < 10; n++)
            {
                float x = n < 5 ? -380 : 380, y = h / 2 - 74 - step * (n % 5) - 16; var c = Parts[n] == 100 ? Lime : Parts[n] >= 45 ? Yellow : Orange; string id = Ids[n];
                b.Icon("symbols/" + (id == "surfaceSample" ? "sample" : id == "mysteryGoo" ? "goo" : id == "mobileMaterialsLab" ? "materials" : id == "evaReport" ? "eva" : id.Replace("Analysis", "").Replace("Scan", "")), x - 338, y, 38, 38, c);
                b.Text(x - 104, y, 420, 42, 34, Bright, p.Experiment(id)); b.Line(V(x + 120, y), V(x + 256, y), 18, Track); b.Line(V(x + 120, y), V(x + 120 + 136 * Parts[n] / 100f, y), 18, c); b.Text(x + 310, y, 100, 44, 38, c, Parts[n] + "%", Sheet.Side.Right);
            }
        }
    }
}
