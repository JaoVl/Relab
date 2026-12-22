using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Relab
{
    // Cópia de um planeta só para o mapa: a forma e a textura dele, sem nuvens, sombras nem efeitos de outros mods.
    // Fica desligada fora da foto, então nenhuma outra câmera a vê.
    class Globe
    {
        public const int Layer = 28; // nenhuma luz do jogo ilumina esta camada
        public readonly CelestialBody body;
        readonly GameObject go; readonly MeshRenderer shape; readonly Material own; float retry; int tries; bool told;
        static readonly Dictionary<string, RenderTexture> copies = new Dictionary<string, RenderTexture>(); // valem até fechar o jogo: ao voltar de um voo o Parallax já soltou as texturas

        public Globe(CelestialBody b)
        {
            body = b; go = new GameObject("RelabPlaneta " + b.bodyName, typeof(MeshFilter), typeof(MeshRenderer)); go.layer = Layer;
            var mesh = b.scaledBody.GetComponent<MeshFilter>(); var game = b.scaledBody.GetComponent<Renderer>();
            go.GetComponent<MeshFilter>().sharedMesh = mesh == null ? null : mesh.sharedMesh;
            var r = shape = go.GetComponent<MeshRenderer>(); r.enabled = false; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var look = game == null ? null : game.sharedMaterial;
            // o material do jogo serve, menos o do Parallax, que só funciona na câmera do jogo, e o que está sem textura
            if (look != null && !look.HasProperty("_ColorMap") && b.scaledBody.GetComponent("ScaledOnDemandComponent") == null && look.HasProperty("_MainTex") && look.mainTexture != null) { r.sharedMaterial = look; return; }
            own = new Material(Shader.Find("Legacy Shaders/Diffuse"));
            var c = b.orbitDriver != null ? b.orbitDriver.orbitColor : Color.gray; own.color = new Color(c.r, c.g, c.b, 1); // até a textura chegar
            r.sharedMaterial = own;
        }
        // A textura pode sair da memória quando o planeta está longe: guarda uma cópia. "load" pede ao Parallax para carregar.
        public void Paint(bool load)
        {
            if (own == null) return; RenderTexture copy;
            if (copies.TryGetValue(body.bodyName, out copy) && copy != null && copy.IsCreated()) { if (own.mainTexture != copy) { own.mainTexture = copy; own.color = Color.white; } return; }
            if (Time.unscaledTime < retry) return;
            retry = Time.unscaledTime + (tries < 40 ? 0.25f : 5); Texture t = null;
            try { t = Source(); if (t == null && load) { tries++; Load(); t = Source(); } }
            catch (Exception e) { retry = Time.unscaledTime + 30; Debug.LogWarning("[Relab] textura de " + body.bodyName + ": " + (e.InnerException ?? e).Message); }
            if (t == null) { if (tries >= 40 && !told) { told = true; Text.Log("planeta sem textura: " + body.bodyName); } return; }
            if (copy != null) { copy.Release(); UnityEngine.Object.Destroy(copy); }
            copy = new RenderTexture(Mathf.Min(t.width, Ui.Weak ? 1024 : 2048), Mathf.Min(t.height, Ui.Weak ? 512 : 1024), 0, RenderTextureFormat.ARGB32);
            copy.useMipMap = true; copy.autoGenerateMips = true; copy.wrapMode = TextureWrapMode.Repeat; copy.filterMode = FilterMode.Trilinear; copy.anisoLevel = 4;
            var before = RenderTexture.active; Graphics.Blit(t, copy); RenderTexture.active = before;
            copies[body.bodyName] = copy; own.mainTexture = copy; own.color = Color.white; Text.Log("textura de " + body.bodyName + ": " + t.name + " " + t.width + "x" + t.height);
            try { Return(); } catch (Exception e) { Debug.LogWarning("[Relab] textura de " + body.bodyName + ": " + (e.InnerException ?? e).Message); }
        }
        // No planeta, no material que o Parallax guarda para ele, ou no arquivo que ele carregou. Textura minúscula é só a cor provisória.
        Texture Source()
        {
            var t = Map(body.scaledBody.GetComponent<Renderer>().sharedMaterial); if (t != null) return t;
            var data = Data(); if (data == null) return null;
            t = Map(data.GetType().GetField("scaledMaterial", Any).GetValue(data) as Material); if (t != null) return t;
            var h = Files(data)[Color0]; if (h == null) return null; var type = h.GetType();
            return ((bool)type.GetProperty("IsComplete").GetValue(h, null) || tries > 8) && !(bool)type.GetProperty("IsError").GetValue(h, null) ? type.GetMethod("GetTexture", Type.EmptyTypes).Invoke(h, null) as Texture : null;
        }
        const string Color0 = "_ColorMap"; readonly List<object> mine = new List<object>(); // arquivos que só foram abertos para esta cópia
        static System.Collections.IDictionary Files(object data) { return (System.Collections.IDictionary)data.GetType().GetField("loadedTextures", Any).GetValue(data); }
        static Texture Map(Material m)
        {
            if (m == null) return null; var t = m.HasProperty("_ColorMap") ? m.GetTexture("_ColorMap") : m.HasProperty("_MainTex") ? m.mainTexture : null; return t != null && t.width >= 64 ? t : null;
        }
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        // Da lista geral do Parallax: no Centro Espacial ele tira do planeta o componente que apontava para cá
        object Data()
        {
            foreach (var l in AssemblyLoader.loadedAssemblies)
            {
                var t = l.assembly.GetType("Parallax.ConfigLoader"); if (t == null) continue;
                var f = t.GetField("parallaxScaledBodies", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic); var all = f == null ? null : f.GetValue(null) as System.Collections.IDictionary; return all == null ? null : all[body.bodyName];
            }
            return null;
        }
        // No Centro Espacial o Parallax não carrega Kerbin visto de longe: pede só os arquivos, sem mexer no estado dele
        void Load()
        {
            var data = Data(); if (data == null) return; var files = Files(data); if (files.Contains(Color0)) return;
            var had = new HashSet<object>(); foreach (var k in files.Keys) had.Add(k);
            data.GetType().GetMethod("StartLoadingTextures", Any, null, Type.EmptyTypes, null).Invoke(data, null);
            foreach (var k in files.Keys) if (!had.Contains(k)) mine.Add(k);
        }
        // Copiada a textura, devolve o que abriu; se o Parallax passou a usar os arquivos, eles são dele
        void Return()
        {
            if (mine.Count == 0) return; var data = Data(); var type = data.GetType(); var files = Files(data);
            if (!(bool)type.GetProperty("Loaded", Any).GetValue(data, null) && !(bool)type.GetProperty("IsLoading", Any).GetValue(data, null))
                foreach (var k in mine) { var h = files[k] as IDisposable; if (h == null) continue; files.Remove(k); h.Dispose(); }
            mine.Clear();
        }
        // Giro próprio: igual ao do jogo, ou andando "turn" graus por conta própria enquanto o mapa está atrasado em relação ao warp
        Quaternion look; bool started;
        public void Spin(bool real, float turn)
        {
            if (real || !started) { look = body.scaledBody.transform.rotation; started = true; }
            else look = Quaternion.AngleAxis(body.rotationPeriod < 0 ? turn : -turn, Vector3.up) * look;
        }
        public void Place(Vector3 at, float grow) { var t = go.transform; t.position = at; t.rotation = look; t.localScale = body.scaledBody.transform.lossyScale * grow; }
        public void Show(bool on) { shape.enabled = on; }
        public void Destroy() { try { Return(); } catch (Exception) { } if (own != null) UnityEngine.Object.Destroy(own); UnityEngine.Object.Destroy(go); }
    }
}
