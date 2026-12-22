using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Relab
{
    // Bolhas de refrigerante do painel do laboratório. É uma animação gravada (PluginData/bubbles.bin, feita por tools/grava.py), que se repete sem emenda.
    // Cada grupo da gravação é a história inteira de uma bolha que chega ao átomo, com todas as que se juntaram nela; por isso dá para saber quantas faltam.
    // Medidas no painel, com o centro no zero; 30 quadros por segundo.
    class Bubbles
    {
        class Track { public int start, air; public Vector3[] at; } // "air" = quadro em que sai do líquido; at = x, y, raio
        class Group { public int start; public Track[] tracks; }
        class Live { public Group group; public float from; public bool caught; public Vector3 at; } // "caught" = já encostou no átomo, que a puxa para dentro
        static Group[] tape; static int loop;

        public static readonly Vector2 Atom = new Vector2(500, 112);
        public float Reach = 132; public bool Flow; // o átomo pega quem chega a "Reach" dele; "Flow" = saem bolhas novas
        public int Touches { get; private set; }
        public int Left { get { int n = 0; foreach (var l in live) if (!l.caught) n++; return n; } } // quantas ainda vão encostar
        // Segundos até a última encostar, sem nenhuma nova: a contagem na tela termina junto com ela
        public float Last
        {
            get
            {
                float far = 0;
                foreach (var l in live)
                {
                    if (l.caught) continue; var t = l.group.tracks[0]; int n = Mathf.Max(t.air, 0);
                    while (n < t.at.Length - 1 && ((Vector2)t.at[n] - Atom).magnitude >= Reach + t.at[n].z * 0.5f) n++;
                    far = Mathf.Max(far, l.from + t.start + n - clock);
                }
                return far / (30 * Rest);
            }
        }
        public const float Rest = 2.2f; // ritmo das que sobraram quando nenhuma nova sai
        readonly List<Live> live = new List<Live>(); readonly List<Vector3> outside = new List<Vector3>(); float clock, turn; int next; bool flowing;

        public Bubbles() { if (tape == null) Read(); }
        static void Read()
        {
            tape = new Group[0]; var f = Path.Combine(KSPUtil.ApplicationRootPath, "GameData/Relab/PluginData/bubbles.bin");
            try
            {
                using (var r = new BinaryReader(File.OpenRead(f)))
                {
                    var all = new Group[r.ReadUInt16()]; loop = r.ReadUInt16();
                    for (int n = 0; n < all.Length; n++)
                    {
                        var g = all[n] = new Group { start = r.ReadUInt16() }; g.tracks = new Track[r.ReadUInt16()];
                        for (int k = 0; k < g.tracks.Length; k++)
                        {
                            var t = g.tracks[k] = new Track { start = r.ReadUInt16() }; t.at = new Vector3[r.ReadUInt16()]; t.air = r.ReadUInt16();
                            for (int i = 0; i < t.at.Length; i++) t.at[i] = new Vector3(r.ReadInt16() / 40f, r.ReadInt16() / 40f, r.ReadByte() / 14f);
                        }
                    }
                    tape = all;
                }
            }
            catch (Exception e) { Debug.LogError("[Relab] bubbles.bin: " + e.Message); }
        }
        // Abrir a janela com o laboratório trabalhando já mostra o painel cheio
        public void Fill() { Flow = true; for (int n = 0; n < 390; n++) Go(1 / 30f); }
        public void Go(float seconds)
        {
            if (tape.Length == 0) return;
            clock += seconds * 30;
            if (Flow && !flowing) turn = clock - tape[next].start; // continua a fita de onde parou
            flowing = Flow;
            while (Flow && clock >= turn + tape[next].start)
            {
                live.Add(new Live { group = tape[next], from = turn }); if (++next < tape.Length) continue;
                next = 0; turn += loop;
            }
            float pull = Mathf.Pow(0.78f, seconds * 60), shrink = Mathf.Pow(0.86f, seconds * 60); Vector3 atom = Atom;
            foreach (var l in live)
            {
                if (l.caught) { float r = l.at.z * shrink; l.at = atom + (l.at - atom) * pull; l.at.z = r; continue; }
                int i; var t = l.group.tracks[0]; Vector3 p; if (!At(l, t, true, out p, out i) || i < t.air || ((Vector2)p - Atom).magnitude >= Reach + p.z * 0.5f) continue;
                l.caught = true; l.at = p; Touches++;
            }
            live.RemoveAll(l => l.caught && l.at.z < 0.6f);
        }
        public void Clear() { live.Clear(); flowing = false; next = 0; }
        bool At(Live l, Track t, bool stay, out Vector3 p, out int i)
        {
            float f = clock - l.from - t.start; p = Vector3.zero; i = (int)f; if (f < 0 || t.at.Length == 0) return false;
            if (i >= t.at.Length) { if (!stay) return false; i = t.at.Length - 1; f = i; }
            p = Vector3.Lerp(t.at[i], t.at[Mathf.Min(i + 1, t.at.Length - 1)], f - i); return true;
        }
        // As do líquido são furos da cor do painel; as de fora, da cor do frasco
        public void Draw(MapLines lines, Color c)
        {
            outside.Clear();
            foreach (var l in live)
            {
                if (l.caught) outside.Add(l.at);
                for (int n = l.caught ? 1 : 0; n < l.group.tracks.Length; n++)
                {
                    Vector3 p; int i; var t = l.group.tracks[n]; if (!At(l, t, n == 0, out p, out i) || p.z <= 0.7f) continue;
                    if (i >= t.air) outside.Add(p); else lines.Dot(p, p.z, Ui.Card);
                }
            }
            foreach (var p in outside) lines.Dot(p, p.z, c); // por cima das do líquido
        }
    }
}
