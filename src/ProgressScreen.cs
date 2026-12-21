using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LabWarp
{
    // Tela cheia mostrada durante o warp: cobre o planeta piscando e mostra o andamento.
    public class ProgressScreen : MonoBehaviour
    {
        static readonly Color Back = new Color32(16, 17, 21, 255), Card = new Color32(30, 31, 38, 255), Track = new Color32(44, 46, 56, 255),
                              Lime = new Color32(190, 255, 0, 255), Blue = new Color32(77, 166, 255, 255), Text1 = new Color32(236, 238, 242, 255), Text2 = new Color32(150, 155, 168, 255);
        const string Lock = "LabWarpScreen";
        WarpJob job;
        Image dataRing, sciRing;
        TextMeshProUGUI phase, dataPct, dataSub, sciNum, sciSub, sent, left, speed, round, button;
        static Sprite ring;

        public static ProgressScreen Open(WarpJob job, UnityEngine.Events.UnityAction onButton)
        {
            var go = new GameObject("LabWarpScreen", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 30000;
            var s = go.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = 1f;
            var p = go.AddComponent<ProgressScreen>(); p.job = job; p.Build(onButton);
            InputLockManager.SetControlLock(ControlTypes.STAGING | ControlTypes.THROTTLE | ControlTypes.GROUPS_ALL, Lock);
            return p;
        }
        void OnDestroy() { InputLockManager.RemoveControlLock(Lock); }

        static Sprite Ring()
        {
            if (ring != null) return ring;
            const int n = 512; const float R = 252, r = 222;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false); var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - 255.5f) * (x - 255.5f) + (y - 255.5f) * (y - 255.5f));
                px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(R - d) * Mathf.Clamp01(d - r)));
            }
            t.SetPixels32(px); t.Apply();
            return ring = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }
        static RectTransform Node(string name, Transform parent, float x, float y, float w, float h, params Type[] parts)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.layer = 5;
            foreach (var p in parts) go.AddComponent(p);
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            return rt;
        }
        static Image Box(Transform p, float x, float y, float w, float h, Color c)
        { var i = Node("box", p, x, y, w, h, typeof(Image)).GetComponent<Image>(); i.color = c; return i; }
        static TextMeshProUGUI Txt(Transform p, float x, float y, float w, float h, float size, Color c, string s)
        {
            var t = Node("text", p, x, y, w, h, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            if (UISkinManager.TMPFont != null) t.font = UISkinManager.TMPFont;
            t.fontSize = size; t.color = c; t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false; t.text = s;
            t.enableWordWrapping = true; t.overflowMode = size > 50 ? TextOverflowModes.Overflow : TextOverflowModes.Ellipsis;
            return t;
        }
        Image RingAt(float x, float y, Color c)
        {
            Box(transform, x, y, 380, 380, Track).sprite = Ring();
            var i = Box(transform, x, y, 380, 380, c); i.sprite = Ring();
            i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Radial360; i.fillOrigin = 2; i.fillClockwise = true; i.fillAmount = 0;
            return i;
        }
        TextMeshProUGUI CardAt(float x, string label)
        {
            var b = Box(transform, x, -190, 290, 116, Card).transform;
            Txt(b, 0, 28, 270, 30, 20, Text2, label);
            return Txt(b, 0, -14, 270, 50, 32, Text1, "");
        }
        void Build(UnityEngine.Events.UnityAction onButton)
        {
            var bg = Box(transform, 0, 0, 0, 0, Back).rectTransform; bg.anchorMin = Vector2.zero; bg.anchorMax = Vector2.one; bg.offsetMin = bg.offsetMax = Vector2.zero;
            Txt(transform, 0, 470, 1400, 56, 40, Text1, job.Title);
            phase = Txt(transform, 0, 418, 1400, 40, 26, Lime, "");
            dataRing = RingAt(-250, 150, Lime); sciRing = RingAt(250, 150, Blue);
            Txt(transform, -250, 215, 280, 34, 22, Text2, Text.L("scrData")); Txt(transform, 250, 215, 280, 34, 22, Text2, Text.L("scrLab"));
            dataPct = Txt(transform, -250, 155, 300, 90, 72, Text1, ""); sciNum = Txt(transform, 250, 155, 300, 90, 72, Text1, "");
            dataSub = Txt(transform, -250, 95, 280, 34, 22, Text2, ""); sciSub = Txt(transform, 250, 95, 280, 34, 22, Text2, "");
            sent = CardAt(-465, Text.L("scrSent")); left = CardAt(-155, Text.L("scrLeft")); speed = CardAt(155, Text.L("scrSpeed")); round = CardAt(465, Text.L("scrRound"));
            Txt(transform, 0, -300, 1400, 60, 22, Text2, job.Origins == "" ? Text.L("noOrigin") : Text.L("origin", job.Origins));
            var b = Box(transform, 0, -405, 300, 64, Card); var btn = b.gameObject.AddComponent<Button>(); btn.targetGraphic = b;
            var cs = btn.colors; cs.normalColor = Color.white; cs.highlightedColor = new Color(1.5f, 1.5f, 1.5f, 1f); cs.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f); cs.colorMultiplier = 1.4f; btn.colors = cs;
            var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
            btn.onClick.AddListener(onButton);
            button = Txt(b.transform, 0, 0, 280, 50, 26, Lime, "");
            Update();
        }
        void Update()
        {
            if (job == null) return;
            float d = job.Progress; double s = job.Science;
            phase.text = job.Phase;
            dataRing.fillAmount = d; dataPct.text = (d * 100).ToString("N0") + "%"; dataSub.text = Text.L("scrRemain", job.Data.ToString("N1"));
            sciRing.fillAmount = job.Cap <= 0 ? 0 : (float)(s / job.Cap); sciNum.text = s.ToString("N0"); sciSub.text = Text.L("scrOf", job.Cap.ToString("N0"));
            sent.text = job.Sent.ToString("N0"); left.text = job.Running ? Text.Time(job.TimeLeft) : "-";
            speed.text = TimeWarp.CurrentRate.ToString("N0") + "x"; round.text = job.Round.ToString();
            button.text = Text.L(job.Running ? "stop" : "close");
        }
    }
}
