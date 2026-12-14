using System;
using System.Collections.Generic;
using DieDiceDie.Decision;
using DieDiceDie.Rolls;
using DieDiceDie.Rolls.Adjust;
using DieDiceDie.Score;
using DieDiceDie.Sim;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;
using UnityEngine;

namespace DieDiceDie.Tests
{
    /// <summary>
    /// Spec §5.6: the simulator keeps its own turn loop, so this ties it to the game. One duel is played the way
    /// GameManager plays it — the shipped band asset, <see cref="GameDuel"/> for every roll and Null turn, a reading
    /// taken when the player's turn starts, Null's slot re-chosen from the settled faces — and must match
    /// <see cref="DuelSimulator"/> roll for roll with the same seeds and the same bot.
    /// </summary>
    public class SimGameParityTests
    {
        sealed class GameSide
        {
            public int PlayerTotal, NullTotal;
            public readonly List<RollResolution> Rolls = new List<RollResolution>();
            public readonly List<double> DdaStrengths = new List<double>();
        }

        static GameMasterScoreProfile.Band AssetBand(int duel)
        {
            var profile = Resources.Load<GameMasterScoreProfile>("GameMasterScoreProfile");
            Assert.That(profile, Is.Not.Null);
            Assert.That(profile.TrySelectBand(new System.Random(0), 6, duel, out var band), Is.True);
            return band;
        }

        static DuelSetup Setup(int seed, string condition, int duel, Func<IPlayerBot> bot, string[] stickerKeys = null)
        {
            var dda = new DdaTuning();
            PlayerLoadout player = PlayerLoadout.Start();
            if (stickerKeys != null)
                foreach (string key in stickerKeys)
                    player.Stickers.Add(StickerId.FromKey(key));
            var band = SimBands.Pick(SimBands.Default(), duel, new System.Random(0));
            return new DuelSetup
            {
                Player = player,
                Band = band,
                Condition = RollConditions.Create(condition, dda),
                Dda = dda,
                Bot = bot(),
                Duel = duel,
                PlayerRolls = new System.Random(seed * 3 + 1),
                NullRolls = new System.Random(seed * 3 + 2),
                Profile = new System.Random(seed * 3 + 3),
            };
        }

