using System;
using DieDiceDie.Decision;
using DieDiceDie.Rolls;
using DieDiceDie.Rolls.Adjust;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class RollConditionsTests
    {
        [Test]
        public void Conditions_AllNamesCreate()
        {
            foreach (var n in RollConditions.Names)
            {
                var c = RollConditions.Create(n, new DdaTuning());
                Assert.AreEqual(n, c.Name);
                Assert.AreEqual(n, c.Resolver.Condition);
            }
        }

        [Test]
        public void UnknownName_Throws()
        {
            Assert.Throws<ArgumentException>(() => RollConditions.Create("bogus", new DdaTuning()));
        }

        [Test]
        public void None_IsExactlyUniform()
        {
            var resolver = RollConditions.Create("none", new DdaTuning()).Resolver;
            var faces = new[] { 1, 2, 3, 4, 5, 6 };
            foreach (var actor in new[] { RollActor.Player, RollActor.Opponent })
            foreach (var gap in new[] { -100, 100 })
            {
                var state = new RollState(1, 1, 1, Math.Max(0, gap), Math.Max(0, -gap));
                var request = new RollRequest(actor, new[] { faces, faces }, new int[0], state);
                var resolution = resolver.Resolve(request, new Random(1));
                foreach (var die in resolution.Dice)
                    foreach (var p in die.FinalProbabilities)
                        Assert.AreEqual(1.0 / 6, p);
            }
        }

        [Test]
        public void NullBehaviorFlag()
        {
            Assert.IsTrue(RollConditions.Create("dda-null-behavior", new DdaTuning()).NullBehavior);
            Assert.IsFalse(RollConditions.Create("dda-null-prob", new DdaTuning()).NullBehavior);
        }

        [Test]
        public void NullBehavior_OnlyInBehaviorConditions()
        {
            foreach (var n in RollConditions.Names)
            {
                bool expected = n == "dda-null-behavior" || n == "dda-null" || n == "dda" || n == "all";
                Assert.AreEqual(expected, RollConditions.Create(n, new DdaTuning()).NullBehavior, n);
            }
        }

        [Test]
        public void NullProb_TiltsOpponentOnly()
        {
            var resolver = RollConditions.Create("dda-null-prob", new DdaTuning()).Resolver;
            var faces = new[] { 1, 2, 3, 4, 5, 6 };
            var state = new RollState(1, 1, 1, 0, 25);
            var opp = resolver.Resolve(new RollRequest(RollActor.Opponent, new[] { faces }, new int[0], state), new Random(1));
            var ply = resolver.Resolve(new RollRequest(RollActor.Player, new[] { faces }, new int[0], state), new Random(1));
            Assert.AreEqual(1.5, opp.Dice[0].FinalProbabilities[0] / opp.Dice[0].FinalProbabilities[5], 1e-9);
            Assert.AreEqual(1.0 / 6, ply.Dice[0].FinalProbabilities[0]);
        }
    }
}
