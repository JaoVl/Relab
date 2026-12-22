using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Relab
{
    // Antes de enviar: quanto vale guardado e quanto vale depois de passar por este sinal
    class Confirm
    {
        const float W = 900, H = 700, Kept = 60, Sent = 305;
        readonly RectTransform root; readonly TextMeshProUGUI title, sub, percent, warn, limit, sendText; readonly Image edge, split; readonly Image[] links = new Image[2]; readonly Line data, science, lab, made;
        List<CargoItem> items; float next;
        public bool Open { get { return root.gameObject.activeSelf; } }

        class Line
        {
            public readonly RectTransform rt; readonly TextMeshProUGUI before, after;
            public Line(Transform p, Texture2D icon, string name)
            {
                rt = Ui.Node("linha", p, 0, 0, W, 60); Ui.Drawing(rt, -392, 0, 40, icon).color = Ui.Dim; Ui.Txt(rt, -217, 0, 286, 36, 34, Ui.Bright, name, TextAlignmentOptions.Left);
                before = Value(Kept); after = Value(Sent);
            }
            TextMeshProUGUI Value(float x) { var t = Ui.Txt(rt, x, 0, 210, 46, 42, Ui.Bright, ""); t.enableWordWrapping = false; return t; }
            public void Set(float y, string a, string b, Color c) { rt.gameObject.SetActive(true); rt.anchoredPosition = new Vector2(0, y); before.text = a; after.text = b; after.color = c; }
        }

        public Confirm(Transform win, Action go)
        {
            root = Ui.Node("confirmar", win, 0, 0, 1920, 1060);
            Ui.Round(root, 0, 0, 1920, 1060, new Color(0.03f, 0.03f, 0.045f, 0.72f), false).raycastTarget = true; // segura os cliques do que está atrás
            var card = Ui.Round(root, Ui.RightX, 20, W, H, Ui.Card, false); card.raycastTarget = true; Ui.Round(card.transform, 0, 0, W, H, Ui.Track, true); var b = Ui.Node("corpo", card.transform, 0, 20, W, H);
            title = Ui.Txt(b, 0, 280, W - 80, 50, 52, Ui.Bright, ""); title.enableWordWrapping = false;
            sub = Ui.Txt(b, 0, 236, W - 80, 34, 30, Ui.Dim, "");
            Ui.Round(b, Kept, 25, 230, 366, Ui.Back, false); Ui.Round(b, Sent, 25, 230, 366, Ui.Back, false); edge = Ui.Round(b, Sent, 25, 230, 366, Ui.Lime, true);
            Ui.Txt(b, Kept, 180, 210, 34, 30, Ui.Dim, Text.L("cfStored")); Ui.Txt(b, Sent, 180, 210, 34, 30, Ui.Dim, Text.L("cfSent"));
            Ui.Txt(b, Kept, 134, 210, 60, 50, Ui.Bright, "100%"); percent = Ui.Txt(b, Sent, 134, 210, 60, 50, Ui.Lime, "");
            // os ícones ligados por um traço contam o caminho: dados enviados, dados no laboratório, ciência; embaixo da divisória, o outro destino possível
            for (int n = 0; n < 2; n++) links[n] = Ui.Box(b, -392, 35 - 54 * n, 3, 12, Ui.Dim); split = Ui.Box(b, 0, -81, W - 60, 2, Ui.Track);
            data = new Line(b, Icons.Box(), Text.L("cfData")); science = new Line(b, Icons.Science(), Text.L("cfScience")); lab = new Line(b, Icons.Ship(true), Text.L("cfLab")); made = new Line(b, Icons.Science(), Text.L("cfMade"));
            warn = Ui.Txt(b, 0, -198, W - 60, 36, 31, Ui.Lime, ""); limit = Ui.Txt(b, 0, -240, W - 60, 36, 31, Ui.Yellow, "");
            var no = Ui.Btn(b, -285, -314, 270, 72, Ui.Track, Close); Ui.Txt(no.transform, 0, 0, 260, 44, 36, Ui.Bright, Text.L("cfCancel"));
            var yes = Ui.Btn(b, 140, -314, 560, 72, Ui.Track, () => go()); sendText = Ui.Txt(yes.transform, 0, 0, 540, 44, 38, Ui.Lime, "");
            Close();
        }
        public void Ask(List<CargoItem> what) { items = what; next = 0; root.gameObject.SetActive(true); root.SetAsLastSibling(); }
        public void Close() { root.gameObject.SetActive(false); items = null; }
        public List<CargoItem> Take() { var r = items; Close(); return r; }

        // O sinal muda enquanto a pessoa decide: os valores acompanham. "ready" falso = perdeu o sinal, a antena ou a nave
        public void Update(Vessel dest, Route route, ModuleRelabAnalyzer an, string way, bool ready)
        {
            if (!Open) return;
            if (!ready || items.Any(i => !i.Exists)) { Close(); return; }
            if (Time.unscaledTime < next) return; next = Time.unscaledTime + 0.25f;
            var all = items.Select(i => i.data).ToList(); Func<ScienceData, double> pass = d => route.Keep * Analyzer.Share(d, an);
            double mits = all.Sum(d => d.dataAmount), most = mits <= 0 ? 1 : all.Sum(d => d.dataAmount * Analyzer.Share(d, an)) / mits, keep = route.Keep * most; bool capped = most < 0.9995, whole = !capped && route.Keep >= 1; // "most" = o que chegaria com o sinal em 100%
            double sci = Worth.Science(all, d => 1), got = Worth.Science(all, pass);
            Color c = whole ? Ui.Lime : keep < 0.5 ? Ui.Red : Ui.Yellow; string share = (keep * 100).ToString("N0") + "%";
            title.text = Text.L("cfTitle", dest.GetDisplayName()); sub.text = (items.Count == 1 ? items[0].info.title : Text.L("rlHas", items.Count.ToString())) + "  -  " + way;
            percent.text = share; percent.color = edge.color = warn.color = c; sendText.text = Text.L(capped ? "cfSendLess" : "cfSend", share);
            limit.text = capped ? Text.L("cfLimit", (most * 100).ToString("N0") + "%") : ""; warn.rectTransform.anchoredPosition = new Vector2(0, capped ? -198 : -219);
            // o laboratório só estuda cada assunto uma vez; cada dado vira uma quantia fixa de ciência, que depende do modelo dele
            bool count = Worth.Counts, study = Worth.Lab(dest) != null; double yield = Worth.Yield(dest), full = 0, part = 0;
            if (study) { var seen = new HashSet<string>(Labs.All().Where(l => l.vessel == dest).SelectMany(l => l.subjects)); foreach (var d in all) if (seen.Add(d.subjectID)) { full += Worth.LabData(dest, d, 1); part += Worth.LabData(dest, d, pass(d)); } }
            bool chain = study && count; foreach (var l in new[] { science, lab, made }) l.rt.gameObject.SetActive(false); links[0].enabled = study; links[1].enabled = split.enabled = chain;
            data.Set(62, mits.ToString("N1"), (mits * keep).ToString("N1"), c);
            if (study) lab.Set(8, Worth.Num(full), Worth.Num(part), c);
            if (chain) { made.Set(-46, Worth.Num(full * yield), Worth.Num(part * yield), c); }
            if (count) science.Set(chain ? -116 : 8, Worth.Num(sci), Worth.Num(got), c);
            double less = Math.Max(0, sci - got), lessLab = Math.Max(0, full - part) * yield;
            warn.text = whole ? Text.L("cfWhole") : !count ? Text.L(capped ? "cfLostData" : "cfLossData", (mits * (1 - keep)).ToString("N1")) : lessLab > 0 ? Text.L(capped ? "cfLostLab" : "cfLossLab", Worth.Num(lessLab), Worth.Num(less)) : Text.L(capped ? "cfLost" : "cfLoss", Worth.Num(less));
        }
    }
}