        /// <summary>
        /// GameManager's order: <c>ResetTurnState</c>/<c>EndTurn</c> take the reading, <c>RollDice</c> resolves each player
        /// roll (rolls left including this one), <c>TryCommitSlotScore</c> records the evaluator's score, then
        /// <c>PlayOpponentTurn</c> plans Null's turn on the same reading and <c>RecordOpponentScore</c> picks the slot
        /// from the faces that settled.
        /// </summary>
        static GameSide PlayGameOrder(DuelSetup s, GameMasterScoreProfile.Band band)
        {
            var game = new GameDuel(s.Condition, s.Dda);
            PlayerLoadout player = s.Player;
            List<ICategoryScoreModifier> modifiers = StickerModifiers.Build(player.Stickers);
            var evaluator = new YachtScoreEvaluator(() => modifiers);
            // As GameManager.PlayerEngine.
            var playerEngine = new ExpectedValueEngine(ScoreFunctions.Situational(evaluator, player.Categories),
                StickerTotals.Of(player.Stickers).UsesSituation);
            var nullEngine = new ExpectedValueEngine(ScoreFunctions.Plain());
            List<int[]> nullFaces = band.DiceFaceValues();
            IReadOnlyList<YachtPointEnum> nullCategories = band.Categories;

            IReadOnlyList<int[]> faces = player.DiceFaces;
            int turns = player.Categories.Count;
            var playerSheet = new ScorecardState(turns);
            var nullSheet = new ScorecardState(turns);
            // As GameManager.ApplySubtotalBonus does for both cards.
            playerSheet.SetBonus(SubtotalBonusRules.Threshold(player.Categories), SubtotalBonusRules.BonusValue());
            nullSheet.SetBonus(SubtotalBonusRules.Threshold(nullCategories), SubtotalBonusRules.BonusValue());
            var side = new GameSide();

            for (int turn = 1; turn <= turns; turn++)
            {
                game.BeginPlayerTurn(s.Duel, turn, playerSheet.Total, nullSheet.Total);

                List<YachtPointEnum> open = GameDuel.OpenCategories(player.Categories, playerSheet);
                var intent = new RollIntent(open, playerEngine);
                var values = new int[faces.Count];
                var keep = new bool[faces.Count];
                int rerollsRemaining = player.RerollLimit + 1;
                while (rerollsRemaining > 0)
                {
                    // The tray hands over the rolling dice and the fixed values in die order.
                    var rolling = new List<int>();
                    var rollingFaces = new List<int[]>();
                    var fixedValues = new List<int>();
                    for (int i = 0; i < faces.Count; i++)
                    {
                        if (keep[i])
                        {
                            fixedValues.Add(values[i]);
                        }
                        else
                        {
                            rolling.Add(i);
                            rollingFaces.Add(faces[i]);
                        }
                    }

                    if (rolling.Count == 0)
                        break;

                    RollResolution roll = game.ResolvePlayerRoll(rollingFaces, fixedValues, rerollsRemaining, intent,
                        s.PlayerRolls);
                    side.Rolls.Add(roll);
                    for (int r = 0; r < rolling.Count; r++)
                        values[rolling[r]] = faces[rolling[r]][roll.FaceIndices[r]];
                    rerollsRemaining--;

                    if (rerollsRemaining > 0)
                        keep = s.Bot.ChooseKeep(faces, values, rerollsRemaining, open, playerEngine);
                }

                int slot = s.Bot.ChooseSlot(player.Categories, playerSheet, values, rerollsRemaining, playerEngine);
                ScoreResult score = evaluator.Evaluate(new ScoreContext(player.Categories[slot], values, rerollsRemaining,
                    playerSheet.IsLastEmptySlot(slot), player.Categories));
                Assert.That(score.IsValid, Is.True);
                Assert.That(playerSheet.TryRecord(slot, score.DisplayScore, score.BaseScore), Is.True);

                side.DdaStrengths.Add(game.Start.SignedStrength);
                NullTurnResult plan = game.PlanNullTurn(nullFaces, nullCategories, nullSheet, band.RerollsPerTurn,
                    band.Epsilon, nullEngine, s.NullRolls, side.Rolls);
                var settled = new int[nullFaces.Count];
                for (int i = 0; i < settled.Length; i++)
                    settled[i] = nullFaces[i][plan.Faces[i]];
                SlotChoice chosen = nullEngine.ChooseSlot(nullCategories, nullSheet, settled);
                Assert.That(chosen.Slot, Is.EqualTo(plan.Slot), "the settled faces pick the planned slot");
                Assert.That(nullSheet.TryRecord(chosen.Slot, chosen.Score), Is.True);
            }

            side.PlayerTotal = playerSheet.Total;
            side.NullTotal = nullSheet.Total;
            return side;
        }

        static void AssertSameDuel(int seed, string condition, int duel, Func<IPlayerBot> bot, string[] stickerKeys = null)
        {
            DuelRecord sim = DuelSimulator.Play(Setup(seed, condition, duel, bot, stickerKeys));
            GameSide game = PlayGameOrder(Setup(seed, condition, duel, bot, stickerKeys), AssetBand(duel));
            string where = $"seed {seed}, {condition}, duel {duel}";

            Assert.AreEqual(sim.Rolls.Count, game.Rolls.Count, where + ": roll count");
            for (int i = 0; i < sim.Rolls.Count; i++)
            {
                Assert.AreEqual(sim.Rolls[i].Request.Actor, game.Rolls[i].Request.Actor, $"{where}: roll {i} actor");
                Assert.AreEqual(sim.Rolls[i].Request.State.RerollsRemaining, game.Rolls[i].Request.State.RerollsRemaining,
                    $"{where}: roll {i} rolls left");
                Assert.AreEqual(sim.Rolls[i].Request.State.PlayerTotal, game.Rolls[i].Request.State.PlayerTotal,
                    $"{where}: roll {i} reading");
                Assert.AreEqual(sim.Rolls[i].Request.State.OpponentTotal, game.Rolls[i].Request.State.OpponentTotal,
                    $"{where}: roll {i} reading");
                CollectionAssert.AreEqual(sim.Rolls[i].FaceIndices, game.Rolls[i].FaceIndices, $"{where}: roll {i} faces");
                for (int d = 0; d < sim.Rolls[i].Dice.Count; d++)
                    CollectionAssert.AreEqual(sim.Rolls[i].Dice[d].FinalProbabilities,
                        game.Rolls[i].Dice[d].FinalProbabilities, $"{where}: roll {i} die {d} odds");
            }

            CollectionAssert.AreEqual(sim.DdaStrengths, game.DdaStrengths, where + ": DDA readings");
            Assert.AreEqual(sim.PlayerTotal, game.PlayerTotal, where + ": player total");
            Assert.AreEqual(sim.NullTotal, game.NullTotal, where + ": Null total");
        }

