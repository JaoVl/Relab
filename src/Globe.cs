using System;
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
        readonly GameObject go; readonly Material own; RenderTexture copy; float retry; int tries;

        public Globe(CelestialBody b)
        {
            body = b; go = new GameObject("RelabPlaneta " + b.bodyName, typeof(MeshFilter), typeof(MeshRenderer)); go.layer = Layer; go.SetActive(false);
            var mesh = b.scaledBody.GetComponent<MeshFilter>(); var game = b.scaledBody.GetComponent<Renderer>();
            go.GetComponent<MeshFilter>().sharedMesh = mesh == null ? null : mesh.sharedMesh;
            var r = go.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var look = game == null ? null : game.sharedMaterial;
            // o material do jogo serve, menos o do Parallax, que só funciona na câmera do jogo
            if (look != null && !look.HasProperty("_ColorMap")) { r.sharedMaterial = look; return; }
            own = new Material(Shader.Find("Legacy Shaders/Diffuse"));
            var c = b.orbitDriver != null ? b.orbitDriver.orbitColor : Color.gray; own.color = new Color(c.r, c.g, c.b, 1); // até a textura chegar
            r.sharedMaterial = own;
        }
        // A textura pode sair da memória quando o planeta está longe: guarda uma cópia. "load" pede ao Parallax para carregar.
        public void Paint(bool load)
        {
            if (own == null || (copy != null && copy.IsCreated()) || Time.unscaledTime < retry) return;
            retry = Time.unscaledTime + 1;
            var source = body.scaledBody.GetComponent<Renderer>().sharedMaterial; var t = source == null ? null : source.GetTexture("_ColorMap");
            if (t == null && load && tries++ < 5) { Load(); t = source == null ? null : source.GetTexture("_ColorMap"); }
            if (t == null) return;
            Free(); copy = new RenderTexture(Mathf.Min(t.width, 4096), Mathf.Min(t.height, 2048), 0, RenderTextureFormat.ARGB32);
            copy.useMipMap = true; copy.autoGenerateMips = true; copy.wrapMode = TextureWrapMode.Repeat; copy.filterMode = FilterMode.Trilinear; copy.anisoLevel = 4;
            var before = RenderTexture.active; Graphics.Blit(t, copy); RenderTexture.active = before;
            own.mainTexture = copy; own.color = Color.white;
        }
        void Load()
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            try
            {
                var c = body.scaledBody.GetComponent("ScaledOnDemandComponent"); if (c == null) return;
                var data = c.GetType().GetField("scaledBody", any).GetValue(c); var type = data.GetType();
                if (!(bool)type.GetProperty("Loaded", any).GetValue(data, null) && !(bool)type.GetProperty("IsLoading", any).GetValue(data, null)) type.GetMethod("Load", any, null, Type.EmptyTypes, null).Invoke(data, null);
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
        void Free() { if (copy != null) { copy.Release(); UnityEngine.Object.Destroy(copy); } copy = null; }
        public void Destroy() { Free(); if (own != null) UnityEngine.Object.Destroy(own); UnityEngine.Object.Destroy(go); }
    }
}
