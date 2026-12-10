using System;
using DieDiceDie.Dice;
using GameLogic.Enum;

namespace DieDiceDie.Sim
{
    /// <summary>Null's strength for a range of duels (simulator stand-in for a GameMasterScoreProfile band).</summary>
    public sealed class SimBand
    {
        public string Name;
        public int MinDuel, MaxDuel, SelectionWeight, Rerolls;
        /// <summary>Base tolerance ε_band of Null's plausible slack, in expected points.</summary>
        public double Epsilon;
        public DieKind[] Dice;
        public YachtPointEnum[] Categories;
    }

    public static class SimBands
    {
        static readonly YachtPointEnum[] Numbers =
        {
            YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES,
            YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES
        };

        /// <summary>
        /// Calibrated in Task 15 (docs/thesis/data/README.md, "밴드"): with roll condition none, the EV bot and the
        /// StrategyFollow shop policy, the first duel of each band's range lands on the spec §11 target (duel 1 ≈ 75 %,
        /// duel 3 ≈ 65 %, duel 5 ≈ 55 %). Duels 2 and 4 stay well above target: the player grows a lot in the shop
        /// between two duels of the same band, and one band cannot match both (the user chose to revisit this with
        /// one band per duel later). Later bands keep up with the player's
        /// growth through bigger dice with the matching number slots (spec §11-1 allows dice and number slot changes).
        /// </summary>
        public static SimBand[] Default()
        {
            return new[]
            {
                new SimBand
                {
                    Name = "Standard", MinDuel = 1, MaxDuel = 2, SelectionWeight = 55, Rerolls = 2, Epsilon = 4.0,
                    Dice = new[] { DieKind.D6, DieKind.D6, DieKind.D6, DieKind.D6, DieKind.D4 },
                    Categories = (YachtPointEnum[])Numbers.Clone(),
                },
                new SimBand
                {
                    Name = "Tactical", MinDuel = 3, MaxDuel = 4, SelectionWeight = 30, Rerolls = 2, Epsilon = 0.0,
                    Dice = Repeat(DieKind.D12, 5), Categories = NumbersFrom(7),
                },
                new SimBand
                {
                    Name = "Veteran", MinDuel = 5, MaxDuel = 5, SelectionWeight = 15, Rerolls = 5, Epsilon = 0.0,
                    Dice = Repeat(DieKind.D20, 6), Categories = NumbersFrom(15),
                },
            };
        }

        /// <summary>The six number slots first .. first + 5.</summary>
        static YachtPointEnum[] NumbersFrom(int first)
        {
            var categories = new YachtPointEnum[6];
            for (int i = 0; i < categories.Length; i++)
                categories[i] = YachtScoreRules.NumberCategory(first + i);
            return categories;
        }

        /// <summary>
        /// Weighted pick among bands whose duel range holds <paramref name="duel"/>; same draw as
        /// GameMasterScoreProfile.TrySelectBand (one NextDouble, ticket walk in array order).
        /// </summary>
        public static SimBand Pick(SimBand[] bands, int duel, Random r)
        {
            if (bands == null)
                throw new ArgumentNullException(nameof(bands));
            if (r == null)
                throw new ArgumentNullException(nameof(r));

            double totalWeight = 0;
            foreach (SimBand band in bands)
            {
                if (Eligible(band, duel))
                    totalWeight += band.SelectionWeight;
            }

            if (totalWeight <= 0)
                throw new InvalidOperationException($"No band covers duel {duel}.");

            double ticket = r.NextDouble() * totalWeight;
            SimBand last = null;
            foreach (SimBand band in bands)
            {
                if (!Eligible(band, duel))
                    continue;
                last = band;
                ticket -= band.SelectionWeight;
                if (ticket < 0)
                    return band;
            }

            return last;
        }

        static bool Eligible(SimBand band, int duel) =>
            band != null && band.SelectionWeight > 0 && duel >= band.MinDuel && duel <= band.MaxDuel;

        static DieKind[] Repeat(DieKind kind, int count)
        {
            var dice = new DieKind[count];
            for (int i = 0; i < count; i++)
                dice[i] = kind;
            return dice;
        }
    }
}
