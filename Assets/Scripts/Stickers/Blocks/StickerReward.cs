using System;
using System.Collections.Generic;
using System.Globalization;
using DieDiceDie.Shop.Offers;
using GameLogic.Enum;
using UnityEngine;

namespace DieDiceDie.Stickers
{
    public enum RewardKind { SlotFlat, SlotMult, TotalMult, Run }

    /// <summary>What run-wide stickers add up to; <c>StickerTotals</c> exposes it.</summary>
    public sealed class StickerRunStats
    {
        public int ExtraRerolls;
        public int CreditGainPercent;
        public int ExtraFreeReprints;
        public int ShopDiscounts;
    }

    /// <summary>What a sticker gives when its conditions are met. Plain serializable class held by [SerializeReference].</summary>
    [Serializable]
    public abstract class StickerReward
    {
        public abstract RewardKind Kind { get; }

        public virtual int Flat => 0;

        public virtual double FactorFor(YachtPointEnum category) => 1.0;

        public virtual void AddRunStats(StickerRunStats stats)
        {
        }

        public virtual void AppendArgs(List<object> args, YachtPointEnum category, ShopPricing pricing)
        {
        }

        protected static string Format(double factor) => factor.ToString("0.##", CultureInfo.InvariantCulture);
    }

    [Serializable]
    public sealed class SlotFlatReward : StickerReward
    {
        [SerializeField] int amount;

        public SlotFlatReward()
        {
        }

        public SlotFlatReward(int amount)
        {
            this.amount = amount;
        }

        public override RewardKind Kind => RewardKind.SlotFlat;
        public override int Flat => amount;
        public override void AppendArgs(List<object> args, YachtPointEnum category, ShopPricing pricing) => args.Add(amount);
    }

    [Serializable]
    public sealed class SlotMultReward : StickerReward
    {
        [SerializeField] double factor = 1.0;

        public SlotMultReward()
        {
        }

        public SlotMultReward(double factor)
        {
            this.factor = factor;
        }

        public override RewardKind Kind => RewardKind.SlotMult;
        public override double FactorFor(YachtPointEnum category) => factor;
        public override void AppendArgs(List<object> args, YachtPointEnum category, ShopPricing pricing) => args.Add(Format(factor));
    }

    /// <summary>Number slots only: factor 1 + k / face, so small faces gain the most.</summary>
    [Serializable]
    public sealed class SlotMultByFaceReward : StickerReward
    {
        [SerializeField] double k;

        public SlotMultByFaceReward()
        {
        }

        public SlotMultByFaceReward(double k)
        {
            this.k = k;
        }

        public double K => k;
        public override RewardKind Kind => RewardKind.SlotMult;

        public override double FactorFor(YachtPointEnum category) =>
            YachtScoreRules.TryGetNumberFace(category, out int face) ? 1.0 + k / face : 1.0;

        public override void AppendArgs(List<object> args, YachtPointEnum category, ShopPricing pricing) =>
            args.Add(Format(FactorFor(category)));
    }

    [Serializable]
    public sealed class TotalMultReward : StickerReward
    {
        [SerializeField] double factor = 1.0;

        public TotalMultReward()
        {
        }

        public TotalMultReward(double factor)
        {
            this.factor = factor;
        }

        public double Factor => factor;
        public override RewardKind Kind => RewardKind.TotalMult;
        public override double FactorFor(YachtPointEnum category) => factor;
        public override void AppendArgs(List<object> args, YachtPointEnum category, ShopPricing pricing) => args.Add(Format(factor));
    }

    [Serializable]
    public sealed class ExtraRerollsReward : StickerReward
    {
        [SerializeField] int count;

        public ExtraRerollsReward()
        {
        }

        public ExtraRerollsReward(int count)
        {
            this.count = count;
        }

        public override RewardKind Kind => RewardKind.Run;
        public override void AddRunStats(StickerRunStats stats) => stats.ExtraRerolls += count;
        public override void AppendArgs(List<object> args, YachtPointEnum category, ShopPricing pricing) => args.Add(count);
    }

    [Serializable]
    public sealed class CreditGainReward : StickerReward
    {
        [SerializeField] int percent;

        public CreditGainReward()
        {
        }

        public CreditGainReward(int percent)
        {
            this.percent = percent;
        }

        public override RewardKind Kind => RewardKind.Run;
        public override void AddRunStats(StickerRunStats stats) => stats.CreditGainPercent += percent;
        public override void AppendArgs(List<object> args, YachtPointEnum category, ShopPricing pricing) => args.Add(percent);
    }

    [Serializable]
    public sealed class ExtraFreeReprintsReward : StickerReward
    {
        [SerializeField] int count;

        public ExtraFreeReprintsReward()
        {
        }

        public ExtraFreeReprintsReward(int count)
        {
            this.count = count;
        }

        public override RewardKind Kind => RewardKind.Run;
        public override void AddRunStats(StickerRunStats stats) => stats.ExtraFreeReprints += count;
        public override void AppendArgs(List<object> args, YachtPointEnum category, ShopPricing pricing) => args.Add(count);
    }

    [Serializable]
    public sealed class ShopDiscountReward : StickerReward
    {
        public override RewardKind Kind => RewardKind.Run;
        public override void AddRunStats(StickerRunStats stats) => stats.ShopDiscounts++;

        public override void AppendArgs(List<object> args, YachtPointEnum category, ShopPricing pricing) =>
            args.Add((pricing ?? new ShopPricing()).discountPercentPerSticker);
    }
}
