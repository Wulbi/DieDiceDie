using System.IO;
using System.Linq;
using DieDiceDie.LocalizationTools;
using NUnit.Framework;
using UnityEngine;

namespace DieDiceDie.Tests
{
    public sealed class LocalizationImporterTests
    {
        const string Workbook = "Assets/Data/Localization/Strings.xlsx";
        string _language;

        [SetUp]
        public void SetUp()
        {
            _language = Localization.Language;
            Localization.Unload();
        }

        [TearDown]
        public void TearDown()
        {
            Localization.Language = _language;
            Localization.Unload();
        }

        [Test]
        public void Read_ProjectWorkbook_BuildsValidTable()
        {
            var table = LocalizationImporter.Read(Workbook);
            Assert.DoesNotThrow(() => table.BuildIndex());
        }

        [Test]
        public void ProjectJson_MatchesWorkbook()
        {
            const string json = "Assets/Resources/Localization/Strings.json";
            Assert.IsTrue(File.Exists(json), "Strings.json was not generated.");
            var fromJson = JsonUtility.FromJson<LocalizationTable>(File.ReadAllText(json));
            var fromXlsx = LocalizationImporter.Read(Workbook);
            Assert.AreEqual(fromXlsx.entries.Length, fromJson.entries.Length);
            foreach (var pair in fromXlsx.entries.Zip(fromJson.entries, (a, b) => (a, b)))
            {
                Assert.AreEqual(pair.a.key, pair.b.key);
                Assert.AreEqual(pair.a.ko, pair.b.ko, pair.a.key);
                Assert.AreEqual(pair.a.en ?? string.Empty, pair.b.en ?? string.Empty, pair.a.key);
            }
        }

        [Test]
        public void Dialogue_AllCurrentEventsExist()
        {
            foreach (string id in new[] { "intro", "after_duel.win", "after_duel.tie", "after_shop", "run_end.loss", "run_end.clear", "opponent_scores" })
                Assert.IsTrue(Localization.Has($"dlg.{id}.1"), id);
            Assert.IsTrue(Localization.Has("dlg.intro.2"));
            foreach (string old in new[] { "duel_intro", "round_win", "round_tie", "round_loss" })
                Assert.IsFalse(Localization.Has($"dlg.{old}.1"), old);
        }
    }
}
