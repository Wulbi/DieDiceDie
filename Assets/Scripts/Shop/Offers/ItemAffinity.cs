using System.Collections.Generic;
using DieDiceDie.Dice;
using DieDiceDie.Stickers;
using GameLogic.Enum;

namespace DieDiceDie.Shop.Offers
{
    /// <summary>Affinity table of shop items (spec 5.4.1).</summary>
    public static class ItemAffinity
    {
        public static CategoryAffinity Of(StickerId sticker)
        {
            if (sticker.Effect == StickerEffect.CategoryFlat || sticker.Effect == StickerEffect.CategoryMult)
                return CategoryAffinity.Of((sticker.Category, 1));
            return CategoryAffinity.None;
        }

        public static CategoryAffinity Of(DieKind kind)
        {
            var items = new List<(YachtPointEnum, double)>();
            switch (kind)
            {
                case DieKind.D4:
                    items.Add((YachtPointEnum.FOURKIND, 1));
                    items.Add((YachtPointEnum.FULLHOUSE, 1));
                    items.Add((YachtPointEnum.YACHT, 1));
                    AddNumbers(items, 1, 4, 0.5);
                    break;
                case DieKind.D6:
                    items.Add((YachtPointEnum.SSTRAIGHT, 1));
                    items.Add((YachtPointEnum.LSTRAIGHT, 1));
                    AddNumbers(items, 1, 6, 0.5);
                    break;
                case DieKind.D20:
                    AddNumbers(items, 7, 20, 1);
                    items.Add((YachtPointEnum.CHOICE, 0.5));
                    break;
                default: // D8, D10, D12
                    items.Add((YachtPointEnum.CHOICE, 1));
                    AddNumbers(items, 7, (int)kind, 1);
                    break;
            }
            return CategoryAffinity.Of(items.ToArray());
        }

        public static CategoryAffinity OfSlot(YachtPointEnum c) => CategoryAffinity.Of((c, 1));

        public static CategoryAffinity OfFaceEdit(int oldValue, int newValue)
        {
            var items = new List<(YachtPointEnum, double)>();
            YachtPointEnum number = YachtScoreRules.NumberCategory(newValue);
            if (number != YachtPointEnum.NONE) items.Add((number, 1));
            if (newValue > oldValue)
            {
                items.Add((YachtPointEnum.CHOICE, 0.5));
                items.Add((YachtPointEnum.FOURKIND, 0.5));
            }
            return CategoryAffinity.Of(items.ToArray());
        }

        static void AddNumbers(List<(YachtPointEnum, double)> items, int from, int to, double a)
        {
            for (int n = from; n <= to; n++)
            {
                YachtPointEnum c = YachtScoreRules.NumberCategory(n);
                if (c != YachtPointEnum.NONE) items.Add((c, a));
            }
        }
    }
}
