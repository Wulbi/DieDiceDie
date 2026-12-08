using System;
using System.Collections.Generic;
using DieDiceDie.Rolls;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class RollResolverTests
    {
        sealed class TestAdjuster : IRollAdjuster
        {
            readonly Func<double[], bool> body;
            public TestAdjuster(string name, Func<double[], bool> body) { Name = name; this.body = body; }
            public string Name { get; }
            public bool Adjust(RollRequest request, int dieIndex, IReadOnlyList<int> resolvedSoFar, double[] weights) => body(weights);
        }

        sealed class SpyAdjuster : IRollAdjuster
        {
            readonly Func<RollRequest, int, IReadOnlyList<int>, double[], bool> body;
            public SpyAdjuster(Func<RollRequest, int, IReadOnlyList<int>, double[], bool> body) { this.body = body; }
            public string Name => "spy";
            public bool Adjust(RollRequest request, int dieIndex, IReadOnlyList<int> resolvedSoFar, double[] weights) => body(request, dieIndex, resolvedSoFar, weights);
        }

        static int[] Six() => new[] { 1, 2, 3, 4, 5, 6 };

        static RollRequest Request(params int[][] dice) =>
            new RollRequest(RollActor.Player, dice, new int[0], new RollState(1, 1, 2, 0, 0));

        static RollResolver With(string name, Func<double[], bool> body) =>
            new RollResolver("test", new IRollAdjuster[] { new TestAdjuster(name, body) });

        [Test]
        public void Resolve_PassesEarlierDiceToAdjuster()
        {
            var seen = new List<int[]>();
            var spy = new SpyAdjuster((req, d, prior, w) => { seen.Add(System.Linq.Enumerable.ToArray(prior)); return false; });
            new RollResolver("t", new IRollAdjuster[] { spy }).Resolve(Request(Six(), Six(), Six()), new Random(3));
            Assert.AreEqual(0, seen[0].Length);
            Assert.AreEqual(1, seen[1].Length);
            Assert.AreEqual(2, seen[2].Length);
        }

        [Test]
        public void Request_IntentDefaultsToNull() => Assert.IsNull(Request(Six()).Intent);

        [Test]
        public void Resolve_SameSeedGivesSameFaces()
        {
            var request = Request(Six(), Six(), Six(), Six(), Six());
            var a = RollResolver.Uniform().Resolve(request, new Random(1234));
            var b = RollResolver.Uniform().Resolve(request, new Random(1234));
            CollectionAssert.AreEqual(a.FaceIndices, b.FaceIndices);
        }

        [Test]
        public void Resolve_WithoutAdjusters_IsUniformAndUnchanged()
        {
            var resolver = RollResolver.Uniform();
            var request = Request(Six());
            var random = new Random(7);
            var counts = new int[6];
            for (int i = 0; i < 60000; i++)
            {
                var res = resolver.Resolve(request, random);
                var rec = res.Dice[0];
                counts[rec.FaceIndex]++;
                for (int f = 0; f < 6; f++)
                {
                    Assert.AreEqual(1.0 / 6, rec.BaseProbabilities[f], 1e-9);
                    Assert.AreEqual(1.0 / 6, rec.FinalProbabilities[f], 1e-9);
                }
                Assert.AreEqual(0, rec.Modules.Length);
                Assert.AreEqual("none", res.Condition);
            }
            foreach (var c in counts) Assert.AreEqual(10000, c, 400);
        }

        [Test]
        public void Resolve_AppliesAdjusterAndRecordsItsName()
        {
            var resolver = With("ZeroFirst", w => { w[0] = 0; return true; });
            var request = Request(Six());
            var random = new Random(3);
            for (int i = 0; i < 1000; i++)
            {
                var rec = resolver.Resolve(request, random).Dice[0];
                Assert.AreNotEqual(0, rec.FaceIndex);
                Assert.AreEqual(0.0, rec.FinalProbabilities[0]);
                for (int f = 1; f < 6; f++)
                {
                    Assert.AreEqual(0.2, rec.FinalProbabilities[f], 1e-9);
                    Assert.AreEqual(1.0 / 6, rec.BaseProbabilities[f], 1e-9);
                }
                Assert.AreEqual(1.0 / 6, rec.BaseProbabilities[0], 1e-9);
                CollectionAssert.AreEqual(new[] { "ZeroFirst" }, rec.Modules);
            }
        }

        [Test]
        public void Resolve_AdjusterReturningFalseIsNotRecorded()
        {
            var resolver = With("Noop", w => false);
            var rec = resolver.Resolve(Request(Six()), new Random(1)).Dice[0];
            Assert.AreEqual(0, rec.Modules.Length);
        }

        [Test]
        public void Resolve_UsesEachDiesOwnFaceCountAndValues()
        {
            var four = new[] { 1, 1, 6, 6 };
            var six = new[] { 2, 3, 4, 5, 6, 6 };
            var res = RollResolver.Uniform().Resolve(Request(four, six), new Random(5));
            Assert.AreEqual(4, res.Dice[0].FinalProbabilities.Length);
            Assert.AreEqual(6, res.Dice[1].FinalProbabilities.Length);
            Assert.AreEqual(four[res.Dice[0].FaceIndex], res.Dice[0].Value);
            Assert.AreEqual(six[res.Dice[1].FaceIndex], res.Dice[1].Value);
        }

        [Test]
        public void Resolve_RejectsAllZeroWeights()
        {
            var resolver = With("ZeroAll", w => { Array.Clear(w, 0, w.Length); return true; });
            Assert.Throws<InvalidOperationException>(() => resolver.Resolve(Request(Six()), new Random(1)));
        }

        [Test]
        public void Resolve_RejectsNegativeNaNAndInfiniteWeights()
        {
            foreach (double bad in new[] { -1.0, double.NaN, double.PositiveInfinity })
            {
                var resolver = With("Bad", w => { w[2] = bad; return true; });
                Assert.Throws<InvalidOperationException>(() => resolver.Resolve(Request(Six()), new Random(1)),
                    $"weight {bad} must be rejected");
            }
        }

        sealed class CountingRandom : Random
        {
            public CountingRandom(int seed) : base(seed) { }
            public int Calls { get; private set; }
            protected override double Sample() { Calls++; return base.Sample(); }
            public override double NextDouble() { Calls++; return base.Sample(); }
        }

        [Test]
        public void Resolve_DrawsExactlyOneNextDoublePerRollingDie()
        {
            var request = Request(Six(), Six(), Six(), Six(), Six());

            var uniformRandom = new CountingRandom(9);
            RollResolver.Uniform().Resolve(request, uniformRandom);
            Assert.AreEqual(5, uniformRandom.Calls);

            var adjustedRandom = new CountingRandom(9);
            With("Skew", w => { w[5] = 4; w[0] = 0; return true; }).Resolve(request, adjustedRandom);
            Assert.AreEqual(5, adjustedRandom.Calls);
        }
    }
}
