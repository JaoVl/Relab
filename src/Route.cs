using System;
using System.Collections.Generic;
using System.Linq;
using CommNet;

namespace Relab
{
    // Um ponto do caminho do sinal: nave, satélite ou estação de Kerbin
    class Stop
    {
        public Vessel vessel; public CommNode node;
        public string Name { get { return vessel != null ? vessel.GetDisplayName() : KSP.Localization.Localizer.Format(node.displayName); } }
        public Vector3d Position { get { return vessel != null ? vessel.GetWorldPos3D() : node.precisePosition; } }
    }
    class Route { public readonly List<Stop> stops = new List<Stop>(); public double signal, first = 1, flow = double.MaxValue; public Stop slow; // "flow" = Mits/s que os satélites do meio aguentam; "slow" = o que aguenta menos
        public int Jumps { get { return stops.Count - 1; } }
        // Os outros caminhos, quando a pessoa ligou mais de um satélite
        public readonly List<Route> also = new List<Route>();
        public double Flow { get { double f = flow; foreach (var r in also) f += Math.Min(r.flow, 1e9); return f; } }
        // Parte dos dados que chega inteira do outro lado: é o sinal, em porcentagem redonda como na tela. Com mais de um caminho, cada um conta pelo que carrega.
        public double Keep { get { double f = 0, s = 0; foreach (var r in All) { double x = Math.Min(r.flow, 1e9); f += x; s += x * r.signal; } return Math.Max(1, Math.Min(100, Math.Round(100 * s / f))) / 100; } }
        public IEnumerable<Route> All { get { yield return this; foreach (var r in also) yield return r; } }
    }

    // Caminhos de sinal a partir de uma nave. O sinal de um caminho é o produto dos trechos; vence o mais forte, direto ou por satélites.
    // Passar pela superfície (antenas de Kerbin ou nave pousada no meio do caminho) perde sinal: só quando não há caminho pelo espaço.
    class Signals
    {
        class Reach { public double signal; public CommNode from; public bool closed; }
        const double Weak = 0.05; // abaixo disso um caminho não conta
        readonly Vessel source; readonly CommNode start; readonly bool sky; Signals above;
        readonly Dictionary<CommNode, Reach> best = new Dictionary<CommNode, Reach>();
        readonly Dictionary<CommNode, List<CommLink>> links = new Dictionary<CommNode, List<CommLink>>();
        readonly Dictionary<CommNode, Vessel> owners = new Dictionary<CommNode, Vessel>();

        public static CommNode Node(Vessel v) { return v == null || v.Connection == null ? null : v.Connection.Comm; }

        // "on" nulo: o caminho mais forte, um só. Com satélites escolhidos: só eles, e se houver mais de um caminho separado, até três ao mesmo tempo.
        public static Route Pick(Vessel from, Vessel to, HashSet<Guid> on)
        {
            if (on == null) return new Signals(from).Best(to);
            var skip = new HashSet<CommNode>(); var ground = new HashSet<CommNode>(); var ours = new HashSet<CommNode>();
            foreach (var v in FlightGlobals.Vessels) { var n = Node(v); if (n == null) continue; ours.Add(n); if (v != from && v != to && !on.Contains(v.id)) skip.Add(n); }
            if (CommNetNetwork.Instance != null && CommNetNetwork.Instance.CommNet != null) foreach (var l in CommNetNetwork.Instance.CommNet.Links) { if (!ours.Contains(l.a)) ground.Add(l.a); if (!ours.Contains(l.b)) ground.Add(l.b); }
            var used = new HashSet<CommNode>(skip); used.UnionWith(ground);
            var main = new Signals(from, used).To(to); if (main == null || main.signal < Weak) return new Signals(from, skip).Best(to); // sem satélite que sirva, vale passar pelas antenas de Kerbin
            for (var r = main; main.also.Count < 2; )
            {
                for (int n = 1; n < r.Jumps; n++) used.Add(r.stops[n].node);
                r = new Signals(from, used).To(to); if (r == null || r.Jumps < 2 || r.signal < Weak) break;
                main.also.Add(r);
            }
            return main;
        }
        // O caminho automático: pelo espaço sempre que houver um que preste
        public Route Best(Vessel v)
        {
            if (above == null) above = new Signals(source, skipped, true);
            var r = above.To(v); return r != null && r.signal >= Weak ? r : To(v);
        }
        bool Surface(CommNode n) { Vessel o; return n != start && (!owners.TryGetValue(n, out o) || o.LandedOrSplashed); }
        readonly HashSet<CommNode> skipped;
        public Signals(Vessel v, HashSet<CommNode> skip = null, bool sky = false)
        {
            source = v; start = Node(v); skipped = skip; this.sky = sky;
            if (start == null || !CommNetScenario.CommNetEnabled || CommNetNetwork.Instance == null || CommNetNetwork.Instance.CommNet == null) return;
            foreach (var o in FlightGlobals.Vessels) { var n = Node(o); if (n != null) owners[n] = o; }
            foreach (var l in CommNetNetwork.Instance.CommNet.Links) { if (skip != null && (skip.Contains(l.a) || skip.Contains(l.b))) continue; Of(l.a).Add(l); Of(l.b).Add(l); }
            best[start] = new Reach { signal = 1 };
            while (true)
            {
                CommNode u = null; Reach r = null;
                foreach (var p in best) if (!p.Value.closed && (r == null || p.Value.signal > r.signal)) { u = p.Key; r = p.Value; }
                if (u == null) break;
                r.closed = true; if (sky && Surface(u)) continue; // chega até ali, mas não segue adiante
                foreach (var l in Of(u))
                {
                    var to = l.a == u ? l.b : l.a; double s = r.signal * Strength(l, u, u != start, true) * (owners.ContainsKey(to) ? 0.9999 : 0.999); Reach old; // empate: menos pulos, e satélite antes das antenas de Kerbin
                    if (s > 0.0001 && (!best.TryGetValue(to, out old) || s > old.signal)) best[to] = new Reach { signal = s, from = u };
                }
            }
        }
        public List<Vessel> Relays { get { var r = new List<Vessel>(); foreach (var p in owners) if (p.Key.antennaRelay.power > 0) r.Add(p.Value); return r; } }
        // Todas as ligações da rede, aos pares, para desenhar o mapa inteiro. Entre as pontas, só as que têm um retransmissor.
        public List<CommNode> Net(Vessel from, Vessel to)
        {
            var r = new List<CommNode>(); CommNode a = Node(from), b = Node(to);
            foreach (var p in links) foreach (var l in p.Value)
            {
                if (l.a != p.Key || r.Count >= 160) continue;
                bool ra = l.a.antennaRelay.power > 0 && owners.ContainsKey(l.a), rb = l.b.antennaRelay.power > 0 && owners.ContainsKey(l.b);
                if ((ra && (rb || l.b == a || l.b == b)) || (rb && (l.a == a || l.a == b))) { r.Add(l.a); r.Add(l.b); }
            }
            return r;
        }
        List<CommLink> Of(CommNode n) { List<CommLink> r; if (!links.TryGetValue(n, out r)) links[n] = r = new List<CommLink>(); return r; }

