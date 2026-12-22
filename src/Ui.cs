using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Relab
{
    // Peças básicas e cores da tela
    static class Ui
    {
        public const float RightX = 295, RightW = 1270; // coluna da direita das duas abas
        // cinzas, botões e X tirados das imagens do ZTheme
        public static readonly Color Back = new Color32(26, 24, 30, 255), Card = new Color32(40, 38, 45, 255), Track = new Color32(63, 61, 68, 255), Over = new Color32(107, 106, 113, 255), Down = new Color32(33, 31, 38, 255), Edge = new Color32(39, 37, 43, 255),
                                     CloseBack = new Color32(66, 29, 30, 255), CloseOver = new Color32(104, 66, 68, 255), CloseDown = new Color32(48, 20, 21, 255), CloseMark = new Color32(226, 150, 152, 255),
                                     Lime = new Color32(190, 255, 0, 255), Blue = new Color32(77, 166, 255, 255), Green = new Color32(82, 178, 87, 255), Orange = new Color32(255, 146, 36, 255), Red = new Color32(228, 84, 80, 255), Yellow = new Color32(255, 204, 64, 255),
                                     Bright = new Color32(236, 238, 242, 255), Dim = new Color32(158, 157, 168, 255);
        static Sprite ring, frame, plate;

        // O mesmo mouse que os botões enxergam
        public static Vector2 Mouse { get { var e = UnityEngine.EventSystems.EventSystem.current; var m = e == null ? null : e.currentInputModule; return m == null ? (Vector2)Input.mousePosition : m.input.mousePosition; } }

        public static RectTransform Node(string name, Transform parent, float x, float y, float w, float h, params Type[] parts)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.layer = 5;
            foreach (var p in parts) go.AddComponent(p);
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            return rt;
        }
        // Camada própria: o que muda aqui dentro não obriga o jogo a remontar a janela inteira. Só para o que não recebe clique.
        public static void Layer(Component c) { var k = c.gameObject.AddComponent<Canvas>(); k.overrideSorting = false; k.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent; }
        // Textos e listas mudam no máximo 30 vezes por segundo; o que se move continua a cada quadro.
        // Num computador lento o ritmo cai junto com os quadros, até 8 vezes por segundo: senão tudo seria refeito em todo quadro, justo onde pesa mais
        public static float Beat { get; private set; }
        static float pace = 0.016f; static Ui() { Beat = 0.032f; }
        public static void Clock() { pace = Mathf.Lerp(pace, Mathf.Min(0.1f, Time.unscaledDeltaTime), 0.05f); Beat = pace < 0.02f ? 0.032f : Mathf.Clamp(pace * 2.6f, 0.032f, 0.125f); }
        // Placa de vídeo com pouca memória: o mapa usa imagens menores
        public static readonly bool Weak = SystemInfo.graphicsMemorySize > 0 && SystemInfo.graphicsMemorySize < 2100;
        public static Image Box(Transform p, float x, float y, float w, float h, Color c)
        { var i = Node("box", p, x, y, w, h, typeof(Image)).GetComponent<Image>(); i.color = c; return i; }
        // A fonte pontilhada do menu do jogo, em toda a tela; a hierarquia vem só do tamanho
        public static TMP_FontAsset menuFont;
        public static TextMeshProUGUI Txt(Transform p, float x, float y, float w, float h, float size, Color c, string s, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = Node("text", p, x, y, w, h, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            var font = menuFont != null ? menuFont : UISkinManager.TMPFont; if (font != null) t.font = font;
            // a caixa tem altura de sobra para a linha; o texto comprido encolhe até caber
            t.rectTransform.sizeDelta = new Vector2(w, Mathf.Max(h, size * 1.35f)); t.enableAutoSizing = true; t.fontSizeMin = size * 0.6f; t.fontSizeMax = size;
            t.fontSize = size; t.color = c; t.alignment = align; t.raycastTarget = false; t.text = s;
            t.enableWordWrapping = h > size * 2; t.overflowMode = size > 40 ? TextOverflowModes.Overflow : TextOverflowModes.Ellipsis;
            return t;
        }
        public static Button Btn(Transform p, float x, float y, float w, float h, Color back, UnityEngine.Events.UnityAction click)
        {
            var b = Round(p, x, y, w, h, Color.white, false); b.raycastTarget = true; var btn = b.gameObject.AddComponent<Button>(); btn.targetGraphic = b;
            btn.colors = Colors(back, Over, Down);
            if (back == Track) Round(b.transform, 0, 0, w, h, Edge, true);
            var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
            btn.onClick.AddListener(click);
            return btn;
        }
        // Cor parada, com o mouse em cima e apertado, como nos botões do tema
        public static ColorBlock Colors(Color normal, Color over, Color down)
        {
            var c = ColorBlock.defaultColorBlock; c.normalColor = c.selectedColor = normal; c.highlightedColor = over; c.pressedColor = down;
            c.disabledColor = new Color(normal.r, normal.g, normal.b, 0.45f); c.colorMultiplier = 1; c.fadeDuration = 0.08f;
            return c;
        }
        public static RawImage Drawing(Transform p, float x, float y, float size, Texture2D t)
        {
            var i = Node("desenho", p, x, y, size, size, typeof(RawImage)).GetComponent<RawImage>(); i.texture = t; i.enabled = t != null; i.raycastTarget = false;
            return i;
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
