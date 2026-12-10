using System;
using System.Collections.Generic;
using DieDiceDie.Decision;
using DieDiceDie.Score;
using DieDiceDie.Stickers;
using GameLogic.Enum;

namespace DieDiceDie.Tests
{
    /// <summary>
    /// Fixed engine inputs whose exact results were recorded from the engine before its speed-up (Task 14b).
    /// Each case writes every public result it computes, as raw bits, into a list; the golden table holds a
    /// digest of that list. No NUnit here, so the same cases can be run outside Unity.
    /// </summary>
    public static class ExpectedValueEngineGoldenCases
    {
        public sealed class Case
        {
            public string Name;
            public Func<ExpectedValueEngine> NewEngine;
            public Action<ExpectedValueEngine, List<long>> Run;
        }

        static int[] D(int n)
        {
            var faces = new int[n];
            for (int f = 0; f < n; f++)
                faces[f] = f + 1;
            return faces;
        }

        static readonly int[] OddD6 = { 1, 1, 2, 3, 4, 5 };

        static readonly YachtPointEnum[] Numbers =
        {
            YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES,
            YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES,
        };

        static readonly YachtPointEnum[] Specials =
        {
            YachtPointEnum.CHOICE, YachtPointEnum.FOURKIND, YachtPointEnum.FULLHOUSE,
            YachtPointEnum.SSTRAIGHT, YachtPointEnum.LSTRAIGHT, YachtPointEnum.YACHT,
        };

        static readonly YachtPointEnum[][] OpenSets =
        {
            new[] { YachtPointEnum.SIXES },
            Numbers,
            Specials,
            new[] { YachtPointEnum.NUM8, YachtPointEnum.SSTRAIGHT, YachtPointEnum.NUM8, YachtPointEnum.THREES, YachtPointEnum.NUM20 },
        };

        sealed class Hand
        {
            public string Name;
            public int[][] Faces;
            public int[] Values;
        }

        static readonly Hand[] Hands =
        {
            new Hand { Name = "5d6", Faces = new[] { D(6), D(6), D(6), D(6), D(6) }, Values = new[] { 6, 6, 1, 2, 3 } },
            new Hand { Name = "4d6+d8", Faces = new[] { D(6), D(6), D(6), D(6), D(8) }, Values = new[] { 2, 3, 4, 5, 8 } },
            new Hand
            {
                Name = "7mixed",
                Faces = new[] { D(4), D(6), D(20), D(6), D(4), D(8), D(6) },
                Values = new[] { 4, 6, 17, 1, 2, 8, 6 },
            },
            new Hand
            {
                Name = "7distinct",
                Faces = new[] { D(4), D(6), D(8), D(10), D(12), D(20), D(6) },
                Values = new[] { 4, 6, 8, 3, 12, 17, 1 },
            },
            // Repeated faces (weights) and a shown value missing from its die's faces (weight 0).
            new Hand { Name = "odd", Faces = new[] { OddD6, OddD6, D(6), D(6), D(6) }, Values = new[] { 6, 1, 2, 2, 6 } },
        };

        static Hand HandNamed(string name) => Array.Find(Hands, h => h.Name == name);

        static void Add(List<long> output, double value) => output.Add(BitConverter.DoubleToInt64Bits(value));

        static void Keeps(ExpectedValueEngine e, Hand h, IReadOnlyList<YachtPointEnum> open, int rerolls, List<long> output)
        {
            IReadOnlyList<KeepOption> options = e.EvaluateKeeps(h.Faces, h.Values, rerolls, open);
            output.Add(options.Count);
            foreach (KeepOption o in options)
            {
                long mask = 0;
                for (int i = 0; i < o.Keep.Length; i++)
                {
                    if (o.Keep[i])
                        mask |= 1L << i;
                }

                output.Add(mask);
                output.Add(o.KeptCount);
                Add(output, o.Expected);
            }

            Add(output, e.BestFinal(h.Faces, h.Values, rerolls, open));
        }

        /// <summary>FaceUsefulness-style call: held dice as one-face dice, some rolled dice known, the rest unknown.</summary>
        static void Category(ExpectedValueEngine e, YachtPointEnum c, int[] held, int[][] rolling, int?[] rolled, int rerolls, List<long> output)
        {
            var faces = new List<int[]>();
            var known = new List<int?>();
            foreach (int v in held)
            {
                faces.Add(new[] { v });
                known.Add(v);
            }

            for (int i = 0; i < rolling.Length; i++)
            {
                faces.Add(rolling[i]);
                known.Add(rolled[i]);
            }

            Add(output, e.CategoryExpectation(c, faces, known, rerolls));
        }

        /// <summary>Every open set with 0..2 rerolls; past the first <paramref name="deepOpenSets"/> sets only 0..1.</summary>
        static void KeepsFor(ExpectedValueEngine e, Hand h, List<long> output, int deepOpenSets = int.MaxValue)
        {
            for (int s = 0; s < OpenSets.Length; s++)
            {
                for (int r = 0; r <= (s < deepOpenSets ? 2 : 1); r++)
                    Keeps(e, h, OpenSets[s], r, output);
            }
        }

