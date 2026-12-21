using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KSPAssets.KSPedia;
using TMPro;
using UnityEngine;

namespace Relab
{
    // Põe as páginas do Relab no manual do jogo (KSPedia). O jogo só lê páginas prontas de arquivos do Unity; aqui elas são desenhadas na hora.
    [KSPAddon(KSPAddon.Startup.Instantly, true)]
    public class Manual : MonoBehaviour
    {
        const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        const string RelayPage = "RelabRelay", LabPage = "RelabLab";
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
            var relay = new KSPediaDatabase.Screen { name = RelayPage, title = Text.L("manRelay") }; var lab = new KSPediaDatabase.Screen { name = LabPage, title = Text.L("manLab") };
            cat.screens.Add(RelayPage); cat.screens.Add(LabPage); db.screens.Add(relay); db.screens.Add(lab); db.categories.Add(cat);
            Slide(k, relay, slides, size, Relay); Slide(k, lab, slides, size, Lab);
            var root = Call(k, "InstantiateCategoryItem", null, cat); foreach (var s in new[] { relay, lab }) Call(k, "InstantiateScreenItem", root, s);
            // o manual reabre na última página vista; se era uma nossa, ela só existe a partir de agora
            var history = (List<string>)typeof(KSPedia).GetField("history", All).GetValue(null); int at = (int)typeof(KSPedia).GetField("historyIndex", All).GetValue(null);
            if (at >= 0 && at < history.Count && history[at].StartsWith("Relab")) k.ShowScreen(history[at]);
            Text.Log("manual pronto, página " + size.x.ToString("N0") + " x " + size.y.ToString("N0"));
        }
        static void Slide(KSPedia k, KSPediaDatabase.Screen screen, Dictionary<string, GameObject> slides, Vector2 size, Action<Transform> draw)
        {
            var go = new GameObject(screen.name, typeof(RectTransform)); go.SetActive(false); go.layer = 5; var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.sizeDelta = size;
            Ui.Box(rt, 0, 0, size.x, size.y, Ui.Back).raycastTarget = false;
            // desenhada em 1600 x 1200 e encolhida para caber na página
            var inner = Ui.Node("pagina", rt, 0, 0, 1600, 1200); inner.localScale = Vector3.one * Mathf.Min(size.x / 1600, size.y / 1200); draw(inner);
            typeof(KSPedia).GetMethod("SetupScale", All).Invoke(k, new object[] { go, true });
            var tell = go.AddComponent<ManualPage>(); tell.shown = () => typeof(KSPedia).GetMethod("OnShowScreen", All).Invoke(k, new object[] { screen });
            slides.Add(screen.name, go);
        }

        static void Head(Transform p, string title, string sub)
        {
            Ui.Lcd(Ui.Txt(p, -610, 520, 300, 100, 92, Ui.Lime, "Relab", TextAlignmentOptions.Left));
            Ui.Lcd(Ui.Txt(p, 170, 538, 1180, 64, 52, Ui.Bright, title, TextAlignmentOptions.Left)); Ui.Txt(p, 170, 484, 1180, 40, 28, Ui.Dim, sub, TextAlignmentOptions.Left);
        }
        // Um cartão com desenho, título e explicação
        static void Step(Transform p, int n, float top, Texture2D icon, Color c, string key)
        {
            var b = Ui.Round(p, n % 2 == 0 ? -385 : 385, top - n / 2 * 226, 750, 210, Ui.Card, false).transform;
            Ui.Drawing(b, -300, 0, 104, icon).color = c;
            Ui.Lcd(Ui.Txt(b, 62, 68, 560, 48, 38, c, Text.L(key + "T"), TextAlignmentOptions.Left)); Ui.Txt(b, 62, -28, 560, 136, 25, Ui.Bright, Text.L(key), TextAlignmentOptions.TopLeft);
        }
        static void Relay(Transform p)
        {
            Head(p, Text.L("manRelay"), Text.L("manRelaySub"));
            // a rede em desenho: uma nave, dois satélites e o destino
            var box = Ui.Round(p, 0, 296, 1520, 300, Ui.Card, false).transform; var l = Ui.Node("linhas", box, 0, 0, 1500, 290, typeof(CanvasRenderer)).gameObject.AddComponent<MapLines>(); l.raycastTarget = false;
            Vector2 a = new Vector2(-560, 0), z = new Vector2(560, 0);
            foreach (float y in new[] { 76f, -76f })
            {
                var mid = new Vector2(0, y); Leg(l, a + new Vector2(80, y * 0.3f), mid - new Vector2(70, 0), y * 0.35f); Leg(l, mid + new Vector2(70, 0), z + new Vector2(-80, y * 0.3f), y * 0.35f);
                Ui.Drawing(box, 0, y, 96, Icons.Ship(false)).color = Ui.Orange; Ui.Lcd(Ui.Txt(box, 330, y * 1.55f, 260, 40, 30, Ui.Orange, "3 Mits/s"));
            }
            Ui.Drawing(box, a.x, 14, 130, Icons.Ship(true)).color = Ui.Lime; Ui.Lcd(Ui.Txt(box, a.x, -80, 300, 40, 30, Ui.Lime, Text.L("manFrom")));
            Ui.Drawing(box, z.x, 14, 130, Icons.Ship(true)); Ui.Lcd(Ui.Txt(box, z.x, -80, 300, 40, 30, Ui.Bright, "6 Mits/s"));
            Step(p, 0, 20, Icons.Experiment("sample"), Ui.Lime, "manSend"); Step(p, 1, 20, Icons.Beacon(), Ui.Orange, "manRoute"); Step(p, 2, 20, Icons.Clock(), Ui.Bright, "manPack");
            Step(p, 3, 20, Icons.Ship(false), Ui.Orange, "manTwo"); Step(p, 4, 20, Icons.Dish(), Ui.Green, "manSignal"); Step(p, 5, 20, Icons.Bolt(), Ui.Yellow, "manPower");
        }
        static void Lab(Transform p)
        {
            Head(p, Text.L("manLab"), Text.L("manLabSub"));
            Step(p, 0, 330, Icons.Experiment("goo"), Ui.Blue, "manData"); Step(p, 1, 330, Icons.Experiment("mobileMaterialsLab"), Ui.Lime, "manWarp"); Step(p, 2, 330, Icons.Clock(), Ui.Bright, "manSmart");
            Step(p, 3, 330, Icons.Science(), Ui.Blue, "manFull"); Step(p, 4, 330, Icons.Bolt(), Ui.Yellow, "manBattery"); Step(p, 5, 330, Icons.Warning(), Ui.Orange, "manStop");
        }
        static void Leg(MapLines l, Vector2 a, Vector2 b, float rise)
        {
            var last = a; for (int n = 1; n <= 24; n++) { float t = n / 24f; var q = Vector2.Lerp(a, b, t) + new Vector2(0, rise * 4 * t * (1 - t)); if (n % 3 != 0) l.Line(last, q, Ui.Orange, 5); last = q; }
        }
    }
    // Avisa o manual quando a página aparece, para o título e as setas acompanharem
    class ManualPage : MonoBehaviour { public Action shown; void OnEnable() { if (shown != null) shown(); } }
}
