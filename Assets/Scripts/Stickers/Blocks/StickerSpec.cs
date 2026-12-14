using System.Collections.Generic;
using DieDiceDie.Score;
using DieDiceDie.Shop.Offers;
using GameLogic.Enum;
using UnityEngine;

namespace DieDiceDie.Stickers
{
    /// <summary>Runtime form of a sticker: its conditions, its one reward and its text/art keys.</summary>
    public sealed class StickerSpec
    {
        readonly StickerCondition[] _conditions;

        public StickerSpec(string key, IReadOnlyList<StickerCondition> conditions, StickerReward reward,
            string nameKey, string descriptionKey, Sprite sprite)
        {
            Key = key;
            _conditions = new StickerCondition[conditions?.Count ?? 0];
            for (int i = 0; i < _conditions.Length; i++)
                _conditions[i] = conditions[i];
            Reward = reward;
            NameKey = nameKey;
            DescriptionKey = descriptionKey;
            Sprite = sprite;

            Category = YachtPointEnum.NONE;
            foreach (StickerCondition c in _conditions)
            {
                if (c is CategoryIsCondition)
                {
                    Category = c.Category;
                    break;
                }
            }

            foreach (StickerCondition c in _conditions)
                if (c.DependsOnSituation)
                    UsesSituation = true;
        }

        public string Key { get; }
        public IReadOnlyList<StickerCondition> Conditions => _conditions;
        public StickerReward Reward { get; }
        public string NameKey { get; }
        public string DescriptionKey { get; }
        public Sprite Sprite { get; }

        /// <summary>The slot the first CategoryIs condition pins this sticker to; NONE when there is none.</summary>
        public YachtPointEnum Category { get; }

        public bool IsCommon => Category == YachtPointEnum.NONE;

        /// <summary>True when the result depends on rerolls left or on the last empty slot.</summary>
        public bool UsesSituation { get; }

        public bool Matches(in ScoreContext context)
        {
            foreach (StickerCondition c in _conditions)
                if (!c.IsMet(in context))
                    return false;
            return true;
        }

        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            if (string.IsNullOrEmpty(Key))
                errors.Add("Sticker key is empty.");
            if (Reward == null)
            {
                errors.Add("Sticker has no reward.");
                return errors;
            }

            if (Reward.Kind == RewardKind.Run && _conditions.Length > 0)
                errors.Add("A run reward cannot have conditions.");

            if (Reward is TotalMultReward total && (double.IsNaN(total.Factor) || double.IsInfinity(total.Factor) || total.Factor <= 0))
                errors.Add("A total multiplier needs a factor above zero.");

            if (Reward is SlotMultByFaceReward && Category != YachtPointEnum.NONE
                && !YachtScoreRules.TryGetNumberFace(Category, out _))
                errors.Add("A face-scaled multiplier only works on a number category.");

            if (Reward.Kind == RewardKind.TotalMult)
            {
                foreach (StickerCondition c in _conditions)
                {
                    if (c.Scope != ConditionScope.Scorecard)
                    {
                        errors.Add("A total multiplier only accepts scorecard conditions.");
                        break;
                    }
                }
            }

            int categoryConditions = 0;
            foreach (StickerCondition c in _conditions)
                if (c is CategoryIsCondition)
                    categoryConditions++;
            if (categoryConditions > 1)
                errors.Add("A sticker can pin at most one category.");

            return errors;
        }

        /// <summary>Description arguments: each condition's in list order, then the reward's.</summary>
        public object[] DescriptionArgs(ShopPricing pricing)
        {
            var args = new List<object>();
            foreach (StickerCondition c in _conditions)
                c.AppendArgs(args);
            Reward?.AppendArgs(args, Category, pricing);
            return args.ToArray();
        }
    }
}