        static void Categories(ExpectedValueEngine e, List<long> output)
        {
            var rolling = new[] { D(6), D(8), D(12), D(20) };
            foreach (YachtPointEnum c in new[] { YachtPointEnum.SIXES, YachtPointEnum.FULLHOUSE, YachtPointEnum.SSTRAIGHT, YachtPointEnum.NUM8, YachtPointEnum.YACHT })
            {
                for (int r = 0; r <= 2; r++)
                {
                    Category(e, c, new[] { 6, 6, 5 }, rolling, new int?[] { null, null, null, null }, r, output);
                    Category(e, c, new[] { 6, 6, 5 }, rolling, new int?[] { 6, null, null, null }, r, output);
                    Category(e, c, new[] { 3, 4 }, rolling, new int?[] { 5, 8, null, null }, r, output);
                    Category(e, c, new int[0], new[] { D(6), D(6), D(6), D(6), D(6) }, new int?[] { 2, null, null, null, null }, r, output);
                }
            }

            // Shown value outside the faces of a die.
            Add(output, e.CategoryExpectation(YachtPointEnum.SIXES, new[] { OddD6, OddD6, D(6) }, new int?[] { 6, null, null }, 1));
        }

        static void Slots(ExpectedValueEngine e, List<long> output)
        {
            foreach (YachtPointEnum c in Enum.GetValues(typeof(YachtPointEnum)))
            {
                if (c == YachtPointEnum.NONE)
                    continue;
                Add(output, e.SlotBaseline(c));
                Add(output, e.SlotValue(c, new[] { 6, 6, 6, 5, 5 }));
                Add(output, e.SlotValue(c, new[] { 1, 2, 3, 4, 8 }));
            }

            var cats = new[]
            {
                YachtPointEnum.SSTRAIGHT, YachtPointEnum.TWOS, YachtPointEnum.THREES,
                YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES,
            };
            foreach (int[] values in new[] { new[] { 6, 6, 6, 5, 5 }, new[] { 1, 2, 3, 4, 6 }, new[] { 2, 2, 2, 2, 2 } })
            {
                for (int recorded = -1; recorded < cats.Length - 1; recorded++)
                {
                    var sheet = new ScorecardState(cats.Length);
                    for (int s = 0; s <= recorded; s++)
                        sheet.TryRecord(s, 0);
                    SlotChoice choice = e.ChooseSlot(cats, sheet, values);
                    output.Add(choice.Slot);
                    output.Add(choice.Score);
                    Add(output, choice.Value);
                }
            }
        }

        static ExpectedValueEngine Plain() => new ExpectedValueEngine(ScoreFunctions.Plain());

        static ExpectedValueEngine AllSampled() =>
            new ExpectedValueEngine(ScoreFunctions.Plain(), new EngineSettings { Seed = 7, Samples = 8, ExactOutcomeLimit = 0 });

        static ExpectedValueEngine MostlySampled() =>
            new ExpectedValueEngine(ScoreFunctions.Plain(), new EngineSettings { Seed = 99, Samples = 6, ExactOutcomeLimit = 30 });

        static ExpectedValueEngine Stickered()
        {
            List<ICategoryScoreModifier> modifiers = StickerModifiers.Build(new[]
            {
                StickerId.Flat(YachtPointEnum.SIXES), StickerId.Mult(YachtPointEnum.SSTRAIGHT), StickerId.Common(StickerEffect.AllFlat),
            }, null);
            return new ExpectedValueEngine(ScoreFunctions.From(new YachtScoreEvaluator(() => modifiers)));
        }

        public static List<Case> All()
        {
            var cases = new List<Case>();
            foreach (string name in new[] { "5d6", "4d6+d8", "odd" })
            {
                Hand hand = HandNamed(name);
                cases.Add(new Case { Name = "keeps " + name, NewEngine = Plain, Run = (e, o) => KeepsFor(e, hand, o) });
            }

            // Seven dice: two rerolls only for the first open set, to keep the test fast.
            cases.Add(new Case { Name = "keeps 7mixed", NewEngine = Plain, Run = (e, o) => KeepsFor(e, HandNamed("7mixed"), o, 1) });
            // Seven dice in six face groups: too many states for the default exact limit in a fast test.
            cases.Add(new Case { Name = "keeps 7distinct sampled", NewEngine = AllSampled, Run = (e, o) => KeepsFor(e, HandNamed("7distinct"), o, 1) });
            cases.Add(new Case { Name = "keeps 7distinct mostly sampled", NewEngine = MostlySampled, Run = (e, o) => KeepsFor(e, HandNamed("7distinct"), o, 1) });
            cases.Add(new Case { Name = "keeps 4d6+d8 stickered", NewEngine = Stickered, Run = (e, o) => KeepsFor(e, HandNamed("4d6+d8"), o) });
            cases.Add(new Case { Name = "categories", NewEngine = Plain, Run = Categories });
            cases.Add(new Case { Name = "categories sampled", NewEngine = AllSampled, Run = Categories });
            cases.Add(new Case { Name = "slots", NewEngine = Plain, Run = Slots });
            cases.Add(new Case { Name = "slots stickered", NewEngine = Stickered, Run = Slots });
            return cases;
        }

        /// <summary>FNV-1a over the recorded values.</summary>
        public static ulong Digest(List<long> output)
        {
            ulong h = 14695981039346656037UL;
            foreach (long v in output)
            {
                unchecked
                {
                    for (int b = 0; b < 8; b++)
                    {
                        h ^= (ulong)((v >> (8 * b)) & 0xFF);
                        h *= 1099511628211UL;
                    }
                }
            }

            return h;
        }
    }
}
