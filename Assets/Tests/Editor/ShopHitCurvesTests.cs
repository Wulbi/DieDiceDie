using System.Collections.Generic;
using System.IO;
using DieDiceDie.Shop.Offers;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class ShopHitCurvesTests
    {
        const int Seed = 12345;
        const int MaxUses = 10;

        static readonly (ShopMachineKind machine, string scenario)[] Machines =
        {
            (ShopMachineKind.Gacha, ShopHitCurves.SameValue),
            (ShopMachineKind.SpecialPencil, ShopHitCurves.Straights),
            (ShopMachineKind.Printer, ShopHitCurves.FourKindYacht),
        };

        static readonly OfferModules[] Conditions =
        {
            OfferModules.None, OfferModules.Strategy, OfferModules.Pity, OfferModules.Reject, OfferModules.All,
        };

        static (double[] hit, double[] credits) Curve(ShopMachineKind m, string scenario, OfferModules modules,
            int startPity, int trials)
            => ShopHitCurves.Compute(m, scenario, new OfferTuning { modules = modules }, startPity, MaxUses, trials, Seed);

        [Test]
        public void HitRateNonDecreasingInK()
        {
            foreach (var (machine, scenario) in Machines)
                foreach (OfferModules modules in Conditions)
                {
                    var (hit, credits) = Curve(machine, scenario, modules, 2, 500);
                    Assert.AreEqual(MaxUses, hit.Length);
                    Assert.AreEqual(MaxUses, credits.Length);
                    for (int i = 1; i < hit.Length; i++)
                    {
                        Assert.That(hit[i], Is.GreaterThanOrEqualTo(hit[i - 1]), $"{machine} {modules} k={i + 1}");
                        Assert.That(credits[i], Is.GreaterThanOrEqualTo(credits[i - 1]), $"{machine} {modules} k={i + 1}");
                    }
                    Assert.That(hit[MaxUses - 1], Is.LessThanOrEqualTo(1.0));
                }
        }

        [Test]
        public void AllAtLeastNoneAtK3()
        {
            foreach (var (machine, scenario) in Machines)
            {
                double none = Curve(machine, scenario, OfferModules.None, 0, 2000).hit[2];
                double all = Curve(machine, scenario, OfferModules.All, 0, 2000).hit[2];
                Assert.That(all, Is.GreaterThanOrEqualTo(none), machine.ToString());
            }
        }

        [Test]
        public void PityEqualsNoneAtK1_WhenStartPity0()
        {
            foreach (var (machine, scenario) in Machines)
            {
                double none = Curve(machine, scenario, OfferModules.None, 0, 2000).hit[0];
                Assert.AreEqual(none, Curve(machine, scenario, OfferModules.Pity, 0, 2000).hit[0], machine.ToString());
            }
        }

        [Test]
        public void Credits_FollowThePriceLadderUntilTheFirstHit()
        {
            var pricing = new ShopPricing();
            foreach (var (machine, scenario) in Machines)
            {
                var (hit, credits) = Curve(machine, scenario, OfferModules.All, 0, 500);
                int first = pricing.Price(machine, 0, 0), second = pricing.Price(machine, 1, 0);
                // Every trial pays the first use; only trials without a hit pay the second.
                Assert.AreEqual(first, credits[0], 1e-9, machine.ToString());
                Assert.AreEqual(first + (1.0 - hit[0]) * second, credits[1], 1e-9, machine.ToString());
            }
        }

        [Test]
        public void WriteThesisCsv_Smoke_HasAllKeysAndRows()
        {
            var sw = new StringWriter();
            ShopHitCurves.WriteThesisCsv(sw, 10, Seed);
            var lines = sw.ToString().Split(new[] { '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            Assert.AreEqual(451, lines.Length);
            Assert.AreEqual("machine,scenario,condition,start_pity,k,hit_rate,mean_credits", lines[0]);
            Assert.AreEqual(ShopHitCurves.CsvHeader, lines[0]);
            var ks = new Dictionary<string, HashSet<int>>();
            for (int i = 1; i < lines.Length; i++)
            {
                var f = lines[i].Split(',');
                Assert.AreEqual(7, f.Length, lines[i]);
                string key = f[0] + "|" + f[1] + "|" + f[2] + "|" + f[3];
                if (!ks.ContainsKey(key)) ks[key] = new HashSet<int>();
                ks[key].Add(int.Parse(f[4]));
            }
            Assert.AreEqual(45, ks.Count);
            foreach (var kv in ks) Assert.AreEqual(10, kv.Value.Count, kv.Key);
        }

        [Test, Explicit("Regenerates docs/thesis/data/shop_hit_curves.csv (20000 trials, seed 12345).")]
        public void RegenerateThesisCsv()
        {
            string root = Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            string path = Path.Combine(root, "docs", "thesis", "data", "shop_hit_curves.csv");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var sw = new StringWriter();
            ShopHitCurves.WriteThesisCsv(sw, 20000, Seed);
            File.WriteAllText(path, sw.ToString(), new System.Text.UTF8Encoding(false));
        }
    }
}
