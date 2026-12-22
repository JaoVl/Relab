using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Relab
{
    // Planeta que gira como globo: metade de uma esfera com o mapa plano da pasta planets/globe por cima. O contorno fica parado.
    class SpinPlanet : MaskableGraphic
    {
        const int Across = 40, Down = 24; const float Soft = 1.3f; // borda que some aos poucos
        // Os que têm contorno: espessura dele e tamanho do miolo, em partes do raio
        static readonly Dictionary<string, Vector2> Rims = new Dictionary<string, Vector2> { { "Kerbin", new Vector2(0.045f, 0.905f) }, { "Duna", new Vector2(0.05f, 0.975f) }, { "Laythe", new Vector2(0.05f, 0.975f) }, { "Eve", new Vector2(0.045f, 0.9775f) } };
        Texture2D map; float spin, drawn, core = 1; static Vector2[] grid; public float Rim { get; private set; }
        public override Texture mainTexture { get { return map == null ? s_WhiteTexture : map; } }

        // Falso quando o planeta não tem mapa: os irregulares e os de outros mods usam o desenho plano
        public bool Show(string name)
        {
            map = name == null ? null : Icons.File("planets/globe/" + name); enabled = map != null; if (map == null) return false;
            map.wrapModeU = TextureWrapMode.Repeat; Vector2 rim; if (!Rims.TryGetValue(name, out rim)) rim = new Vector2(0, 1);
            Rim = rim.x; core = rim.y; SetAllDirty(); return true;
        }
        public void Spin(float degrees) { spin = degrees / 360 % 1; if (Mathf.Abs(spin - drawn) * rectTransform.sizeDelta.x * Mathf.PI > 0.2f) SetVerticesDirty(); } // menos que isso não se vê
        // A esfera de raio 1, vista de frente: é sempre a mesma
        static void Grid()
        {
            grid = new Vector2[(Across + 3) * (Down + 1)]; int n = 0;
            for (int y = 0; y <= Down; y++) for (int x = -1; x <= Across + 1; x++)
            {
                float lat = (y / (float)Down - 0.5f) * Mathf.PI, lon = (Mathf.Clamp(x, 0, Across) / (float)Across - 0.5f) * Mathf.PI; grid[n++] = new Vector2(Mathf.Cos(lat) * Mathf.Sin(lon), Mathf.Sin(lat));
            }
        }
        protected override void UpdateGeometry()
        {
            Brush.Begin(); int row = Across + 3; if (map == null || !Brush.Room(row * (Down + 1), (row - 1) * Down * 2)) { Brush.End(canvasRenderer, true); return; }
            drawn = spin; if (grid == null) Grid(); float r = rectTransform.sizeDelta.x / 2 * core; Color32 full = color, clear = color; clear.a = 0;
            for (int y = 0; y <= Down; y++)
                for (int x = -1; x <= Across + 1; x++) // as colunas de fora são só a borda macia
                {
                    bool edge = x < 0 || x > Across; float u = Mathf.Clamp(x, 0, Across) / (float)Across * 0.5f + 0.25f, big = edge ? r + Soft : r; var p = grid[y * row + x + 1];
                    Brush.Point(p.x * big, p.y * big, edge ? clear : full, u - spin, y / (float)Down);
                }
            for (int y = 0; y < Down; y++) for (int x = 0; x < row - 1; x++) { int i = y * row + x; Brush.Tri(i, i + row, i + row + 1); Brush.Tri(i, i + row + 1, i + 1); }
            Brush.End(canvasRenderer, true);
        }
    }
}
