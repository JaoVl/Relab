using System;
namespace LabRelay
{
    // Mesma conta do ModuleScienceConverter: dD/dt = -k*D ; dS/dt = mult*k*D ; para se S passar do limite.
    public static class LabMath
    {
        public const double DoneData = 1.0;
        public static double K(double dataMult, double scientists, double researchTime)
        { return dataMult * scientists / Math.Pow(10.0, researchTime); }
        // Segundos até os dados caírem para "target"
        public static double TimeToData(double data, double target, double k)
        {
            if (data <= target) return 0;
            if (k <= 0 || target <= 0) return double.PositiveInfinity;
            return Math.Log(data / target) / k;
        }
        public static double DataAfter(double data, double k, double seconds) { return data * Math.Exp(-k * Math.Max(0, seconds)); }
        // Dados que sobram quando a ciência bate no limite (<=0: não enche com esses dados)
        public static double DataWhenFull(double data, double stored, double cap, double sciMult)
        { return data - Math.Max(0, cap - stored) / sciMult; }
    }
}
