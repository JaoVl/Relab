using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Relab
{
    // Painel do laboratório, irmão do painel do envio: o frasco num canto, o átomo no outro e as bolhas indo dos dados à ciência.
    // Os números ficam nos dois cantos que sobram. Quanto maior o warp, mais depressa.
    class Scene
    {
        const float W = Ui.RightW, H = 296;
        readonly MapLines lines; readonly RawImage flask, atom; readonly TextMeshProUGUI done, stored, speed, time, perDay;
        readonly Ease pace = new Ease(1.6f), glow = new Ease(1.2f), lit = new Ease(1.2f); float spin, size = 0.3f, speedUp, from = 1, clock, beat; int seen; object shown; Turn turn; readonly Bubbles bubbles = new Bubbles();
        double part, sci, top, topPart, runSci, runPart; bool swap; // o que as bolhas já trouxeram; "run" = o número na tela, que corre até lá sem saltar; "top" = o mais cheio que o laboratório ficou; "swap" = a ciência já saiu dele

        float whirl, slip, slipSpeed; int failures; // giro do envio, em graus por segundo, e a mola de quando ele falha
        enum Turn { Grow, Leave, Arrive } // o átomo cresce com a ciência guardada; quando ela é retirada, sai por cima e desce outro vazio

        public Scene(Transform p)
        {
            var card = Ui.Round(p, Ui.RightX, -354, W, H, Ui.Card, false); card.gameObject.AddComponent<Mask>().showMaskGraphic = true; var b = card.transform; // recorta o frasco e o átomo nos cantos
            flask = Ui.Drawing(b, -515, -38, 10, Icons.File("flask")); flask.rectTransform.sizeDelta = new Vector2(240, 220);
            lines = Radio.Lines(b); lines.rectTransform.sizeDelta = new Vector2(W, H); // por cima do frasco: no líquido as bolhas são furos da cor do painel
            atom = Ui.Drawing(b, Bubbles.Atom.x, Bubbles.Atom.y, 330, Icons.Science()); // por cima das bolhas que ele puxa
            Ui.Txt(b, -500, 124, 220, 24, 17, Ui.Dim, Text.L("scrData"), TextAlignmentOptions.Left); done = Radio.Number(b, -555, 88, 110, 48);
            Ui.Txt(b, -200, 124, 220, 24, 17, Ui.Dim, Text.L("scrLab"), TextAlignmentOptions.Left); stored = Radio.Number(b, -200, 88, 220, 48);
            speed = Radio.Number(b, 214, -80, 160, 34); time = Radio.Sign(b, Icons.Clock(), 318, -80, 90); perDay = Radio.Sign(b, Icons.Science(), 448, -80, 150);
        }
        public void Numbers(string speed, string time, string perDay)
        {
            this.speed.text = speed; this.time.text = time; this.perDay.text = perDay;
        }
        // "rate" = ritmo das bolhas; zero = não está processando, e nenhuma nova sobe. "upload" = o envio da ciência pela antena.
        // "nowPart" = parte dos dados já processada; "nowSci" = ciência no laboratório, que cabe até "cap"; "lab" = de quem são os números
        public void Draw(bool live, float rate, Upload upload, double nowPart, double nowSci, double cap, object lab)
        {
            bool sending = upload.On;
            float hot = glow.Go(live || sending || bubbles.Left > 0 ? 1 : 0), on = lit.Go(rate > 0 ? 1 : 0), step = pace.Go(rate, 0.05f) * Time.unscaledDeltaTime;
            if (!Equals(lab, shown)) { shown = lab; turn = Turn.Grow; swap = false; failures = upload.Failures; whirl = 0; slip = slipSpeed = 0; part = topPart = nowPart; sci = top = nowSci; bubbles.Clear(); if (rate > 0) bubbles.Fill(); seen = bubbles.Touches; size = Size(cap); speedUp = 0; runSci = sci; runPart = part; }
            if (nowSci < top - cap * 0.03) swap = true;
            if (!swap)
            {
                if (nowSci < top) { sci = Math.Max(0, sci - (top - nowSci)); top = nowSci; } // saída pequena, como a do envio automático: só acompanha
                if (nowPart < topPart) { bubbles.Forget(); part = topPart = nowPart; sci = top = nowSci; } // começou outra meta: as bolhas no caminho seguem, já sem valor
                bubbles.Load(nowSci - top, nowPart - topPart); top = nowSci; topPart = nowPart;
            }
            bubbles.Flow = rate > 0 && !swap && !sending && turn == Turn.Grow; // no envio o frasco descansa
            bubbles.Go(bubbles.Flow ? step * 2.6f : Time.unscaledDeltaTime * 2.2f);
            double newSci, newPart; bubbles.Unload(out newSci, out newPart); sci = Math.Min(top, sci + newSci); part = Math.Min(topPart, part + newPart); if (bubbles.Touches != seen) { seen = bubbles.Touches; speedUp += 0.3f; }
            bool calm = !bubbles.Flow && bubbles.Left == 0; if (calm && turn == Turn.Grow) { sci = top; part = topPart; }
            Spin(step * 24, sending && !upload.Held, upload.Part, upload.Failures); sending &= calm;
            var c = Color.Lerp(Ui.Dim, Ui.Lime, hot); atom.color = flask.color = c; speed.color = Color.Lerp(Ui.Dim, Ui.Bright, on);
            runSci = Run(runSci, sci, cap); runPart = Run(runPart, part, 1);
            done.text = (runPart * 100).ToString("N0") + "%"; stored.text = runSci.ToString("N0") + "<size=55%><color=#" + ColorUtility.ToHtmlStringRGB(Ui.Dim) + "> /" + cap.ToString("N0") + "</color></size>";
            lines.Clear(); Atom(cap, calm, sending, nowPart, nowSci, c); bubbles.Draw(lines, c); lines.SetVerticesDirty();
        }
        // O número corre até o valor novo; para trás (ciência retirada, outro laboratório) troca na hora
        static double Run(double from, double to, double all) { return to < from || to - from < all * 0.001 ? to : from + (to - from) * (1 - Math.Exp(-4 * Time.unscaledDeltaTime)); }
        // Quanto mais perto de 100% enviado, mais depressa gira. Se o envio falha, trava na hora: passa um pouco do ponto e volta, como uma mola
        void Spin(float idle, bool sending, float sent, int fails)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (fails != failures) { failures = fails; slipSpeed = Mathf.Clamp(whirl, 260, 520); whirl = 0; }
            whirl = Mathf.Lerp(whirl, sending ? 40 + 600 * Mathf.Pow(sent, 1.5f) : 0, 1 - Mathf.Exp(-3 * dt)); spin = (spin - idle - whirl * dt) % 360;
            for (int n = 0; n < 4; n++) { slipSpeed += (-slip * 170 - slipSpeed * 6) * dt / 4; slip += slipSpeed * dt / 4; }
            atom.rectTransform.localRotation = Quaternion.Euler(0, 0, spin - slip);
        }
        float Size(double cap) { return 0.3f + 0.7f * (cap > 0 ? Mathf.Clamp01((float)(sci / cap)) : 0); }
        void Atom(double cap, bool calm, bool sending, double nowPart, double nowSci, Color c)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); var at = Bubbles.Atom;
            if (turn == Turn.Grow)
            {
                if (swap && calm) { turn = Turn.Leave; clock = 0; from = size; }
                float rest = Size(cap);
                if (sending) // pulsa e solta ondas até a ciência ir embora
                {
                    rest *= 0.74f; if ((int)((beat + dt) / 0.8f) != (int)(beat / 0.8f)) speedUp -= 1.5f; beat += dt;
                    for (int n = 0; n < 2; n++)
                    {
                        float f = beat / 1.6f - n * 0.5f; if (f < 0) continue;
                        f %= 1; var ring = c; ring.a = Mathf.Min(1, f * 8) * Mathf.Pow(1 - f, 0.8f); lines.Arc(at, 92 + 100 * f, 0, Mathf.PI * 2, 9, ring);
                    }
                }
                else beat = 0;
                for (int n = 0; n < 3; n++) { speedUp += ((rest - size) * 170 - speedUp * 15) * dt / 3; size += speedUp * dt / 3; }
            }
            else if (turn == Turn.Leave)
            {
                clock += dt; float q = Mathf.Max(0, (clock - 0.45f) / 0.5f), wave = clock / 0.75f; at.y += 360 * q * q; size = from * (1 + 0.1f * Mathf.Sin(Mathf.Min(1, clock / 0.45f) * Mathf.PI));
                if (wave < 1) { var ring = c; ring.a = (1 - wave) * 0.9f; lines.Arc(Bubbles.Atom, 115 + 75 * wave, 0, Mathf.PI * 2, 9 * (1 - wave * 0.6f), ring); }
                if (clock > 1) { turn = Turn.Arrive; clock = 0; swap = false; sci = top = nowSci; part = topPart = nowPart; size = Size(cap); speedUp = 0; }
            }
            else { clock += dt; float q = Mathf.Min(1, clock / 0.7f); at.y += 250 * (1 - q) * (1 - q) * Mathf.Cos(q * Mathf.PI * 1.5f); if (q >= 1) turn = Turn.Grow; }
            atom.rectTransform.localScale = Vector3.one * size; atom.rectTransform.anchoredPosition = at; bubbles.Reach = turn == Turn.Grow ? Mathf.Max(48, 132 * size) : 60;
        }
    }
}
