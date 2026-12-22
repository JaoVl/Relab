using System;
using KSP.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Relab
{
    // Bateria da nave. Clicar troca entre porcentagem e unidades (vale para as duas abas e fica lembrado).
    class EnergyBar
    {
        const string Key = "Relab.EnergiaUnidades";
        readonly Image fill; readonly RectTransform full, empty; readonly TextMeshProUGUI valueFull, valueEmpty; readonly float width; float next; double amount, max;

        public EnergyBar(Transform parent, float x, float y, float w)
        {
            // o desenho é uma pilha deitada, bem comprida: contorno, bico na ponta e a carga por dentro
            var b = Ui.Node("bateria", parent, x - 7, y, w - 14, 52); width = w - 14 - 14;
            var tip = Ui.Round(b, (w - 14) / 2 + 4, 0, 16, 24, Ui.Dim, false); tip.pixelsPerUnitMultiplier = 4;
            Ui.Round(b, 0, 0, w - 14, 52, Ui.Back, false);
            fill = Ui.Round(b, 0, 0, width, 38, Ui.Green, false); fill.pixelsPerUnitMultiplier = 1.5f; fill.rectTransform.pivot = new Vector2(0, 0.5f); fill.rectTransform.anchoredPosition = new Vector2(-width / 2, 0);
            // o botão é só a parte de dentro, onde fica a carga
            var hit = Ui.Btn(b, 0, 0, width, 38, Color.white, () => { PlayerPrefs.SetInt(Key, 1 - PlayerPrefs.GetInt(Key, 0)); PlayerPrefs.Save(); next = 0; });
            hit.colors = Ui.Colors(Color.clear, new Color(1, 1, 1, 0.14f), new Color(0, 0, 0, 0.2f)); ((Image)hit.targetGraphic).pixelsPerUnitMultiplier = 1.5f;
            Ui.Round(b, 0, 0, w - 14, 52, Ui.Dim, true);
            // o texto existe duas vezes, no mesmo lugar: da cor do fundo sobre a carga e branco na parte vazia; cada um só aparece no seu lado
            full = Side(b, 0); empty = Side(b, 1); valueFull = Words(full, 0, w, Ui.Back); valueEmpty = Words(empty, 1, w, Ui.Bright);
        }
        RectTransform Side(Transform b, float end)
        {
            var r = Ui.Node("texto", b, 0, 0, width, 38, typeof(RectMask2D)); r.pivot = new Vector2(end, 0.5f); r.anchoredPosition = new Vector2((end - 0.5f) * width, 0); return r;
        }
        TextMeshProUGUI Words(RectTransform side, float end, float w, Color c)
        {
            var name = Ui.Lcd(Ui.Txt(side, 0, 0, w / 2 - 50, 34, 26, c, Name(), TextAlignmentOptions.Left)); name.enableWordWrapping = false; name.enableAutoSizing = true; name.fontSizeMin = 17; name.fontSizeMax = 26; var number = Ui.Lcd(Ui.Txt(side, 0, 0, w / 2 - 50, 34, 27, c, "", TextAlignmentOptions.Right));
            Pin(name, end, -w / 4); Pin(number, end, w / 4); return number;
        }
        // preso à ponta que não se mexe, para o texto ficar parado enquanto a carga anda
        void Pin(TextMeshProUGUI t, float end, float x) { var r = t.rectTransform; r.anchorMin = r.anchorMax = new Vector2(end, 0.5f); r.anchoredPosition = new Vector2(x - (end - 0.5f) * width, 0); }
        // O nome que o próprio jogo usa, no idioma dele
        static string Name() { var d = PartResourceLibrary.Instance == null ? null : PartResourceLibrary.Instance.GetDefinition("ElectricCharge"); return d == null ? "" : d.displayName.LocalizeRemoveGender(); }
        public void Update(Vessel v)
        {
            if (Time.unscaledTime >= next) { next = Time.unscaledTime + 0.25f; Read(v); }
            double part = max <= 0 ? 0 : Math.Min(1, amount / max);
            float on = width * (float)part; fill.rectTransform.sizeDelta = full.sizeDelta = new Vector2(on, 38); empty.sizeDelta = new Vector2(width - on, 38);
            fill.color = part < 0.15 ? Ui.Red : part < 0.35 ? Ui.Orange : Ui.Green;
            valueFull.text = valueEmpty.text = max <= 0 ? "-" : PlayerPrefs.GetInt(Key, 0) == 1 ? amount.ToString("N0") + " / " + max.ToString("N0") : (part * 100).ToString("N0") + "%";
        }
        Guid ship; double real;
        void Read(Vessel v)
        {
            amount = max = 0; if (v == null) return;
            if (v.loaded)
            {
                v.GetConnectedResourceTotals(PartResourceLibrary.ElectricityHashcode, out amount, out max);
                // no warp, o Dynamic Battery Storage aumenta a bateria por conta própria; aqui vale o tamanho de verdade
                if (v.id != ship || TimeWarp.CurrentRate <= 1) { ship = v.id; real = max; }
                real = Math.Min(real, max); max = real; amount = Math.Min(amount, max); return;
            }
            if (v.protoVessel == null) return; // nave distante: última leitura guardada pelo jogo
            foreach (var p in v.protoVessel.protoPartSnapshots) foreach (var r in p.resources) if (r.resourceName == "ElectricCharge") { amount += r.amount; max += r.maxAmount; }
        }
    }
}
