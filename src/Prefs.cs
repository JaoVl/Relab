using System;
using System.IO;

namespace Relab
{
    // Escolhas da janela, guardadas num arquivo dentro da pasta do mod. O arquivo só nasce quando a pessoa muda alguma
    static class Prefs
    {
        static ConfigNode node;
        static string Where { get { return Path.Combine(KSPUtil.ApplicationRootPath, "GameData/Relab/PluginData/settings.cfg"); } }
        static ConfigNode Node { get { return node ?? (node = (File.Exists(Where) ? ConfigNode.Load(Where) : null) ?? new ConfigNode()); } }
        public static bool Get(string key) { bool on; return Node.HasValue(key) && bool.TryParse(Node.GetValue(key), out on) && on; }
        public static void Set(string key, bool on)
        {
            Node.SetValue(key, on.ToString(), true);
            try { Node.Save(Where); } catch (Exception e) { Text.Log("preferências: " + e.Message); }
        }
    }
}
