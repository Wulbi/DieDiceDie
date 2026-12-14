using System;
using System.Collections.Generic;
using System.Linq;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DieDiceDie.Tests
{
    /// <summary>
    /// Keeps the keys in Strings.xlsx and the StickerDefinition assets linked: a renamed or deleted row,
    /// a typo in a definition, or an asset left out of the database fails here instead of showing a raw key in game.
    /// </summary>
    public sealed class StickerDefinitionTests
    {
        const string NamePrefix = "sticker.name.";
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

        static StickerDatabase Database
        {
            get
            {
                StickerDatabase database = StickerDatabase.Load();
                Assert.That(database, Is.Not.Null, $"Missing Resources/{StickerDatabase.ResourcePath}.asset.");
                return database;
            }
        }

        static IEnumerable<string> TableKeys()
        {
            var json = Resources.Load<TextAsset>("Localization/Strings");
            Assert.That(json, Is.Not.Null);
            return JsonUtility.FromJson<LocalizationTable>(json.text).entries.Select(e => e.key);
        }

        [Test]
        public void DatabaseHasNoEmptySlots()
        {
            Assert.That(Database.Definitions, Is.Not.Empty);
            Assert.That(Database.Definitions, Has.None.Null);
        }

        [Test]
        public void EveryDefinitionAssetIsListedInTheDatabase()
        {
            var listed = new HashSet<StickerDefinition>(Database.Definitions);
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(StickerDefinition)))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var definition = AssetDatabase.LoadAssetAtPath<StickerDefinition>(path);
                Assert.That(listed.Contains(definition), Is.True, path + " is not in the StickerDatabase.");
            }
        }

        [Test]
        public void EveryReachableStickerHasADefinitionWithArt()
        {
            foreach (StickerId id in StickerCatalog.PoolFor(YachtScoreRules.MaxNumberFace, null))
            {
                StickerSpec spec = Database.Find(id);
                Assert.That(spec, Is.Not.Null, id.Key);
                Assert.That(spec.Sprite, Is.Not.Null, id.Key);
            }
        }

        [Test]
        public void DefinitionsDescribeDistinctValidStickers()
        {
            var keys = new HashSet<string>();
            foreach (StickerDefinition definition in Database.Definitions)
            {
                string n = definition.name;
                if (definition.NumberTemplate)
                {
                    Assert.That(definition.Key, Does.StartWith("{0}."), n + ": a template key carries the category.");
                    Assert.That(definition.ToSpec(YachtPointEnum.NUM7).Category, Is.EqualTo(YachtPointEnum.NUM7), n);
                    Assert.That(keys.Add(definition.Key), Is.True, n + " duplicates a template.");
                    continue;
                }

                StickerSpec spec = definition.ToSpec();
                Assert.That(spec.Key, Is.Not.Empty, n);
                Assert.That(keys.Add(spec.Key), Is.True, n + " duplicates another definition.");
                Assert.That(StickerId.FromKey(spec.Key).Spec, Is.Not.Null, n + " cannot be found by its key.");
            }
        }

        [Test]
        public void EveryNameKeyExistsInTheStringsTable()
        {
            foreach (StickerDefinition definition in Database.Definitions)
            {
                Assert.That(definition.NameKey, Does.StartWith(NamePrefix), definition.name);
                Assert.That(Localization.Has(definition.NameKey), Is.True,
                    $"{definition.name}: '{definition.NameKey}' is not in Strings.xlsx.");
            }
        }

        [Test]
        public void EveryStickerNameRowIsUsedByADefinition()
        {
            var used = new HashSet<string>(Database.Definitions.Select(d => d.NameKey), StringComparer.Ordinal);
            string[] unused = TableKeys().Where(k => k.StartsWith(NamePrefix, StringComparison.Ordinal) && !used.Contains(k))
                .ToArray();
            Assert.That(unused, Is.Empty, "Rows no StickerDefinition uses: " + string.Join(", ", unused));
        }

        [TestCase(Localization.Korean)]
        [TestCase(Localization.English)]
        public void EveryReachableStickerShowsAFilledName(string language)
        {
            Localization.Language = language;
            foreach (StickerId id in StickerCatalog.PoolFor(YachtScoreRules.MaxNumberFace, null))
            {
                string name = StickerText.Name(id);
                Assert.That(name, Is.Not.Empty, id.Key);
                Assert.That(name, Does.Not.StartWith(NamePrefix), id.Key + " shows its raw key.");
                Assert.That(name, Does.Not.Contain("{"), id.Key + " left a placeholder unfilled.");
            }
        }

        [Test]
        public void BasicStickersHaveDistinctNames()
        {
            string[] names = StickerCatalog.All.Select(StickerText.Name).ToArray();
            Assert.That(names, Is.Unique);
        }

        [Test]
        public void NumberTemplatesNameTheExactCategory()
        {
            Assert.That(StickerText.Name(StickerId.Flat(YachtPointEnum.NUM7)),
                Is.Not.EqualTo(StickerText.Name(StickerId.Flat(YachtPointEnum.NUM8))));
            Assert.That(StickerText.Name(StickerId.Mult(YachtPointEnum.NUM20)),
                Does.Contain(YachtScoreRules.GetDisplayName(YachtPointEnum.NUM20)));
        }

        static StickerSpec SpecOf(StickerDefinition d) =>
            d.NumberTemplate ? d.ToSpec(YachtPointEnum.NUM7) : d.ToSpec();

        [Test]
        public void EveryDefinition_HasBlocksMatchingLegacyEffect()
        {
            foreach (StickerDefinition d in Database.Definitions)
            {
                StickerSpec spec = SpecOf(d);
                if (spec.Key.StartsWith("cond.", StringComparison.Ordinal))
                    continue; // the condition stickers are checked by NewStickers_* below
                YachtPointEnum c = spec.Category;
                string n = d.name;
                switch (KindOf(spec))
                {
                    case "flat":
                        Assert.That(spec.Key, Is.EqualTo(c + ".flat"), n);
                        Assert.That(spec.Category, Is.EqualTo(c), n);
                        Assert.That(spec.Conditions.Count, Is.EqualTo(1), n);
                        Assert.That(spec.Conditions[0], Is.TypeOf<CategoryIsCondition>(), n);
                        Assert.That(spec.Reward, Is.TypeOf<SlotFlatReward>(), n);
                        Assert.That(spec.Reward.Flat, Is.EqualTo(5), n);
                        Assert.That(d.DescriptionKey, Is.EqualTo("sticker.category_flat"), n);
                        break;
                    case "mult":
                        Assert.That(spec.Key, Is.EqualTo(c + ".mult"), n);
                        Assert.That(spec.Category, Is.EqualTo(c), n);
                        Assert.That(spec.Conditions.Count, Is.EqualTo(1), n);
                        Assert.That(spec.Conditions[0], Is.TypeOf<CategoryIsCondition>(), n);
                        if (YachtScoreRules.TryGetNumberFace(c, out int face))
                        {
                            Assert.That(spec.Reward, Is.TypeOf<SlotMultByFaceReward>(), n);
                            Assert.That(spec.Reward.FactorFor(c), Is.EqualTo(1.0 + 3.0 / face), n);
                        }
                        else
                        {
                            Assert.That(spec.Reward, Is.TypeOf<SlotMultReward>(), n);
                            Assert.That(spec.Reward.FactorFor(c), Is.EqualTo(1.5), n);
                        }

                        Assert.That(d.DescriptionKey, Is.EqualTo("sticker.category_mult"), n);
                        break;
                    default:
                        AssertCommon(d, spec);
                        break;
                }
            }
        }

        /// <summary>"flat" / "mult" for the row stickers (keys ending .flat/.mult), otherwise the key.</summary>
        static string KindOf(StickerSpec spec)
        {
            if (spec.Key.EndsWith(".flat", StringComparison.Ordinal)) return "flat";
            if (spec.Key.EndsWith(".mult", StringComparison.Ordinal)) return "mult";
            return spec.Key;
        }

        static void AssertCommon(StickerDefinition d, StickerSpec spec)
        {
            string n = d.name;
            var stats = new StickerRunStats();
            Assert.That(spec.Conditions, Is.Empty, n);
            Assert.That(spec.Category, Is.EqualTo(YachtPointEnum.NONE), n);
            switch (spec.Key)
            {
                case StickerKeys.FreeReprint:
                    Assert.That(spec.Key, Is.EqualTo("common.free_reprint"));
                    Assert.That(spec.Reward, Is.TypeOf<ExtraFreeReprintsReward>());
                    spec.Reward.AddRunStats(stats);
                    Assert.That(stats.ExtraFreeReprints, Is.EqualTo(1));
                    Assert.That(d.DescriptionKey, Is.EqualTo("sticker.shop_free_reprint"));
                    break;
                case StickerKeys.CreditGain:
                    Assert.That(spec.Key, Is.EqualTo("common.credit_gain"));
                    Assert.That(spec.Reward, Is.TypeOf<CreditGainReward>());
                    spec.Reward.AddRunStats(stats);
                    Assert.That(stats.CreditGainPercent, Is.EqualTo(25));
                    Assert.That(d.DescriptionKey, Is.EqualTo("sticker.credit_gain"));
                    break;
                case StickerKeys.DiceReroll:
                    Assert.That(spec.Key, Is.EqualTo("common.dice_reroll"));
                    Assert.That(spec.Reward, Is.TypeOf<ExtraRerollsReward>());
                    spec.Reward.AddRunStats(stats);
                    Assert.That(stats.ExtraRerolls, Is.EqualTo(1));
                    Assert.That(d.DescriptionKey, Is.EqualTo("sticker.dice_reroll"));
                    break;
                case StickerKeys.AllFlat:
                    Assert.That(spec.Key, Is.EqualTo("common.all_flat"));
                    Assert.That(spec.Reward, Is.TypeOf<SlotFlatReward>());
                    Assert.That(spec.Reward.Flat, Is.EqualTo(2));
                    Assert.That(d.DescriptionKey, Is.EqualTo("sticker.all_flat"));
                    break;
                case StickerKeys.ShopDiscount:
                    Assert.That(spec.Key, Is.EqualTo("common.shop_discount"));
                    Assert.That(spec.Reward, Is.TypeOf<ShopDiscountReward>());
                    spec.Reward.AddRunStats(stats);
                    Assert.That(stats.ShopDiscounts, Is.EqualTo(1));
                    Assert.That(d.DescriptionKey, Is.EqualTo("sticker.shop_discount"));
                    break;
                default:
                    Assert.Fail(n + ": unexpected sticker " + spec.Key);
                    break;
            }
        }

        [Test]
        public void EveryDefinition_ValidatesClean()
        {
            var keys = new HashSet<string>();
            foreach (StickerDefinition d in Database.Definitions)
            {
                Assert.That(d.Conditions, Is.Not.Null, d.name);
                Assert.That(d.Conditions, Has.None.Null, d.name + " has an unassigned condition slot.");
                Assert.That(d.Reward, Is.Not.Null, d.name);
                StickerSpec spec = SpecOf(d);
                Assert.That(spec.Validate(), Is.Empty, d.name);
                Assert.That(keys.Add(spec.Key), Is.True, d.name + " repeats key " + spec.Key);
            }
        }

        [Test]
        public void TemplateToSpec_DoesNotMutateTheAsset()
        {
            StickerDefinition template = Database.Definitions.First(d => d.NumberTemplate);
            StickerSpec spec = template.ToSpec(YachtPointEnum.NUM9);
            Assert.That(spec.Category, Is.EqualTo(YachtPointEnum.NUM9));
            Assert.That(template.Conditions[0].Category, Is.EqualTo(YachtPointEnum.NONE));
        }

        [Test]
        public void DescriptionKeys_ExistInStrings()
        {
            foreach (StickerDefinition d in Database.Definitions)
                Assert.That(Localization.Has(d.DescriptionKey), Is.True,
                    $"{d.name}: '{d.DescriptionKey}' is not in Strings.xlsx.");
        }

        [TestCase("cond.rerolls_1.mult", "리롤이 1개 이상 남았을 때 기록하면 점수 ×1.2", "Record with 1+ rerolls left: score ×1.2")]
        [TestCase("cond.rerolls_2.mult", "리롤이 2개 이상 남았을 때 기록하면 점수 ×1.5", "Record with 2+ rerolls left: score ×1.5")]
        [TestCase("cond.rerolls_3.mult", "리롤이 3개 이상 남았을 때 기록하면 점수 ×2", "Record with 3+ rerolls left: score ×2")]
        [TestCase("cond.last_slot.mult", "마지막 빈칸 점수 ×2", "Last empty slot: score ×2")]
        [TestCase("cond.all_number.total", "점수표가 전부 숫자칸이면 합계 ×1.5", "All-number scorecard: total ×1.5")]
        [TestCase("cond.six_x3.flat", "점수를 낸 주사위에 6이(가) 3개 이상이면 +10", "3+ scoring 6s: +10")]
        public void NewStickers_DescribeWithTheirNumbers(string key, string ko, string en)
        {
            StickerId id = StickerId.FromKey(key);
            Assert.That(id.Spec, Is.Not.Null, key);
            Localization.Language = Localization.Korean;
            Assert.That(StickerText.Describe(id), Is.EqualTo(ko), key);
            Localization.Language = Localization.English;
            Assert.That(StickerText.Describe(id), Is.EqualTo(en), key);
        }
    }
}
