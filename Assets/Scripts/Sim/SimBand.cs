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

        /// <summary>Initial values (designer's call; calibrated in Task 15).</summary>
        public static SimBand[] Default()
        {
            return new[]
            {
                new SimBand
                {
                    Name = "Standard", MinDuel = 1, MaxDuel = 2, SelectionWeight = 55, Rerolls = 2, Epsilon = 4.0,
                    Dice = Repeat(DieKind.D6, 5), Categories = (YachtPointEnum[])Numbers.Clone(),
                },
                new SimBand
                {
                    Name = "Tactical", MinDuel = 3, MaxDuel = 4, SelectionWeight = 30, Rerolls = 2, Epsilon = 2.0,
                    Dice = new[] { DieKind.D6, DieKind.D6, DieKind.D6, DieKind.D6, DieKind.D8 },
                    Categories = (YachtPointEnum[])Numbers.Clone(),
                },
                new SimBand
                {
                    Name = "Veteran", MinDuel = 5, MaxDuel = 5, SelectionWeight = 15, Rerolls = 2, Epsilon = 0.5,
                    Dice = Repeat(DieKind.D6, 5), Categories = (YachtPointEnum[])Numbers.Clone(),
                },
            };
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