        [TestCase("none")]
        [TestCase("dda")]
        [TestCase("all")]
        public void GameOrderMatchesSimulator_EvBot(string condition)
        {
            for (int seed = 0; seed < 3; seed++)
            {
                AssertSameDuel(seed, condition, 1, () => new EvBot());
                AssertSameDuel(seed, condition, 3, () => new EvBot());
            }
        }

        // Situational stickers make the score depend on the rerolls left and the last open slot, so the player's
        // engine switches to the situational mode in both orders; the duel must still match.
        [TestCase("cond.rerolls_2.mult")]
        [TestCase("cond.last_slot.mult")]
        public void GameOrderMatchesSimulator_SituationalSticker(string stickerKey)
        {
            Assert.That(StickerTotals.Of(new List<StickerId> { StickerId.FromKey(stickerKey) }).UsesSituation, Is.True);
            for (int seed = 0; seed < 3; seed++)
            {
                AssertSameDuel(seed, "none", 1, () => new EvBot(), new[] { stickerKey });
                AssertSameDuel(seed, "all", 3, () => new EvBot(), new[] { stickerKey });
            }
        }

        [Test]
        public void GameOrderMatchesSimulator_RandomBot()
        {
            for (int seed = 0; seed < 3; seed++)
                AssertSameDuel(seed, "all", 2, () => new RandomBot(new System.Random(100 + seed)));
        }

        [Test]
        public void GameOrderMatchesSimulator_Veteran()
        {
            AssertSameDuel(0, "dda-null", 5, () => new EvBot());
        }

