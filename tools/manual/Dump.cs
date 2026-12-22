// Writes what each manual page draws, one command per line, for tools/manual/preview.py. No game needed.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
namespace Relab
{
    class Dump : Sheet
    {
        public StreamWriter o; public Dictionary<string, string> words; public string way = ""; static int count;
        void Put(string kind, Color c, string text, params float[] n) { o.WriteLine(string.Join("\t", new[] { way, kind, string.Join(",", new[] { c.r, c.g, c.b, c.a }.Select(F).ToArray()), string.Join(",", n.Select(F).ToArray()), text })); }
        static string F(float f) { return f.ToString("0.###", CultureInfo.InvariantCulture); }
        public override string L(string k, params string[] a) { string s; if (!words.TryGetValue(k, out s)) { Console.WriteLine("falta " + k); return "??" + k; } for (int n = 0; n < a.Length; n++) s = s.Replace("<<" + (n + 1) + ">>", a[n]); return s; }
        public override string Experiment(string id) { string s; return words.TryGetValue("exp." + id, out s) ? s : id; }
        public override string Node { get { return "Scanning Tech"; } }
        public override Sheet Card(float x, float y, float w, float h, Color c) { var id = "c" + ++count; Put("card", c, id, x, y, w, h); return new Dump { o = o, words = words, way = id }; }
        public override void Frame(float x, float y, float w, float h, Color c) { Put("frame", c, "", x, y, w, h); }
        public override void Text(float x, float y, float w, float h, float size, Color c, string s, Side side) { Put("text", c, s, x, y, w, h, size, (int)side); }
        public override void Icon(string f, float x, float y, float w, float h, Color c, float turn) { Put("icon", c, f, x, y, w, h, turn); }
        public override void Line(Vector2 a, Vector2 b, float w, Color c) { Put("line", c, "", a.x, a.y, b.x, b.y, w); }
        public override void Arc(Vector2 p, float r, float from, float to, float w, Color c) { Put("arc", c, "", p.x, p.y, r, from, to, w); }
        public override void Dot(Vector2 p, float r, Color c) { Put("dot", c, "", p.x, p.y, r); }
        // Dump.exe <localization cfg> <output folder> <prefix> [frames of one cycle of the movement]
        static void Main(string[] a)
        {
            var words = File.ReadAllLines(a[0]).Where(l => l.Contains("#Relab_")).Select(l => l.Trim().Substring(7).Split(new[] { " = " }, 2, StringSplitOptions.None)).ToDictionary(k => k[0], k => k[1]);
            string[,] exp = { { "crewReport", "Crew Report" }, { "evaReport", "EVA Report" }, { "atmosphereAnalysis", "Atmosphere Analysis" }, { "temperatureScan", "Temperature Scan" }, { "barometerScan", "Atmospheric Pressure Scan" }, { "seismicScan", "Seismic Scan" }, { "gravityScan", "Gravity Scan" }, { "mobileMaterialsLab", "Materials Study" }, { "mysteryGoo", "Mystery Goo Observation" }, { "surfaceSample", "Surface Sample" } };
            for (int n = 0; n < exp.GetLength(0); n++) words["exp." + exp[n, 0]] = exp[n, 1];
                    int frames = a.Length > 3 ? int.Parse(a[3]) : 1;
            for (int f = 0; f < frames; f++)
                foreach (var page in new Dictionary<string, Action<Sheet>> { { "relay", ManualPages.Relay }, { "lab", ManualPages.Lab }, { "analyzer", ManualPages.Analyzer } })
                    using (var o = new StreamWriter(Path.Combine(a[1], a[2] + page.Key + (frames > 1 ? "-" + f.ToString("000") : "") + ".txt"))) { ManualPages.Phase = f / (float)frames; count = 0; page.Value(new Dump { o = o, words = words }); }
        }
    }
}
