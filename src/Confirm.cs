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
        const float W = 900, H = 660, Kept = 60, Sent = 305;
        readonly RectTransform root; readonly TextMeshProUGUI title, sub, percent, warn, sendText; readonly Image edge, split; readonly Image[] links = new Image[2]; readonly Line data, science, lab, made;
        List<CargoItem> items; float next;
        public bool Open { get { return root.gameObject.activeSelf; } }

        class Line
        {
            public readonly RectTransform rt; readonly TextMeshProUGUI before, after; public readonly TextMeshProUGUI name;
            public Line(Transform p, Texture2D icon, string name)
            {
                rt = Ui.Node("linha", p, 0, 0, W, 60); Ui.Drawing(rt, -392, 0, 40, icon).color = Ui.Dim; this.name = Ui.Txt(rt, -217, 0, 286, 36, 26, Ui.Bright, name, TextAlignmentOptions.Left);
                before = Value(Kept); after = Value(Sent);
            }
            TextMeshProUGUI Value(float x) { var t = Ui.Lcd(Ui.Txt(rt, x, 0, 210, 46, 36, Ui.Bright, "")); t.enableWordWrapping = false; t.enableAutoSizing = true; t.fontSizeMin = 18; t.fontSizeMax = 36; return t; }
            public void Set(float y, string a, string b, Color c) { rt.gameObject.SetActive(true); rt.anchoredPosition = new Vector2(0, y); before.text = a; after.text = b; after.color = c; }
        }

        public Confirm(Transform win, Action go)
        {
            root = Ui.Node("confirmar", win, 0, 0, 1920, 1060);
            Ui.Round(root, 0, 0, 1920, 1060, new Color(0.03f, 0.03f, 0.045f, 0.72f), false).raycastTarget = true; // segura os cliques do que está atrás
            var card = Ui.Round(root, Ui.RightX, 20, W, H, Ui.Card, false); card.raycastTarget = true; var b = card.transform; Ui.Round(b, 0, 0, W, H, Ui.Track, true);
            title = Ui.Lcd(Ui.Txt(b, 0, 280, W - 80, 50, 40, Ui.Bright, "")); title.enableWordWrapping = false; title.enableAutoSizing = true; title.fontSizeMin = 22; title.fontSizeMax = 40;
            sub = Ui.Txt(b, 0, 236, W - 80, 34, 23, Ui.Dim, "");
            Ui.Round(b, Kept, 25, 230, 366, Ui.Back, false); Ui.Round(b, Sent, 25, 230, 366, Ui.Back, false); edge = Ui.Round(b, Sent, 25, 230, 366, Ui.Lime, true);
            Ui.Txt(b, Kept, 180, 210, 34, 23, Ui.Dim, Text.L("cfStored")); Ui.Txt(b, Sent, 180, 210, 34, 23, Ui.Dim, Text.L("cfSent"));
            Ui.Lcd(Ui.Txt(b, Kept, 134, 210, 60, 50, Ui.Bright, "100%")); percent = Ui.Lcd(Ui.Txt(b, Sent, 134, 210, 60, 50, Ui.Lime, ""));
            // os ícones ligados por um traço contam o caminho: dados enviados, dados no laboratório, ciência; embaixo da divisória, o outro destino possível
            for (int n = 0; n < 2; n++) links[n] = Ui.Box(b, -392, 35 - 54 * n, 3, 12, Ui.Dim); split = Ui.Box(b, 0, -81, W - 60, 2, Ui.Track);
            data = new Line(b, Icons.Box(), Text.L("cfData")); science = new Line(b, Icons.Science(), Text.L("cfScience")); lab = new Line(b, Icons.Ship(true), Text.L("cfLab")); made = new Line(b, Icons.Science(), "");
            warn = Ui.Txt(b, 0, -198, W - 80, 36, 25, Ui.Lime, "");
            var no = Ui.Btn(b, -285, -274, 270, 72, Ui.Track, Close); Ui.Lcd(Ui.Txt(no.transform, 0, 0, 260, 44, 28, Ui.Bright, Text.L("cfCancel")));
            var yes = Ui.Btn(b, 140, -274, 560, 72, Ui.Track, () => go()); sendText = Ui.Lcd(Ui.Txt(yes.transform, 0, 0, 540, 44, 30, Ui.Lime, ""));
            Close();
        }
        public void Ask(List<CargoItem> what) { items = what; next = 0; root.gameObject.SetActive(true); root.SetAsLastSibling(); }
        public void Close() { root.gameObject.SetActive(false); items = null; }
        public List<CargoItem> Take() { var r = items; Close(); return r; }

        // O sinal muda enquanto a pessoa decide: os valores acompanham. "ready" falso = perdeu o sinal, a antena ou a nave
        public void Update(Vessel dest, Route route, string way, bool ready)
        {
            if (!Open) return;
            if (!ready || items.Any(i => !i.Exists)) { Close(); return; }
            if (Time.unscaledTime < next) return; next = Time.unscaledTime + 0.25f;
            double keep = route.Keep; bool whole = keep >= 1; var all = items.Select(i => i.data).ToList(); double mits = all.Sum(d => d.dataAmount), sci = Worth.Science(all, 1), got = Worth.Science(all, keep);
            Color c = whole ? Ui.Lime : keep < 0.5 ? Ui.Red : Ui.Yellow; string share = (keep * 100).ToString("N0") + "%";
            title.text = Text.L("cfTitle", dest.GetDisplayName()); sub.text = (items.Count == 1 ? items[0].info.title : Text.L("rlHas", items.Count.ToString())) + "  -  " + way;
            percent.text = share; percent.color = edge.color = warn.color = c; sendText.text = Text.L("cfSend", share);
            // o laboratório só estuda cada assunto uma vez; cada dado vira uma quantia fixa de ciência, que depende do modelo dele
            bool count = Worth.Counts, study = Worth.Lab(dest) != null; double yield = Worth.Yield(dest), full = 0, part = 0;
            if (study) { var seen = new HashSet<string>(Labs.All().Where(l => l.vessel == dest).SelectMany(l => l.subjects)); foreach (var d in all) if (seen.Add(d.subjectID)) { full += Worth.LabData(dest, d, 1); part += Worth.LabData(dest, d, keep); } }
            bool chain = study && count; foreach (var l in new[] { science, lab, made }) l.rt.gameObject.SetActive(false); links[0].enabled = study; links[1].enabled = split.enabled = chain;
            data.Set(62, mits.ToString("N1"), (mits * keep).ToString("N1"), c);
            if (study) lab.Set(8, Worth.Num(full), Worth.Num(part), c);
            if (chain) { made.name.text = Text.L("cfMade") + "  <size=80%><color=#" + ColorUtility.ToHtmlStringRGB(Ui.Dim) + ">x" + yield.ToString("0.#") + "</color></size>"; made.Set(-46, Worth.Num(full * yield), Worth.Num(part * yield), c); }
            if (count) science.Set(chain ? -116 : 8, Worth.Num(sci), Worth.Num(got), c);
            double less = Math.Max(0, sci - got), lessLab = Math.Max(0, full - part) * yield;
            warn.text = whole ? Text.L("cfWhole") : !count ? Text.L("cfLossData", (mits * (1 - keep)).ToString("N1")) : lessLab > 0 ? Text.L("cfLossLab", Worth.Num(lessLab), Worth.Num(less)) : Text.L("cfLoss", Worth.Num(less));
        }
    }
}
