using System;
using System.Collections.Generic;
using DieDiceDie.Dice;
using DieDiceDie.Shop;
using DieDiceDie.Sim;
using NUnit.Framework;
using UnityEngine;

namespace DieDiceDie.Tests
{
    /// <summary>The player's dice as one plain data model (task 18).</summary>
    public sealed class PlayerDiceLoadoutTests
    {
        static readonly int[] FreshD6 = { 1, 2, 3, 4, 5, 6 };

        static int[] FacesOf(IReadOnlyPlayerDice dice, int die)
        {
            var faces = new int[dice.FaceCount(die)];
            for (int f = 0; f < faces.Length; f++)
                faces[f] = dice.GetFace(die, f);
            return faces;
        }

        [Test]
        public void Starting_IsFiveFreshD6()
        {
            PlayerDiceLoadout dice = PlayerDiceLoadout.Starting();
            Assert.AreEqual(5, dice.Count);
            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(DieKind.D6, dice.KindOf(i));
                CollectionAssert.AreEqual(FreshD6, FacesOf(dice, i));
            }

            Assert.AreEqual(6, dice.MaxFace);
        }

        [Test]
        public void TryAdd_AppendsAFreshDieOfTheKind()
        {
            PlayerDiceLoadout dice = PlayerDiceLoadout.Starting();
            Assert.IsTrue(dice.TryAdd(DieKind.D8));
            Assert.AreEqual(6, dice.Count);
            Assert.AreEqual(DieKind.D8, dice.KindOf(5));
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5, 6, 7, 8 }, FacesOf(dice, 5));
            Assert.AreEqual(8, dice.MaxFace);
        }

        // B2: adding a die of another kind keeps every existing die's kind and faces.
        [Test]
        public void TryAdd_AnotherKind_KeepsEveryExistingDie()
        {
            PlayerDiceLoadout dice = PlayerDiceLoadout.Starting();
            Assert.IsTrue(dice.TrySetFace(0, 0, 6));
            Assert.IsTrue(dice.TryAdd(DieKind.D8));
            Assert.IsTrue(dice.TrySetFace(5, 3, 1));
            PlayerDiceSnapshot before = dice.Snapshot();

            Assert.IsTrue(dice.TryAdd(DieKind.D20));
            for (int i = 0; i < before.dice.Count; i++)
            {
                Assert.AreEqual(before.dice[i].kind, dice.KindOf(i), $"die {i} kind");
                CollectionAssert.AreEqual(before.dice[i].faces, FacesOf(dice, i), $"die {i} faces");
            }

            Assert.AreEqual(ShopTuning.MaxPlayerDice, dice.Count);
        }

        [Test]
        public void TryAdd_StopsAtSeven()
        {
            PlayerDiceLoadout dice = PlayerDiceLoadout.Starting();
            Assert.IsTrue(dice.TryAdd(DieKind.D4));
            Assert.IsTrue(dice.TryAdd(DieKind.D12));
            Assert.AreEqual(7, dice.Count);
            Assert.IsFalse(dice.CanAdd(DieKind.D6));
            Assert.IsFalse(dice.TryAdd(DieKind.D6));
            Assert.AreEqual(7, dice.Count);
        }

        [Test]
        public void TryAdd_RefusesAnUnknownKind()
        {
            PlayerDiceLoadout dice = PlayerDiceLoadout.Starting();
            Assert.IsFalse(dice.TryAdd((DieKind)7));
            Assert.AreEqual(5, dice.Count);
        }

        [Test]
        public void TryReplace_SwapsOneDieAndKeepsTheOthers()
        {
            PlayerDiceLoadout dice = PlayerDiceLoadout.Starting();
            Assert.IsTrue(dice.TrySetFace(1, 2, 6));
            Assert.IsTrue(dice.TrySetFace(2, 2, 6));
            Assert.IsTrue(dice.TryReplace(2, DieKind.D10));
            Assert.AreEqual(5, dice.Count);
            Assert.AreEqual(DieKind.D10, dice.KindOf(2));
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, FacesOf(dice, 2));
            CollectionAssert.AreEqual(new[] { 1, 2, 6, 4, 5, 6 }, FacesOf(dice, 1));
            Assert.IsFalse(dice.TryReplace(5, DieKind.D4), "out of range");
            Assert.IsFalse(dice.TryReplace(-1, DieKind.D4), "negative index");
        }

        // B3 (model): an added die's face can be edited.
        [Test]
        public void TrySetFace_EditsAnAddedDie()
        {
            PlayerDiceLoadout dice = PlayerDiceLoadout.Starting();
            Assert.IsTrue(dice.TryAdd(DieKind.D8));
            Assert.IsTrue(dice.TrySetFace(5, 0, 8));
            CollectionAssert.AreEqual(new[] { 8, 2, 3, 4, 5, 6, 7, 8 }, FacesOf(dice, 5));
        }

        [Test]
        public void TrySetFace_FollowsTheFacePencilRule()
        {
            PlayerDiceLoadout dice = PlayerDiceLoadout.Starting();
            Assert.IsFalse(dice.TrySetFace(0, 0, 1), "same value");
            Assert.IsFalse(dice.TrySetFace(0, 0, 7), "above the face count");
            Assert.IsFalse(dice.TrySetFace(0, 0, 0), "below 1");
            Assert.IsFalse(dice.TrySetFace(0, 6, 2), "face out of range");
            Assert.IsFalse(dice.TrySetFace(5, 0, 2), "die out of range");
            CollectionAssert.AreEqual(FreshD6, FacesOf(dice, 0));
        }

        [Test]
        public void Changed_FiresOncePerSuccessfulChangeOnly()
        {
            PlayerDiceLoadout dice = PlayerDiceLoadout.Starting();
            int fired = 0;
            dice.Changed += () => fired++;

            Assert.IsTrue(dice.TryAdd(DieKind.D8));
            Assert.AreEqual(1, fired, "add");
            Assert.IsTrue(dice.TryReplace(0, DieKind.D4));
            Assert.AreEqual(2, fired, "replace");
            Assert.IsTrue(dice.TrySetFace(1, 0, 6));
            Assert.AreEqual(3, fired, "set face");
            dice.Restore(PlayerDiceLoadout.Starting().Snapshot());
            Assert.AreEqual(4, fired, "restore");

            Assert.IsFalse(dice.TrySetFace(1, 0, 1));
            Assert.IsFalse(dice.TryReplace(9, DieKind.D4));
            dice.TryAdd(DieKind.D6);
            dice.TryAdd(DieKind.D6);
            Assert.IsFalse(dice.TryAdd(DieKind.D6));
            Assert.AreEqual(6, fired, "refused changes do not fire");
        }

        [Test]
        public void SnapshotAndRestore_CopyInAndOut()
        {
            PlayerDiceLoadout dice = PlayerDiceLoadout.Starting();
            PlayerDiceSnapshot start = dice.Snapshot();
            Assert.IsTrue(dice.TrySetFace(0, 0, 6));
            Assert.IsTrue(dice.TryAdd(DieKind.D12));

            // The snapshot taken earlier is a copy: later edits do not reach it.
            CollectionAssert.AreEqual(FreshD6, start.dice[0].faces);
            Assert.AreEqual(5, start.dice.Count);

            PlayerDiceSnapshot edited = dice.Snapshot();
            dice.Restore(start);
            Assert.AreEqual(5, dice.Count);
            CollectionAssert.AreEqual(FreshD6, FacesOf(dice, 0));

            // Restore copies too: changing the snapshot afterwards leaves the dice alone.
            start.dice[0].faces[0] = 4;
            Assert.AreEqual(1, dice.GetFace(0, 0));

            dice.Restore(edited);
            Assert.AreEqual(6, dice.Count);
            Assert.AreEqual(DieKind.D12, dice.KindOf(5));
            Assert.AreEqual(6, dice.GetFace(0, 0));
        }

        [Test]
        public void Snapshot_RoundTripsThroughJson()
        {
            PlayerDiceLoadout dice = PlayerDiceLoadout.Starting();
            Assert.IsTrue(dice.TryAdd(DieKind.D20));
            Assert.IsTrue(dice.TrySetFace(5, 19, 1));

            string json = JsonUtility.ToJson(dice.Snapshot());
            var loaded = new PlayerDiceLoadout();
            loaded.Restore(JsonUtility.FromJson<PlayerDiceSnapshot>(json));

            Assert.AreEqual(dice.Count, loaded.Count);
            for (int i = 0; i < dice.Count; i++)
            {
                Assert.AreEqual(dice.KindOf(i), loaded.KindOf(i));
                CollectionAssert.AreEqual(FacesOf(dice, i), FacesOf(loaded, i));
            }
        }

        [Test]
        public void Restore_RejectsAnInvalidSnapshot()
        {
            var dice = PlayerDiceLoadout.Starting();
            var wrongFaces = new PlayerDiceSnapshot();
            wrongFaces.dice.Add(new PlayerDieData(DieKind.D8, new[] { 1, 2, 3 }));
            Assert.Throws<ArgumentException>(() => dice.Restore(wrongFaces));

            var tooMany = new PlayerDiceSnapshot();
            for (int i = 0; i < ShopTuning.MaxPlayerDice + 1; i++)
                tooMany.dice.Add(new PlayerDieData(DieKind.D6, (int[])FreshD6.Clone()));
            Assert.Throws<ArgumentException>(() => dice.Restore(tooMany));
            Assert.Throws<ArgumentNullException>(() => dice.Restore(null));

            Assert.AreEqual(5, dice.Count, "a refused restore leaves the dice alone");
        }

        [Test]
        public void SimLoadout_UsesTheSameModel()
        {
            PlayerLoadout loadout = PlayerLoadout.Start();
            Assert.AreEqual(5, loadout.Dice.Count);
            Assert.AreSame(loadout.Dice.FaceArrays, loadout.DiceFaces);

            PlayerLoadout copy = loadout.Clone();
            Assert.IsTrue(copy.Dice.TrySetFace(0, 0, 6));
            Assert.AreEqual(1, loadout.Dice.GetFace(0, 0), "a clone owns its own dice");
            CollectionAssert.AreEqual(PlayerDiceLoadout.FreshFaces(DieKind.D8), PlayerLoadout.FacesOf(DieKind.D8));
        }

        // B4 (list): the face pencil lists exactly one entry per player die.
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        public void FacePencilDieList_HasOneEntryPerDie(int count)
        {
            PlayerDiceLoadout dice = PlayerDiceLoadout.Starting();
            DieKind[] extra = { DieKind.D8, DieKind.D20 };
            for (int i = 5; i < count; i++)
                Assert.IsTrue(dice.TryAdd(extra[i - 5]));

            IReadOnlyList<string> labels = PencilShopPanel.FaceTabDieLabels(dice, 1);
            Assert.AreEqual(count, labels.Count);
            Assert.AreEqual("1: D6", labels[0]);
            Assert.AreEqual("[2: D6]", labels[1], "the selected die is bracketed");
            if (count >= 6) Assert.AreEqual("6: D8", labels[5]);
            if (count >= 7) Assert.AreEqual("7: D20", labels[6]);
        }
    }
}
