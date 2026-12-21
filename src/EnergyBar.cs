using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Relab
{
    // Bateria da nave. Clicar troca entre porcentagem e unidades (vale para as duas abas e fica lembrado).
    class EnergyBar
    {
        const string Key = "Relab.EnergiaUnidades";
        readonly Image fill; readonly TextMeshProUGUI value; readonly float width; float next; double amount, max;

        public EnergyBar(Transform parent, float x, float y, float w)
        {
            // o desenho é uma pilha deitada, bem comprida: contorno, bico na ponta e a carga por dentro
            var hit = Ui.Btn(parent, x, y, w, 56, Color.white, () => { PlayerPrefs.SetInt(Key, 1 - PlayerPrefs.GetInt(Key, 0)); PlayerPrefs.Save(); next = 0; });
            hit.colors = Ui.Colors(Ui.Back, Ui.Card, Ui.Down);
            var b = Ui.Node("bateria", hit.transform, -7, 0, w - 14, 52); width = w - 14 - 14;
            var tip = Ui.Round(b, (w - 14) / 2 + 4, 0, 16, 24, Ui.Dim, false); tip.pixelsPerUnitMultiplier = 4;
            Ui.Round(b, 0, 0, w - 14, 52, Ui.Back, false);
            fill = Ui.Round(b, 0, 0, width, 38, Ui.Green, false); fill.pixelsPerUnitMultiplier = 1.5f; fill.rectTransform.pivot = new Vector2(0, 0.5f); fill.rectTransform.anchoredPosition = new Vector2(-width / 2, 0);
            Ui.Round(b, 0, 0, w - 14, 52, Ui.Dim, true);
            Ui.Lcd(Ui.Txt(b, -w / 4, 0, w / 2 - 50, 34, 26, Ui.Bright, Text.L("energy"), TextAlignmentOptions.Left));
            value = Ui.Lcd(Ui.Txt(b, w / 4, 0, w / 2 - 50, 34, 27, Ui.Bright, "", TextAlignmentOptions.Right));
        }
        public void Update(Vessel v)
        {
            if (Time.unscaledTime >= next) { next = Time.unscaledTime + 0.25f; Read(v); }
            double part = max <= 0 ? 0 : Math.Min(1, amount / max);
            fill.rectTransform.sizeDelta = new Vector2(width * (float)part, 38); var c = part < 0.15 ? Ui.Red : part < 0.35 ? Ui.Orange : Ui.Green; fill.color = new Color(c.r * 0.8f, c.g * 0.8f, c.b * 0.8f, 1); // mais escura, para o texto ler bem
            value.text = max <= 0 ? "-" : PlayerPrefs.GetInt(Key, 0) == 1 ? amount.ToString("N0") + " / " + max.ToString("N0") : (part * 100).ToString("N0") + "%";
        }
        void Read(Vessel v)
        {
            amount = max = 0; if (v == null) return;
            if (v.loaded) { v.GetConnectedResourceTotals(PartResourceLibrary.ElectricityHashcode, out amount, out max); return; }
            if (v.protoVessel == null) return; // nave distante: última leitura guardada pelo jogo
            foreach (var p in v.protoVessel.protoPartSnapshots) foreach (var r in p.resources) if (r.resourceName == "ElectricCharge") { amount += r.amount; max += r.maxAmount; }
        }
    }
}
