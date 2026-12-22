using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Relab
{
    // Aba Relay: manda experimentos de uma nave para outra. Em voo envia a nave no controle; no Centro Espacial dá para escolher qual envia, pelo caminho de sinal mais forte
    class RelayPage : IPage
    {
        const float X = Ui.RightX, W = Ui.RightW;
        static Guid target, source; // lembra o destino, e a nave que envia fora do voo, entre uma abertura e outra
        class Place { public Vessel v; public Route route; public Row row; public bool holds; public int amount; }

        readonly RelabAddon addon; readonly ListPanel cargo, places; readonly MapPanel map; readonly EnergyBar energy; readonly Notice notice;
        readonly Button pick, origin, send, stop; readonly TextMeshProUGUI pickText, originText, sendText; readonly Radio radio; readonly Confirm confirm;
        readonly Dictionary<string, Row> rows = new Dictionary<string, Row>(); readonly HashSet<string> marked = new HashSet<string>(); // sem nada marcado, envia todos
        bool fresh; // linhas recém-criadas: pintar já, no mesmo quadro
        List<CargoItem> items = new List<CargoItem>(); List<Place> spots = new List<Place>(); string itemsKey, spotsKey; int list; bool choosing { get { return list > 0; } } // 0 = experimentos, 1 = destinos, 2 = naves que podem enviar
        static HashSet<Guid> on; // satélites ligados pela pessoa; nulo = rota automática
        readonly Button auto; readonly TextMeshProUGUI hint;
        ModuleRelabAnalyzer lab; RelayJob heard; Vessel ship, dest; Route route; IScienceDataTransmitter antenna;
        public RectTransform Root { get; private set; }

        public RelayPage(RelabAddon a, Transform win)
        {
            addon = a; Root = Ui.Node("relay", win, 0, 0, 1920, 1060);
            cargo = new ListPanel(Root, -640, -32, 956); cargo.title.text = Text.L("expTitle");
            places = new ListPanel(Root, -640, -32, 956); places.title.text = Text.L("rlPick");
            map = MapPanel.Create(Root, X, 176, W, 540); map.clicked = Toggle; map.chose = Pick;
            hint = Ui.Txt(Root, X - W / 2 + 320, 424, 600, 32, 29, Ui.Dim, Text.L("rlHint"), TextAlignmentOptions.Left);
            auto = Ui.Btn(Root, X + W / 2 - 116, 414, 208, 44, Ui.Track, () => { on = null; Read(); }); Ui.Txt(auto.transform, 0, 0, 196, 34, 28, Ui.Bright, Text.L("rlAuto"));
            pick = Ui.Btn(Root, X - W / 2 + 380, -150, 760, 88, Ui.Track, () => Choose(!choosing)); pickText = Ui.Txt(pick.transform, 0, 0, 740, 66, 36, Ui.Bright, "");
            origin = Ui.Btn(Root, X - W / 2 + 186, -150, 372, 88, Ui.Track, () => Open(list == 2 ? 0 : 2)); originText = Ui.Txt(origin.transform, 0, 0, 352, 66, 36, Ui.Bright, "");
            if (!HighLogic.LoadedSceneIsFlight) { var r = (RectTransform)pick.transform; r.anchoredPosition = new Vector2(X - W / 2 + 574, -150); foreach (var i in pick.GetComponentsInChildren<Image>()) i.rectTransform.sizeDelta = new Vector2(372, 88); pickText.rectTransform.sizeDelta = new Vector2(352, 66); }
            foreach (var t in new[] { pickText, originText }) { t.enableWordWrapping = false; }
            send = Ui.Btn(Root, X + W / 2 - 249, -150, 498, 88, Ui.Track, Send); sendText = Ui.Txt(send.transform, 0, 0, 480, 70, 36, Ui.Lime, "");
            stop = Ui.Btn(Root, X, -150, W, 88, Ui.Track, () => addon.StopRelay()); Ui.Txt(stop.transform, 0, 0, 600, 44, 40, Ui.Orange, Text.L("rlStop"));
            radio = new Radio(Root); confirm = new Confirm(win, Go);
            var low = Ui.Node("energia", Root, X + 366, -476, 10, 10); low.localScale = Vector3.one * 0.8f; energy = new EnergyBar(low, 0, 0, 580); notice = new Notice(Root, X, -40); if (!Busy) heard = addon.Relay; Open(HighLogic.LoadedSceneIsFlight || Origin() != null ? 0 : 2);
        }
        bool Busy { get { return addon.Relay != null && addon.Relay.Running; } }
        List<CargoItem> Marked { get { return items.Where(i => !i.sent && marked.Contains(i.key)).ToList(); } }
        List<CargoItem> Picked { get { var m = Marked; return m.Count > 0 ? m : items.Where(i => !i.sent).ToList(); } }

        static Vessel Origin() { return FlightGlobals.Vessels.FirstOrDefault(v => v.id == source && Storage.Craft(v)); }
        public void Choose(bool on) { Open(on ? 1 : 0); }
        void Open(int which) { list = Busy ? 0 : which; map.choosing = choosing; cargo.Show(!choosing); places.Show(choosing); places.title.text = Text.L(list == 2 ? "rlPickFrom" : "rlPick"); if (Root != null && map != null) Read(); }
        public void From(Vessel v) { source = v.id; Open(0); }
        // Liga ou desliga um satélite; a primeira vez parte da rota sugerida
        public void Toggle(Vessel v)
        {
            if (Busy || dest == null || v == null) return;
            if (on == null) on = new HashSet<Guid>(route == null ? new Guid[0] : route.All.SelectMany(r => r.stops).Where(s => s.vessel != null && s.vessel != ship && s.vessel != dest).Select(s => s.vessel.id).ToArray());
            if (!on.Remove(v.id)) on.Add(v.id);
            Read();
        }
        bool Sending { get { return list == 2 || ship == null; } }
        // Clique numa nave do mapa: escolhe quem envia, ou para quem vai
        void Pick(Vessel v) { if (Busy) return; Choice(v, Sending); }
        // Clicar de novo na nave já escolhida tira a escolha, e a lista continua aberta
        void Choice(Vessel v, bool from)
        {
            if (v.id != (from ? source : target)) { if (from) From(v); else Aim(v); return; }
            if (from) { source = Guid.Empty; Open(2); } else { target = Guid.Empty; on = null; Open(1); }
        }
        public void Aim(Vessel v) { if (target != v.id) on = null; target = v.id; Choose(false); }
        public void Send() { Ask(Picked); }
        // Só um experimento, sem mexer no que está marcado
        public void Only(string id) { Ask(items.Where(i => !i.sent && i.key == id).Take(1).ToList()); }
        // Mostra quanto vale guardado e quanto vale enviado; só envia depois do sim
        void Ask(List<CargoItem> what) { if (Ready && what.Count > 0) confirm.Ask(what); }
        public void Go() { if (confirm.Open) Dispatch(confirm.Take()); }
        public void Dismiss() { confirm.Close(); }
        bool Ready { get { return !Busy && dest != null && route != null && antenna != null; } }
        void Mark(string id) { if (!Busy && items.Any(i => !i.sent && i.key == id) && !marked.Remove(id)) marked.Add(id); }
        // Apaga o experimento da nave, carregada ou distante. Quem pede a confirmação é o botão.
        void Discard(string id)
        {
            var item = Busy ? null : items.FirstOrDefault(i => !i.sent && i.key == id); if (item == null || !item.Exists) return;
            item.Remove(); marked.Remove(id); Text.Log("descartado " + item.data.subjectID); Read();
        }
        void Dispatch(List<CargoItem> what)
        {
            if (!Ready || what.Count == 0) return;
            Choose(false); addon.BeginRelay(new RelayJob(ship, dest, what, on)); Read();
        }

        public void Read()
        {
            soon = 0; var job = addon.Relay; bool busy = Busy;
            var before = ship; ship = busy ? job.From : HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : Origin();
            if (before != null && ship != before) on = null;
            antenna = RelayJob.Antenna(ship); lab = Analyzer.On(ship);
            ReadCargo(job);
            var signals = ship == null ? null : new Signals(ship); ReadPlaces(signals);
            dest = busy ? job.To : ship == null ? null : FlightGlobals.Vessels.FirstOrDefault(v => v.id == target && v != ship && Storage.Has(v));
            route = busy ? job.Path : dest == null ? null : on == null ? signals.Best(dest) : Signals.Pick(ship, dest, on);
            if (job != null && job != heard && !job.Running) { heard = job; if (job.Result != "parado") Sound.Play(job.Failed ? Tone.Fail : Tone.Done, 1.3f); }
            // com um destino escolhido, o clique nos satélites muda a rota; as outras naves continuam trocando o destino
            var relays = signals == null ? new List<Vessel>() : signals.Relays; bool routing = dest != null && !choosing;
            map.ships = busy ? new List<Vessel>() : spots.Where(p => p.holds && !(routing && relays.Contains(p.v))).Select(p => p.v).ToList(); map.ghost = ship == null; map.senders = Sending;
            map.Show(ship ?? map.ships.FirstOrDefault() ?? FlightGlobals.Vessels.FirstOrDefault(Storage.Craft), true); map.relays = relays; map.net.Clear(); if (signals != null) { map.net = signals.Net(ship, dest); } map.on = on; map.Aim(dest, route);
            if (fresh) { fresh = false; PaintRows(); }
        }
        void ReadCargo(RelayJob job)
        {
            var list = CargoItem.On(ship);
            if (job != null && job.From == ship) list.AddRange(job.Items.Where(i => i.sent)); // os enviados ficam no fim, em cinza
            string k = (ship == null ? "" : ship.id.ToString()) + string.Join("|", list.Select(i => Id(i)).ToArray());
            var were = items.Where(i => !i.sent && marked.Contains(i.key)).ToList(); items = list; if (k == itemsKey) return;
            // a numeração de experimentos repetidos muda quando um sai: a marca acompanha o dado, não o número
            itemsKey = k; marked.Clear(); marked.UnionWith(items.Where(i => !i.sent && were.Any(i.Same)).Select(i => i.key).ToList());
            var heights = rows.ToDictionary(p => p.Key, p => p.Value.y); foreach (var r in rows.Values) cargo.Remove(r);
            rows.Clear(); fresh = true;
            foreach (var i in items)
            {
                string id = Id(i); if (rows.ContainsKey(id)) continue;
                rows[id] = cargo.Add(Icons.Experiment(i.info.kind), i.info.body == "" ? null : Icons.Planet(i.info.body), i.info.title, i.info.place, () => Mark(id)); if (!i.sent) cargo.Menu(rows[id], () => Only(id), () => Mark(id), () => Discard(id));
                float y; if (heights.TryGetValue(id, out y)) rows[id].y = y; // as que sobram deslizam até o novo lugar
            }
            cargo.Fit(rows.Count, false); cargo.empty.text = ship == null ? Text.L("rlPickFrom") : rows.Count == 0 ? Text.L("rlEmpty") : "";
        }
        static string Id(CargoItem i) { return i.sent ? "enviado " + i.key + i.GetHashCode() : i.key; }
        void ReadPlaces(Signals s)
        {
            bool from = Sending;
            var list = from ? FlightGlobals.Vessels.Where(Storage.Craft).Select(v => new Place { v = v, amount = CargoItem.On(v).Count }).Select(p => { p.holds = p.amount > 0; return p; }).OrderByDescending(p => p.amount).ThenBy(p => p.v.vesselName).ToList()
                : s == null ? new List<Place>() : FlightGlobals.Vessels.Where(v => v != ship && Storage.Craft(v)).Select(v => new Place { v = v, route = s.Best(v), holds = Storage.Has(v) })
                .OrderByDescending(p => p.holds).ThenByDescending(p => p.route == null ? 0 : p.route.signal).ThenBy(p => p.v.vesselName).ToList();
            string k = from + string.Join("|", list.Select(p => p.v.id + p.v.vesselName + p.v.mainBody.bodyName + p.v.situation + p.holds).OrderBy(x => x, StringComparer.Ordinal).ToArray());
            if (k == spotsKey) foreach (var p in list) p.row = spots.First(o => o.v.id == p.v.id).row;
            else
            {
                spotsKey = k; fresh = true; foreach (var p in spots) places.Remove(p.row);
                foreach (var p in list)
                {
                    var v = p.v; bool can = p.holds;
                    p.row = places.Add(Icons.Ship(v.vesselType != VesselType.Probe && v.vesselType != VesselType.Relay), Icons.Planet(v.mainBody.name), v.GetDisplayName(), v.mainBody.displayName.LocalizeRemoveGender() + " - " + Vessel.GetSituationString(v), () => { if (can && !Busy) Choice(v, from); });
                }
                places.Fit(list.Count, true); places.empty.text = list.Count == 0 ? Text.L("rlNoPlaces") : "";
            }
            spots = list; places.count.text = list.Count == 0 ? "" : Text.Count("rlPlaces", list.Count);
        }

        public void Update(TextMeshProUGUI title, TextMeshProUGUI phase)
        {
            if (Time.unscaledTime < soon) { Slide(); return; }
            soon = Time.unscaledTime + Ui.Beat;
            var job = addon.Relay; bool busy = Busy, mine = job != null && job.From == ship && (busy || job.To == dest); var picked = Picked; double size = picked.Sum(i => i.data.dataAmount), study = busy ? 0 : picked.Sum(i => Analyzer.Seconds(i.data, lab)); // a análise vem antes do envio de cada um
            if (busy) route = job.Path;
            double rate = RelayJob.Rate(antenna, route); string hops = route == null ? Text.L("rlSignal") : route.Jumps <= 1 ? Text.L("rlDirect") : Text.L("rlSignal") + "  -  " + Text.L("rlJumps", route.Jumps.ToString());
            title.text = ship == null ? "Relay" : Text.Name(ship) + (dest == null ? "" : "  >  " + Text.Name(dest));
            phase.color = busy ? Ui.Orange : Ui.Dim;
            phase.text = busy ? job.Phase : ship == null ? Text.L("rlPickFrom") : antenna == null ? Text.L("rlNoAntenna") : dest == null ? Text.L("rlPick") : route == null ? Text.L("rlNoSignal")
                : route.Jumps <= 1 ? Text.L("rlDirect") : Text.L("rlVia", string.Join(", ", route.stops.Skip(1).Take(route.Jumps - 1).Select(p => p.Name).Concat(route.also.Select(o => "+ " + string.Join(", ", o.stops.Skip(1).Take(o.Jumps - 1).Select(p => p.Name).ToArray()))).ToArray()).Replace(", + ", " + ")) + (route.slow != null && antenna.DataRate * Signals.Pass(route.first) > route.Flow * 1.02 ? "  -  " + Text.L("rlSlow", route.slow.Name, route.Flow.ToString("N1")) : "");
            notice.Set(job, job != null && job.Failed, job == null || !job.Failed ? "" : job.Phase, job != null && job.Result == "sumiu");
            map.Flow(busy && job.Speed > 0, busy);
            bool free = !busy && !choosing && dest != null && antenna != null; bool pointing = !busy && map.Choosable && (choosing || dest == null) && map.ships.Count > 0; hint.gameObject.SetActive(pointing || (free && on == null && map.relays.Count > 0)); hint.text = Text.L(pointing ? Sending ? "mapFrom" : "mapTo" : "rlHint"); auto.gameObject.SetActive(free && on != null);

            int chosen = Marked.Count; PaintRows();
            cargo.count.text = items.Count == 0 ? "" : chosen == 0 ? Text.Count("rlHas", items.Count(i => !i.sent)) : Text.L("rlChosen", chosen.ToString(), items.Count(i => !i.sent).ToString());
            originText.text = list == 2 ? Text.L("rlBack") : ship == null ? Text.L("rlPickFrom") : Text.L("rlFrom", Text.Name(ship));
            pickText.text = (list == 1 ? Text.L("rlBack") : dest == null ? Text.L("rlPick") : Text.L("rlTo", Text.Name(dest))) + "";
            sendText.text = Text.L(chosen == 0 ? "rlSendAll" : "rlSend") + "\n<size=78%>" + size.ToString("N1") + " Mits   " + (rate > 0 ? Text.Time(size / rate + study) : "-") + "</size>";
            pick.gameObject.SetActive(!busy); origin.gameObject.SetActive(!busy && !HighLogic.LoadedSceneIsFlight); send.gameObject.SetActive(!busy); stop.gameObject.SetActive(busy);
            pick.interactable = ship != null; send.interactable = dest != null && route != null && antenna != null && picked.Count > 0;

            float d = mine ? job.Progress : 0; double strong = route == null ? 0 : route.Keep, now = busy ? job.Speed : rate, todo = busy ? job.Total - job.Sent : size, packet = antenna == null ? 1 : Math.Max(0.1, ((ModuleDataTransmitter)antenna).packetSize);
            radio.Numbers((d * 100).ToString("N0") + "%", (strong * 100).ToString("N0") + "%", hops,
                now > 0 ? now.ToString("N1") + " Mits/s" : "-", now > 0 && todo > 0 ? Text.Time(todo / now + study) : "-", antenna == null ? "-" : (todo * antenna.DataResourceCost + (lab == null ? 0 : study * lab.power)).ToString("N0"), antenna == null ? "-" : Math.Ceiling(todo / packet).ToString("N0"));
            to = dest != null ? dest.mainBody : ship != null ? ship.mainBody : null; live = busy && now > 0; pace = now <= 0 ? 0 : busy ? 0.8f + Mathf.Min(1, (float)now / 20) : 0.25f; radio.Draw(to, live, pace);
            energy.Update(ship); confirm.Update(dest, route, lab, route == null || route.Jumps <= 1 ? hops : phase.text, Ready);
        }
        // Entre uma pintura e outra só anda o que se move: as linhas, o menu delas e o painel da antena
        float soon, pace; CelestialBody to; bool live;
        void Slide()
        {
            bool busy = Busy, ready = Ready;
            if (choosing) for (int n = 0; n < spots.Count; n++) places.Place(spots[n].row, n);
            else for (int n = 0; n < items.Count; n++)
            {
                var i = items[n]; Row r; if (i.sent || !rows.TryGetValue(i.key, out r)) continue;
                cargo.Place(r, n); cargo.Options(r, !busy, ready, marked.Contains(i.key));
            }
            radio.Draw(to, live, pace);
        }
        void PaintRows()
        {
            var job = addon.Relay; bool busy = Busy, ready = Ready;
            for (int n = 0; n < items.Count; n++) PaintCargo(items[n], n, busy ? job : null, ready);
            for (int n = 0; n < spots.Count; n++)
            {
                var p = spots[n]; bool sel = p.v.id == (Sending ? source : target); places.Place(p.row, n);
                if (Sending) { places.Paint(p.row, sel ? Ui.Lime : p.holds ? ListPanel.White : ListPanel.Gray, sel, !p.holds, p.holds ? Text.Count("rlHas", p.amount) : Text.L("rlEmpty"), -1); continue; }
                places.Paint(p.row, sel ? Ui.Lime : p.route == null || !p.holds ? ListPanel.Gray : ListPanel.White, sel, p.route == null || !p.holds,
                    !p.holds ? Text.L("rlNoRoom") : p.route == null ? Text.L("rlNoSignal") : Text.L(p.route.Jumps <= 1 ? "rlDirect" : "rlSignal") + " " + (p.route.Keep * 100).ToString("N0") + "%" + (p.route.Jumps <= 1 ? "" : "  -  " + Text.L("rlJumps", p.route.Jumps.ToString())), -1);
            }
        }
        // Mits e ciência guardados; com sinal abaixo de 100%, também a ciência que sobra se enviar
        static string Worths(CargoItem i, double keep)
        {
            if (i.sent) return (i.data.dataAmount * i.kept).ToString("N1") + " Mits" + (Worth.Counts ? "  -  " + Worth.Sci(Worth.Science(i.data, i.kept)) : "");
            return i.data.dataAmount.ToString("N1") + " Mits" + (!Worth.Counts ? "" : "  -  " + (keep >= 1 ? "" : Worth.Num(i.Science) + " > ") + Worth.Sci(keep >= 1 ? i.Science : Worth.Science(i.data, keep))) + (keep < 1 ? "  (" + (keep * 100).ToString("N0") + "%)" : "");
        }
        void PaintCargo(CargoItem i, int n, RelayJob job, bool ready)
        {
            Row r; if (!rows.TryGetValue(Id(i), out r)) return;
            var going = job == null ? null : job.Items.FirstOrDefault(o => o.Same(i)); float p = going == null || i.sent ? -1 : job.ProgressOf(going);
            bool on = job == null || going != null, mark = job == null && !i.sent && marked.Contains(i.key); double keep = i.sent ? i.kept : job == null && route != null ? route.Keep * Analyzer.Share(i.data, lab) : 1; string mits = Worths(i, keep);
            cargo.Place(r, n);
            cargo.Paint(r, i.sent || !on ? ListPanel.Gray : p >= 0 ? Ui.Orange : mark ? Ui.Blue : ListPanel.White, mark, i.sent || !on,
                i.sent ? Text.L("rlSentRow", mits) : p >= 0 ? Text.L(job.Analysis >= 0 ? "anRow" : "rlRow", (p * 100).ToString("N0")) : mits + (job != null && on ? "  -  " + Text.L("expWait") : ""), p);
            cargo.Options(r, job == null && !i.sent, ready, mark);
        }
    }
}
