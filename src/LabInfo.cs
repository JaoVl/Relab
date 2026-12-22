using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Relab
{
    // Retrato de um laboratório em um instante, com as contas de tempo e ciência
    public enum Goal { Full, Half, Smart, All }

    public class LabInfo
    {
        public Vessel vessel;
        public string partTitle;
        public uint partId;
        public double data, stored, cap, sciMult, k, lastUpdate, scientists;
        public bool running, autoSend, canSend;
        public ModuleScienceConverter conv; // null quando a nave não está carregada
        public ProtoPartSnapshot proto;
        public List<string> subjects = new List<string>(); // experimentos já colocados no laboratório
        public Dictionary<string, double> worth = new Dictionary<string, double>(); // quantos dados cada um rendeu, quando entrou pelo Relab

        public double Now { get { return Planetarium.GetUniversalTime(); } }
        public bool CanWork { get { return running && k > 0 && data >= LabMath.DoneData; } }

        public double TargetData(Goal g)
        {
            double full = LabMath.DataWhenFull(data, stored, cap, sciMult);
            if (g == Goal.Full) return Math.Max(full, LabMath.DoneData);
            if (g == Goal.Half) return data * 0.5;
            // otimizado: 85% da ciência em menos de 1/3 do tempo; o resto rende cada vez menos por dia
            return g == Goal.Smart ? Math.Max(data * 0.15, LabMath.DoneData) : LabMath.DoneData;
        }
        // Sem envio automático, o laboratório para ao encher antes de chegar nesse ponto
        public bool Reachable(Goal g)
        {
            if (!CanWork) return false;
            if (g == Goal.Full) return true;
            return autoSend || canSend || TargetData(g) >= LabMath.DataWhenFull(data, stored, cap, sciMult);
        }
        public bool FillsUp { get { return LabMath.DataWhenFull(data, stored, cap, sciMult) > LabMath.DoneData; } }
        public double EndUT(Goal g)
        {
            double full = LabMath.DataWhenFull(data, stored, cap, sciMult), target = TargetData(g);
            // já encheu e ficou parado: o resto só começa a contar a partir de agora
            if (conv != null && g != Goal.Full && target < full && lastUpdate + LabMath.TimeToData(data, full, k) < Now)
                return Now + LabMath.TimeToData(full, target, k);
            return Math.Max(Now, lastUpdate + LabMath.TimeToData(data, target, k));
        }
        public string Status
        {
            get
            {
                if (scientists <= 0) return Text.L("noScientist");
                if (!running) return Text.L("stopped");
                if (data < LabMath.DoneData) return Text.L("noData");
                if (stored >= cap - 0.5 && !autoSend) return Text.L("full");
                return Text.L(FillsUp ? "fillsIn" : "endsIn", Text.Time(EndUT(Goal.Full) - Now));
            }
        }
        public double Science(Goal g) { return (data - TargetData(g)) * sciMult; }
    }
}
