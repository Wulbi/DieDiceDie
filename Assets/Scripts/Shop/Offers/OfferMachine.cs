using System;
using System.Collections.Generic;
using System.Linq;
using GameLogic.Enum;

namespace DieDiceDie.Shop.Offers
{
    /// <summary>
    /// Offer state of one shop machine (gacha, special pencil, printer): the current strip, whether it was picked,
    /// this visit's rejections and the run's pity counter. Pays nothing itself: charge the ShopVisitLedger first.
    /// </summary>
    public sealed class OfferMachine<T>
    {
        readonly Func<T, CategoryAffinity> _affinity;
        readonly Dictionary<T, int> _rejections = new Dictionary<T, int>();

        public OfferMachine(ShopMachineKind kind, Func<T, CategoryAffinity> affinity)
        {
            Kind = kind;
            _affinity = affinity ?? throw new ArgumentNullException(nameof(affinity));
        }

        public ShopMachineKind Kind { get; }

        /// <summary>The strip on the machine; kept until the next Use, so reopening the machine shows it again.</summary>
        public OfferStrip<T> Current { get; private set; }

        public bool PickedCurrent { get; private set; }

        /// <summary>Strips in a row without a top item (only counted while the machine has a strategy).</summary>
        public int Pity { get; private set; }

        /// <summary>Times the item was passed over this visit.</summary>
        public int Rejections(T item) => item != null && _rejections.TryGetValue(item, out int n) ? n : 0;

        /// <summary>
        /// Draws a new strip. Call only after the ledger charged this use. An unpicked previous strip counts as passed over:
        /// each item shown gets one rejection and the strategy weights see a reroll-away.
        /// </summary>
        /// <param name="draw">Draws with (pity, rejections), e.g. a lambda over ShopOfferDrawer.Draw.</param>
        /// <param name="machineHasStrategy">The strategy reaches a category in this machine's pool.</param>
        public OfferStrip<T> Use(StrategyWeights weights, Func<int, Func<T, int>, OfferStrip<T>> draw, bool machineHasStrategy)
        {
            if (draw == null) throw new ArgumentNullException(nameof(draw));

            if (Current != null && !PickedCurrent)
            {
                List<T> passed = Current.Shown.Distinct().ToList();
                foreach (T item in passed)
                    if (item != null) _rejections[item] = Rejections(item) + 1;
                weights?.RerollAway(passed.Select(Affinity));
            }

            Current = draw(Pity, Rejections) ?? throw new InvalidOperationException("draw returned no strip");
            PickedCurrent = false;
            if (machineHasStrategy && !Current.HadTop) Pity++;
            return Current;
        }

        /// <param name="strongest">Strongest categories reachable by this machine, before the pick raises them.</param>
        public bool TryPick(int index, StrategyWeights weights, bool pencilSlot, IReadOnlyCollection<YachtPointEnum> strongest,
            out T picked)
        {
            picked = default;
            if (Current == null || PickedCurrent || index < 0 || index >= Current.Shown.Count) return false;

            picked = Current.Shown[index];
            CategoryAffinity a = Affinity(picked);
            if (strongest != null && StrategyWeights.IsTop(a, strongest)) Pity = 0;
            weights?.Pick(a, pencilSlot);
            PickedCurrent = true;
            return true;
        }

        /// <summary>Clears the strip and this visit's rejections; pity carries over to the next visit.</summary>
        public void EndVisit()
        {
            Current = null;
            PickedCurrent = false;
            _rejections.Clear();
        }

        public void ResetRun()
        {
            EndVisit();
            Pity = 0;
        }

        /// <summary>Starts the pity counter at a given value (Monte Carlo curves). Clamped to 0 or more.</summary>
        internal void SetPity(int pity) => Pity = Math.Max(0, pity);

        CategoryAffinity Affinity(T item) => _affinity(item) ?? CategoryAffinity.None;
    }
}
