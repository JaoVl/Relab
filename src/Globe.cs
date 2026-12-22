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
        readonly GameObject go; readonly Material own; float retry; int tries; bool told;
        static readonly Dictionary<string, RenderTexture> copies = new Dictionary<string, RenderTexture>(); // valem até fechar o jogo: ao voltar de um voo o Parallax já soltou as texturas

        public Globe(CelestialBody b)
        {
            body = b; go = new GameObject("RelabPlaneta " + b.bodyName, typeof(MeshFilter), typeof(MeshRenderer)); go.layer = Layer; go.SetActive(false);
            var mesh = b.scaledBody.GetComponent<MeshFilter>(); var game = b.scaledBody.GetComponent<Renderer>();
            go.GetComponent<MeshFilter>().sharedMesh = mesh == null ? null : mesh.sharedMesh;
            var r = go.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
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
            retry = Time.unscaledTime + 1; var t = Source();
            if (t == null && load && tries++ < 5) { Load(); t = Source(); }
            if (t == null) { if (tries >= 5 && !told) { told = true; Text.Log("planeta sem textura: " + body.bodyName); } return; }
            if (copy != null) { copy.Release(); UnityEngine.Object.Destroy(copy); }
            copy = new RenderTexture(Mathf.Min(t.width, 4096), Mathf.Min(t.height, 2048), 0, RenderTextureFormat.ARGB32);
            copy.useMipMap = true; copy.autoGenerateMips = true; copy.wrapMode = TextureWrapMode.Repeat; copy.filterMode = FilterMode.Trilinear; copy.anisoLevel = 4;
            var before = RenderTexture.active; Graphics.Blit(t, copy); RenderTexture.active = before;
            copies[body.bodyName] = copy; own.mainTexture = copy; own.color = Color.white; Text.Log("textura de " + body.bodyName + ": " + t.name + " " + t.width + "x" + t.height);
        }
        // No planeta, ou no material que o Parallax guarda para ele. Textura minúscula é só a cor provisória.
        Texture Source()
        {
            var t = Map(body.scaledBody.GetComponent<Renderer>().sharedMaterial); if (t != null) return t;
            var data = Data(); return data == null ? null : Map(data.GetType().GetField("scaledMaterial", Any).GetValue(data) as Material);
        }
        static Texture Map(Material m)
        {
            if (m == null) return null; var t = m.HasProperty("_ColorMap") ? m.GetTexture("_ColorMap") : m.HasProperty("_MainTex") ? m.mainTexture : null; return t != null && t.width >= 64 ? t : null;
        }
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        object Data() { var c = body.scaledBody.GetComponent("ScaledOnDemandComponent"); return c == null ? null : c.GetType().GetField("scaledBody", Any).GetValue(c); }
        void Load()
        {
            try
            {
                var data = Data(); if (data == null) return; var type = data.GetType();
                if (!(bool)type.GetProperty("Loaded", Any).GetValue(data, null) && !(bool)type.GetProperty("IsLoading", Any).GetValue(data, null)) type.GetMethod("Load", Any, null, Type.EmptyTypes, null).Invoke(data, null);
            }
            catch (Exception e) { tries = 99; Debug.LogWarning("[Relab] textura de " + body.bodyName + ": " + e.Message); }
        }
        // Giro próprio: igual ao do jogo, ou andando "turn" graus por conta própria enquanto o mapa está atrasado em relação ao warp
        Quaternion look; bool started;
        public void Spin(bool real, float turn)
        {
            if (real || !started) { look = body.scaledBody.transform.rotation; started = true; }
            else look = Quaternion.AngleAxis(body.rotationPeriod < 0 ? turn : -turn, Vector3.up) * look;
        }
        public void Place(Vector3 at, float grow) { var t = go.transform; t.position = at; t.rotation = look; t.localScale = body.scaledBody.transform.lossyScale * grow; }
        public void Show(bool on) { go.SetActive(on); }
        public void Destroy() { if (own != null) UnityEngine.Object.Destroy(own); UnityEngine.Object.Destroy(go); }
    }
}
