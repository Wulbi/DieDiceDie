using System;
using System.Collections.Generic;
using DieDiceDie.Decision;
using DieDiceDie.Dice;
using DieDiceDie.Rolls;
using DieDiceDie.Rolls.Adjust;
using DieDiceDie.Score;
using DieDiceDie.Sim;
using GameLogic.Enum;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    /// <summary>At most five dice are held at once (user decision 2026-12-10), for the player, Null and every bot.</summary>
    public class HoldCapTests
    {
        static int[] D6 => new[] { 1, 2, 3, 4, 5, 6 };

        static int[][] Dice(int count, int[] faces)
        {
            var dice = new int[count][];
            for (int i = 0; i < count; i++)
                dice[i] = faces;
            return dice;
        }

        static int Kept(bool[] keep)
        {
            int kept = 0;
            foreach (bool k in keep)
            {
                if (k)
                    kept++;
            }

            return kept;
        }

        [Test] public void AfterFiveHeld_ASixthHoldIsRefused()
        {
            for (int held = 0; held < HoldRules.MaxHeldDice; held++)
                Assert.That(HoldRules.CanHoldAnother(held), Is.True, $"{held} held");
            Assert.That(HoldRules.MaxHeldDice, Is.EqualTo(5));
            Assert.That(HoldRules.CanHoldAnother(5), Is.False);
            Assert.That(HoldRules.CanHoldAnother(6), Is.False);
        }

        [TestCase(4, 5, true)]
        [TestCase(5, 5, true)]
        [TestCase(5, 6, true)]
        [TestCase(6, 6, true)]   // keeping every die stops the turn
        [TestCase(5, 7, true)]
        [TestCase(6, 7, false)]
        [TestCase(7, 7, true)]
        public void IsAllowedKeep_AtMostFiveOrEvery(int kept, int dice, bool allowed)
        {
            Assert.That(HoldRules.IsAllowedKeep(kept, dice), Is.EqualTo(allowed));
        }

        [Test] public void Cap_ReleasesTheLowestHeldDice()
        {
            var keep = new[] { true, true, true, true, true, true, false };
            HoldRules.Cap(keep, new[] { 6, 1, 5, 2, 4, 3, 6 });
            CollectionAssert.AreEqual(new[] { true, false, true, true, true, true, false }, keep);

            var ties = new[] { true, true, true, true, true, true, false };
            HoldRules.Cap(ties, new[] { 4, 4, 4, 4, 4, 4, 4 });
            CollectionAssert.AreEqual(new[] { true, true, true, true, true, false, false }, ties);
        }

        [Test] public void Cap_LeavesLegalKeepsAlone()
        {
            var stop = new[] { true, true, true, true, true, true, true };
            HoldRules.Cap(stop, new[] { 1, 2, 3, 4, 5, 6, 6 });
            CollectionAssert.AreEqual(new[] { true, true, true, true, true, true, true }, stop);

            var five = new[] { true, true, false, true, true, true, false };
            HoldRules.Cap(five, new[] { 1, 2, 3, 4, 5, 6, 6 });
            CollectionAssert.AreEqual(new[] { true, true, false, true, true, true, false }, five);
        }

        [Test] public void EvaluateKeeps_SevenDice_NeverHoldsMoreThanFive()
        {
            var e = new ExpectedValueEngine(ScoreFunctions.Plain());
            IReadOnlyList<KeepOption> options = e.EvaluateKeeps(Dice(7, D6), new[] { 6, 6, 6, 6, 6, 6, 1 }, 2,
                new[] { YachtPointEnum.SIXES, YachtPointEnum.CHOICE });

            // 2^7 patterns minus the seven that hold six dice; keeping all seven is the stop option.
            Assert.AreEqual(128 - 7, options.Count);
            var masks = new HashSet<int>();
            foreach (KeepOption o in options)
            {
                Assert.That(o.KeptCount <= HoldRules.MaxHeldDice || o.KeptCount == 7, $"kept {o.KeptCount}");
                int mask = 0;
                for (int i = 0; i < o.Keep.Length; i++)
                {
                    if (o.Keep[i])
                        mask |= 1 << i;
                }

                Assert.IsTrue(masks.Add(mask), "each pattern once");
            }
        }

        [Test] public void EvaluateKeeps_FiveAndSixDice_OfferEveryPattern()
        {
            var e = new ExpectedValueEngine(ScoreFunctions.Plain());
            Assert.AreEqual(32, e.EvaluateKeeps(Dice(5, D6), new[] { 6, 6, 1, 2, 3 }, 1, new[] { YachtPointEnum.SIXES }).Count);
            Assert.AreEqual(64, e.EvaluateKeeps(Dice(6, D6), new[] { 6, 6, 1, 2, 3, 4 }, 1, new[] { YachtPointEnum.SIXES }).Count);
        }

        [Test] public void SixDice_EveryKeep_EqualsBruteForce_OneReroll()
        {
            var e = new ExpectedValueEngine(ScoreFunctions.Plain());
            int[][] faces = Dice(6, D6);
            int[] values = { 6, 5, 5, 2, 1, 6 };
            var open = new[] { YachtPointEnum.CHOICE };
            double baseline = e.SlotBaseline(YachtPointEnum.CHOICE);
            Func<int[], double> terminal = hand => BestFiveScoreTests.BestOfFiveSubsets(YachtPointEnum.CHOICE, hand) - baseline;

            double best = double.NegativeInfinity;
            foreach (KeepOption o in e.EvaluateKeeps(faces, values, 1, open))
            {
                double brute = KeepExpectation(faces, values, o.Keep, h => terminal(h));
                Assert.AreEqual(brute, o.Expected, 1e-9, $"keep {string.Join(",", o.Keep)}");
                best = Math.Max(best, brute);
            }

            Assert.AreEqual(best, e.BestFinal(faces, values, 1, open), 1e-9);
        }

        [Test] public void SixDice_TwoRerolls_EqualsBruteForce()
        {
            var e = new ExpectedValueEngine(ScoreFunctions.Plain());
            int[][] faces = Dice(6, new[] { 1, 2, 3 });
            int[] values = { 3, 3, 1, 2, 2, 1 };
            var open = new[] { YachtPointEnum.FOURKIND };
            double baseline = e.SlotBaseline(YachtPointEnum.FOURKIND);
            var brute = new BruteForce(faces, h => BestFiveScoreTests.BestOfFiveSubsets(YachtPointEnum.FOURKIND, h) - baseline);

            Assert.AreEqual(brute.Value(values, 2), e.BestFinal(faces, values, 2, open), 1e-9);
        }

        [Test] public void SevenDice_TwoRerolls_EqualsBruteForceWithTheHoldCap()
        {
            var e = new ExpectedValueEngine(ScoreFunctions.Plain());
            int[][] faces = Dice(7, new[] { 1, 2, 3 });
            int[] values = { 3, 3, 3, 2, 2, 1, 1 };
            var open = new[] { YachtPointEnum.FULLHOUSE, YachtPointEnum.THREES, YachtPointEnum.CHOICE };
            var baselines = new double[open.Length];
            for (int i = 0; i < open.Length; i++)
                baselines[i] = e.SlotBaseline(open[i]);
            var brute = new BruteForce(faces, h =>
            {
                double best = double.NegativeInfinity;
                for (int i = 0; i < open.Length; i++)
                    best = Math.Max(best, BestFiveScoreTests.BestOfFiveSubsets(open[i], h) - baselines[i]);
                return best;
            });

            Assert.AreEqual(brute.Value(values, 2), e.BestFinal(faces, values, 2, open), 1e-9);
            foreach (KeepOption o in e.EvaluateKeeps(faces, values, 2, open))
            {
                double expected = o.KeptCount == 7 ? brute.Value(values, 0) : brute.KeepValue(values, o.Keep, 2);
                Assert.AreEqual(expected, o.Expected, 1e-9, $"keep {string.Join(",", o.Keep)}");
            }
        }

        [Test] public void CategoryExpectation_SixDice_EqualsBruteForce()
        {
            var e = new ExpectedValueEngine(ScoreFunctions.Plain());
            int[][] faces = Dice(6, new[] { 1, 2, 3 });
            var brute = new BruteForce(faces, h => BestFiveScoreTests.BestOfFiveSubsets(YachtPointEnum.CHOICE, h));
            // Roll all six now, then one reroll aiming at Choice.
            double expected = brute.KeepValue(new int[6], new bool[6], 2);

            Assert.AreEqual(expected, e.CategoryExpectation(YachtPointEnum.CHOICE, faces, new int?[6], 1), 1e-9);
        }

        [Test] public void NullPlanner_SevenDice_NeverHoldsMoreThanFive()
        {
            var cats = new[]
            {
                YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES,
                YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES,
            };
            var engine = new ExpectedValueEngine(ScoreFunctions.Plain());
            foreach (double tolerance in new[] { 0.0, 50.0 })
            {
                for (int seed = 0; seed < 20; seed++)
                {
                    var rolls = new List<RollResolution>();
                    var input = new NullTurnInput
                    {
                        Faces = Dice(7, D6), Categories = cats, Sheet = new ScorecardState(cats.Length), RerollLimit = 3,
                        State = new RollState(1, 1, 3, 0, 0), Tolerance = tolerance,
                    };
                    NullTurnPlanner.Plan(input, engine, RollResolver.Uniform(), new Random(seed), rolls);
                    foreach (RollResolution roll in rolls)
                        Assert.LessOrEqual(roll.Request.FixedValues.Count, HoldRules.MaxHeldDice, $"seed {seed}");
                }
            }
        }

        [Test] public void GameMasterPlanner_SevenDice_NeverHoldsMoreThanFive()
        {
            var cats = new[] { YachtPointEnum.CHOICE, YachtPointEnum.SIXES };
            for (int seed = 0; seed < 30; seed++)
            {
                var rolls = new List<RollResolution>();
                GameMasterTurnPlanner.PlanFaces(Dice(7, D6), cats, new ScorecardState(cats.Length), 1000, 3,
                    RollResolver.Uniform(), new RollState(1, 1, 3, 0, 0), new Random(seed), rolls, out _);
                foreach (RollResolution roll in rolls)
                    Assert.LessOrEqual(roll.Request.FixedValues.Count, HoldRules.MaxHeldDice, $"seed {seed}");
            }
        }

        static DuelSetup SevenDiceDuel(int seed, IPlayerBot bot)
        {
            var dda = new DdaTuning();
            PlayerLoadout player = PlayerLoadout.Start();
            Assert.IsTrue(player.Dice.TryAdd(DieKind.D6));
            Assert.IsTrue(player.Dice.TryAdd(DieKind.D6));
            return new DuelSetup
            {
                Player = player,
                Band = SimBands.Default()[0],
                Condition = RollConditions.Create("all", dda),
                Dda = dda,
                Bot = bot,
                Duel = 1,
                PlayerRolls = new Random(seed * 3 + 1),
                NullRolls = new Random(seed * 3 + 2),
                Profile = new Random(seed * 3 + 3),
            };
        }

        [Test] public void SimulatedBots_SevenDice_NeverHoldMoreThanFive()
        {
            for (int seed = 0; seed < 6; seed++)
            {
                foreach (IPlayerBot bot in new IPlayerBot[] { new RandomBot(new Random(seed)), new EvBot() })
                {
                    DuelRecord r = DuelSimulator.Play(SevenDiceDuel(seed, bot));
                    foreach (RollResolution roll in r.Rolls)
                        Assert.LessOrEqual(roll.Request.FixedValues.Count, HoldRules.MaxHeldDice, $"seed {seed} {bot.GetType().Name}");
                }
            }
        }

        sealed class SixHoldBot : IPlayerBot
        {
            public bool[] ChooseKeep(IReadOnlyList<int[]> faces, IReadOnlyList<int> values, int rerollsLeft,
                IReadOnlyList<YachtPointEnum> open, ExpectedValueEngine engine)
            {
                var keep = new bool[values.Count];
                for (int i = 0; i < keep.Length - 1; i++)
                    keep[i] = true;
                return keep;
            }

            public int ChooseSlot(IReadOnlyList<YachtPointEnum> cats, ScorecardState sheet, IReadOnlyList<int> values,
                int rerollsLeft, ExpectedValueEngine engine) => new EvBot().ChooseSlot(cats, sheet, values, rerollsLeft, engine);
        }

        [Test] public void Simulator_RefusesABotHoldingSix()
        {
            Assert.Throws<InvalidOperationException>(() => DuelSimulator.Play(SevenDiceDuel(1, new SixHoldBot())));
        }

        static double KeepExpectation(int[][] faces, int[] values, bool[] keep, Func<int[], double> value)
        {
            var hand = (int[])values.Clone();
            double sum = 0;
            long outcomes = 0;
            void Roll(int die)
            {
                if (die == hand.Length)
                {
                    sum += value((int[])hand.Clone());
                    outcomes++;
                    return;
                }

                if (keep[die])
                {
                    Roll(die + 1);
                    return;
                }

                foreach (int face in faces[die])
                {
                    hand[die] = face;
                    Roll(die + 1);
                }
            }

            Roll(0);
            return sum / outcomes;
        }

        /// <summary>
        /// Exhaustive search over identical dice: stop, or any keep of at most five dice (or every die), then roll the
        /// rest uniformly. Hands are memoized as sorted multisets.
        /// </summary>
        sealed class BruteForce
        {
            readonly int[][] _faces;
            readonly Func<int[], double> _terminal;
            readonly Dictionary<string, double> _memo = new Dictionary<string, double>();

            public BruteForce(int[][] faces, Func<int[], double> terminal)
            {
                _faces = faces;
                _terminal = terminal;
            }

            public double Value(int[] values, int rerolls)
            {
                var sorted = (int[])values.Clone();
                Array.Sort(sorted);
                string key = rerolls + ":" + string.Join(",", sorted);
                if (_memo.TryGetValue(key, out double cached))
                    return cached;

                double best = _terminal(sorted);
                if (rerolls > 0)
                {
                    int n = sorted.Length;
                    for (int mask = 0; mask < (1 << n) - 1; mask++)
                    {
                        var keep = new bool[n];
                        int kept = 0;
                        for (int i = 0; i < n; i++)
                        {
                            keep[i] = (mask & (1 << i)) != 0;
                            if (keep[i])
                                kept++;
                        }

                        if (kept > 5)
                            continue;
                        best = Math.Max(best, KeepValue(sorted, keep, rerolls));
                    }
                }

                _memo[key] = best;
                return best;
            }

            /// <summary>Roll the dice not kept, then play on with rerolls − 1 left.</summary>
            public double KeepValue(int[] values, bool[] keep, int rerolls) =>
                KeepExpectation(_faces, values, keep, hand => Value(hand, rerolls - 1));
        }
    }
}
