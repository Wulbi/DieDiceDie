using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using DieDiceDie;
using DieDiceDie.Decision;
using DieDiceDie.Rolls.Adjust;
using DieDiceDie.Score;
using DieDiceDie.Sim;
using DieDiceDie.Stickers;
using GameLogic.Enum;

/// <summary>
/// Text record of what the sticker system produces (scores, totals, descriptions, duels, offers).
/// The reference output lives in Data/sticker-parity.txt; the sticker rework must leave it byte-identical.
/// Everything is built from sticker KEYS, so the same builder works before and after the rework.
/// </summary>
public static class StickerParitySnapshot
{
    static readonly int[][] Hands =
    {
        new[] { 1, 1, 1, 2, 3 }, new[] { 6, 6, 6, 5, 5 }, new[] { 2, 3, 4, 5, 6 },
        new[] { 4, 4, 4, 4, 1 }, new[] { 6, 6, 6, 6, 6 }, new[] { 7, 7, 7, 1, 2 }, new[] { 1, 1, 6, 6, 6, 6 }, new[] { 20, 20, 20, 7, 7 },
    };

    static readonly string[] CommonKeys =
    {
        "common.free_reprint", "common.credit_gain", "common.dice_reroll", "common.all_flat", "common.shop_discount",
    };

    /// <summary>Resolves a sticker key. Only this body changes when the sticker id type changes.</summary>
    public static StickerId Sticker(string key)
    {
        switch (key)
        {
            case "common.free_reprint": return StickerId.Common(StickerEffect.ShopFreeReprint);
            case "common.credit_gain": return StickerId.Common(StickerEffect.CreditGain);
            case "common.dice_reroll": return StickerId.Common(StickerEffect.DiceReroll);
            case "common.all_flat": return StickerId.Common(StickerEffect.AllFlat);
            case "common.shop_discount": return StickerId.Common(StickerEffect.ShopDiscount);
        }

        int dot = key.IndexOf('.');
        var category = Enum.Parse<YachtPointEnum>(key.Substring(0, dot));
        string kind = key.Substring(dot + 1);
        if (kind == "flat") return StickerId.Flat(category);
        if (kind == "mult") return StickerId.Mult(category);
        throw new ArgumentException("Unknown sticker key: " + key);
    }

    static List<string> StickerKeys()
    {
        var keys = new List<string>();
        for (var c = YachtPointEnum.ONES; c <= YachtPointEnum.YACHT; c++)
        {
            keys.Add(c + ".flat");
            keys.Add(c + ".mult");
        }
        keys.AddRange(CommonKeys);
        foreach (YachtPointEnum c in new[] { YachtScoreRules.NumberCategory(7), YachtScoreRules.NumberCategory(20) })
        {
            keys.Add(c + ".flat");
            keys.Add(c + ".mult");
        }
        return keys;
    }

    static List<YachtPointEnum> ScoreCategories()
    {
        var list = new List<YachtPointEnum>();
        for (var c = YachtPointEnum.ONES; c <= YachtPointEnum.YACHT; c++) list.Add(c);
        list.Add(YachtScoreRules.NumberCategory(7));
        list.Add(YachtScoreRules.NumberCategory(20));
        return list;
    }

    static string F(double v) => v.ToString("R", CultureInfo.InvariantCulture);

    public static string Build()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        string previousLanguage = Localization.Language;
        Localization.Language = Localization.Korean; // descriptions are recorded in Korean whatever the editor uses
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            var sb = new StringBuilder();
            List<string> keys = StickerKeys();

            sb.Append("catalog:");
            foreach (StickerId id in StickerCatalog.All) sb.Append(' ').Append(id.Key);
            sb.Append('\n');

            List<YachtPointEnum> categories = ScoreCategories();
            var tuning = new StickerTuning();
            foreach (string key in keys)
            {
                StickerId id = Sticker(key);
                var modifiers = StickerModifiers.Build(new[] { id }, null);
                var evaluator = new YachtScoreEvaluator(() => modifiers);
                foreach (int[] hand in Hands)
                {
                    sb.Append("score ").Append(key).Append(" [").Append(string.Join(",", hand)).Append("]:");
                    foreach (YachtPointEnum c in categories)
                    {
                        ScoreResult r = evaluator.Evaluate(new ScoreContext(c, hand));
                        sb.Append(' ').Append(c).Append('=').Append(r.IsValid ? r.CategoryScore.ToString(CultureInfo.InvariantCulture) : "x");
                    }
                    sb.Append('\n');
                }

                StickerTotals t = StickerTotals.Of(new[] { id }, null);
                sb.Append("totals ").Append(key)
                    .Append(" rerolls=").Append(t.ExtraRerolls)
                    .Append(" credit=").Append(t.CreditGainPercent)
                    .Append(" reprints=").Append(t.ExtraFreeReprints)
                    .Append(" discounts=").Append(t.ShopDiscounts)
                    .Append(" text=").Append(StickerText.Describe(id, tuning).Replace("\r", "").Replace("\n", "\\n"))
                    .Append('\n');
            }

            for (int seed = 1; seed <= 5; seed++)
            {
                DuelRecord r = DuelSimulator.Play(DuelSetup(seed));
                sb.Append("duel seed=").Append(seed)
                    .Append(" player=").Append(r.PlayerTotal)
                    .Append(" null=").Append(r.NullTotal)
                    .Append(" outcome=").Append(r.Outcome)
                    .Append('\n');
            }

            StrategyProfile profile = StickerTestProfiles.PencilTwoSlots();
            for (int seed = 1; seed <= 10; seed++)
            {
                StickerPrint p = StickerOfferDrawer.Draw(profile, 0, null, new StickerTuning(), new Random(seed));
                sb.Append("offer seed=").Append(seed).Append(" shown=");
                for (int i = 0; i < p.Shown.Count; i++) sb.Append(i > 0 ? "," : "").Append(p.Shown[i].Key);
                sb.Append(" topFinal=").Append(F(p.TopProbFinal)).Append('\n');
            }

            return sb.ToString();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
            Localization.Language = previousLanguage;
        }
    }

    // Copy of DuelSimulatorTests.Setup with the default settings.
    static DuelSetup DuelSetup(int seed)
    {
        var dda = new DdaTuning();
        var player = PlayerLoadout.Start();
        foreach (string key in new[] { "ONES.mult", "SIXES.flat", "common.all_flat", "common.dice_reroll", "common.credit_gain" })
            player.Stickers.Add(Sticker(key));
        return new DuelSetup
        {
            Player = player,
            Band = SimBands.Default()[0],
            Condition = RollConditions.Create("none", dda),
            Dda = dda,
            Bot = new EvBot(),
            Duel = 1,
            PlayerRolls = new Random(seed * 3 + 1),
            NullRolls = new Random(seed * 3 + 2),
            Profile = new Random(seed * 3 + 3),
        };
    }
}
