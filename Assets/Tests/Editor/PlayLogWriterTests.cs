using System.Globalization;
using System.IO;
using System.Threading;
using DieDiceDie.Rolls;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DieDiceDie.Tests
{
    public class PlayLogWriterTests
    {
        StringWriter _rolls, _turns, _duels, _runs;

        PlayLogWriter Create()
        {
            _rolls = new StringWriter(); _turns = new StringWriter();
            _duels = new StringWriter(); _runs = new StringWriter();
            return new PlayLogWriter(_rolls, _turns, _duels, _runs);
        }

        static string[] Lines(StringWriter w) =>
            w.ToString().Split(new[] { "\r\n", "\n" }, System.StringSplitOptions.RemoveEmptyEntries);

        static LogContext Ctx() => new LogContext(42, "uniform", 2, 1, 3);

        static RollResolution Resolution()
        {
            var faces = new[] { 1, 2, 3, 4, 5, 6 };
            double[] p = { 1 / 6.0, 1 / 6.0, 1 / 6.0, 1 / 6.0, 1 / 6.0, 1 / 6.0 };
            var request = new RollRequest(RollActor.Player, new[] { faces, faces }, new[] { 4 },
                new RollState(2, 3, 2, 0, 0));
            return new RollResolution
            {
                Request = request,
                Condition = "uniform",
                FaceIndices = new[] { 0, 2 },
                Dice = new[]
                {
                    new DieRollRecord { FaceValues = faces, BaseProbabilities = p, FinalProbabilities = p, Modules = new string[0], FaceIndex = 0, Value = 1 },
                    new DieRollRecord { FaceValues = faces, BaseProbabilities = p, FinalProbabilities = p, Modules = new string[0], FaceIndex = 2, Value = 3 }
                }
            };
        }

        [Test]
        public void Headers_AreWrittenOnce()
        {
            using var writer = Create();
            Assert.AreEqual("run_seed,condition,duel,attempt,turn,actor,roll_index,die_index,faces,fixed,base_probs,final_probs,modules,value,dda_s,dda_direction,candidates,noop_modules", Lines(_rolls)[0]);
            Assert.AreEqual("run_seed,condition,duel,attempt,turn,actor,slot,category,score,base_score,rerolls_used,null_decisions,null_suboptimal,null_ev_loss,bonus", Lines(_turns)[0]);
            Assert.AreEqual("run_seed,condition,duel,attempt,band,target_score,player_total,opponent_total,outcome,null_decisions,null_suboptimal,null_ev_loss,player_total_raw", Lines(_duels)[0]);
            Assert.AreEqual("run_seed,condition,reached_duel,cleared,total_game_point,end_reason", Lines(_runs)[0]);
            Assert.AreEqual(1, Lines(_rolls).Length);
        }

        [Test]
        public void WriteTurn_EndsWithBonusEarnedByThatRecord()
        {
            using var writer = Create();
            writer.WriteTurn(new TurnLogEntry(Ctx(), RollActor.Player, 2, "Threes", 14, 9, 1, 35));
            writer.WriteTurn(new TurnLogEntry(Ctx(), RollActor.Opponent, 0, "Ones", 3, 3, 0));
            string[] lines = Lines(_turns);
            string[] earned = lines[1].Split(',');
            Assert.AreEqual(15, earned.Length);
            Assert.AreEqual("14", earned[8]);
            Assert.AreEqual("9", earned[9]);
            Assert.AreEqual("35", earned[14]);
            Assert.AreEqual("0", lines[2].Split(',')[14]);
        }

        [Test]
        public void WriteRoll_WritesOneLinePerDieIncludingFixed()
        {
            using var writer = Create();
            writer.WriteRoll(Ctx(), 0, Resolution());
            string[] lines = Lines(_rolls);
            Assert.AreEqual(4, lines.Length);
            string[] first = lines[1].Split(',');
            Assert.AreEqual("0.1667;0.1667;0.1667;0.1667;0.1667;0.1667", first[10]);
            string[] last = lines[3].Split(',');
            Assert.AreEqual("1", last[9]);
            Assert.AreEqual("4", last[13]);
            Assert.AreEqual("2", last[7]);
            Assert.AreEqual("", last[10]);
        }

        [Test]
        public void WriteRoll_WritesReadingCandidatesAndNoOps()
        {
            using var writer = Create();
            var open = new[] { GameLogic.Enum.YachtPointEnum.FOURS, GameLogic.Enum.YachtPointEnum.SIXES };
            var faces = new[] { 1, 2, 3, 4, 5, 6 };
            double[] p = { 1 / 6.0, 1 / 6.0, 1 / 6.0, 1 / 6.0, 1 / 6.0, 1 / 6.0 };
            var request = new RollRequest(RollActor.Player, new[] { faces }, new[] { 4 }, new RollState(2, 3, 2, 0, 10),
                new RollIntent(open, null));
            var roll = new RollResolution
            {
                Request = request,
                Condition = "all",
                FaceIndices = new[] { 3 },
                Dice = new[]
                {
                    new DieRollRecord { FaceValues = faces, BaseProbabilities = p, FinalProbabilities = p,
                        Modules = new string[0], NoOpModules = new[] { "nearmiss" }, FaceIndex = 3, Value = 4 },
                },
            };

            writer.WriteRoll(Ctx(), 1, roll, new DieDiceDie.Decision.DdaReading(0.25, -1));

            string[] die = Lines(_rolls)[1].Split(',');
            Assert.AreEqual("0.2500", die[14]);
            Assert.AreEqual("-1", die[15]);
            Assert.AreEqual("Fours", die[16], "the held 4 points at Fours only");
            Assert.AreEqual("nearmiss", die[17]);
            string[] held = Lines(_rolls)[2].Split(',');
            Assert.AreEqual("1", held[9]);
            Assert.AreEqual("", held[17]);
        }

        [Test]
        public void WriteTurn_NullColumnsOnlyForPlannedTurns()
        {
            using var writer = Create();
            writer.WriteTurn(new TurnLogEntry(Ctx(), RollActor.Player, 0, "ONES", 3, 3, 1));
            writer.WriteTurn(new TurnLogEntry(Ctx(), RollActor.Opponent, 1, "TWOS", 4, 4, 2, 2, 1, 0.5));
            StringAssert.EndsWith(",1,,,,0", Lines(_turns)[1]);
            StringAssert.EndsWith(",2,2,1,0.5000,0", Lines(_turns)[2]);
        }

        [Test]
        public void WriteOffer_WritesHeaderAndRow()
        {
            var offers = new StringWriter();
            using var writer = new PlayLogWriter(new StringWriter(), new StringWriter(), new StringWriter(),
                new StringWriter(), null, null, null, offers);
            writer.WriteOffer(new OfferLogEntry(42, "none", "all", 2, "printer", 1, 15, false, 3, "YACHT=3",
                new[] { "flat.YACHT", "common.credit_gain", "mult.ONES" }, new[] { 0.1, 0.2, 0.3 },
                new[] { 0.2, 0.2, 0.2 }, 0.1, 0.4, new[] { "strategy", "pity" }, true, "flat.YACHT", true));

            string[] lines = Lines(offers);
            Assert.AreEqual("run_seed,condition,shop_condition,duel,machine,use_index,cost,free,pity_before,weights,shown,base_probs,final_probs,top_prob_base,top_prob_final,modules,had_top,picked,picked_top", lines[0]);
            Assert.AreEqual("42,none,all,2,printer,1,15,0,3,YACHT=3,flat.YACHT;common.credit_gain;mult.ONES,"
                + "0.1000;0.2000;0.3000,0.2000;0.2000;0.2000,0.1000,0.4000,strategy;pity,1,flat.YACHT,1", lines[1]);
        }

        [Test]
        public void Numbers_UseInvariantCulture()
        {
            CultureInfo original = CultureInfo.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
                using var writer = Create();
                writer.WriteRoll(Ctx(), 0, Resolution());
                StringAssert.Contains("0.1667", Lines(_rolls)[1]);
            }
            finally { Thread.CurrentThread.CurrentCulture = original; }
        }

        [Test]
        public void TextFields_AreQuoted()
        {
            using var writer = Create();
            writer.WriteDuel(new DuelLogEntry(Ctx(), "Tac,tical \"A\"", 100, 90, 80, "win"));
            StringAssert.Contains("\"Tac,tical \"\"A\"\"\"", Lines(_duels)[1]);
        }

        [Test]
        public void WriteDuel_LastColumnIsTotalBeforeMultiplier()
        {
            using var writer = Create();
            writer.WriteDuel(new DuelLogEntry(Ctx(), "B", 100, 90, 80, "win", 1, 0, 0, 60));
            string[] cols = Lines(_duels)[1].Split(',');
            Assert.AreEqual("60", cols[cols.Length - 1]);
            Assert.AreEqual("90", cols[6]);
        }

        [Test]
        public void WriteRun_WritesEndReasonAsLastColumn()
        {
            using var writer = Create();
            writer.WriteRun(new RunLogEntry(42, "none", 3, false, 120, PlayLogOutcome.Quit));
            Assert.AreEqual("42,none,3,0,120,quit", Lines(_runs)[1]);
        }

        [Test]
        public void WriteDuel_WritesForfeitAndQuitOutcomes()
        {
            using var writer = Create();
            writer.WriteDuel(new DuelLogEntry(Ctx(), "B", 100, 10, 20, PlayLogOutcome.Forfeit));
            writer.WriteDuel(new DuelLogEntry(Ctx(), "B", 100, 10, 20, PlayLogOutcome.Quit));
            Assert.AreEqual("forfeit", Lines(_duels)[1].Split(',')[8]);
            Assert.AreEqual("quit", Lines(_duels)[2].Split(',')[8]);
        }

        [Test]
        public void RunEndReason_FollowsTheDuelThatEndedTheRun()
        {
            Assert.AreEqual("clear", PlayLogOutcome.RunEndReason(PlayLogOutcome.Win));
            Assert.AreEqual("loss", PlayLogOutcome.RunEndReason(PlayLogOutcome.Loss));
            Assert.AreEqual("forfeit", PlayLogOutcome.RunEndReason(PlayLogOutcome.Forfeit));
            Assert.AreEqual("interrupted", PlayLogOutcome.RunEndReason(PlayLogOutcome.Interrupted));
        }

        [Test]
        public void DuelInProgressOnQuit_NeedsDuelPhaseAndActivity()
        {
            Assert.IsFalse(PlayLogOutcome.DuelInProgressOnQuit(true, 0, 0, 0), "fresh duel, nothing done");
            Assert.IsTrue(PlayLogOutcome.DuelInProgressOnQuit(true, 0, 0, 1), "rolled this duel");
            Assert.IsTrue(PlayLogOutcome.DuelInProgressOnQuit(true, 1, 0, 0), "player scored");
            Assert.IsTrue(PlayLogOutcome.DuelInProgressOnQuit(true, 0, 1, 0), "opponent scored");
            Assert.IsFalse(PlayLogOutcome.DuelInProgressOnQuit(false, 3, 3, 2), "shop or round result");
        }

        [Test]
        public void Writer_DisabledWhenDirectoryCannotBeCreated()
        {
            string file = Path.GetTempFileName();
            try
            {
                LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("PlayLogWriter disabled"));
                using var writer = new PlayLogWriter(file);
                Assert.IsFalse(writer.Enabled);
                Assert.DoesNotThrow(() => writer.WriteRun(new RunLogEntry(1, "uniform", 1, false, 0, "loss")));
            }
            finally { File.Delete(file); }
        }

        static StickerPrintLogEntry StickerEntry(bool paid, string picked, string tier) =>
            new StickerPrintLogEntry(42, "uniform", 2, 1, paid, 6, 1, "FOURKIND:2;ONES:1",
                new[] { "FOURKIND.flat", "ONES.mult", "common.credit_gain" },
                new[] { 0.5, 0.3, 0.2 }, new[] { 0.6, 0.25, 0.15 },
                0.5, 0.6, 0.3, 0.25, new[] { "pity", "guarantee" }, picked, tier);

        [Test]
        public void WriteStickerPrint_WritesHeaderAndRow()
        {
            var stickers = new StringWriter();
            using var writer = new PlayLogWriter(new StringWriter(), new StringWriter(),
                new StringWriter(), new StringWriter(), stickers);
            writer.WriteStickerPrint(StickerEntry(true, "", ""));
            string[] lines = Lines(stickers);
            Assert.AreEqual("run_seed,condition,duel,visit_print_index,cost_type,cost,pity_before,strategy_scores,shown,base_probs,final_probs,top_prob_base,top_prob_final,strategy_prob_base,strategy_prob_final,modules,picked,picked_tier", lines[0]);
            string[] cols = lines[1].Split(',');
            Assert.AreEqual(18, cols.Length);
            Assert.AreEqual("credit", cols[4]);
            Assert.AreEqual("6", cols[5]);
            Assert.AreEqual("FOURKIND.flat;ONES.mult;common.credit_gain", cols[8]);
            Assert.AreEqual("0.5000;0.3000;0.2000", cols[9]);
            Assert.AreEqual("0.5000", cols[11]);
            Assert.AreEqual("pity;guarantee", cols[15]);
            Assert.AreEqual("", cols[16]);
            Assert.AreEqual("", cols[17]);
        }

        [Test]
        public void WriteStickerPrint_FreePickedRow()
        {
            var stickers = new StringWriter();
            using var writer = new PlayLogWriter(new StringWriter(), new StringWriter(),
                new StringWriter(), new StringWriter(), stickers);
            writer.WriteStickerPrint(StickerEntry(false, "ONES.mult", "weaker"));
            string[] cols = Lines(stickers)[1].Split(',');
            Assert.AreEqual("free", cols[4]);
            Assert.AreEqual("ONES.mult", cols[16]);
            Assert.AreEqual("weaker", cols[17]);
        }

        [Test]
        public void WritesShopHeaderAndRow()
        {
            var shops = new StringWriter();
            using var writer = new PlayLogWriter(new StringWriter(), new StringWriter(),
                new StringWriter(), new StringWriter(), null, shops);
            writer.WriteShop(new ShopLogEntry(Ctx(), "gacha_take", "replace:2", "D6", "D20"));
            string[] lines = Lines(shops);
            Assert.AreEqual("run_seed,condition,duel,attempt,turn,action,detail,before,after", lines[0]);
            Assert.AreEqual("42,uniform,2,1,3,gacha_take,replace:2,D6,D20", lines[1]);
        }

        [Test]
        public void WriteShop_QuotesCommasAndAllowsEmptyBefore()
        {
            var shops = new StringWriter();
            using var writer = new PlayLogWriter(new StringWriter(), new StringWriter(),
                new StringWriter(), new StringWriter(), null, shops);
            writer.WriteShop(new ShopLogEntry(Ctx(), "pencil_number", "1", "", "A, B"));
            Assert.AreEqual("42,uniform,2,1,3,pencil_number,1,,\"A, B\"", Lines(shops)[1]);
        }

        [Test]
        public void NoShopWriter_IgnoresShopRows()
        {
            using var writer = Create();
            Assert.DoesNotThrow(() => writer.WriteShop(new ShopLogEntry(Ctx(), "gacha_offer", "D6", "", "")));
            Assert.IsTrue(writer.Enabled);
        }

        [Test]
        public void NoStickerWriter_IgnoresStickerRows()
        {
            using var writer = Create();
            Assert.DoesNotThrow(() => writer.WriteStickerPrint(StickerEntry(false, "", "")));
            Assert.IsTrue(writer.Enabled);
        }

        [Test]
        public void WriteAfterDispose_IsNoOp()
        {
            var writer = Create();
            writer.Dispose();
            Assert.DoesNotThrow(() => writer.WriteRun(new RunLogEntry(1, "uniform", 1, true, 5, "clear")));
            Assert.AreEqual(1, Lines(_runs).Length);
        }

        [Test]
        public void WriteDialogue_WritesHeaderAndRow()
        {
            var dialogue = new StringWriter();
            using var writer = new PlayLogWriter(new StringWriter(), new StringWriter(), new StringWriter(), new StringWriter(), null, null, dialogue);
            writer.WriteDialogue(new DialogueLogEntry(Ctx(), "after_duel", new[] { "after_duel.win", "after_duel" }, "after_duel.win"));
            var lines = Lines(dialogue);
            Assert.AreEqual("run_seed,condition,duel,attempt,transition,candidates,chosen_id", lines[0]);
            Assert.AreEqual("42,uniform,2,1,after_duel,after_duel.win;after_duel,after_duel.win", lines[1]);
        }

        [Test]
        public void WriteDialogue_SkippedBeatHasEmptyChosenId()
        {
            var dialogue = new StringWriter();
            using var writer = new PlayLogWriter(new StringWriter(), new StringWriter(), new StringWriter(), new StringWriter(), null, null, dialogue);
            writer.WriteDialogue(new DialogueLogEntry(Ctx(), "intro", new[] { "intro" }, null));
            Assert.AreEqual("42,uniform,2,1,intro,intro,", Lines(dialogue)[1]);
        }
    }
}
