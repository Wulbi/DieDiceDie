using System.Collections.Generic;
using DieDiceDie.Dice;
using NUnit.Framework;
using UnityEngine;

namespace DieDiceDie.Tests
{
    /// <summary>The scene template dice are built from the player's dice data, never the other way round (task 18).</summary>
    public sealed class PlayerDiceViewsTests
    {
        readonly List<GameObject> _owned = new List<GameObject>();
        DieKindCatalog _catalog;
        Die[] _scene;
        PlayerDiceLoadout _dice;
        PlayerDiceViews _views;

        [SetUp]
        public void SetUp()
        {
            _catalog = DieKindCatalog.Load();
            Assert.IsNotNull(_catalog, "Resources/DieKindCatalog.asset");
            _scene = new Die[5];
            for (int i = 0; i < _scene.Length; i++)
                _scene[i] = Create(DieKind.D6);
            _dice = PlayerDiceLoadout.Starting();
            _views = new PlayerDiceViews(_scene, Create, die => Object.DestroyImmediate(die.gameObject));
            _views.Sync(_dice);
            _dice.Changed += () => _views.Sync(_dice);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _owned)
            {
                if (go != null)
                    Object.DestroyImmediate(go);
            }

            _owned.Clear();
        }

        Die Create(DieKind kind)
        {
            Die die = Object.Instantiate(_catalog.GetPrefab(kind));
            die.ConfigureAsTemplate();
            _owned.Add(die.gameObject);
            return die;
        }

        static int[] FacesOf(Die die)
        {
            var faces = new int[die.FaceCount];
            for (int f = 0; f < faces.Length; f++)
                faces[f] = die.GetFaceValue(f);
            return faces;
        }

        void AssertViewsMatchData()
        {
            Assert.AreEqual(_dice.Count, _views.Templates.Count, "one template per die");
            for (int i = 0; i < _dice.Count; i++)
            {
                Die view = _views.Templates[i];
                Assert.IsTrue(view != null, $"template {i}");
                Assert.IsTrue(view.gameObject.activeSelf, $"template {i} active");
                Assert.AreEqual((int)_dice.KindOf(i), view.FaceCount, $"template {i} kind");
                for (int f = 0; f < view.FaceCount; f++)
                    Assert.AreEqual(_dice.GetFace(i, f), view.GetFaceValue(f), $"template {i} face {f}");
            }
        }

        [Test]
        public void StartingDice_UseTheSceneTemplatesInOrder()
        {
            CollectionAssert.AreEqual(_scene, _views.Templates);
            AssertViewsMatchData();
        }

        // B2: adding a die of another kind keeps every existing template, its kind and its faces.
        [Test]
        public void AddingAnotherKind_KeepsEveryExistingTemplate()
        {
            Assert.IsTrue(_dice.TrySetFace(0, 0, 6));
            var before = new List<Die>(_views.Templates);

            Assert.IsTrue(_dice.TryAdd(DieKind.D8));
            Assert.IsTrue(_dice.TryAdd(DieKind.D4));

            for (int i = 0; i < before.Count; i++)
                Assert.AreSame(before[i], _views.Templates[i], $"template {i} survives");
            AssertViewsMatchData();
            Assert.AreEqual(6, _views.Templates[0].GetFaceValue(0));
        }

        // B3: an added die's face can be edited, and the edit reaches the die that is rolled.
        [Test]
        public void EditingAnAddedDie_ReachesTheRolledDie()
        {
            Assert.IsTrue(_dice.TryAdd(DieKind.D8));
            Assert.IsTrue(_dice.TrySetFace(5, 0, 8));
            AssertViewsMatchData();

            // The tray rolls a copy of the template (DiceTray.SpawnRollDieFromTemplate: pool clone + CopyFrom).
            Die template = _views.Templates[5];
            Die rolled = Object.Instantiate(template);
            _owned.Add(rolled.gameObject);
            rolled.ConfigureAsRollInstance();
            rolled.CopyFrom(template);
            CollectionAssert.AreEqual(new[] { 8, 2, 3, 4, 5, 6, 7, 8 }, FacesOf(rolled));
        }

        [Test]
        public void Replacing_SwapsOnlyThatTemplate()
        {
            Die keep = _views.Templates[1];
            Die replaced = _views.Templates[2];
            Assert.IsTrue(_dice.TryReplace(2, DieKind.D12));
            AssertViewsMatchData();
            Assert.AreSame(keep, _views.Templates[1]);
            Assert.IsFalse(replaced.gameObject.activeSelf, "a scene template is parked, not destroyed");
        }

        // The run reset restores the starting dice, including faces a pencil edited during the run.
        [Test]
        public void RestoringTheStart_UndoesEditsAddsAndReplaces()
        {
            PlayerDiceSnapshot start = _dice.Snapshot();
            Assert.IsTrue(_dice.TrySetFace(0, 0, 6));
            Assert.IsTrue(_dice.TryReplace(3, DieKind.D20));
            Assert.IsTrue(_dice.TryAdd(DieKind.D8));
            Die added = _views.Templates[5];
            Die replacement = _views.Templates[3];

            _dice.Restore(start);

            AssertViewsMatchData();
            CollectionAssert.AreEquivalent(_scene, _views.Templates, "the scene templates come back");
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5, 6 }, FacesOf(_views.Templates[0]));
            Assert.IsTrue(added == null, "a shop-made template is destroyed");
            Assert.IsTrue(replacement == null, "a shop-made template is destroyed");
        }
    }
}
