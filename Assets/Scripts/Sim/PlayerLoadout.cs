using System.Collections.Generic;
using DieDiceDie.Dice;
using DieDiceDie.Stickers;
using GameLogic.Enum;

namespace DieDiceDie.Sim
{
    /// <summary>What the simulated player brings to a duel: dice faces, score slots, applied stickers.</summary>
    public sealed class PlayerLoadout
    {
        /// <summary>The dice: the same model the game keeps (<see cref="PlayerDiceLoadout"/>).</summary>
        public PlayerDiceLoadout Dice = new PlayerDiceLoadout();
        /// <summary>Face values per die, in order (the model's own arrays: read only).</summary>
        public IReadOnlyList<int[]> DiceFaces => Dice.FaceArrays;
        /// <summary>One category per score slot (slot index = list index).</summary>
        public List<YachtPointEnum> Categories = new List<YachtPointEnum>();
        public List<StickerId> Stickers = new List<StickerId>();
        public int BaseRerolls = 2;

        /// <summary>Rerolls per turn after the first roll: base plus one per DiceReroll sticker (same as the game).</summary>
        public int RerollLimit
        {
            get
            {
                int limit = BaseRerolls;
                foreach (StickerId id in Stickers)
                {
                    if (id.Effect == StickerEffect.DiceReroll)
                        limit++;
                }

                return limit;
            }
        }

        public PlayerLoadout Clone()
        {
            var copy = new PlayerLoadout
            {
                Categories = new List<YachtPointEnum>(Categories),
                Stickers = new List<StickerId>(Stickers),
                BaseRerolls = BaseRerolls,
                Dice = Dice.Clone(),
            };
            return copy;
        }

        /// <summary>Run start: five D6, the six number slots, no stickers.</summary>
        public static PlayerLoadout Start()
        {
            var loadout = new PlayerLoadout { Dice = PlayerDiceLoadout.Starting() };
            loadout.Categories.AddRange(new[]
            {
                YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES,
                YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES
            });
            return loadout;
        }

        /// <summary>Face values 1..n of a fresh die of this kind.</summary>
        public static int[] FacesOf(DieKind kind) => PlayerDiceLoadout.FreshFaces(kind);
    }
}
