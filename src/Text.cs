using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Relab
{
    static class Text
    {
        public static string L(string k, params string[] a) { return KSP.Localization.Localizer.Format("#Relab_" + k, a); }
        public static string Count(string k, int n) { return L(n == 1 ? k + "One" : k, n.ToString()); }
        public static string Time(double s) { return Bad(s) ? "-" : KSPUtil.PrintDateDeltaCompact(s, true, s < 3600); }
        // no botão cabe só anos e dias
        public static string ShortTime(double s) { return Bad(s) ? "-" : KSPUtil.PrintDateDeltaCompact(s, s < KSPUtil.dateTimeFormatter.Day, false); }
        static bool Bad(double s) { return double.IsInfinity(s) || double.IsNaN(s); }
        public static void Show(string s) { ScreenMessages.PostScreenMessage(s, 8f, ScreenMessageStyle.UPPER_CENTER); Log(s); }
        public static void Log(string s) { Debug.Log("[Relab] " + s); }
    }
}
