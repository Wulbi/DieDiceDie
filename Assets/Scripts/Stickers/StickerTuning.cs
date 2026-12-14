using System;
using System.Collections.Generic;
using GameLogic.Enum;

namespace DieDiceDie.Stickers
{
    [Flags]
    public enum StickerModules { None = 0, Strategy = 1, Pity = 2, Reject = 4, All = 7 }

    [Serializable]
    public sealed class StickerTuning
    {
        public StickerModules modules = StickerModules.All;
        public int baseWeight = 10;
        public float strategyAlpha = 1f;
        public float pityStep = 0.5f;
        public float pityMax = 3f;
        public int pityGuaranteeAfter = 0;
        public float rejectFactor = 0.6f;
        public float rejectFloor = 0.2f;
        public int freeReprintsPerVisit = 1;
        public int reprintBaseCost = 4;
        public int reprintCostStep = 2;
        public int strengthPerSlot = 1;
        public int strengthPerPencilSlot = 2;

        /// <summary>Independent copy (all fields are value types).</summary>
        public StickerTuning Clone() => (StickerTuning)MemberwiseClone();

        public string ConditionName
        {
            get
            {
                if (modules == StickerModules.None) return "none";
                if (modules == StickerModules.All) return "all";
                var parts = new List<string>();
                if ((modules & StickerModules.Strategy) != 0) parts.Add("strategy");
                if ((modules & StickerModules.Pity) != 0) parts.Add("pity");
                if ((modules & StickerModules.Reject) != 0) parts.Add("reject");
                return string.Join("+", parts);
            }
        }
    }
}
