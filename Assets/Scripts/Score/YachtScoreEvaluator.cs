using System;
using System.Collections.Generic;
using DieDiceDie;
using GameLogic.Enum;

namespace DieDiceDie.Score
{
    public class YachtScoreEvaluator
    {
        readonly Func<IReadOnlyList<ICategoryScoreModifier>> _getCategoryModifiers;

        public YachtScoreEvaluator(Func<IReadOnlyList<ICategoryScoreModifier>> getCategoryModifiers)
        {
            _getCategoryModifiers = getCategoryModifiers;
        }

        public ScoreResult Evaluate(in ScoreContext context)
        {
            if (!YachtScoreRules.TryCalculate(context.Category, context.Dice, out int baseScore))
                return ScoreResult.Invalid;

            var evaluation = new ScoreEvaluation();
            evaluation.InitFromBase(baseScore, isValid: true);
            ApplyCategoryModifiers(context, ref evaluation);
            return ScoreResult.FromEvaluation(in evaluation);
        }

        void ApplyCategoryModifiers(in ScoreContext context, ref ScoreEvaluation evaluation)
        {
            IReadOnlyList<ICategoryScoreModifier> modifiers = _getCategoryModifiers?.Invoke();
            if (modifiers == null || modifiers.Count == 0)
                return;

            var sorted = new List<ICategoryScoreModifier>(modifiers);
            sorted.Sort((a, b) => a.Order.CompareTo(b.Order));

            foreach (ICategoryScoreModifier modifier in sorted)
            {
                if (!modifier.AppliesTo(context.Category, context))
                    continue;

                modifier.Apply(context.Category, ref evaluation);
            }
        }
    }
}
