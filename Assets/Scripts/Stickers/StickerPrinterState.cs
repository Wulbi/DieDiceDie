using System;
using System.Collections.Generic;

namespace DieDiceDie.Stickers
{
    /// <summary>What happened to one printed strip: reported once per print when it is resolved.</summary>
    public readonly struct StickerPrintOutcome
    {
        public StickerPrint Print { get; }

        /// <summary>0 = first print of the visit.</summary>
        public int VisitPrintIndex { get; }
        public bool Paid { get; }
        public int Cost { get; }

        /// <summary>Pity counter at the moment this print was made.</summary>
        public int PityBefore { get; }

        /// <summary>Index of the picked card, or -1 when the strip was not picked.</summary>
        public int PickedIndex { get; }

        /// <summary>Tier of the picked sticker. Meaningless (Off) when PickedIndex is -1.</summary>
        public StickerTier PickedTier { get; }

        public StickerPrintOutcome(StickerPrint print, int visitPrintIndex, bool paid, int cost,
            int pityBefore, int pickedIndex, StickerTier pickedTier)
        {
            Print = print;
            VisitPrintIndex = visitPrintIndex;
            Paid = paid;
            Cost = cost;
            PityBefore = pityBefore;
            PickedIndex = pickedIndex;
            PickedTier = pickedTier;
        }
    }

    /// <summary>
    /// Per-visit sticker printer: first print, free/paid reprints, pity counter, per-visit rejections, picking.
    /// Never touches credits; the caller deducts the cost returned by TryReprint.
    /// </summary>
    public sealed class StickerPrinterState
    {
        readonly StickerTuning _t;
        readonly Dictionary<StickerId, int> _rejections = new Dictionary<StickerId, int>();
        StickerPrint _current;
        int _printIndex;
        bool _currentPaid;
        int _currentCost;
        int _freeLeft;

        public StickerPrinterState(StickerTuning t)
        {
            _t = t ?? throw new ArgumentNullException(nameof(t));
        }

        public int PityCount { get; private set; }
        public bool VisitOpen { get; private set; }
        public bool HasStrip => _current != null;
        public bool Picked { get; private set; }
        public IReadOnlyList<StickerId> Strip => _current != null ? _current.Shown : Array.Empty<StickerId>();
        public int FreeReprintsLeft => _freeLeft;
        public int PaidReprintsThisVisit { get; private set; }

        /// <summary>Cost of the next reprint (0 while free reprints remain). Only meaningful while VisitOpen.</summary>
        public int NextReprintCost => _freeLeft > 0 ? 0 : _t.reprintBaseCost + _t.reprintCostStep * PaidReprintsThisVisit;

        /// <summary>Raised once per print when resolved. Subscribers must not throw: TryReprint raises it before mutating state, so an exception would leave the reprint half-applied.</summary>
        public event Action<StickerPrintOutcome> PrintResolved;

        public bool CanReprint(int credits) => CanReprintNow() && NextReprintCost <= credits;

        bool CanReprintNow() => VisitOpen && HasStrip && !Picked;

        internal int RejectionCount(StickerId id) => _rejections.TryGetValue(id, out int n) ? n : 0;

        /// <summary>Starts the pity counter at a given value (Monte Carlo curves). Clamped to 0 or more.</summary>
        internal void SetPity(int pity) => PityCount = Math.Max(0, pity);

        internal void SetStripForTest(StickerPrint print)
        {
            _current = print;
            Picked = false;
            if (_printIndex < 0) _printIndex = 0;
            _currentPaid = false;
            _currentCost = 0;
        }

        public void BeginVisit(int extraFreeReprints)
        {
            if (VisitOpen) EndVisit();
            VisitOpen = true;
            _freeLeft = Math.Max(0, _t.freeReprintsPerVisit + extraFreeReprints);
            PaidReprintsThisVisit = 0;
            _printIndex = -1;
        }

        public bool EnsureFirstPrint(StrategyProfile p, Random r, IReadOnlyList<StickerId> pool = null)
        {
            if (!VisitOpen || HasStrip) return false;
            Print(p, r, false, 0, pool);
            return true;
        }

        public bool TryReprint(StrategyProfile p, int credits, Random r, out int cost,
            IReadOnlyList<StickerId> pool = null)
        {
            cost = 0;
            if (!CanReprintNow()) return false;
            int c = NextReprintCost;
            if (c > credits) return false;

            Resolve(-1);
            foreach (var id in _current.Shown)
                _rejections[id] = RejectionCount(id) + 1;
            if (_current.Profile.HasStrategy) PityCount++;

            bool paid = _freeLeft <= 0;
            if (paid) PaidReprintsThisVisit++;
            else _freeLeft--;

            Print(p, r, paid, c, pool);
            cost = c;
            return true;
        }

        public bool TryPick(int index, out StickerId picked)
        {
            picked = default;
            if (!VisitOpen || !HasStrip || Picked) return false;
            if (index < 0 || index >= _current.Shown.Count) return false;

            picked = _current.Shown[index];
            var tier = _current.Profile.TierOf(picked);
            if (tier == StickerTier.Top) PityCount = 0;
            Picked = true;
            Resolve(index);
            return true;
        }

        public void EndVisit()
        {
            if (!VisitOpen) return;
            if (HasStrip && !Picked) Resolve(-1);
            _current = null;
            Picked = false;
            _rejections.Clear();
            _freeLeft = 0;
            PaidReprintsThisVisit = 0;
            VisitOpen = false;
        }

        public void ResetRun()
        {
            if (VisitOpen) EndVisit();
            PityCount = 0;
        }

        void Print(StrategyProfile p, Random r, bool paid, int cost, IReadOnlyList<StickerId> pool)
        {
            _current = StickerOfferDrawer.Draw(p, PityCount, _rejections, _t, r, pool);
            Picked = false;
            _printIndex++;
            _currentPaid = paid;
            _currentCost = cost;
        }

        void Resolve(int pickedIndex)
        {
            var tier = pickedIndex >= 0 ? _current.Profile.TierOf(_current.Shown[pickedIndex]) : StickerTier.Off;
            PrintResolved?.Invoke(new StickerPrintOutcome(_current, _printIndex, _currentPaid, _currentCost,
                _current.PityAtPrint, pickedIndex, tier));
        }
    }
}
