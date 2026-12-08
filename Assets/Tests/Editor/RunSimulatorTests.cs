using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using DieDiceDie.Decision;
using DieDiceDie.Growth;
using DieDiceDie.Rolls.Adjust;
using DieDiceDie.Shop.Offers;
using DieDiceDie.Sim;
using GameLogic.Enum;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class RunSimulatorTests
    {
        static RunSetup Setup(int seed, IShopPolicy policy, string condition = "none")
        {
            var dda = new DdaTuning();
            return new RunSetup
            {
                Roll = RollConditions.Create(condition, dda),
                Offers = new OfferTuning(),
                Dda = dda,
                Strategy = new StrategyTuning(),
                Pricing = new ShopPricing(),
                Bands = SimBands.Default(),
                Bot = new EvBot(),
                Policy = policy,
                Seed = seed,
            };
        }

        /// <summary>Numbers of the won duels that open a shop (every win except the run-clearing one).</summary>
        static List<int> ShopDuels(RunRecord r) =>
            r.Duels.Where(d => d.Outcome > 0 && d.Duel < RunProgress.DefaultDuelCount).Select(d => d.Duel).ToList();

        /// <summary>Records what the shop looks like when each visit starts, then lets the inner policy shop.</summary>
        sealed class SpyPolicy : IShopPolicy
        {
            readonly IShopPolicy _inner;
            public readonly List<bool> HasStrategyAtStart = new List<bool>();
            public readonly List<YachtPointEnum> FirstSlotAtStart = new List<YachtPointEnum>();
            public readonly List<int> VisitAtStart = new List<int>();

            public SpyPolicy(IShopPolicy inner) => _inner = inner;

            public void Visit(SimShop shop, PlayerLoadout loadout, ref int credits, Random r)
            {
                HasStrategyAtStart.Add(shop.Weights.HasStrategy);
                FirstSlotAtStart.Add(loadout.Categories[0]);
                VisitAtStart.Add(shop.Visit);
                _inner.Visit(shop, loadout, ref credits, r);
            }
        }

        static string Describe(ShopEvent e) =>
            $"{e.Machine}|{e.Visit}|{e.UseIndex}|{e.Cost}|{e.PityBefore}|{e.Weights}|{string.Join(";", e.Shown)}|"
            + $"{string.Join(";", e.FinalProbs)}|{string.Join(";", e.Modules)}|{e.HadTop}|{e.Picked}|{e.PickedTop}";

        [Test] public void SameSeedSameRun()
        {
            // A run that reaches the shop, under "all" so every adjuster and every offer module is exercised.
            RunRecord a = null;
            int seed = 0;
            for (; seed < 40 && (a == null || a.ShopEvents.Count == 0); seed++)
                a = RunSimulator.Run(Setup(seed, new StrategyFollowPolicy(), "all"));
            seed--;
            Assert.IsTrue(a.ShopEvents.Count > 0, "some seed should reach the shop");

            RunRecord b = RunSimulator.Run(Setup(seed, new StrategyFollowPolicy(), "all"));

            Assert.AreEqual(a.Cleared, b.Cleared);
            Assert.AreEqual(a.ReachedDuel, b.ReachedDuel);
            Assert.AreEqual(a.Duels.Count, b.Duels.Count);
            for (int i = 0; i < a.Duels.Count; i++)
            {
                Assert.AreEqual(a.Duels[i].Duel, b.Duels[i].Duel, $"duel {i}");
                Assert.AreEqual(a.Duels[i].Band, b.Duels[i].Band, $"duel {i}");
                Assert.AreEqual(a.Duels[i].PlayerTotal, b.Duels[i].PlayerTotal, $"duel {i}");
                Assert.AreEqual(a.Duels[i].NullTotal, b.Duels[i].NullTotal, $"duel {i}");
                CollectionAssert.AreEqual(a.Duels[i].DdaStrengths, b.Duels[i].DdaStrengths, $"duel {i}");
            }

            CollectionAssert.AreEqual(a.ShopEvents.Select(Describe).ToList(), b.ShopEvents.Select(Describe).ToList());
            CollectionAssert.AreEqual(a.CreditsLeftPerVisit, b.CreditsLeftPerVisit);
            Assert.AreEqual(a.WeightsPerVisit.Count, b.WeightsPerVisit.Count);
            for (int v = 0; v < a.WeightsPerVisit.Count; v++)
                CollectionAssert.AreEquivalent(a.WeightsPerVisit[v], b.WeightsPerVisit[v], $"visit {v}");

            bool differs = false;
            for (int other = seed + 1; other < seed + 6 && !differs; other++)
            {
                RunRecord c = RunSimulator.Run(Setup(other, new StrategyFollowPolicy(), "all"));
                differs = c.Duels[0].PlayerTotal != a.Duels[0].PlayerTotal || c.Duels[0].NullTotal != a.Duels[0].NullTotal;
            }
            Assert.IsTrue(differs, "other seeds should give other runs");
        }

        [Test] public void NoShop_CreditsOnlyGrow()
        {
            int visits = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                RunRecord r = RunSimulator.Run(Setup(seed, new NoShopPolicy()));

                Assert.AreEqual(0, r.ShopEvents.Count, $"seed {seed}");
                List<int> shopDuels = ShopDuels(r);
                Assert.AreEqual(shopDuels.Count, r.CreditsLeftPerVisit.Count, $"seed {seed}");

                // No stickers: each win pays exactly the player's total; nothing is ever spent.
                int expected = 0, v = 0;
                foreach (DuelRecord d in r.Duels)
                {
                    if (d.Outcome <= 0 || d.Duel >= RunProgress.DefaultDuelCount)
                        continue;
                    expected += d.PlayerTotal;
                    Assert.AreEqual(expected, r.CreditsLeftPerVisit[v], $"seed {seed} visit {v}");
                    if (v > 0)
                        Assert.That(r.CreditsLeftPerVisit[v], Is.GreaterThanOrEqualTo(r.CreditsLeftPerVisit[v - 1]));
                    v++;
                }

                // Not shopping is not a signal: W stays 1 everywhere.
                foreach (Dictionary<YachtPointEnum, double> w in r.WeightsPerVisit)
                    Assert.IsTrue(w.Values.All(x => x == 1.0), $"seed {seed}");
                visits += r.CreditsLeftPerVisit.Count;
            }

            Assert.That(visits, Is.GreaterThan(0), "some run should reach the shop");
        }

        // 300 runs as the brief asks; runs whose loadout grows to 7 mixed dice (D8..D20) cost seconds each in the EV engine.
        [Test, Timeout(1800000)] public void Shop_CreditsNeverNegative()
        {
            int paidUses = 0, visits = 0;
            var watch = Stopwatch.StartNew();
            for (int seed = 0; seed < 300; seed++)
            {
                RunRecord r = RunSimulator.Run(Setup(seed, new StrategyFollowPolicy()));
                Assert.AreEqual(ShopDuels(r).Count, r.CreditsLeftPerVisit.Count, $"seed {seed}");
                foreach (int credits in r.CreditsLeftPerVisit)
                    Assert.That(credits, Is.GreaterThanOrEqualTo(0), $"seed {seed}");
                foreach (ShopEvent e in r.ShopEvents)
                {
                    Assert.That(e.Cost, Is.GreaterThanOrEqualTo(0), $"seed {seed}");
                    if (e.Cost > 0)
                        paidUses++;
                }

                visits += r.CreditsLeftPerVisit.Count;
            }

            TestContext.WriteLine($"300 StrategyFollow runs: {visits} visits, {paidUses} paid uses ({watch.ElapsedMilliseconds} ms)");
            Assert.That(paidUses, Is.GreaterThan(0), "the follow policy should spend credits");
        }

        [Test] public void FollowPolicy_BuildsStrategy()
        {
            int secondVisits = 0;
            for (int seed = 0; seed < 20; seed++)
            {
                var spy = new SpyPolicy(new StrategyFollowPolicy());
                RunSimulator.Run(Setup(seed, spy));

                if (spy.HasStrategyAtStart.Count > 0)
                {
                    Assert.IsFalse(spy.HasStrategyAtStart[0], $"seed {seed}: a run starts without a strategy");
                    Assert.AreEqual(1, spy.VisitAtStart[0]);
                }

                if (spy.HasStrategyAtStart.Count < 2)
                    continue;
                secondVisits++;
                Assert.AreEqual(2, spy.VisitAtStart[1]);
                Assert.IsTrue(spy.HasStrategyAtStart[1], $"seed {seed}: the first visit sets a direction");
                Assert.IsFalse(YachtScoreRules.IsNumberCategory(spy.FirstSlotAtStart[1]),
                    $"seed {seed}: slot 0 holds the special category from the first visit");
            }

            Assert.That(secondVisits, Is.GreaterThan(0), "some run should reach a second visit");
        }

        [Test] public void LossEndsRun_TieRematchesSameBand()
        {
            int ties = 0, losses = 0;
            for (int seed = 0; seed < 400 && (seed < 30 || ties == 0); seed++)
            {
                RunRecord r = RunSimulator.Run(Setup(seed, new NoShopPolicy()));
                DuelRecord last = r.Duels[r.Duels.Count - 1];
                Assert.AreEqual(last.Duel, r.ReachedDuel, $"seed {seed}");

                for (int i = 0; i < r.Duels.Count - 1; i++)
                {
                    DuelRecord d = r.Duels[i], next = r.Duels[i + 1];
                    Assert.That(d.Outcome, Is.GreaterThanOrEqualTo(0), $"seed {seed}: only the last duel can be lost");
                    if (d.Outcome == 0)
                    {
                        ties++;
                        Assert.AreEqual(d.Duel, next.Duel, $"seed {seed}: a tie replays the same duel");
                        Assert.AreEqual(d.Band, next.Band, $"seed {seed}: a tie keeps the band");
                        Assert.AreEqual(d.Attempt + 1, next.Attempt, $"seed {seed}");
                    }
                    else
                    {
                        Assert.AreEqual(d.Duel + 1, next.Duel, $"seed {seed}: a win moves on");
                        Assert.AreEqual(1, next.Attempt, $"seed {seed}");
                    }
                }

                Assert.AreNotEqual(0, last.Outcome, $"seed {seed}: a tie never ends the run");
                if (last.Outcome < 0)
                {
                    losses++;
                    Assert.IsFalse(r.Cleared, $"seed {seed}");
                }
                else
                {
                    Assert.IsTrue(r.Cleared, $"seed {seed}");
                    Assert.AreEqual(RunProgress.DefaultDuelCount, last.Duel, $"seed {seed}");
                }
            }

            Assert.That(ties, Is.GreaterThan(0), "some run should tie");
            Assert.That(losses, Is.GreaterThan(0), "some run should be lost");
        }

        [Test] public void Flow_FollowsPlayLoopFlow()
        {
            int visits = 0;
            for (int seed = 0; seed < 20; seed++)
            {
                RunRecord r = RunSimulator.Run(Setup(seed, new StrategyFollowPolicy()));
                Assert.AreEqual(1, r.Duels[0].Duel, $"seed {seed}");
                Assert.AreEqual(1, r.Duels[0].Attempt, $"seed {seed}");

                // A visit only after a won duel that does not clear the run; its number is that duel's.
                List<int> shopDuels = ShopDuels(r);
                Assert.AreEqual(shopDuels.Count, r.CreditsLeftPerVisit.Count, $"seed {seed}");
                Assert.AreEqual(shopDuels.Count, r.WeightsPerVisit.Count, $"seed {seed}");
                CollectionAssert.AreEqual(Enumerable.Range(1, shopDuels.Count).ToList(), shopDuels, $"seed {seed}");
                foreach (ShopEvent e in r.ShopEvents)
                    CollectionAssert.Contains(shopDuels, e.Visit, $"seed {seed}");
                for (int i = 1; i < r.ShopEvents.Count; i++)
                    Assert.That(r.ShopEvents[i].Visit, Is.GreaterThanOrEqualTo(r.ShopEvents[i - 1].Visit), $"seed {seed}");

                // After a tie: same duel number, same band.
                for (int i = 0; i + 1 < r.Duels.Count; i++)
                {
                    if (r.Duels[i].Outcome != 0)
                        continue;
                    Assert.AreEqual(r.Duels[i].Duel, r.Duels[i + 1].Duel, $"seed {seed}");
                    Assert.AreEqual(r.Duels[i].Band, r.Duels[i + 1].Band, $"seed {seed}");
                }

                visits += shopDuels.Count;
            }

            Assert.That(visits, Is.GreaterThan(0), "some run should reach the shop");
        }
    }
}
