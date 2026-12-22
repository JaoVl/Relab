using System;
using UnityEngine;

namespace Relab
{
    // Monta os desenhos da janela em listas que ficam guardadas e vão de uma vez para a tela.
    // O caminho normal do Unity copia cada ponto para oito listas, e as linhas do mapa e da antena têm milhares deles por quadro.
    static class Brush
    {
        const int Most = 65000; // o que cabe num desenho da interface
        static Vector3[] at = new Vector3[4096]; static Vector2[] uv = new Vector2[4096]; static Color32[] ink = new Color32[4096]; static int[] tri = new int[16384];
        static int points, corners, pictured; static Mesh mesh; // "pictured" = até onde a lista de textura pode ter sobras de outro desenho
        public static int Count { get { return points; } }
        public static void Begin() { points = corners = 0; }
        // Garante o espaço de um pedaço; falso quando o desenho já está cheio
        public static bool Room(int p, int t)
        {
            if (points + p > Most) return false;
            if (points + p > at.Length) { int n = Math.Max(points + p, at.Length * 2); Array.Resize(ref at, n); Array.Resize(ref uv, n); Array.Resize(ref ink, n); }
            if (corners + t * 3 > tri.Length) Array.Resize(ref tri, Math.Max(corners + t * 3, tri.Length * 2));
            return true;
        }
        public static void Point(float x, float y, Color32 c) { at[points].x = x; at[points].y = y; ink[points++] = c; }
        public static void Point(float x, float y, Color32 c, float u, float v) { uv[points].x = u; uv[points].y = v; Point(x, y, c); }
        public static void Tri(int a, int b, int c) { tri[corners] = a; tri[corners + 1] = b; tri[corners + 2] = c; corners += 3; }
        public static void End(CanvasRenderer to, bool picture)
        {
            if (mesh == null) { mesh = new Mesh { name = "Relab", hideFlags = HideFlags.HideAndDontSave }; mesh.MarkDynamic(); }
            if (picture) pictured = Math.Max(pictured, points); else if (pictured > 0) { Array.Clear(uv, 0, Math.Min(pictured, uv.Length)); pictured = 0; }
            mesh.Clear(); if (points > 0) { mesh.SetVertices(at, 0, points); mesh.SetColors(ink, 0, points); mesh.SetUVs(0, uv, 0, points); mesh.SetTriangles(tri, 0, corners, 0, true); }
            to.SetMesh(mesh);
        }
    }
}
