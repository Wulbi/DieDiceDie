using System.Collections.Generic;
using DieDiceDie.Decision;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    /// <summary>
    /// The engine's results are bit-identical to the engine before its speed-up (Task 14b): digests of every
    /// result of <see cref="ExpectedValueEngineGoldenCases"/>, recorded from the old engine.
    /// Task 17 (each category scores its best five dice, at most five dice held) changed only the cases with six or
    /// seven dice ("keeps 7…", "categories…"); those were re-recorded then, and HoldCapTests checks the new rule
    /// against brute force. Every five-dice case still carries the old engine's digest.
    /// </summary>
    public class ExpectedValueEngineGoldenTests
    {
        static readonly Dictionary<string, (ulong Digest, int Count)> Golden = new Dictionary<string, (ulong, int)>
        {
            { "keeps 5d6", (0xBD7D8FB30B6F2DA6UL, 804) },
            { "keeps 4d6+d8", (0xB220D3F12FFFC421UL, 804) },
            { "keeps odd", (0xB4C09ACFBC5F8D5FUL, 804) },
            { "keeps 7mixed", (0xE58F7C1F1F2C7563UL, 1845) },
            { "keeps 7distinct sampled", (0x8FB5952A929A3B02UL, 1845) },
            { "keeps 7distinct mostly sampled", (0xEC35F027159CD6C0UL, 1845) },
            { "keeps 4d6+d8 stickered", (0x83D033C24A1104F2UL, 804) },
            { "categories", (0x961C694212AE0855UL, 61) },
            { "categories sampled", (0x147C6ADE497A094EUL, 61) },
            { "slots", (0xB6E79AD255925C95UL, 132) },
            { "slots stickered", (0xF101C2DB8D718222UL, 132) },
        };

        static void AssertGolden(ExpectedValueEngineGoldenCases.Case c, List<long> output, string when)
        {
            Assert.IsTrue(Golden.TryGetValue(c.Name, out (ulong Digest, int Count) golden), $"no golden entry for {c.Name}");
            Assert.AreEqual(golden.Count, output.Count, $"{c.Name} ({when}): result count");
            Assert.AreEqual(golden.Digest, ExpectedValueEngineGoldenCases.Digest(output), $"{c.Name} ({when}): results differ from the old engine");
        }

        [Test] public void EveryCase_FreshEngine_MatchesOldEngine()
        {
            List<ExpectedValueEngineGoldenCases.Case> cases = ExpectedValueEngineGoldenCases.All();
            Assert.AreEqual(Golden.Count, cases.Count);
            foreach (ExpectedValueEngineGoldenCases.Case c in cases)
            {
                var output = new List<long>();
                c.Run(c.NewEngine(), output);
                AssertGolden(c, output, "fresh engine");
            }
        }

        [Test] public void SharedEngine_ReverseOrderThenRepeat_MatchesOldEngine()
        {
            // One engine per settings kind sees every case of that kind, last case first, then all of them again:
            // results computed earlier for other calls must never leak into a later call's answer.
            List<ExpectedValueEngineGoldenCases.Case> cases = ExpectedValueEngineGoldenCases.All();
            cases.Reverse();
            var engines = new Dictionary<string, ExpectedValueEngine>();
            for (int pass = 1; pass <= 2; pass++)
            {
                foreach (ExpectedValueEngineGoldenCases.Case c in cases)
                {
                    string kind = c.NewEngine.Method.Name;
                    if (!engines.TryGetValue(kind, out ExpectedValueEngine e))
                    {
                        e = c.NewEngine();
                        engines[kind] = e;
                    }

                    var output = new List<long>();
                    c.Run(e, output);
                    AssertGolden(c, output, $"shared engine, pass {pass}");
                }
            }
        }
    }
}
