using System;

namespace Relab
{
    // O que o painel mostra do laboratório: ciência, parte da meta e dados que restam. Os três andam juntos, com o mesmo atraso,
    // e a lista de experimentos usa os mesmos dados: nada na tela conta uma história diferente do resto.
    class Tally
    {
        const double Lag = 1.2, Hurry = 0.35; // segundos: atraso com bolhas chegando, e pressa para completar quando a ciência sai
        public double Sci { get; private set; }
        public double Part { get; private set; }
        public double Data { get; private set; }
        public bool Full { get { return gone && !away && left <= 0; } } // a ciência já saiu do laboratório e a tela terminou de contar: o átomo pode subir
        double sci, part, data, lastSci, lastPart, lastData, left; bool gone, away; // "last" = como estava quando a ciência saiu; "away" = o átomo está subindo

        public void Reset(double nowSci, double nowPart, double nowData) { Sci = sci = nowSci; Part = part = nowPart; Data = data = nowData; gone = away = false; }
        // O que o laboratório tem agora
        public void See(double nowSci, double nowPart, double nowData, double cap)
        {
            if (nowSci < sci - cap * 0.03) { if (!gone) { gone = true; left = Hurry; lastSci = sci; lastPart = part; lastData = data; } }
            else if (nowSci < sci && !gone) Sci = Math.Max(0, Sci - (sci - nowSci)); // saída pequena, como a do envio automático de outro mod
            sci = nowSci;
            // o relógio do jogo volta um pouco quando o warp freia: só uma queda de verdade é outra meta
            if (nowPart < part - 0.03) { Part = part = lastPart = nowPart; } else part = Math.Max(part, nowPart);
            if (nowData > data + 1) { Data = data = lastData = nowData; } else data = Math.Min(data, nowData); // entrou dado novo
        }
        // "flow" = há bolhas saindo; "wait" = nenhuma chegou ainda; "last" = segundos até a última encostar
        public void Go(double dt, bool flow, bool wait, double last)
        {
            if (away || dt <= 0) return;
            if (gone) { double f = left <= dt ? 1 : dt / left; left -= dt; Step(f, lastSci, lastPart, lastData); return; }
            if (flow && wait) return;
            Step(flow ? 1 - Math.Exp(-dt / Lag) : Math.Min(1, dt / Math.Max(last, 0.25)), sci, part, data);
        }
        void Step(double f, double s, double p, double d) { Sci += (s - Sci) * f; Part += (p - Part) * f; Data += (d - Data) * f; }
        public void Leave() { away = true; }
        public void Arrive() { gone = away = false; Sci = 0; }
    }
}
