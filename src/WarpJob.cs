using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Relab
{
    // Um trabalho: acelera, enche, envia e repete até o alvo. Guarda também o andamento mostrado na tela.
    public class WarpJob
    {
        public readonly string Title;
        public string Phase = "", Result = "";
        public uint LabId { get { return id; } }
        public bool Running = true;
        public int Round = 1;
        public bool Failed { get { return !Running && Result != "ok" && Result != "parado" && Result != ""; } }
        public double Cap;

        readonly WarpBoost boost = new WarpBoost();
        readonly Goal goal;
        readonly uint id;
        readonly bool loaded;
        readonly double startData, startScience, target;
        double data, science, time, stop, k, mult; // último ponto conhecido; o resto é calculado a partir dele

        public WarpJob(LabInfo i, Goal g)
        {
            goal = g; id = i.partId; loaded = i.conv != null; target = i.TargetData(g);
            Title = i.vessel.GetDisplayName();
            startData = i.data; startScience = i.stored; Cap = i.cap;
            Mark(i, target); Phase = Text.L("phWarp");
        }

        // ---- andamento ----
        void Mark(LabInfo i, double until) { data = i.data; science = i.stored; time = i.lastUpdate; k = i.k; mult = i.sciMult; stop = until; }
        public double Data { get { return Math.Max(Math.Min(data, stop), LabMath.DataAfter(data, k, Now - time)); } }
        public double Science { get { return Math.Min(Cap, science + (data - Data) * mult); } }
        public double Sent { get { return Math.Max(0, startScience + (startData - Data) * mult - Science); } }
        public float Progress { get { double t = startData - target; return t <= 0 ? 1f : (float)Math.Max(0, Math.Min(1, (startData - Data) / t)); } }
        public double TimeLeft { get { return LabMath.TimeToData(Data, target, k); } }
        static double Now { get { return Planetarium.GetUniversalTime(); } }

        // ---- fim ----
        void Finish(string result, string text) { boost.Restore(); LabWriter.Release(); Result = result; Phase = text; Running = false; Text.Log(text); }
        // Interrompido no meio: a conta do período que passou não pode se perder
        public void Cancel()
        {
            if (!Running) return;
            if (TimeWarp.fetch != null) { TimeWarp.fetch.CancelAutoWarp(); TimeWarp.SetRate(0, true); }
            SettleNow();
            Finish("parado", Text.L("canceled"));
        }
        // A cena está fechando: só devolve o warp
        public void Abandon() { boost.Restore(); LabWriter.Release(); Running = false; }
        void SettleNow()
        {
            var i = Labs.Find(id);
            if (i == null || (i.conv != null) != loaded || !i.running || i.k <= 0) return;
            if (loaded) LabWriter.Settle(i, Data);
            else if (goal != Goal.Full) LabWriter.SettleRemote(i, target);
            else return;
            i = Labs.Find(id);
            Mark(i, i.data);
        }

        // ---- trabalho ----
        public IEnumerator Run()
        {
            boost.Apply();
            string name = Title;
            for (; Round <= 60; Round++)
            {
                var i = Labs.Find(id);
                if (i == null) { Finish("sumiu", Text.L("canceled")); yield break; }
                // 1. acelera até encher, até o alvo ou até um evento
                double until = loaded ? Math.Max(target, LabMath.DataWhenFull(i.data, i.stored, i.cap, i.sciMult)) : target;
                Mark(i, until); Phase = Text.L("phWarp");
                string why; double limit = WarpLimits.NextEvent(out why), end = i.lastUpdate + LabMath.TimeToData(i.data, until, i.k) + 1;
                bool early = limit < end;
                if (early && limit <= Now + 1) { Finish("evento", why); yield break; }
                var warp = WarpTo(Math.Min(end, limit));
                while (warp.MoveNext()) yield return warp.Current;
                if (!arrived) { SettleNow(); Finish("parado", Text.L("canceled")); yield break; }

                // 2. acerta a conta do período que passou
                i = Labs.Find(id);
                if (i == null || (i.conv != null) != loaded) { Finish("sumiu", Text.L("canceled")); yield break; }
                if (!i.running || i.k <= 0) { Finish("energia", Text.L("lag", name)); yield break; }
                SettleNow();
                if (early) { Finish("evento", why); yield break; }
                if (!loaded) { Finish("ok", Text.L("done", name)); yield break; }
                i = Labs.Find(id);
                Text.Log("ciclo " + Round + ": dados " + i.data.ToString("F1") + ", ciencia " + i.stored.ToString("F1"));

                // 3. envia; no alvo termina, senão volta a acelerar
                bool done = goal == Goal.Full || i.data <= target + 0.05;
                if (goal != Goal.Full && (done || i.stored >= i.cap * 0.9))
                {
                    Phase = Text.L(done ? "phLast" : "phSend");
                    if (i.canSend && i.stored >= 1)
                    {
                        // sai pela antena, com o tempo acelerado; o envio automático de outro mod espera, para não levar a ciência no meio
                        var lab = LabWriter.Lab(i); string text = Phase; float before = lab.storedScience; LabWriter.Hold(lab);
                        for (int attempt = 0; attempt < 3; attempt++)
                        {
                            if (attempt > 0 || LabWriter.Battery(lab.vessel) < 0.5)
                            {
                                Phase = Text.L("phCharge");
                                var charge = Recharge(lab.vessel);
                                while (charge.MoveNext()) yield return charge.Current;
                                if (!arrived) { SettleNow(); Finish("parado", Text.L("canceled")); yield break; }
                            }
                            Phase = text;
                            var send = LabWriter.SendByAntenna(lab);
                            while (send.MoveNext()) yield return send.Current;
                            if (lab == null || lab.storedScience < before - 0.5f) break;
                            Text.Log("envio nao terminou, tentativa " + (attempt + 1));
                        }
                        LabWriter.Release(); if (lab != null && lab.storedScience < before - 0.5f) Text.Log("enviada " + (before - lab.storedScience).ToString("F0") + " pela antena");
                    }
                    i = Labs.Find(id); if (i != null && i.autoSend && i.stored >= i.cap * 0.5) LabWriter.SendDirect(i); // sem antena que dê conta, vale o envio direto que o jogador já usa
                    i = Labs.Find(id);
                    if (i == null) { Finish("sumiu", Text.L("canceled")); yield break; }
                    Mark(i, i.data);
                    if (!done && i.stored >= i.cap * 0.5) { Finish("cheio", Text.L("noSend", name)); yield break; }
                }
                if (done) { Finish("ok", Text.L("done", name)); yield break; }
            }
            Finish("limite", Text.L("canceled"));
        }

        // Avança aos poucos até a bateria encher e a nave estar no sol (até umas 3 horas de jogo)
        IEnumerator Recharge(Vessel v)
        {
            arrived = true;
            for (int n = 0; n < 36; n++)
            {
                if (LabWriter.Battery(v) >= 0.95 && (n >= 20 || v.directSunlight)) yield break;
                string why;
                if (WarpLimits.NextEvent(out why) < Now + 320) yield break;
                var warp = WarpTo(Now + 300);
                while (warp.MoveNext()) yield return warp.Current;
                if (!arrived) yield break;
                yield return new WaitForSecondsRealtime(0.3f);
            }
        }

        bool arrived;
        IEnumerator WarpTo(double ut)
        {
            double from = Now; arrived = false;
            for (int tries = 0; Now < ut - 2; tries++)
            {
                if (tries >= 5) yield break;
                TimeWarp.fetch.CancelAutoWarp();
                yield return new WaitForSecondsRealtime(0.2f);
                boost.Pace(ut - Now);
                TimeWarp.fetch.WarpTo(ut, WarpBoost.StretchSeconds, 1);
                bool started = false; float idle = 0;
                while (Now < ut - 2 && idle < 1.5f)
                {
                    if (TimeWarp.CurrentRateIndex != 0) { started = true; idle = 0; } else idle += Time.unscaledDeltaTime;
                    yield return null;
                }
                // parou longe do fim: foi o jogador (ou o jogo) que cancelou
                if (started && Now < ut - Math.Max(60, (ut - from) * 0.02)) yield break;
            }
            for (float w = 0; w < 5 && TimeWarp.CurrentRateIndex != 0; w += Time.unscaledDeltaTime) yield return null;
            arrived = true;
        }
    }
}
