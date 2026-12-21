using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LabWarp
{
    // Foto do instrumento que faz cada experimento, tirada do modelo da peça
    static class PartPhoto
    {
        const int Layer = 31, Size = 128;
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        public static Texture2D Get(string experiment)
        {
            Texture2D t;
            if (cache.TryGetValue(experiment, out t)) return t;
            try { t = Shoot(Find(experiment)); } catch (Exception e) { Text.Log("sem foto de " + experiment + ": " + e.Message); t = null; }
            return cache[experiment] = t;
        }
        static AvailablePart Find(string experiment)
        {
            return PartLoader.LoadedPartsList.Where(p => p.iconPrefab != null && p.partPrefab != null && !p.name.StartsWith("kerbalEVA") && p.TechRequired != "Unresearcheable")
                .Where(p => p.partPrefab.FindModulesImplementing<ModuleScienceExperiment>().Any(m => m.experimentID == experiment))
                .OrderBy(p => p.partPrefab.CrewCapacity).ThenBy(p => p.partPrefab.mass).FirstOrDefault();
        }
        static Texture2D Shoot(AvailablePart part)
        {
            if (part == null) return null;
            var root = new GameObject("LabWarpPhoto"); root.transform.position = new Vector3(0, -20000, 0);
            var old = RenderTexture.active; var rt = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32);
            try
            {
                var go = (GameObject)UnityEngine.Object.Instantiate(part.iconPrefab, root.transform, false);
                go.transform.localPosition = Vector3.zero; go.SetActive(true);
                foreach (var tr in go.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = Layer;
                var rs = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
                if (rs.Length == 0) return null;
                var b = rs[0].bounds;
                foreach (var r in rs)
                {
                    b.Encapsulate(r.bounds);
                    // os materiais do ícone recortam pela janela do VAB; aqui não há recorte
                    foreach (var m in r.materials) { m.SetFloat("_MinX", -1e6f); m.SetFloat("_MinY", -1e6f); m.SetFloat("_MaxX", 1e6f); m.SetFloat("_MaxY", 1e6f); }
                }
                var c = new GameObject("cam", typeof(Camera)).GetComponent<Camera>(); c.transform.SetParent(root.transform, false); c.enabled = false;
                float size = b.extents.magnitude; var dir = new Vector3(0.6f, 0.45f, -1f).normalized;
                c.transform.position = b.center + dir * size * 4; c.transform.LookAt(b.center);
                c.orthographic = true; c.orthographicSize = size * 0.92f; c.nearClipPlane = 0.01f; c.farClipPlane = size * 9; c.cullingMask = 1 << Layer;
                c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Ui.Card; c.targetTexture = rt;
                var l = new GameObject("luz", typeof(Light)).GetComponent<Light>(); l.transform.SetParent(root.transform, false);
                l.type = LightType.Directional; l.cullingMask = 1 << Layer; l.intensity = 1.3f; l.transform.rotation = c.transform.rotation * Quaternion.Euler(20, 25, 0);
                c.Render();
                RenderTexture.active = rt;
                var t = new Texture2D(Size, Size, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, Size, Size), 0, 0); t.Apply();
                c.targetTexture = null;
                return t;
            }
            finally { RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); root.SetActive(false); UnityEngine.Object.Destroy(root); }
        }
    }
}
