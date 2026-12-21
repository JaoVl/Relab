using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Relab
{
    // Uma aba da janela
    interface IPage { RectTransform Root { get; } void Read(); void Update(TextMeshProUGUI title, TextMeshProUGUI phase); }

    // Aba do laboratório: experimentos à esquerda, mapa em cima à direita, botões e andamento embaixo
    class LabPage : IPage
    {
        const float X = Ui.RightX, W = Ui.RightW;
        static readonly Goal[] Goals = { Goal.Full, Goal.Half, Goal.Smart, Goal.All };
        static System.Guid ship; // última nave no controle: ao trocar de nave, a aba vai para o laboratório dela
        static uint chosen; // lembra o laboratório entre uma abertura e outra

        readonly RelabAddon addon; readonly ExperimentList list; readonly MapPanel map; readonly EnergyBar energy; readonly Notice notice;
        readonly Button[] goals = new Button[4]; readonly TextMeshProUGUI[] goalText = new TextMeshProUGUI[4];
        readonly Button prev, following, stop; readonly Dial data, science; readonly TextMeshProUGUI sent, left, speed, round;
        WarpJob job; List<LabInfo> labs = new List<LabInfo>(); LabInfo lab;
        public RectTransform Root { get; private set; }

        public LabPage(RelabAddon a, Transform win)
        {
            addon = a; Root = Ui.Node("lab", win, 0, 0, 1920, 1060);
            prev = Ui.Btn(Root, X - W / 2 + 28, 486, 56, 52, Ui.Track, () => Step(-1)); Ui.Txt(prev.transform, 0, 0, 50, 40, 28, Ui.Bright, "<");
            following = Ui.Btn(Root, X - W / 2 + 96, 486, 56, 52, Ui.Track, () => Step(1)); Ui.Txt(following.transform, 0, 0, 50, 40, 28, Ui.Bright, ">");
            list = new ExperimentList(Root, -640, -32, 956, () => Read());
            map = MapPanel.Create(Root, X, 176, W, 540);
            for (int n = 0; n < 4; n++)
            {
                var g = Goals[n]; float w = (W - 36) / 4;
                goals[n] = Ui.Btn(Root, X - W / 2 + w / 2 + n * (w + 12), -146, w, 80, Ui.Track, () => { if (lab != null) addon.Begin(lab, g); });
                goalText[n] = Ui.Txt(goals[n].transform, 0, 0, w - 12, 66, 21, Ui.Bright, "");
            }
            stop = Ui.Btn(Root, X, -146, W, 80, Ui.Track, () => addon.StopWarp()); Ui.Txt(stop.transform, 0, 0, 600, 44, 26, Ui.Lime, Text.L("stop"));
            data = new Dial(Root, -195, Ui.Lime, Text.L("scrData")); science = new Dial(Root, 125, Ui.Blue, Text.L("scrLab"));
            sent = Ui.Card4(Root, 0, Text.L("scrSent")); left = Ui.Card4(Root, 1, Text.L("scrLeft")); speed = Ui.Card4(Root, 2, Text.L("scrSpeed")); round = Ui.Card4(Root, 3, Text.L("scrRound"));
            energy = new EnergyBar(Root, 614, -476, 632); notice = new Notice(Root, X, -40);
        }
        public void Follow(WarpJob j) { job = j; chosen = j.LabId; Read(); }
        public void Highlight(string id) { list.Select(id); }
        void Step(int d)
        {
            if (labs.Count < 2 || addon.Busy) return;
            int n = labs.FindIndex(x => x.partId == chosen); chosen = labs[(n + d + labs.Count) % labs.Count].partId; Read();
        }
        public void Read()
        {
            labs = Labs.All(); var v = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (v != null && v.id != ship && !addon.Busy) { ship = v.id; var own = labs.FirstOrDefault(x => x.vessel == v); if (own != null) chosen = own.partId; }
            lab = labs.FirstOrDefault(x => x.partId == chosen) ?? labs.FirstOrDefault();
            if (lab != null) chosen = lab.partId;
            list.SetLab(lab); map.Show(lab == null ? null : lab.vessel, false);
            prev.gameObject.SetActive(labs.Count > 1); following.gameObject.SetActive(labs.Count > 1);
            for (int n = 0; n < 4; n++)
            {
                var g = Goals[n]; bool can = lab != null && lab.CanWork;
                string name = Text.L(g == Goal.Full && can && !lab.FillsUp ? "goalAll" : "goal" + g);
                goalText[n].text = !can ? name : name + "\n<size=16>" + Text.ShortTime(lab.EndUT(g) - lab.Now) + "   +" + lab.Science(g).ToString("N0") + " " + Text.L("science") + "</size>";
                goals[n].interactable = can && !addon.Busy && lab.Reachable(g) && (g != Goal.Full || lab.EndUT(g) - lab.Now > 5);
            }
        }
        public void Update(TextMeshProUGUI title, TextMeshProUGUI phase)
        {
            bool mine = job != null && lab != null && job.LabId == lab.partId, busy = addon.Busy;
            notice.Set(job, job != null && job.Failed, job == null ? "" : job.Phase, job != null && job.Result == "sumiu");
            if (busy) foreach (var g in goals) g.interactable = false;
            prev.interactable = following.interactable = !busy;
            title.text = lab == null ? Text.L("none") : lab.vessel.GetDisplayName() + (labs.Count > 1 ? "  (" + (labs.IndexOf(lab) + 1) + "/" + labs.Count + ")" : "");
            phase.text = mine ? job.Phase : lab == null ? "" : lab.Status; phase.color = busy ? Ui.Lime : Ui.Dim;
            double d = mine ? job.Data : lab == null ? 0 : lab.data, sci = mine ? job.Science : lab == null ? 0 : lab.stored, cap = lab == null ? 0 : lab.cap; float p = mine ? job.Progress : 0;
            data.Set(p, (p * 100).ToString("N0") + "%", Text.L("scrRemain", d.ToString("N1")));
            science.Set(cap <= 0 ? 0 : (float)(sci / cap), sci.ToString("N0"), Text.L("scrOf", cap.ToString("N0")));
            sent.text = mine ? job.Sent.ToString("N0") : "-"; left.text = mine && busy ? Text.Time(job.TimeLeft) : "-";
            speed.text = TimeWarp.CurrentRate.ToString("N0") + "x"; round.text = mine ? job.Round.ToString() : "-";
            foreach (var g in goals) g.gameObject.SetActive(!busy);
            stop.gameObject.SetActive(busy); list.Update(d, busy); energy.Update(lab == null ? null : lab.vessel);
        }
    }
}
