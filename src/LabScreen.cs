using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Relab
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

    // A janela do mod, com as abas Lab e Relay
    class LabScreen : MonoBehaviour
    {
        const string Lock = "RelabScreen", FullKey = "Relab.TelaCheia";
        static Vector2 place; static int tab; // onde o jogador deixou a janela, e em que aba

        RelabAddon addon; LabPage lab; RelayPage relay; IPage[] pages;
        readonly Button[] tabs = new Button[2]; readonly RawImage[] tabIcons = new RawImage[2]; readonly TextMeshProUGUI[] tabText = new TextMeshProUGUI[2];
        TextMeshProUGUI title, phase, science; RawImage atom; Image shade, frame; RectTransform win; RawImage sizeIcon; WindowDrag drag; bool held, full; float next, points = float.NaN;

        public static LabScreen Open(RelabAddon addon)
        {
            var go = new GameObject("RelabScreen", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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
        public static void First(int n) { tab = n; }
        public void Follow(WarpJob j) { Tab(0); lab.Follow(j); }
        public void Highlight(string id) { if (lab != null) lab.Highlight(id); }

        void Build()
        {
            shade = Ui.Box(transform, 0, 0, 0, 0, Color.clear); var sr = shade.rectTransform; sr.anchorMin = Vector2.zero; sr.anchorMax = Vector2.one; sr.offsetMin = sr.offsetMax = Vector2.zero;
            var back = Ui.Round(transform, place.x, place.y, 1920, 1060, Ui.Back, false); back.raycastTarget = true; win = back.rectTransform;
            drag = back.gameObject.AddComponent<WindowDrag>(); drag.moved = p => place = p;
            frame = Ui.Round(win, 0, 0, 1920, 1060, Ui.Track, true);
            Ui.Txt(win, -806, 488, 232, 70, 72, Ui.Lime, "Relab", TextAlignmentOptions.Left);
            const float right = Ui.RightX + Ui.RightW / 2;
            for (int n = 0; n < 2; n++)
            {
                int k = n; tabs[n] = Ui.Btn(win, -611 + n * 172, 486, 162, 52, Ui.Track, () => Tab(k));
                tabIcons[n] = Ui.Drawing(tabs[n].transform, -48, 0, 34, n == 0 ? Icons.Experiment("mobileMaterialsLab") : Icons.Dish());
                tabText[n] = Ui.Txt(tabs[n].transform, 24, 0, 96, 38, 33, Ui.Bright, n == 0 ? "Lab" : "Relay", TextAlignmentOptions.Left);
            }
            var x = Ui.Btn(win, right - 28, 486, 56, 52, Ui.CloseBack, () => addon.Dismiss()); x.colors = Ui.Colors(Ui.CloseBack, Ui.CloseOver, Ui.CloseDown);
            Ui.Drawing(x.transform, 0, 0, 34, Icons.Cross()).color = Ui.CloseMark;
            var size = Ui.Btn(win, right - 96, 486, 56, 52, Ui.Track, () => { full = !full; PlayerPrefs.SetInt(FullKey, full ? 1 : 0); PlayerPrefs.Save(); Resize(); });
            sizeIcon = Ui.Drawing(size.transform, 0, 0, 30, null); sizeIcon.enabled = true; sizeIcon.color = Ui.Bright;
            full = PlayerPrefs.GetInt(FullKey, 0) == 1; Resize();
            slot = win.childCount; pages = new IPage[2]; Page(addon.Busy ? 0 : tab);
            title = Ui.Txt(win, Ui.RightX, 500, 950, 66, 60, Ui.Bright, ""); title.enableWordWrapping = false; phase = Ui.Txt(win, Ui.RightX, 461, 950, 34, 30, Ui.Dim, "");
            atom = Ui.Drawing(win, -316, 486, 44, Icons.Science()); atom.color = Ui.Blue; science = Ui.Txt(win, -238, 486, 100, 44, 40, Ui.Bright, "", TextAlignmentOptions.Left);
            Tab(addon.Busy ? 0 : tab);
        }
        // Cada aba só é montada quando a pessoa entra nela: a janela abre na metade do tempo, e quem usa uma só não paga pela outra
        int slot;
        void Page(int n)
        {
            if (pages[n] != null) return;
            if (n == 0) pages[0] = lab = new LabPage(addon, win); else pages[1] = relay = new RelayPage(addon, win);
            pages[n].Root.SetSiblingIndex(slot);
        }
        public void Tab(int n)
        {
            tab = n; Page(n); if (n == 0 && relay != null) relay.Dismiss();
            for (int k = 0; k < 2; k++)
            {
                if (pages[k] != null) pages[k].Root.gameObject.SetActive(k == n); tabs[k].colors = k == n ? Ui.Colors(Ui.Down, Ui.Down, Ui.Down) : Ui.Colors(Ui.Track, Ui.Over, Ui.Down);
                tabIcons[k].color = tabText[k].color = k == n ? Ui.Lime : Ui.Dim;
            }
            next = 0; Update();
        }
        // Janela solta com o jogo em volta, ou tela cheia com o jogo todo coberto
        void Resize()
        {
            win.localScale = Vector3.one * (full ? 1 : 0.8f); win.anchoredPosition = full ? Vector2.zero : place;
            drag.enabled = frame.enabled = !full; sizeIcon.texture = Icons.Corners(!full); shade.color = full ? Ui.Back : Color.clear;
        }
        void Update()
        {
            if (addon == null || pages == null) return;
            Ui.Clock();
            var page = pages[tab]; bool busy = addon.Busy;
            if (Time.unscaledTime >= next) { next = Time.unscaledTime + 1; page.Read(); }
            page.Update(title, phase); var rd = ResearchAndDevelopment.Instance; atom.enabled = science.enabled = rd != null; if (rd != null && rd.Science != points) science.text = (points = rd.Science).ToString("N0"); // total de ciência do jogador
            tabs[1].interactable = !busy;
            // no warp o jogo piscaria atrás da janela: escurece o fundo; fora dele o jogo fica livre em volta
            if (!full) { var c = shade.color; c.a = Mathf.MoveTowards(c.a, busy ? 0.97f : 0, Time.unscaledDeltaTime * 4); shade.color = new Color(0.03f, 0.03f, 0.045f, c.a); }
            shade.raycastTarget = busy || full;
            Hold(busy || full || RectTransformUtility.RectangleContainsScreenPoint(win, Ui.Mouse, null));
        }
    }
}
