using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Relab
{
    // Aba Relay: manda experimentos da nave no controle para outra nave, pelo caminho de sinal mais forte
    class RelayPage : IPage
    {
        const float X = Ui.RightX, W = Ui.RightW;
        static Guid target; // lembra o destino entre uma abertura e outra
        class Place { public Vessel v; public Route route; public Row row; public bool holds; }

        readonly RelabAddon addon; readonly ListPanel cargo, places; readonly MapPanel map; readonly EnergyBar energy; readonly Notice notice;
        readonly Button pick, send, stop; readonly TextMeshProUGUI pickText, sendText; readonly Dial data, signal; readonly TextMeshProUGUI speed, left, count, power;
        readonly Dictionary<string, Row> rows = new Dictionary<string, Row>(); readonly HashSet<string> off = new HashSet<string>(); // "off" = desmarcados
        List<CargoItem> items = new List<CargoItem>(); List<Place> spots = new List<Place>(); string itemsKey, spotsKey; bool choosing;
        RelayJob heard; Vessel ship, dest; Route route; IScienceDataTransmitter antenna;
        public RectTransform Root { get; private set; }

        public RelayPage(RelabAddon a, Transform win)
        {
            addon = a; Root = Ui.Node("relay", win, 0, 0, 1920, 1060);
            cargo = new ListPanel(Root, -640, -32, 956); cargo.title.text = Text.L("expTitle");
            places = new ListPanel(Root, -640, -32, 956); places.title.text = Text.L("rlPick");
            map = MapPanel.Create(Root, X, 176, W, 540);
            pick = Ui.Btn(Root, X - W / 2 + 380, -146, 760, 80, Ui.Track, () => Choose(!choosing)); pickText = Ui.Txt(pick.transform, 0, 0, 740, 66, 21, Ui.Bright, "");
            send = Ui.Btn(Root, X + W / 2 - 249, -146, 498, 80, Ui.Track, Send); sendText = Ui.Txt(send.transform, 0, 0, 480, 66, 21, Ui.Lime, "");
            stop = Ui.Btn(Root, X, -146, W, 80, Ui.Track, () => addon.StopRelay()); Ui.Txt(stop.transform, 0, 0, 600, 44, 26, Ui.Orange, Text.L("rlStop"));
            data = new Dial(Root, -195, Ui.Orange, Text.L("rlData")); signal = new Dial(Root, 125, Ui.Green, Text.L("rlSignal"));
            speed = Ui.Card4(Root, 0, Text.L("rlSpeed")); left = Ui.Card4(Root, 1, Text.L("rlLeft")); count = Ui.Card4(Root, 2, Text.L("rlCount")); power = Ui.Card4(Root, 3, Text.L("rlCost"));
            energy = new EnergyBar(Root, 614, -476, 632); notice = new Notice(Root, X, -40); if (!Busy) heard = addon.Relay; Choose(false);
        }
        bool Busy { get { return addon.Relay != null && addon.Relay.Running; } }
        List<CargoItem> Picked { get { return items.Where(i => !i.sent && !off.Contains(i.key)).ToList(); } }

        public void Choose(bool on) { map.choosing = choosing = on && !Busy; cargo.Show(!choosing); places.Show(choosing); }
        public void Aim(Vessel v) { target = v.id; Choose(false); Read(); }
        public void Send()
        {
            if (Busy || dest == null || route == null || Picked.Count == 0) return;
            Choose(false); addon.BeginRelay(new RelayJob(ship, dest, Picked)); Read();
        }

        public void Read()
        {
            var job = addon.Relay; bool busy = Busy;
            ship = busy ? job.From : HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            antenna = RelayJob.Antenna(ship);
            ReadCargo(job);
            var signals = ship == null ? null : new Signals(ship); ReadPlaces(signals);
            var spot = spots.FirstOrDefault(p => p.v.id == target && p.holds); dest = busy ? job.To : spot == null ? null : spot.v;
            route = busy ? job.Path : spot == null ? null : antenna == null ? spot.route : Signals.Split(ship, dest, spot.route, antenna.DataRate);
            if (job != null && job != heard && !job.Running) { heard = job; if (job.Result != "parado") Sound.Play(job.Failed ? Tone.Fail : Tone.Done, 1.3f); }
            map.Show(ship, true); if (signals != null) { map.relays = signals.Relays; map.net = signals.Net(ship, dest); } map.Aim(dest, route);
        }
        void ReadCargo(RelayJob job)
        {
            var list = CargoItem.On(ship);
            if (job != null && job.From == ship) list.AddRange(job.Items.Where(i => i.sent)); // os enviados ficam no fim, em cinza
            string k = (ship == null ? "" : ship.id.ToString()) + string.Join("|", list.Select(i => Id(i)).ToArray());
            items = list; if (k == itemsKey) return;
            itemsKey = k; foreach (var r in rows.Values) cargo.Remove(r);
            rows.Clear();
            foreach (var i in items)
            {
                string id = Id(i); if (rows.ContainsKey(id)) continue;
                rows[id] = cargo.Add(Icons.Experiment(i.info.kind), i.info.body == "" ? null : Icons.Planet(i.info.body), i.info.title, i.info.place, () => { if (!Busy && !off.Remove(id)) off.Add(id); });
            }
            cargo.Fit(rows.Count, false); cargo.empty.text = ship == null ? Text.L("rlNoShip") : rows.Count == 0 ? Text.L("rlEmpty") : "";
        }
        static string Id(CargoItem i) { return i.sent ? "enviado " + i.key + i.GetHashCode() : i.key; }
        void ReadPlaces(Signals s)
        {
            var list = s == null ? new List<Place>() : FlightGlobals.Vessels.Where(v => v != ship && Storage.Craft(v)).Select(v => new Place { v = v, route = s.To(v), holds = Storage.Has(v) })
                .OrderByDescending(p => p.holds).ThenByDescending(p => p.route == null ? 0 : p.route.signal).ThenBy(p => p.v.vesselName).ToList();
            string k = string.Join("|", list.Select(p => p.v.id + p.v.vesselName + p.v.mainBody.bodyName + p.v.situation + p.holds).OrderBy(x => x, StringComparer.Ordinal).ToArray());
            if (k == spotsKey) foreach (var p in list) p.row = spots.First(o => o.v.id == p.v.id).row;
            else
            {
                spotsKey = k; foreach (var p in spots) places.Remove(p.row);
                foreach (var p in list)
                {
                    var v = p.v; bool can = p.holds;
                    p.row = places.Add(Icons.Ship(v.vesselType != VesselType.Probe && v.vesselType != VesselType.Relay), Icons.Planet(v.mainBody.name), v.GetDisplayName(), v.mainBody.displayName.LocalizeRemoveGender() + " - " + Vessel.GetSituationString(v), () => { if (can) Aim(v); });
                }
                places.Fit(list.Count, true); places.empty.text = list.Count == 0 ? Text.L("rlNoPlaces") : "";
            }
            spots = list; places.count.text = list.Count == 0 ? "" : Text.L("rlPlaces", list.Count.ToString());
        }

        public void Update(TextMeshProUGUI title, TextMeshProUGUI phase)
        {
            var job = addon.Relay; bool busy = Busy, mine = job != null && job.From == ship && (busy || job.To == dest); var picked = Picked; double size = picked.Sum(i => i.data.dataAmount);
            if (busy) route = job.Path;
            double rate = RelayJob.Rate(antenna, route); string hops = route == null ? "-" : route.Jumps <= 1 ? Text.L("rlDirect") : Text.L("rlJumps", route.Jumps.ToString());
            title.text = ship == null ? "Relay" : ship.GetDisplayName() + (dest == null ? "" : "  >  " + dest.GetDisplayName());
            phase.color = busy ? Ui.Orange : Ui.Dim;
            phase.text = busy ? job.Phase : ship == null ? "" : antenna == null ? Text.L("rlNoAntenna") : dest == null ? Text.L("rlPick") : route == null ? Text.L("rlNoSignal")
                : route.Jumps <= 1 ? Text.L("rlDirect") : Text.L("rlVia", string.Join(", ", route.stops.Skip(1).Take(route.Jumps - 1).Select(p => p.Name).Concat(route.also.Select(o => "+ " + string.Join(", ", o.stops.Skip(1).Take(o.Jumps - 1).Select(p => p.Name).ToArray()))).ToArray())) + (route.slow != null && antenna.DataRate * Signals.Pass(route.first) > route.Flow * 1.02 ? "  -  " + Text.L("rlSlow", route.slow.Name, route.Flow.ToString("N1")) : "");
            notice.Set(job, job != null && job.Failed, job == null ? "" : job.Phase, job != null && job.Result == "sumiu");
            map.Flow(busy && job.Speed > 0, busy);

            for (int n = 0; n < items.Count; n++) PaintCargo(items[n], n, busy ? job : null);
            cargo.count.text = items.Count == 0 ? "" : Text.L("rlChosen", picked.Count.ToString(), items.Count(i => !i.sent).ToString());
            for (int n = 0; n < spots.Count; n++)
            {
                var p = spots[n]; bool sel = p.v.id == target; places.Place(p.row, n);
                places.Paint(p.row, sel ? Ui.Lime : p.route == null || !p.holds ? ListPanel.Gray : ListPanel.White, sel, p.route == null || !p.holds,
                    !p.holds ? Text.L("rlNoRoom") : p.route == null ? Text.L("rlNoSignal") : Text.L("rlSignal") + " " + (p.route.signal * 100).ToString("N0") + "%  -  " + (p.route.Jumps <= 1 ? Text.L("rlDirect") : Text.L("rlJumps", p.route.Jumps.ToString())), -1);
            }

            pickText.text = (choosing ? Text.L("rlBack") : dest == null ? Text.L("rlPick") : Text.L("rlTo", dest.GetDisplayName())) + "";
            sendText.text = Text.L("rlSend") + "\n<size=16>" + size.ToString("N1") + " Mits   " + (rate > 0 ? Text.Time(size / rate) : "-") + "</size>";
            pick.gameObject.SetActive(!busy); send.gameObject.SetActive(!busy); stop.gameObject.SetActive(busy);
            pick.interactable = ship != null; send.interactable = dest != null && route != null && antenna != null && picked.Count > 0;

            float d = mine ? job.Progress : 0; data.Set(d, (d * 100).ToString("N0") + "%", mine ? Text.L("rlOf", job.Sent.ToString("N1"), job.Total.ToString("N1")) : Text.L("rlOf", "0", size.ToString("N1")));
            double strong = route == null ? 0 : route.signal; signal.Set((float)strong, (strong * 100).ToString("N0") + "%", hops + (route == null || route.Bonus < 1.05 ? "" : "  -  " + Text.L("rlBonus", route.Bonus.ToString("N1"))));
            speed.text = busy ? job.Speed.ToString("N1") + " Mits/s" : rate > 0 ? rate.ToString("N1") + " Mits/s" : "-";
            left.text = busy ? job.Speed > 0 ? Text.Time((job.Total - job.Sent) / job.Speed) : "-" : rate > 0 && size > 0 ? Text.Time(size / rate) : "-";
            count.text = mine ? Text.L("rlOf2", job.Done.ToString(), job.Items.Count.ToString()) : "-";
            power.text = antenna == null ? "-" : ((busy ? job.Total - job.Sent : size) * antenna.DataResourceCost).ToString("N0");
            energy.Update(ship);
        }
        void PaintCargo(CargoItem i, int n, RelayJob job)
        {
            Row r; if (!rows.TryGetValue(Id(i), out r)) return;
            var going = job == null ? null : job.Items.FirstOrDefault(o => o.data == i.data); float p = going == null || i.sent ? -1 : job.ProgressOf(going);
            bool on = job == null ? !off.Contains(i.key) : going != null; string mits = i.data.dataAmount.ToString("N1") + " Mits";
            cargo.Place(r, n);
            cargo.Paint(r, i.sent || !on ? ListPanel.Gray : p >= 0 ? Ui.Orange : ListPanel.White, false, i.sent || !on,
                i.sent ? Text.L("rlSentRow", mits) : p >= 0 ? Text.L("rlRow", (p * 100).ToString("N0")) : mits + "  -  " + Text.L(!on ? "rlOff" : job != null ? "expWait" : "rlOn"), p);
        }
    }
}
