using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LabWarp
{
    // Arrastar pelo fundo da janela muda ela de lugar
    class WindowDrag : MonoBehaviour, IDragHandler
    {
        public System.Action<Vector2> moved;
        public void OnDrag(PointerEventData e)
        {
            var rt = (RectTransform)transform; var p = rt.anchoredPosition + e.delta / GetComponentInParent<Canvas>().scaleFactor;
            rt.anchoredPosition = p = new Vector2(Mathf.Clamp(p.x, -700, 700), Mathf.Clamp(p.y, -400, 110)); moved(p);
        }
    }

    // Janela única: experimentos à esquerda, mapa em cima à direita, botões e andamento embaixo
    class LabScreen : MonoBehaviour
    {
        const string Lock = "LabWarpScreen";
        const float X = 295, W = 1270; // coluna da direita
        static readonly Goal[] Goals = { Goal.Full, Goal.Half, Goal.Smart, Goal.All };
        static uint chosen; // lembra o laboratório entre uma abertura e outra

        LabWarpAddon addon; WarpJob job;
        List<LabInfo> labs = new List<LabInfo>(); LabInfo lab;
        ExperimentList list; MapPanel map;
        readonly Button[] goals = new Button[4]; readonly TextMeshProUGUI[] goalText = new TextMeshProUGUI[4];
        Button prev, following; Image dataRing, sciRing;
        TextMeshProUGUI title, phase, dataPct, dataSub, sciNum, sciSub, sent, left, speed, round;
        Image shade, frame; RectTransform win; RawImage sizeIcon; WindowDrag drag; Button stop; bool held;
        static Vector2 place; // onde o jogador deixou a janela
        const string FullKey = "LabWarp.TelaCheia"; bool full; // lembrada entre partidas
        float next;

        public static LabScreen Open(LabWarpAddon addon)
        {
            var go = new GameObject("LabWarpScreen", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 30000;
            var s = go.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var p = go.AddComponent<LabScreen>(); p.addon = addon; p.Build();
            return p;
        }
        void OnDestroy() { Hold(false); }
        // Com o mouse na janela, ou durante o warp, os cliques e teclas não chegam na nave
        void Hold(bool on)
        {
            if (on == held) return;
            held = on;
            if (!on) InputLockManager.RemoveControlLock(Lock);
            else InputLockManager.SetControlLock(ControlTypes.STAGING | ControlTypes.THROTTLE | ControlTypes.GROUPS_ALL | ControlTypes.CAMERACONTROLS | ControlTypes.CAMERAMODES
                | ControlTypes.MAP_TOGGLE | ControlTypes.KSC_FACILITIES | ControlTypes.TRACKINGSTATION_ALL, Lock);
        }

        public void Follow(WarpJob j) { job = j; chosen = j.LabId; Read(); }
        public void Highlight(string id) { list.Select(id); }

        TextMeshProUGUI Card(float x, float y, string label)
        {
            var b = Ui.Round(win, x, y, 310, 130, Ui.Card, false).transform;
            Ui.Txt(b, 0, 28, 290, 28, 18, Ui.Dim, label);
            return Ui.Txt(b, 0, -14, 290, 46, 30, Ui.Bright, "");
        }
        void Build()
        {
            shade = Ui.Box(transform, 0, 0, 0, 0, Color.clear); var sr = shade.rectTransform; sr.anchorMin = Vector2.zero; sr.anchorMax = Vector2.one; sr.offsetMin = sr.offsetMax = Vector2.zero;
            var back = Ui.Round(transform, place.x, place.y, 1920, 1060, Ui.Back, false); back.raycastTarget = true; win = back.rectTransform;
            drag = back.gameObject.AddComponent<WindowDrag>(); drag.moved = p => place = p;
            frame = Ui.Round(win, 0, 0, 1920, 1060, Ui.Track, true);
            Ui.Txt(win, -640, 488, 560, 50, 34, Ui.Lime, "LabWarp", TextAlignmentOptions.Left);
            title = Ui.Txt(win, X, 500, 900, 40, 28, Ui.Bright, ""); phase = Ui.Txt(win, X, 466, 900, 28, 19, Ui.Dim, "");
            prev = Ui.Btn(win, X - W / 2 + 28, 486, 56, 52, Ui.Card, () => Step(-1)); Ui.Txt(prev.transform, 0, 0, 50, 40, 28, Ui.Bright, "<");
            following = Ui.Btn(win, X + W / 2 - 164, 486, 56, 52, Ui.Card, () => Step(1)); Ui.Txt(following.transform, 0, 0, 50, 40, 28, Ui.Bright, ">");
            var x = Ui.Btn(win, X + W / 2 - 28, 486, 56, 52, Ui.Card, () => addon.Dismiss()); Ui.Txt(x.transform, 0, 0, 50, 40, 26, Ui.Bright, "X");
            var size = Ui.Btn(win, X + W / 2 - 96, 486, 56, 52, Ui.Card, () => { full = !full; PlayerPrefs.SetInt(FullKey, full ? 1 : 0); PlayerPrefs.Save(); Resize(); });
            sizeIcon = Ui.Node("tamanho", size.transform, 0, 0, 30, 30, typeof(RawImage)).GetComponent<RawImage>(); sizeIcon.raycastTarget = false; sizeIcon.color = Ui.Bright;
            full = PlayerPrefs.GetInt(FullKey, 0) == 1; Resize();
            list = new ExperimentList(win, -640, -32, 956);
            map = MapPanel.Create(win, X, 176, W, 540);
            for (int n = 0; n < 4; n++)
            {
                var g = Goals[n]; float w = (W - 36) / 4;
                goals[n] = Ui.Btn(win, X - W / 2 + w / 2 + n * (w + 12), -146, w, 80, Ui.Track, () => { if (lab != null) addon.Begin(lab, g); });
                goalText[n] = Ui.Txt(goals[n].transform, 0, 0, w - 12, 66, 21, Ui.Bright, "");
            }
            stop = Ui.Btn(win, X, -146, W, 80, Ui.Track, () => addon.StopWarp()); Ui.Txt(stop.transform, 0, 0, 600, 44, 26, Ui.Lime, Text.L("stop"));
            dataRing = Ui.Ring(win, -195, -354, 296, Ui.Lime); sciRing = Ui.Ring(win, 125, -354, 296, Ui.Blue);
            Ui.Txt(win, -195, -302, 210, 24, 17, Ui.Dim, Text.L("scrData")); Ui.Txt(win, 125, -302, 210, 24, 17, Ui.Dim, Text.L("scrLab"));
            dataPct = Ui.Txt(win, -195, -350, 240, 60, 52, Ui.Bright, ""); sciNum = Ui.Txt(win, 125, -350, 240, 60, 52, Ui.Bright, "");
            dataSub = Ui.Txt(win, -195, -400, 210, 24, 17, Ui.Dim, ""); sciSub = Ui.Txt(win, 125, -400, 210, 24, 17, Ui.Dim, "");
            sent = Card(453, -283, Text.L("scrSent")); left = Card(775, -283, Text.L("scrLeft")); speed = Card(453, -425, Text.L("scrSpeed")); round = Card(775, -425, Text.L("scrRound"));
            Read(); Update();
        }
        // Janela solta com o jogo em volta, ou tela cheia com o jogo todo coberto
        void Resize()
        {
            win.localScale = Vector3.one * (full ? 1 : 0.8f); win.anchoredPosition = full ? Vector2.zero : place;
            drag.enabled = frame.enabled = !full; sizeIcon.texture = Icons.Corners(!full); shade.color = full ? Ui.Back : Color.clear;
        }
        void Step(int d)
        {
            if (labs.Count < 2 || addon.Busy) return;
            int n = labs.FindIndex(x => x.partId == chosen); chosen = labs[(n + d + labs.Count) % labs.Count].partId; Read();
        }
        void Read()
        {
            next = Time.unscaledTime + 1f; labs = Labs.All();
            lab = labs.FirstOrDefault(x => x.partId == chosen) ?? labs.FirstOrDefault();
            if (lab != null) chosen = lab.partId;
            list.SetLab(lab); map.Show(lab == null ? null : lab.vessel);
            prev.gameObject.SetActive(labs.Count > 1); following.gameObject.SetActive(labs.Count > 1);
            title.text = lab == null ? Text.L("none") : lab.vessel.GetDisplayName() + (labs.Count > 1 ? "  (" + (labs.IndexOf(lab) + 1) + "/" + labs.Count + ")" : "");
            for (int n = 0; n < 4; n++)
            {
                var g = Goals[n]; bool can = lab != null && lab.CanWork;
                string name = Text.L(g == Goal.Full && can && !lab.FillsUp ? "goalAll" : "goal" + g);
                goalText[n].text = !can ? name : name + "\n<size=16>" + Text.ShortTime(lab.EndUT(g) - lab.Now) + "   +" + lab.Science(g).ToString("N0") + " " + Text.L("science") + "</size>";
                goals[n].interactable = can && !addon.Busy && lab.Reachable(g) && (g != Goal.Full || lab.EndUT(g) - lab.Now > 5);
            }
        }
        void Update()
        {
            if (addon == null) return;
            if (Time.unscaledTime >= next) Read();
            bool mine = job != null && lab != null && job.LabId == lab.partId, busy = addon.Busy;
            if (busy) foreach (var g in goals) g.interactable = false;
            prev.interactable = following.interactable = !busy;
            double data = mine ? job.Data : lab == null ? 0 : lab.data, sci = mine ? job.Science : lab == null ? 0 : lab.stored, cap = lab == null ? 0 : lab.cap;
            float d = mine ? job.Progress : 0;
            phase.text = mine ? job.Phase : lab == null ? "" : lab.Status; phase.color = busy ? Ui.Lime : Ui.Dim;
            dataRing.fillAmount = d; dataPct.text = (d * 100).ToString("N0") + "%"; dataSub.text = Text.L("scrRemain", data.ToString("N1"));
            sciRing.fillAmount = cap <= 0 ? 0 : (float)(sci / cap); sciNum.text = sci.ToString("N0"); sciSub.text = Text.L("scrOf", cap.ToString("N0"));
            sent.text = mine ? job.Sent.ToString("N0") : "-"; left.text = mine && busy ? Text.Time(job.TimeLeft) : "-";
            speed.text = TimeWarp.CurrentRate.ToString("N0") + "x"; round.text = mine ? job.Round.ToString() : "-";
            foreach (var g in goals) g.gameObject.SetActive(!busy);
            stop.gameObject.SetActive(busy);
            // no warp o jogo piscaria atrás da janela: escurece o fundo; fora dele o jogo fica livre em volta
            if (!full) { var c = shade.color; c.a = Mathf.MoveTowards(c.a, busy ? 0.97f : 0, Time.unscaledDeltaTime * 4); shade.color = new Color(0.03f, 0.03f, 0.045f, c.a); }
            shade.raycastTarget = busy || full;
            Hold(busy || full || RectTransformUtility.RectangleContainsScreenPoint(win, Input.mousePosition, null));
            list.Update(data);
        }
    }
}
