using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KSPAssets.KSPedia;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Relab
{
    // Põe as páginas do Relab no manual do jogo (KSPedia). O jogo só lê páginas prontas de arquivos do Unity; aqui elas são desenhadas na hora.
    [KSPAddon(KSPAddon.Startup.Instantly, true)]
    public class Manual : MonoBehaviour
    {
        const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        const string RelayPage = "RelabRelay", LabPage = "RelabLab", PiecePage = "RelabAnalyzer";
        KSPediaController seen; int wait;

        void Awake() { DontDestroyOnLoad(this); }
        void Update()
        {
            var k = KSPediaController.Instance; if (k == null || k == seen) return;
            var db = Get<KSPediaDatabase>(k, "db"); var slides = Get<Dictionary<string, GameObject>>(k, "loadedSlides");
            // espera a lista do manual e a primeira página ficarem prontas: o tamanho da nossa sai dela
            if (db == null || slides == null || db.categories.Count == 0) { wait = 0; return; }
            if (++wait < (slides.Count > 0 ? 5 : 90)) return;
            seen = k; wait = 0;
            try { Fill((KSPedia)k, db, slides); } catch (Exception e) { Text.Log("manual: " + e); }
        }
        static T Get<T>(object o, string name) where T : class { return typeof(KSPediaController).GetField(name, All).GetValue(o) as T; }
        static object Call(KSPedia k, string name, params object[] a) { return typeof(KSPedia).GetMethod(name, All).Invoke(k, a); }

        static void Fill(KSPedia k, KSPediaDatabase db, Dictionary<string, GameObject> slides)
        {
            if (db.categories.Any(c => c.name == "Relab")) return;
            var one = slides.Values.FirstOrDefault(); var size = one == null ? new Vector2(1024, 768) : ((RectTransform)one.transform).sizeDelta;
            var cat = new KSPediaDatabase.Category("Relab", "") { title = "Relab", titleScreen = RelayPage };
            var relay = new KSPediaDatabase.Screen { name = RelayPage, title = Text.L("manRelay") }; var lab = new KSPediaDatabase.Screen { name = LabPage, title = Text.L("manLab") }; var piece = new KSPediaDatabase.Screen { name = PiecePage, title = Text.L("manPieceT") };
            foreach (var s in new[] { relay, lab, piece }) { cat.screens.Add(s.name); db.screens.Add(s); } db.categories.Add(cat);
            Slide(k, relay, slides, size, ManualPages.Relay); Slide(k, lab, slides, size, ManualPages.Lab); Slide(k, piece, slides, size, ManualPages.Analyzer);
            var root = Call(k, "InstantiateCategoryItem", null, cat); foreach (var s in new[] { relay, lab, piece }) Call(k, "InstantiateScreenItem", root, s);
            // o manual reabre na última página vista; se era uma nossa, ela só existe a partir de agora
            var history = (List<string>)typeof(KSPedia).GetField("history", All).GetValue(null); int at = (int)typeof(KSPedia).GetField("historyIndex", All).GetValue(null);
            if (at >= 0 && at < history.Count && history[at].StartsWith("Relab")) k.ShowScreen(history[at]);
            Text.Log("manual pronto, página " + size.x.ToString("N0") + " x " + size.y.ToString("N0"));
        }
        static void Slide(KSPedia k, KSPediaDatabase.Screen screen, Dictionary<string, GameObject> slides, Vector2 size, Action<Sheet> draw)
        {
            var go = new GameObject(screen.name, typeof(RectTransform)); go.SetActive(false); go.layer = 5; var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.sizeDelta = size;
            Ui.Box(rt, 0, 0, size.x, size.y, Ui.Back).raycastTarget = false;
            // desenhada em 1600 x 1200 e encolhida para caber na página
            var inner = Ui.Node("pagina", rt, 0, 0, 1600, 1200); inner.localScale = Vector3.one * Mathf.Min(size.x / 1600, size.y / 1200); var page = new GameSheet(inner, 1600, 1200); draw(page); page.Done();
            typeof(KSPedia).GetMethod("SetupScale", All).Invoke(k, new object[] { go, true });
            var tell = go.AddComponent<ManualPage>(); tell.shown = () => typeof(KSPedia).GetMethod("OnShowScreen", All).Invoke(k, new object[] { screen });
            slides.Add(screen.name, go);
        }
    }
    // A página dentro do jogo
    class GameSheet : Sheet
    {
        readonly Transform at; readonly float w, h; readonly List<GameSheet> cards = new List<GameSheet>(); readonly List<MapLines> drawn = new List<MapLines>(); MapLines lines;
        public GameSheet(Transform at, float w, float h) { this.at = at; this.w = w; this.h = h; }
        public void Done() { foreach (var l in drawn) l.Done(); foreach (var c in cards) c.Done(); }
        // os traços seguidos ficam juntos; o que vier depois de outra coisa entra por cima dela
        MapLines Lines { get { if (lines == null) { lines = Radio.Lines(at); lines.rectTransform.sizeDelta = new Vector2(w, h); drawn.Add(lines); } return lines; } }
        public override string L(string key, params string[] a) { return a.Length == 0 ? Relab.Text.L(key) : Relab.Text.L(key, a); }
        public override string Experiment(string id) { var e = ResearchAndDevelopment.GetExperiment(id); return e == null ? id : e.experimentTitle; }
        public override string Node { get { return ResearchAndDevelopment.GetTechnologyTitle("scienceTech"); } }
        public override Sheet Card(float x, float y, float w, float h, Color c)
        {
            lines = null; var i = Ui.Round(at, x, y, w, h, c, false); i.gameObject.AddComponent<Mask>().showMaskGraphic = true; var s = new GameSheet(i.transform, w, h); cards.Add(s); return s;
        }
        public override void Frame(float x, float y, float w, float h, Color c) { lines = null; Ui.Round(at, x, y, w, h, c, true); }
        public override void Text(float x, float y, float w, float h, float size, Color c, string s, Side side)
        {
            lines = null; bool many = h > size * 2; Ui.Txt(at, x, y, w, h, size, c, s, side == Side.Left ? (many ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Left) : side == Side.Center ? (many ? TextAlignmentOptions.Top : TextAlignmentOptions.Center) : TextAlignmentOptions.Right);
        }
        public override void Icon(string file, float x, float y, float w, float h, Color c, float turn) { lines = null; var i = Ui.Drawing(at, x, y, w, Icons.File(file)); i.rectTransform.sizeDelta = new Vector2(w, h); i.rectTransform.localRotation = Quaternion.Euler(0, 0, turn); i.color = c; }
        public override void Photo(string file, float w, float h)
        {
            lines = null; var f = System.IO.Path.Combine(KSPUtil.ApplicationRootPath, "GameData/Relab/Manual/" + file); if (!System.IO.File.Exists(f)) return;
            var t = new Texture2D(2, 2, TextureFormat.RGB24, true); t.LoadImage(System.IO.File.ReadAllBytes(f)); t.filterMode = FilterMode.Trilinear; t.wrapMode = TextureWrapMode.Clamp; Ui.Drawing(at, 0, 0, w, t).rectTransform.sizeDelta = new Vector2(w, h);
        }
        public override void Line(Vector2 a, Vector2 b, float w, Color c) { Lines.Line(a, b, c, w); }
        public override void Arc(Vector2 center, float r, float from, float to, float w, Color c) { Lines.Arc(center, r, from, to, w, c); }
        public override void Dot(Vector2 p, float r, Color c) { Lines.Dot(p, r, c); }
    }
    // Avisa o manual quando a página aparece, para o título e as setas acompanharem
    class ManualPage : MonoBehaviour { public Action shown; void OnEnable() { if (shown != null) shown(); } }
}
