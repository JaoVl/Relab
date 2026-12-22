using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using KSP.Localization;
using UnityEngine;

namespace Relab
{
    static class Text
    {
        // A tradução do jogo é lenta e a tela pede os mesmos textos o tempo todo: guarda o que já veio
        static readonly Dictionary<string, string> known = new Dictionary<string, string>();
        static string Keep(string k, string v) { if (known.Count > 600) known.Clear(); known[k] = v; return v; }
        public static string L(string k)
        {
            string r; return known.TryGetValue(k, out r) ? r : Keep(k, Localizer.Format("#Relab_" + k));
        }
        public static string L(string k, params string[] a)
        {
            string r, id = k + "\n" + string.Join("\n", a); return known.TryGetValue(id, out r) ? r : Keep(id, Localizer.Format("#Relab_" + k, a));
        }
        public static string Name(Vessel v) { string r, id = "nave\n" + v.vesselName; return known.TryGetValue(id, out r) ? r : Keep(id, v.GetDisplayName()); }
        public static string Name(CelestialBody b) { string r, id = "astro\n" + b.bodyName; return known.TryGetValue(id, out r) ? r : Keep(id, b.displayName.LocalizeRemoveGender()); }
        public static string Count(string k, int n) { return L(n == 1 ? k + "One" : k, n.ToString()); }
        public static string Time(double s) { return Bad(s) ? "-" : KSPUtil.PrintDateDeltaCompact(s, true, s < 3600); }
        // no botão cabe só anos e dias
        public static string ShortTime(double s) { return Bad(s) ? "-" : KSPUtil.PrintDateDeltaCompact(s, s < KSPUtil.dateTimeFormatter.Day, false); }
        static bool Bad(double s) { return double.IsInfinity(s) || double.IsNaN(s); }
        public static void Show(string s) { ScreenMessages.PostScreenMessage(s, 8f, ScreenMessageStyle.UPPER_CENTER); Log(s); }
        public static void Log(string s) { Debug.Log("[Relab] " + s); }
    }
}