        // Quem está no meio do caminho precisa de antena de retransmissão; as pontas, não
        static double Strength(CommLink l, CommNode from, bool fromRelays, bool toRelays)
        {
            bool a = l.a == from ? fromRelays : toRelays, b = l.a == from ? toRelays : fromRelays;
            if (a && b) return l.bothRelay ? l.strengthRR : 0;
            if (a) return l.aCanRelay ? Math.Max(l.strengthAR, l.strengthRR) : 0;
            if (b) return l.bCanRelay ? Math.Max(l.strengthBR, l.strengthRR) : 0;
            return Math.Max(l.strengthRR, Math.Max(l.strengthAR, l.strengthBR));
        }

        public Route To(Vessel v)
        {
            var end = Node(v); var r = new Route();
            if (!CommNetScenario.CommNetEnabled) { r.signal = 1; r.stops.Add(new Stop { vessel = source }); r.stops.Add(new Stop { vessel = v }); return r; }
            if (start == null || end == null) return null;
            CommNode last = null; double direct = Direct(end); r.signal = direct;
            foreach (var l in Of(end))
            {
                var u = l.a == end ? l.b : l.a; Reach b; if (!best.TryGetValue(u, out b) || (sky && Surface(u))) continue;
                double s = b.signal * Strength(l, u, u != start, false) * (u == start ? 1 : 0.9999); if (s > r.signal) { r.signal = s; last = u; }
            }
            if (r.signal < 0.001) return null;
            r.stops.Add(new Stop { vessel = v, node = end });
            for (var n = last; n != null && n != start; n = best[n].from) { Vessel o; owners.TryGetValue(n, out o); r.stops.Insert(0, new Stop { vessel = o, node = n }); }
            r.stops.Insert(0, new Stop { vessel = source, node = start });
            for (int n = 0; n < r.Jumps; n++)
            {
                var a = r.stops[n]; double leg = n + 1 < r.Jumps ? best[r.stops[n + 1].node].signal / best[a.node].signal : last == null ? r.signal : r.signal / best[a.node].signal;
                if (n == 0) { r.first = leg; continue; }
                double can = Relaying(a.vessel) * Pass(leg); if (can < r.flow) { r.flow = can; r.slow = a; }
            }
            return r;
        }
        // Quanto passa por um trecho, conforme o sinal dele
        public static double Pass(double signal) { return 0.1 + 0.9 * signal; }
        // Pacotes por segundo × tamanho do pacote das antenas de retransmissão da nave. As antenas de Kerbin não têm limite.
        static double Relaying(Vessel v)
        {
            if (v == null) return double.MaxValue;
            IEnumerable<ModuleDataTransmitter> all = v.loaded ? v.FindPartModulesImplementing<ModuleDataTransmitter>() : v.protoVessel.protoPartSnapshots.Where(p => p.partInfo != null && p.partInfo.partPrefab != null).SelectMany(p => p.partInfo.partPrefab.FindModulesImplementing<ModuleDataTransmitter>());
            return all.Where(t => t.antennaType == AntennaType.RELAY).Select(t => (double)t.DataRate).DefaultIfEmpty(1).Max();
        }
        // O jogo não liga duas naves sem retransmissor, nem lado a lado; aqui elas se falam direto se houver alcance e nada no meio
        double Direct(CommNode end)
        {
            double pa = Math.Max(start.antennaTransmit.power, start.antennaRelay.power), pb = Math.Max(end.antennaTransmit.power, end.antennaRelay.power);
            if (pa <= 0 || pb <= 0) return 0;
            Vector3d a = start.precisePosition, d = end.precisePosition - a; double x = 1 - d.magnitude / CommNetScenario.RangeModel.GetMaximumRange(pa, pb);
            if (x <= 0) return 0;
            foreach (var b in FlightGlobals.Bodies)
            {
                double t = Math.Max(0, Math.Min(1, Vector3d.Dot(b.position - a, d) / Math.Max(1, d.sqrMagnitude)));
                if ((a + d * t - b.position).magnitude < b.Radius * 0.9) return 0;
            }
            return x * x * (3 - 2 * x);
        }
    }
}
