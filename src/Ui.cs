using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LabWarp
{
    // Peças básicas e cores da tela
    static class Ui
    {
        public static readonly Color Back = new Color32(16, 17, 21, 255), Card = new Color32(30, 31, 38, 255), Track = new Color32(44, 46, 56, 255),
                                     Lime = new Color32(190, 255, 0, 255), Blue = new Color32(77, 166, 255, 255), Bright = new Color32(236, 238, 242, 255), Dim = new Color32(150, 155, 168, 255);
        static Sprite ring, frame, plate;

        public static RectTransform Node(string name, Transform parent, float x, float y, float w, float h, params Type[] parts)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.layer = 5;
            foreach (var p in parts) go.AddComponent(p);
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            return rt;
        }
        public static Image Box(Transform p, float x, float y, float w, float h, Color c)
        { var i = Node("box", p, x, y, w, h, typeof(Image)).GetComponent<Image>(); i.color = c; return i; }
        public static TextMeshProUGUI Txt(Transform p, float x, float y, float w, float h, float size, Color c, string s, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = Node("text", p, x, y, w, h, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            if (UISkinManager.TMPFont != null) t.font = UISkinManager.TMPFont;
            t.fontSize = size; t.color = c; t.alignment = align; t.raycastTarget = false; t.text = s;
            t.enableWordWrapping = h > size * 2; t.overflowMode = size > 40 ? TextOverflowModes.Overflow : TextOverflowModes.Ellipsis;
            return t;
        }
        public static Button Btn(Transform p, float x, float y, float w, float h, Color back, UnityEngine.Events.UnityAction click)
        {
            var b = Round(p, x, y, w, h, back, false); b.raycastTarget = true; var btn = b.gameObject.AddComponent<Button>(); btn.targetGraphic = b;
            var cs = btn.colors; cs.normalColor = new Color(0.8f, 0.8f, 0.8f); cs.highlightedColor = Color.white; cs.pressedColor = new Color(0.6f, 0.6f, 0.6f);
            cs.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f); cs.colorMultiplier = 1.25f; btn.colors = cs;
            var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
            btn.onClick.AddListener(click);
            return btn;
        }
        public static Image Ring(Transform p, float x, float y, float size, Color c)
        {
            Box(p, x, y, size, size, Track).sprite = RingSprite();
            var i = Box(p, x, y, size, size, c); i.sprite = RingSprite();
            i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Radial360; i.fillOrigin = 2; i.fillClockwise = true; i.fillAmount = 0;
            return i;
        }
        // Retângulo de cantos redondos: só o contorno, ou cheio
        public static Image Round(Transform p, float x, float y, float w, float h, Color c, bool outline)
        {
            var i = Box(p, x, y, w, h, c); i.type = Image.Type.Sliced; i.raycastTarget = false;
            i.sprite = outline ? frame ?? (frame = RoundSprite(2.5f)) : plate ?? (plate = RoundSprite(99));
            return i;
        }
        static Sprite RoundSprite(float line)
        {
            const int n = 128; const float R = 36; line *= 2; // no dobro do tamanho, para a borda sair lisa
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true); var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                var q = new Vector2(Mathf.Abs(x - 63.5f) - (64 - R), Mathf.Abs(y - 63.5f) - (64 - R));
                float d = R - new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude - Mathf.Min(Mathf.Max(q.x, q.y), 0); // distância até a borda, para dentro
                px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(d) * Mathf.Clamp01(line + 0.5f - d)));
            }
            t.SetPixels32(px); t.Apply(true); t.filterMode = FilterMode.Trilinear; t.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 200, 0, SpriteMeshType.FullRect, new Vector4(44, 44, 44, 44));
        }
        static Sprite RingSprite()
        {
            if (ring != null) return ring;
            const int n = 512; const float R = 252, r = 222;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true); var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - 255.5f) * (x - 255.5f) + (y - 255.5f) * (y - 255.5f));
                px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(R - d) * Mathf.Clamp01(d - r)));
            }
            t.SetPixels32(px); t.Apply(true); t.filterMode = FilterMode.Trilinear; t.wrapMode = TextureWrapMode.Clamp;
            return ring = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }
    }
}
