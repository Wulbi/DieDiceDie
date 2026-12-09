using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace DieDiceDie.Rolls
{
    /// <summary>Writes rolls, turns, duels and runs as CSV. Failures disable the writer after one warning.</summary>
    public sealed class PlayLogWriter : IDisposable
    {
        const string RollsHeader = "run_seed,condition,duel,attempt,turn,actor,roll_index,die_index,faces,fixed,base_probs,final_probs,modules,value";
        const string TurnsHeader = "run_seed,condition,duel,attempt,turn,actor,slot,category,score,base_score,rerolls_used,bonus";
        const string DuelsHeader = "run_seed,condition,duel,attempt,band,target_score,player_total,opponent_total,outcome";
        const string RunsHeader = "run_seed,condition,reached_duel,cleared,total_game_point,end_reason";

        const string StickersHeader = "run_seed,condition,duel,visit_print_index,cost_type,cost,pity_before,strategy_scores,shown,base_probs,final_probs,top_prob_base,top_prob_final,strategy_prob_base,strategy_prob_final,modules,picked,picked_tier";

        const string ShopsHeader = "run_seed,condition,duel,attempt,turn,action,detail,before,after";

        const string DialogueHeader = "run_seed,condition,duel,attempt,transition,candidates,chosen_id";

        static readonly char[] QuoteTriggers = { ',', '"', '\n', '\r' };

        TextWriter _rolls, _turns, _duels, _runs, _stickers, _shops, _dialogue;
        bool _warned;
        bool _disposed;

        public bool Enabled { get; private set; }

        public PlayLogWriter(string directory)
        {
            try
            {
                Directory.CreateDirectory(directory);
                _rolls = OpenFile(directory, "rolls.csv");
                _turns = OpenFile(directory, "turns.csv");
                _duels = OpenFile(directory, "duels.csv");
                _runs = OpenFile(directory, "runs.csv");
                _stickers = OpenFile(directory, "stickers.csv");
                _shops = OpenFile(directory, "shops.csv");
                _dialogue = OpenFile(directory, "dialogue.csv");
                Enabled = true;
                WriteHeaders();
            }
            catch (Exception e)
            {
                Fail(e);
                CloseAll();
            }
        }

        public PlayLogWriter(TextWriter rolls, TextWriter turns, TextWriter duels, TextWriter runs,
            TextWriter stickers = null, TextWriter shops = null, TextWriter dialogue = null)
        {
            _rolls = rolls;
            _turns = turns;
            _duels = duels;
            _runs = runs;
            _stickers = stickers;
            _shops = shops;
            _dialogue = dialogue;
            Enabled = true;
            try { WriteHeaders(); }
            catch (Exception e) { Fail(e); }
        }

        static TextWriter OpenFile(string directory, string name) =>
            new StreamWriter(Path.Combine(directory, name), false, new UTF8Encoding(false));

        void WriteHeaders()
        {
            WriteLine(_rolls, RollsHeader);
            WriteLine(_turns, TurnsHeader);
            WriteLine(_duels, DuelsHeader);
            WriteLine(_runs, RunsHeader);
            if (_stickers != null) WriteLine(_stickers, StickersHeader);
            if (_shops != null) WriteLine(_shops, ShopsHeader);
            if (_dialogue != null) WriteLine(_dialogue, DialogueHeader);
        }

        /// <summary>
        /// Writes one rolls.csv line per die. <c>die_index</c> is the die's position in this roll record:
        /// the rolling dice first (in <see cref="RollResolution.Dice"/> order), then the fixed dice
        /// (in <see cref="RollRequest.FixedValues"/> order). It is not the dice tray slot.
        /// </summary>
        public void WriteRoll(LogContext context, int rollIndex, RollResolution resolution)
        {
            if (!Enabled || resolution == null) return;
            try
            {
                string prefix = string.Join(",", Num(context.RunSeed), Text(context.Condition),
                    Num(context.Duel), Num(context.Attempt), Num(context.Turn),
                    Actor(resolution.Request.Actor), Num(rollIndex));
                int dieIndex = 0;
                foreach (DieRollRecord die in resolution.Dice)
                {
                    WriteLine(_rolls, string.Join(",", prefix, Num(dieIndex++),
                        Text(JoinInts(die.FaceValues)), "0",
                        Text(JoinProbs(die.BaseProbabilities)), Text(JoinProbs(die.FinalProbabilities)),
                        Text(die.Modules == null ? string.Empty : string.Join(";", die.Modules)),
                        Num(die.Value)));
                }

                IReadOnlyList<int> fixedValues = resolution.Request.FixedValues;
                if (fixedValues != null)
                {
                    foreach (int value in fixedValues)
                        WriteLine(_rolls, string.Join(",", prefix, Num(dieIndex++), "", "1", "", "", "", Num(value)));
                }
            }
            catch (Exception e) { Fail(e); }
        }

        public void WriteTurn(TurnLogEntry e)
        {
            if (!Enabled) return;
            try
            {
                LogContext c = e.Context;
                WriteLine(_turns, string.Join(",", Num(c.RunSeed), Text(c.Condition), Num(c.Duel),
                    Num(c.Attempt), Num(c.Turn), Actor(e.Actor), Num(e.Slot), Text(e.Category),
                    Num(e.Score), Num(e.BaseScore), Num(e.RerollsUsed), Num(e.Bonus)));
            }
            catch (Exception ex) { Fail(ex); }
        }

        public void WriteDuel(DuelLogEntry e)
        {
            if (!Enabled) return;
            try
            {
                LogContext c = e.Context;
                WriteLine(_duels, string.Join(",", Num(c.RunSeed), Text(c.Condition), Num(c.Duel),
                    Num(c.Attempt), Text(e.Band), Num(e.TargetScore), Num(e.PlayerTotal),
                    Num(e.OpponentTotal), Text(e.Outcome)));
            }
            catch (Exception ex) { Fail(ex); }
        }

        public void WriteRun(RunLogEntry e)
        {
            if (!Enabled) return;
            try
            {
                WriteLine(_runs, string.Join(",", Num(e.RunSeed), Text(e.Condition), Num(e.ReachedDuel),
                    e.Cleared ? "1" : "0", Num(e.TotalGamePoint), Text(e.EndReason)));
            }
            catch (Exception ex) { Fail(ex); }
        }

        public void WriteStickerPrint(StickerPrintLogEntry e)
        {
            if (!Enabled || _stickers == null) return;
            try
            {
                WriteLine(_stickers, string.Join(",", Num(e.RunSeed), Text(e.Condition), Num(e.Duel),
                    Num(e.VisitPrintIndex), e.Paid ? "credit" : "free", Num(e.Cost), Num(e.PityBefore),
                    Text(e.StrategyScores), Text(JoinStrings(e.ShownKeys)),
                    Text(JoinProbs(e.BaseProbs)), Text(JoinProbs(e.FinalProbs)),
                    Prob(e.TopProbBase), Prob(e.TopProbFinal),
                    Prob(e.StrategyProbBase), Prob(e.StrategyProbFinal),
                    Text(JoinStrings(e.Modules)), Text(e.PickedKey), Text(e.PickedTier)));
            }
            catch (Exception ex) { Fail(ex); }
        }

        public void WriteShop(ShopLogEntry e)
        {
            if (!Enabled || _shops == null) return;
            try
            {
                LogContext c = e.Context;
                WriteLine(_shops, string.Join(",", Num(c.RunSeed), Text(c.Condition), Num(c.Duel),
                    Num(c.Attempt), Num(c.Turn), Text(e.Action), Text(e.Detail), Text(e.Before), Text(e.After)));
            }
            catch (Exception ex) { Fail(ex); }
        }

        public void WriteDialogue(DialogueLogEntry e)
        {
            if (!Enabled || _dialogue == null) return;
            try
            {
                LogContext c = e.Context;
                string candidates = e.Candidates == null ? string.Empty : string.Join(";", e.Candidates);
                WriteLine(_dialogue, string.Join(",", Num(c.RunSeed), Text(c.Condition), Num(c.Duel),
                    Num(c.Attempt), Text(e.Transition), Text(candidates), Text(e.ChosenId)));
            }
            catch (Exception ex) { Fail(ex); }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Enabled = false;
            CloseAll();
        }

        void CloseAll()
        {
            foreach (TextWriter w in new[] { _rolls, _turns, _duels, _runs, _stickers, _shops, _dialogue })
            {
                try { w?.Dispose(); }
                catch { /* closing must not throw */ }
            }
            _rolls = _turns = _duels = _runs = _stickers = _shops = _dialogue = null;
        }

        void Fail(Exception e)
        {
            Enabled = false;
            if (_warned) return;
            _warned = true;
            Debug.LogWarning($"PlayLogWriter disabled: {e.Message}");
        }

        static void WriteLine(TextWriter writer, string line)
        {
            writer.WriteLine(line);
            writer.Flush();
        }

        static string Num(int value) => value.ToString(CultureInfo.InvariantCulture);
        static string Actor(RollActor actor) => actor == RollActor.Player ? "player" : "opponent";

        static string JoinInts(int[] values)
        {
            if (values == null) return string.Empty;
            var parts = new string[values.Length];
            for (int i = 0; i < values.Length; i++) parts[i] = Num(values[i]);
            return string.Join(";", parts);
        }

        static string JoinStrings(string[] values) =>
            values == null ? string.Empty : string.Join(";", values);

        static string Prob(double value) => value.ToString("0.0000", CultureInfo.InvariantCulture);

        static string JoinProbs(double[] values)
        {
            if (values == null) return string.Empty;
            var parts = new string[values.Length];
            for (int i = 0; i < values.Length; i++) parts[i] = Prob(values[i]);
            return string.Join(";", parts);
        }

        static string Text(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            if (value.IndexOfAny(QuoteTriggers) < 0) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
