using System;
using System.Collections.Generic;
using DieDiceDie.Decision;
using DieDiceDie.Rolls;
using DieDiceDie.Rolls.Adjust;
using DieDiceDie.Sim;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class DuelSimulatorTests
    {
        static DuelSetup Setup(int seed, string condition = "none", IPlayerBot bot = null, int band = 0, int duel = 1,
            DdaTuning dda = null)
        {
            dda = dda ?? new DdaTuning();
            return new DuelSetup
            {
                Player = PlayerLoadout.Start(),
                Band = SimBands.Default()[band],
                Condition = RollConditions.Create(condition, dda),
                Dda = dda,
                Bot = bot ?? new EvBot(),
                Duel = duel,
                PlayerRolls = new Random(seed * 3 + 1),
                NullRolls = new Random(seed * 3 + 2),
                Profile = new Random(seed * 3 + 3),
            };
        }

        static List<RollResolution> RollsOf(DuelRecord r, RollActor actor, int turn)
        {
            var result = new List<RollResolution>();
            foreach (RollResolution roll in r.Rolls)
            {
                if (roll.Request.Actor == actor && roll.Request.State.Turn == turn)
                    result.Add(roll);
            }

            return result;
        }

        [Test] public void SameSeedsSameDuel()
        {
            // "all" switches on every adjuster, so the adjusted paths are covered too; Tactical has D12s.
            DuelRecord a = DuelSimulator.Play(Setup(7, "all", band: 1, duel: 3));
            DuelRecord b = DuelSimulator.Play(Setup(7, "all", band: 1, duel: 3));

            Assert.AreEqual(a.PlayerTotal, b.PlayerTotal);
            Assert.AreEqual(a.NullTotal, b.NullTotal);
            Assert.AreEqual(a.Outcome, b.Outcome);
            Assert.AreEqual(a.NullDecisions, b.NullDecisions);
            Assert.AreEqual(a.NullSubOptimal, b.NullSubOptimal);
            Assert.AreEqual(a.NullEvLoss, b.NullEvLoss);
            CollectionAssert.AreEqual(a.DdaStrengths, b.DdaStrengths);
            Assert.AreEqual(a.NearMissApplied, b.NearMissApplied);
            Assert.AreEqual(a.NearMissNoOp, b.NearMissNoOp);
            Assert.AreEqual(a.Rolls.Count, b.Rolls.Count);
            for (int i = 0; i < a.Rolls.Count; i++)
            {
                Assert.AreEqual(a.Rolls[i].Request.Actor, b.Rolls[i].Request.Actor, $"roll {i}");
                CollectionAssert.AreEqual(a.Rolls[i].FaceIndices, b.Rolls[i].FaceIndices, $"roll {i}");
                for (int d = 0; d < a.Rolls[i].Dice.Count; d++)
                    CollectionAssert.AreEqual(a.Rolls[i].Dice[d].FinalProbabilities, b.Rolls[i].Dice[d].FinalProbabilities, $"roll {i} die {d}");
            }

            DuelRecord other = DuelSimulator.Play(Setup(8, "all", band: 1, duel: 3));
            bool differs = other.Rolls.Count != a.Rolls.Count;
            for (int i = 0; !differs && i < a.Rolls.Count; i++)
                differs = string.Join(",", a.Rolls[i].FaceIndices) != string.Join(",", other.Rolls[i].FaceIndices);
            Assert.IsTrue(differs, "another seed should give another duel");
        }

        [Test] public void SubtotalBonus_CountsInBothTotals()
        {
            for (int seed = 0; seed < 5; seed++)
            {
                DuelRecord r = DuelSimulator.Play(Setup(seed));

                // Start card and the Standard band both hold Ones..Sixes: 3 + 6 + ... + 18 = 63.
                Assert.AreEqual(63, r.PlayerSheet.BonusThreshold, $"seed {seed}");
                Assert.AreEqual(63, r.NullSheet.BonusThreshold, $"seed {seed}");
                foreach (DieDiceDie.Score.ScorecardState sheet in new[] { r.PlayerSheet, r.NullSheet })
                {
                    int sum = 0;
                    for (int slot = 0; slot < sheet.SlotCount; slot++)
                        sum += sheet.GetScore(slot) ?? 0;
                    Assert.AreEqual(sheet.DiceSubtotal >= 63, sheet.BonusEarned, $"seed {seed}");
                    Assert.AreEqual(sum + (sheet.BonusEarned ? 35 : 0), sheet.Total, $"seed {seed}");
                }
            }
        }

        [Test] public void SixTurnsEach_AllSlotsFilled()
        {
            for (int seed = 0; seed < 5; seed++)
            {
                DuelRecord r = DuelSimulator.Play(Setup(seed));

                Assert.IsTrue(r.PlayerSheet.IsComplete, $"seed {seed}");
                Assert.IsTrue(r.NullSheet.IsComplete, $"seed {seed}");
                Assert.AreEqual(6, r.PlayerSheet.SlotCount);
                Assert.AreEqual(6, r.NullSheet.SlotCount);
                Assert.AreEqual(r.PlayerSheet.Total, r.PlayerTotal);
                Assert.AreEqual(r.NullSheet.Total, r.NullTotal);
                Assert.AreEqual(Math.Sign(r.PlayerTotal - r.NullTotal), r.Outcome);
                Assert.AreEqual(6, r.DdaStrengths.Count, "one DDA reading per Null turn");

                // Turn order: player turn t, then Null turn t, for t = 1..6 (consecutive rolls grouped).
                var blocks = new List<string>();
                foreach (RollResolution roll in r.Rolls)
                {
                    string block = roll.Request.Actor + "@" + roll.Request.State.Turn;
                    if (blocks.Count == 0 || blocks[blocks.Count - 1] != block)
                        blocks.Add(block);
                }

                var expected = new List<string>();
                for (int turn = 1; turn <= 6; turn++)
                {
                    expected.Add(RollActor.Player + "@" + turn);
                    expected.Add(RollActor.Opponent + "@" + turn);
                }

                CollectionAssert.AreEqual(expected, blocks, $"seed {seed}");

                for (int turn = 1; turn <= 6; turn++)
                {
                    List<RollResolution> player = RollsOf(r, RollActor.Player, turn);
                    Assert.That(player.Count, Is.InRange(1, 3), $"seed {seed} turn {turn}");
                    Assert.AreEqual(5, player[0].Request.RollingFaceValues.Count, "the first roll rolls every die");
                    Assert.AreEqual(0, player[0].Request.FixedValues.Count);
                    foreach (RollResolution roll in player)
                        Assert.IsNotNull(roll.Request.Intent, "every player roll carries the intent");
                }
            }
        }

        [Test] public void DdaReading_TakenAtTurnStart_SameForBothSides()
        {
            // Spec 5.3.1: both sides compare the totals at equal progress (both have finished t - 1 turns). With no
            // dead zone any gap shows; reading after the player has recorded turn t would put Null behind on turn 1.
            var dda = new DdaTuning { deadZone = 0, fullAt = 20 };
            int playerScoredTurns = 0;
            for (int seed = 0; seed < 3; seed++)
            {
                DuelRecord r = DuelSimulator.Play(Setup(seed, "dda", dda: dda));
                Assert.AreEqual(6, r.DdaStrengths.Count);
                Assert.AreEqual(0.0, r.DdaStrengths[0], $"seed {seed}: turn 1 starts at 0 : 0");

                for (int turn = 1; turn <= 6; turn++)
                {
                    RollState start = RollsOf(r, RollActor.Player, turn)[0].Request.State;
                    var sides = new List<RollResolution>(RollsOf(r, RollActor.Player, turn));
                    sides.AddRange(RollsOf(r, RollActor.Opponent, turn));
                    foreach (RollResolution roll in sides)
                    {
                        string where = $"seed {seed} turn {turn} {roll.Request.Actor}";
                        Assert.AreEqual(start.PlayerTotal, roll.Request.State.PlayerTotal, where);
                        Assert.AreEqual(start.OpponentTotal, roll.Request.State.OpponentTotal, where);
                    }

                    DdaReading expected = DdaStrength.Of(start.PlayerTotal - start.OpponentTotal, dda);
                    Assert.AreEqual(expected.S * expected.Direction, r.DdaStrengths[turn - 1], 1e-12,
                        $"seed {seed} turn {turn}: Null's reading is the turn-start reading");

                    int playerAfter = turn < 6 ? RollsOf(r, RollActor.Player, turn + 1)[0].Request.State.PlayerTotal : r.PlayerTotal;
                    if (playerAfter > start.PlayerTotal)
                        playerScoredTurns++;
                }
            }

            Assert.Greater(playerScoredTurns, 0, "the player must score before Null's turn for the timing to matter");
        }

        [Test] public void NoneCondition_AllRollsUniform()
        {
            for (int seed = 0; seed < 5; seed++)
            {
                DuelRecord r = DuelSimulator.Play(Setup(seed, "none", band: 1));
                Assert.IsNotEmpty(r.Rolls);
                foreach (RollResolution roll in r.Rolls)
                {
                    Assert.AreEqual("none", roll.Condition);
                    foreach (DieRollRecord die in roll.Dice)
                    {
                        CollectionAssert.AreEqual(die.BaseProbabilities, die.FinalProbabilities, $"seed {seed}");
                        Assert.IsEmpty(die.Modules, $"seed {seed}");
                    }
                }

                Assert.AreEqual(0, r.NearMissApplied);
                Assert.AreEqual(0, r.NearMissNoOp);
            }
        }

        [Test] public void EvBotBeatsRandomBot()
        {
            const int duels = 200;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            double ev = 0, random = 0;
            for (int seed = 0; seed < duels; seed++)
            {
                ev += DuelSimulator.Play(Setup(seed, bot: new EvBot())).PlayerTotal;
                random += DuelSimulator.Play(Setup(seed, bot: new RandomBot(new Random(seed)))).PlayerTotal;
            }

            ev /= duels;
            random /= duels;
            TestContext.Out.WriteLine($"EvBot average {ev:F2}, RandomBot average {random:F2} over {duels} duels ({watch.ElapsedMilliseconds} ms)");
            Assert.Greater(ev, random + 10);
        }

        [Test] public void NullLogsOneRollPerLogicalRoll()
        {
            for (int seed = 0; seed < 5; seed++)
            {
                SimBand band = SimBands.Default()[1];
                DuelRecord r = DuelSimulator.Play(Setup(seed, band: 1));
                int nullRolls = 0;
                for (int turn = 1; turn <= 6; turn++)
                {
                    List<RollResolution> rolls = RollsOf(r, RollActor.Opponent, turn);
                    Assert.That(rolls.Count, Is.InRange(1, band.Rerolls + 1), $"seed {seed} turn {turn}");
                    Assert.AreEqual(band.Dice.Length, rolls[0].Request.RollingFaceValues.Count, "first roll rolls every die");
                    Assert.AreEqual(0, rolls[0].Request.FixedValues.Count);
                    for (int k = 0; k < rolls.Count; k++)
                    {
                        RollRequest request = rolls[k].Request;
                        // Rolls left this turn, including this one.
                        Assert.AreEqual(band.Rerolls + 1 - k, request.State.RerollsRemaining, $"seed {seed} turn {turn} roll {k}");
                        Assert.That(request.RollingFaceValues.Count, Is.GreaterThan(0));
                        Assert.AreEqual(band.Dice.Length, request.RollingFaceValues.Count + request.FixedValues.Count);
                        Assert.AreEqual(request.RollingFaceValues.Count, rolls[k].Dice.Count, "one resolution covers all rolling dice");
                        Assert.AreEqual(request.RollingFaceValues.Count, rolls[k].FaceIndices.Length);
                    }

                    nullRolls += rolls.Count;
                }

                int nullTotal = 0;
                foreach (RollResolution roll in r.Rolls)
                {
                    if (roll.Request.Actor == RollActor.Opponent)
                        nullTotal++;
                }

                Assert.AreEqual(nullRolls, nullTotal, "every Null roll belongs to turns 1..6");
                // Each reroll follows one keep decision; a decision to keep everything ends the turn without a roll.
                Assert.That(r.NullDecisions, Is.InRange(nullRolls - 6, 6 * band.Rerolls));
            }
        }

        [Test] public void NearMissCounts_MatchRollModules()
        {
            int applied = 0, refused = 0;
            for (int seed = 0; seed < 10; seed++)
            {
                DuelRecord r = DuelSimulator.Play(Setup(seed, "nearmiss"));
                int marked = 0;
                foreach (RollResolution roll in r.Rolls)
                {
                    foreach (DieRollRecord die in roll.Dice)
                    {
                        if (Array.IndexOf(die.Modules, "nearmiss") >= 0)
                            marked++;
                    }
                }

                Assert.AreEqual(marked, r.NearMissApplied, $"seed {seed}");
                applied += r.NearMissApplied;
                refused += r.NearMissNoOp;
            }

            TestContext.Out.WriteLine($"near-miss over 10 duels: applied {applied}, refused (no-op) {refused}");
            Assert.Greater(applied + refused, 0, "near-miss should act at least once in 10 duels");
        }

        [Test] public void Pick_ReturnsBandCoveringDuel()
        {
            SimBand[] bands = SimBands.Default();
            var r = new Random(3);
            string[] expected = { "Standard", "Standard", "Tactical", "Tactical", "Veteran" };
            for (int duel = 1; duel <= 5; duel++)
                Assert.AreEqual(expected[duel - 1], SimBands.Pick(bands, duel, r).Name, $"duel {duel}");
            Assert.Throws<InvalidOperationException>(() => SimBands.Pick(bands, 6, r));
        }
    }
}