        // GameManager plans Null's turn on a worker thread (GameDuel.PlanNullTurnAsync): it must give exactly the
        // synchronous plan — same faces, rerolls, slot, score, decisions and logical rolls — and must not see later
        // changes to the sheet or the turn reading.
        [TestCase("none", 0)]
        [TestCase("all", 3)]
        [TestCase("dda-null", 11)]
        public void NullPlanOnWorkerMatchesSynchronousPlan(string condition, int seed)
        {
            var dda = new DdaTuning();
            var categories = new[]
            {
                YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES,
                YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES,
            };
            int[] d6 = { 1, 2, 3, 4, 5, 6 };

            for (int turn = 1; turn <= 4; turn++)
            {
                var syncSheet = new ScorecardState(categories.Length);
                var asyncSheet = new ScorecardState(categories.Length);
                for (int slot = 0; slot < turn - 1; slot++)
                {
                    syncSheet.TryRecord(slot, slot + 1);
                    asyncSheet.TryRecord(slot, slot + 1);
                }

                var faces = new List<int[]> { d6, d6, d6, d6, d6 };
                var syncDuel = new GameDuel(RollConditions.Create(condition, dda), dda);
                var asyncDuel = new GameDuel(RollConditions.Create(condition, dda), dda);
                syncDuel.BeginPlayerTurn(1, turn, 30 + turn * 7, 20);
                asyncDuel.BeginPlayerTurn(1, turn, 30 + turn * 7, 20);

                var syncRolls = new List<RollResolution>();
                NullTurnResult expected = syncDuel.PlanNullTurn(faces, categories, syncSheet, 2, 4,
                    new ExpectedValueEngine(ScoreFunctions.Plain()), new System.Random(seed + turn), syncRolls);

                var asyncRolls = new List<RollResolution>();
                var task = asyncDuel.PlanNullTurnAsync(faces, categories, asyncSheet, 2, 4,
                    new ExpectedValueEngine(ScoreFunctions.Plain()), new System.Random(seed + turn), asyncRolls);
                // What GameManager may do to its own state meanwhile must not reach the plan (inputs are copied).
                asyncSheet.Reset();
                asyncDuel.BeginPlayerTurn(1, turn + 1, 0, 90);
                NullTurnResult actual = task.Result;

                string at = $"{condition} turn {turn}";
                CollectionAssert.AreEqual(expected.Faces, actual.Faces, at);
                Assert.AreEqual(expected.RerollsUsed, actual.RerollsUsed, at);
                Assert.AreEqual(expected.Slot, actual.Slot, at);
                Assert.AreEqual(expected.Score, actual.Score, at);
                Assert.AreEqual(expected.Decisions, actual.Decisions, at);
                Assert.AreEqual(expected.SubOptimalDecisions, actual.SubOptimalDecisions, at);
                Assert.AreEqual(expected.EvLoss, actual.EvLoss, at);
                Assert.AreEqual(syncRolls.Count, asyncRolls.Count, at);
                for (int r = 0; r < syncRolls.Count; r++)
                {
                    CollectionAssert.AreEqual(syncRolls[r].FaceIndices, asyncRolls[r].FaceIndices, at + " roll " + r);
                    Assert.AreEqual(syncRolls[r].Request.State.PlayerTotal, asyncRolls[r].Request.State.PlayerTotal, at);
                    Assert.AreEqual(syncRolls[r].Request.State.OpponentTotal, asyncRolls[r].Request.State.OpponentTotal, at);
                }
            }
        }

        [Test]
        public void NullPlanOnWorkerSurfacesPlannerFailure()
        {
            var dda = new DdaTuning();
            var duel = new GameDuel(RollConditions.Create("none", dda), dda);
            duel.BeginPlayerTurn(1, 1, 0, 0);
            // A null engine fails inside the worker; the task carries the exception for the main thread to log.
            var task = duel.PlanNullTurnAsync(new List<int[]> { new[] { 1, 2, 3, 4, 5, 6 } },
                new[] { YachtPointEnum.ONES }, new ScorecardState(1), 2, 0, null, new System.Random(1),
                new List<RollResolution>());
            Assert.Throws<AggregateException>(() => task.Wait());
            Assert.IsTrue(task.IsFaulted);
        }

        [Test]
        public void BandAssetMatchesSimBands()
        {
            var profile = Resources.Load<GameMasterScoreProfile>("GameMasterScoreProfile");
            Assert.That(profile, Is.Not.Null);
            SimBand[] sim = SimBands.Default();
            IReadOnlyList<GameMasterScoreProfile.Band> asset = profile.Bands;
            Assert.AreEqual(sim.Length, asset.Count, "band count");
            for (int b = 0; b < sim.Length; b++)
            {
                GameMasterScoreProfile.Band a = asset[b];
                SimBand s = sim[b];
                Assert.AreEqual(s.Name, a.DisplayName, "band name");
                Assert.AreEqual(s.MinDuel, a.MinDuel, s.Name);
                Assert.AreEqual(s.MaxDuel, a.MaxDuel, s.Name);
                Assert.AreEqual(s.SelectionWeight, a.SelectionWeight, s.Name);
                Assert.AreEqual(s.Rerolls, a.RerollsPerTurn, s.Name);
                Assert.AreEqual(s.Epsilon, a.Epsilon, 1e-9, s.Name);
                CollectionAssert.AreEqual(s.Categories, a.Categories, s.Name);
                Assert.AreEqual(s.Dice.Length, a.DiceCount, s.Name);
                List<int[]> faces = a.DiceFaceValues();
                Assert.AreEqual(s.Dice.Length, faces.Count, s.Name);
                for (int i = 0; i < faces.Count; i++)
                    CollectionAssert.AreEqual(PlayerLoadout.FacesOf(s.Dice[i]), faces[i], $"{s.Name} die {i}");
            }
        }
    }
}
