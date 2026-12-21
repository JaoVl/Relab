using System;
using System.Collections.Generic;
using CommNet;

namespace LabRelay
{
    // Um ponto do caminho do sinal: nave, satélite ou estação de Kerbin
    class Stop
    {
        public Vessel vessel; public CommNode node;
        public string Name { get { return vessel != null ? vessel.GetDisplayName() : node.displayName; } }
        public Vector3d Position { get { return vessel != null ? vessel.GetWorldPos3D() : node.precisePosition; } }
    }
    class Route { public readonly List<Stop> stops = new List<Stop>(); public double signal, weakest = 1; public int Jumps { get { return stops.Count - 1; } }
        // Prêmio por uma rede bem montada: até 1,5x quando todos os trechos são fortes. Vale o trecho mais fraco: 60% não ganha nada, 95% ganha tudo.
        public double Bonus { get { return 1 + 0.5 * Math.Max(0, Math.Min(1, (weakest - 0.6) / 0.35)); } }
    }

    // Caminhos de sinal a partir de uma nave. O sinal de um caminho é o produto dos trechos; vence o mais forte, direto ou por satélites.
    class Signals
    {
        class Reach { public double signal; public CommNode from; public bool closed; }
        readonly Vessel source; readonly CommNode start;
        readonly Dictionary<CommNode, Reach> best = new Dictionary<CommNode, Reach>();
        readonly Dictionary<CommNode, List<CommLink>> links = new Dictionary<CommNode, List<CommLink>>();
        readonly Dictionary<CommNode, Vessel> owners = new Dictionary<CommNode, Vessel>();

        public static CommNode Node(Vessel v) { return v == null || v.Connection == null ? null : v.Connection.Comm; }

        public Signals(Vessel v)
        {
            source = v; start = Node(v);
            if (start == null || !CommNetScenario.CommNetEnabled || CommNetNetwork.Instance == null || CommNetNetwork.Instance.CommNet == null) return;
            foreach (var o in FlightGlobals.Vessels) { var n = Node(o); if (n != null) owners[n] = o; }
            foreach (var l in CommNetNetwork.Instance.CommNet.Links) { Of(l.a).Add(l); Of(l.b).Add(l); }
            best[start] = new Reach { signal = 1 };
            while (true)
            {
                CommNode u = null; Reach r = null;
                foreach (var p in best) if (!p.Value.closed && (r == null || p.Value.signal > r.signal)) { u = p.Key; r = p.Value; }
                if (u == null) break;
                r.closed = true;
                foreach (var l in Of(u))
                {
                    var to = l.a == u ? l.b : l.a; double s = r.signal * Strength(l, u, u != start, true) * (owners.ContainsKey(to) ? 0.9999 : 0.999); Reach old; // empate: menos pulos, e satélite antes das antenas de Kerbin
                    if (s > 0.0001 && (!best.TryGetValue(to, out old) || s > old.signal)) best[to] = new Reach { signal = s, from = u };
                }
            }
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
            CommNode last = null; double direct = Direct(end); r.signal = r.weakest = direct;
            foreach (var l in Of(end))
            {
                var u = l.a == end ? l.b : l.a; Reach b; if (!best.TryGetValue(u, out b)) continue;
                double s = b.signal * Strength(l, u, u != start, false) * (u == start ? 1 : 0.9999); if (s > r.signal) { r.signal = s; r.weakest = s / b.signal; last = u; }
            }
            if (r.signal < 0.001) return null;
            r.stops.Add(new Stop { vessel = v, node = end });
            for (var n = last; n != null && n != start; n = best[n].from) { r.weakest = Math.Min(r.weakest, best[n].signal / best[best[n].from].signal); Vessel o; owners.TryGetValue(n, out o); r.stops.Insert(0, new Stop { vessel = o, node = n }); }
            r.stops.Insert(0, new Stop { vessel = source, node = start });
            return r;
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
