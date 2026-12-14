using System;
using System.Collections.Generic;
using DieDiceDie.Score;
using GameLogic.Enum;
using UnityEngine;

namespace DieDiceDie.Stickers
{
    public enum ConditionScope { Slot, Scorecard }

    public enum CategoryClass { Number, Combination }

    /// <summary>One requirement of a sticker. Blocks are plain serializable classes held by [SerializeReference].</summary>
    [Serializable]
    public abstract class StickerCondition
    {
        public abstract ConditionScope Scope { get; }

        public abstract bool IsMet(in ScoreContext context);

        /// <summary>True when the result depends on rerolls left or on the last empty slot.</summary>
        public virtual bool DependsOnSituation => false;

        /// <summary>The slot category this condition pins the sticker to; NONE when it does not.</summary>
        public virtual YachtPointEnum Category => YachtPointEnum.NONE;

        /// <summary>Appends the format arguments this condition adds to the sticker description.</summary>
        public virtual void AppendArgs(List<object> args)
        {
        }
    }

    [Serializable]
    public sealed class CategoryIsCondition : StickerCondition
    {
        [SerializeField] YachtPointEnum category;

        public CategoryIsCondition()
        {
        }

        public CategoryIsCondition(YachtPointEnum category)
        {
            this.category = category;
        }

        public override ConditionScope Scope => ConditionScope.Slot;
        public override YachtPointEnum Category => category;
        public override bool IsMet(in ScoreContext context) => context.Category == category;
        public override void AppendArgs(List<object> args) => args.Add(YachtScoreRules.GetDisplayName(category));
    }

    [Serializable]
    public sealed class CategoryClassCondition : StickerCondition
    {
        [SerializeField] CategoryClass value;

        public CategoryClassCondition()
        {
        }

        public CategoryClassCondition(CategoryClass value)
        {
            this.value = value;
        }

        public override ConditionScope Scope => ConditionScope.Slot;

        public override bool IsMet(in ScoreContext context)
        {
            if (context.Category == YachtPointEnum.NONE)
                return false;
            bool isNumber = YachtScoreRules.TryGetNumberFace(context.Category, out _);
            return value == CategoryClass.Number ? isNumber : !isNumber;
        }
    }

    [Serializable]
    public sealed class FaceCountAtLeastCondition : StickerCondition
    {
        [SerializeField] int face;
        [SerializeField] int count;

        public FaceCountAtLeastCondition()
        {
        }

        public FaceCountAtLeastCondition(int face, int count)
        {
            this.face = face;
            this.count = count;
        }

        public override ConditionScope Scope => ConditionScope.Slot;

        public override bool IsMet(in ScoreContext context)
        {
            if (context.Dice == null)
                return false;
            int found = 0;
            foreach (int d in YachtScoreRules.ScoringDice(context.Category, context.Dice))
                if (d == face)
                    found++;
            return found >= count;
        }

        public override void AppendArgs(List<object> args)
        {
            args.Add(face);
            args.Add(count);
        }
    }

    [Serializable]
    public sealed class RerollsRemainingAtLeastCondition : StickerCondition
    {
        [SerializeField] int count;

        public RerollsRemainingAtLeastCondition()
        {
        }

        public RerollsRemainingAtLeastCondition(int count)
        {
            this.count = count;
        }

        public override ConditionScope Scope => ConditionScope.Slot;
        public override bool DependsOnSituation => true;
        public override bool IsMet(in ScoreContext context) => context.RerollsRemaining >= count;
        public override void AppendArgs(List<object> args) => args.Add(count);
    }

    [Serializable]
    public sealed class LastEmptySlotCondition : StickerCondition
    {
        public override ConditionScope Scope => ConditionScope.Slot;
        public override bool DependsOnSituation => true;
        public override bool IsMet(in ScoreContext context) => context.IsLastEmptySlot;
    }

    [Serializable]
    public sealed class ScorecardAllNumberCondition : StickerCondition
    {
        public override ConditionScope Scope => ConditionScope.Scorecard;

        public override bool IsMet(in ScoreContext context)
        {
            IReadOnlyList<YachtPointEnum> card = context.Scorecard;
            if (card == null || card.Count == 0)
                return false;
            foreach (YachtPointEnum c in card)
                if (!YachtScoreRules.TryGetNumberFace(c, out _))
                    return false;
            return true;
        }
    }
}
