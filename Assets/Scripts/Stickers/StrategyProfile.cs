using System;
using System.Collections.Generic;
using System.Text;
using GameLogic.Enum;

namespace DieDiceDie.Stickers
{
    public enum StickerTier { Top, Weaker, Off, Common }

    /// <summary>Reads the player's strategy (category strengths) from their scorecard.</summary>
    public sealed class StrategyProfile
    {
        static readonly int CategoryCount = Enum.GetValues(typeof(YachtPointEnum)).Length;

        readonly int[] _strength = new int[CategoryCount];

        public int MaxStrength { get; private set; }
        public bool HasStrategy { get; private set; }

        StrategyProfile() { }

        public static StrategyProfile Evaluate(
            IReadOnlyList<YachtPointEnum> current, IReadOnlyList<YachtPointEnum> original, StickerTuning t)
        {
            var p = new StrategyProfile();
            for (int i = 0; i < current.Count; i++)
            {
                var c = current[i];
                if (c == YachtPointEnum.NONE) continue;
                bool pencil = i >= original.Count || current[i] != original[i];
                p._strength[(int)c] += pencil ? t.strengthPerPencilSlot : t.strengthPerSlot;
            }

            int min = int.MaxValue;
            int max = 0;
            for (int c = 0; c < CategoryCount; c++)
            {
                if ((YachtPointEnum)c == YachtPointEnum.NONE) continue;
                int s = p._strength[c];
                if (s <= 0) continue;
                if (s > max) max = s;
                if (s < min) min = s;
            }
            p.MaxStrength = max;
            p.HasStrategy = max > 0 && min != max;
            return p;
        }

        public int Strength(YachtPointEnum c) => _strength[(int)c];

        public StickerTier TierOf(StickerId id)
        {
            if (id.IsCommon) return StickerTier.Common;
            if (!HasStrategy) return StickerTier.Off;
            int s = Strength(id.Category);
            if (s <= 0) return StickerTier.Off;
            return s == MaxStrength ? StickerTier.Top : StickerTier.Weaker;
        }

        public string Describe()
        {
            if (!HasStrategy) return "none";
            var sb = new StringBuilder();
            for (int s = MaxStrength; s > 0; s--)
            {
                for (int c = 0; c < CategoryCount; c++)
                {
                    if ((YachtPointEnum)c == YachtPointEnum.NONE || _strength[c] != s) continue;
                    if (sb.Length > 0) sb.Append(';');
                    sb.Append((YachtPointEnum)c).Append(':').Append(s);
                }
            }
            return sb.ToString();
        }
    }
}
