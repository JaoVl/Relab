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

        readonly RelabAddon addon; readonly ExperimentList list; readonly MapPanel map; readonly EnergyBar energy; readonly Notice notice; readonly TextMeshProUGUI hint;
        readonly Button[] goals = new Button[4]; readonly TextMeshProUGUI[] goalText = new TextMeshProUGUI[4];
        readonly Button prev, following, stop; readonly Scene scene; readonly Upload upload = new Upload();
        WarpJob job; List<LabInfo> labs = new List<LabInfo>(); LabInfo lab; float soon;
        public RectTransform Root { get; private set; }

        public LabPage(RelabAddon a, Transform win)
        {
            addon = a; Root = Ui.Node("lab", win, 0, 0, 1920, 1060);
            prev = Ui.Btn(Root, X - W / 2 + 46, 402, 56, 52, Ui.Track, () => Step(-1)); Ui.Txt(prev.transform, 0, 0, 50, 40, 38, Ui.Bright, "<");
            following = Ui.Btn(Root, X - W / 2 + 110, 402, 56, 52, Ui.Track, () => Step(1)); Ui.Txt(following.transform, 0, 0, 50, 40, 38, Ui.Bright, ">");
            list = new ExperimentList(Root, -640, -32, 956, () => Read());
            map = MapPanel.Create(Root, X, 176, W, 540); map.chose = Pick; hint = Ui.Txt(Root, X - W / 2 + 456, 412, 600, 32, 29, Ui.Dim, Text.L("mapShips"), TextAlignmentOptions.Left); prev.transform.SetAsLastSibling(); following.transform.SetAsLastSibling();
            for (int n = 0; n < 4; n++)
            {
                var g = Goals[n]; float w = (W - 36) / 4;
                goals[n] = Ui.Btn(Root, X - W / 2 + w / 2 + n * (w + 12), -150, w, 88, Ui.Track, () => { if (lab != null) addon.Begin(lab, g); });
                goalText[n] = Ui.Txt(goals[n].transform, 0, 0, w - 12, 70, 36, Ui.Bright, "");
            }
            stop = Ui.Btn(Root, X, -150, W, 88, Ui.Track, () => addon.StopWarp()); Ui.Txt(stop.transform, 0, 0, 600, 44, 40, Ui.Lime, Text.L("stop"));
            scene = new Scene(Root);
            var low = Ui.Node("energia", Root, X + 366, -476, 10, 10); low.localScale = Vector3.one * 0.8f; energy = new EnergyBar(low, 0, 0, 580); notice = new Notice(Root, X, -40);
        }
        public void Follow(WarpJob j) { job = j; chosen = j.LabId; Read(); }
        public void Highlight(string id) { list.Select(id); }
        void Pick(Vessel v) { var l = labs.FirstOrDefault(x => x.vessel == v); if (l == null || addon.Busy) return; chosen = l.partId; Read(); }
        void Step(int d)
        {
            if (labs.Count < 2 || addon.Busy) return;
            int n = labs.FindIndex(x => x.partId == chosen); chosen = labs[(n + d + labs.Count) % labs.Count].partId; Read();
        }
        public void Read()
        {
            soon = 0; labs = Labs.All(); var v = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (v != null && v.id != ship && !addon.Busy) { ship = v.id; var own = labs.FirstOrDefault(x => x.vessel == v); if (own != null) chosen = own.partId; }
            lab = labs.FirstOrDefault(x => x.partId == chosen) ?? labs.FirstOrDefault();
            if (lab != null) chosen = lab.partId;
            list.SetLab(lab); map.ships = labs.Select(x => x.vessel).Distinct().ToList(); map.Show(lab == null ? null : lab.vessel, false);
            prev.gameObject.SetActive(labs.Count > 1); following.gameObject.SetActive(labs.Count > 1);
            for (int n = 0; n < 4; n++)
            {
                var g = Goals[n]; bool can = lab != null && lab.CanWork;
                string name = Text.L(g == Goal.Full && can && !lab.FillsUp ? "goalAll" : "goal" + g);
                goalText[n].text = !can ? name : name + "\n<size=78%>" + Text.ShortTime(lab.EndUT(g) - lab.Now) + "   +" + lab.Science(g).ToString("N0") + " " + Text.L("science") + "</size>";
                goals[n].interactable = can && !addon.Busy && lab.Reachable(g) && (g != Goal.Full || lab.EndUT(g) - lab.Now > 5);
            }
        }
        public void Update(TextMeshProUGUI title, TextMeshProUGUI phase)
        {
            bool mine = job != null && lab != null && job.LabId == lab.partId, busy = addon.Busy;
            notice.Set(job, job != null && job.Failed, job == null || !job.Failed ? "" : job.Phase, job != null && job.Result == "sumiu");
            if (busy) foreach (var g in goals) g.interactable = false;
            map.locked = busy; hint.gameObject.SetActive(map.Choosable && map.ships.Count > 1); prev.interactable = following.interactable = !busy;
            bool paint = Time.unscaledTime >= soon; if (paint) soon = Time.unscaledTime + 0.1f; // números que correm mais que isso nem se leem
            if (paint) title.text = lab == null ? Text.L("none") : Text.Name(lab.vessel) + (labs.Count > 1 ? "  (" + (labs.IndexOf(lab) + 1) + "/" + labs.Count + ")" : "");
            if (paint) phase.text = mine ? job.Phase : lab == null ? "" : lab.Status; phase.color = busy ? Ui.Lime : Ui.Dim;
            // com a nave carregada e sem warp do Relab vale o que está no laboratório agora: a ciência pode ter saído pelo menu do jogo
            var now = lab != null && lab.conv != null && !(mine && busy) ? LabWriter.Lab(lab) : null;
            double d = now != null ? now.dataStored : mine ? job.Data : lab == null ? 0 : lab.data, sci = now != null ? now.storedScience : mine ? job.Science : lab == null ? 0 : lab.stored, cap = lab == null ? 0 : lab.cap; float p = mine ? job.Progress : 0;
            // sem warp do Relab, o tempo é o que falta para encher; o outro número é a ciência por dia agora
            bool working = lab != null && lab.running && lab.k > 0 && d >= LabMath.DoneData && sci < cap - 0.5; upload.Look(lab); float rate = TimeWarp.CurrentRate;
            if (paint) scene.Numbers(rate.ToString("N0") + "x",
                mine && busy ? Text.ShortTime(job.TimeLeft) : working && lab.CanWork ? Text.ShortTime(lab.EndUT(Goal.Full) - lab.Now) : "-", working ? Text.L("perDay", (lab.k * d * lab.sciMult * KSPUtil.dateTimeFormatter.Day).ToString("N1")) : "-");
            bool live = working && rate > 1 || mine && busy && p < 0.9999f; // enquanto o Relab trabalha as bolhas não param, nem para enviar
            scene.Draw(live ? 0.22f + 0.2f * Mathf.Log10(Mathf.Max(1, rate)) : 0, upload, p, sci, d, cap, lab == null ? 0u : lab.partId);
            foreach (var g in goals) g.gameObject.SetActive(!busy);
            stop.gameObject.SetActive(busy); list.Update(scene.Data, busy); energy.Update(lab == null ? null : lab.vessel);
        }
    }
}
