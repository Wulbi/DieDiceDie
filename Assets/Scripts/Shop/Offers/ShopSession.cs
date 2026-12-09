using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DieDiceDie.Dice;
using DieDiceDie.Score;
using DieDiceDie.Stickers;
using GameLogic.Enum;

namespace DieDiceDie.Shop.Offers
{
    /// <summary>
    /// One shop use, for the log (spec 5.5). Names are language-independent: categories via
    /// <see cref="YachtScoreRules.GetLogName"/>, stickers via <see cref="StickerId.Key"/>, dice via the DieKind name.
    /// The number and face pencils draw nothing: their strip fields are empty and Picked is what they wrote.
    /// </summary>
    public sealed class ShopEvent
    {
        public ShopMachineKind Machine;
        /// <summary>Visit number = the duel just won (the game's LastDuelNumber, 1..4).</summary>
        public int Visit;
        /// <summary>0 = this machine's first use in the visit.</summary>
        public int UseIndex;
        public int Cost;
        /// <summary>The use was one of the visit's free uses (ShopFreeReprint stickers).</summary>
        public bool Free;
        /// <summary>The machine's pity counter the strip was drawn with (0 for the number and face pencils).</summary>
        public int PityBefore;
        /// <summary>Strategy weights the use saw: categories with W ≠ 1 as "Name=W" joined by ';' (empty = no change).</summary>
        public string Weights = string.Empty;
        public string[] Shown = Array.Empty<string>();
        public double[] BaseProbs = Array.Empty<double>(), FinalProbs = Array.Empty<double>();
        public double TopProbBase, TopProbFinal;
        public string[] Modules = Array.Empty<string>();
        /// <summary>The strip held a top item.</summary>
        public bool HadTop;
        /// <summary>What was taken from the strip (empty if passed over), or what a pencil wrote.</summary>
        public string Picked = string.Empty;
        /// <summary>The taken item was top for its machine (draw machines only).</summary>
        public bool PickedTop;
    }

    /// <summary>
    /// One run's shop rules, shared by the game (GameManager) and the simulator (SimShop): the gacha, special pencil and
    /// printer offer machines, the visit ledger (prices, free uses, discount), the run's strategy weights and the shop-use
    /// log (spec 5.4, 5.5). Every use charges first; a use that cannot be paid changes nothing. Applying what was taken
    /// (a die, a category, a sticker) is the caller's job: validate with <see cref="OfferStation{T}.TryPeek"/>, then
    /// <see cref="Take{T}"/>, then apply.
    /// </summary>
    public sealed class ShopSession
    {
        readonly OfferTuning _offers;
        readonly Random _random;
        readonly Dictionary<ShopMachineKind, int> _usesThisVisit = new Dictionary<ShopMachineKind, int>();
        readonly HashSet<ShopEvent> _closed = new HashSet<ShopEvent>();

        /// <param name="specialWeights">Special pencil base weights (CategoryOfferDrawer format); number categories are dropped.</param>
        /// <param name="stickerBaseWeight">Printer base weight of every sticker.</param>
        public ShopSession(OfferTuning t, StrategyTuning st, ShopPricing p, Random shopRandom,
            IReadOnlyList<CategoryOfferWeight> specialWeights, double stickerBaseWeight)
        {
            _offers = t ?? throw new ArgumentNullException(nameof(t));
            if (p == null) throw new ArgumentNullException(nameof(p));
            _random = shopRandom ?? throw new ArgumentNullException(nameof(shopRandom));
            Pricing = p;
            Weights = new StrategyWeights(st);
            Ledger = new ShopVisitLedger(p);

            var gachaWeights = ShopTuning.GachaWeights.ToDictionary(w => w.Kind, w => (double)w.Weight);
            Gacha = new OfferStation<DieKind>(ShopMachineKind.Gacha, ItemAffinity.Of, k => gachaWeights[k],
                allowRepeats: true, ShopTuning.GachaOfferCount, pencilSlot: false, k => k.ToString());
            Gacha.Pool = ShopTuning.GachaWeights.Select(w => w.Kind).ToList();

            CategoryOfferWeight[] special = PencilRules.SpecialWeights(specialWeights ?? CategoryOfferDrawer.CreateDefaultWeights());
            var specialWeight = new Dictionary<YachtPointEnum, double>();
            var specialPool = new List<YachtPointEnum>();
            foreach (CategoryOfferWeight w in special)
            {
                if (specialWeight.ContainsKey(w.category)) continue;
                specialWeight[w.category] = w.weight;
                specialPool.Add(w.category);
            }
            Special = new OfferStation<YachtPointEnum>(ShopMachineKind.SpecialPencil, ItemAffinity.OfSlot,
                c => specialWeight[c], allowRepeats: false, CategoryOfferDrawer.DefaultOfferCount, pencilSlot: true,
                YachtScoreRules.GetLogName);
            Special.Pool = specialPool;

            Printer = new OfferStation<StickerId>(ShopMachineKind.Printer, ItemAffinity.Of, _ => stickerBaseWeight,
                allowRepeats: false, StickerOfferDrawer.OfferCount, pencilSlot: false, s => s.Key);
            Printer.Pool = StickerCatalog.All;
        }

        public StrategyWeights Weights { get; }
        public ShopVisitLedger Ledger { get; }
        public ShopPricing Pricing { get; }
        public OfferTuning Offers => _offers;

        public OfferStation<DieKind> Gacha { get; }
        public OfferStation<YachtPointEnum> Special { get; }
        /// <summary>Set <see cref="OfferStation{T}.Pool"/> before each use (the pool follows the player's dice and card).</summary>
        public OfferStation<StickerId> Printer { get; }

        /// <summary>The current visit's number (the duel just won); 0 before the run's first visit.</summary>
        public int Visit { get; private set; }

        /// <summary>Every use this run, in order (charged uses appear at once; Picked fills in later).</summary>
        public List<ShopEvent> Events { get; } = new List<ShopEvent>();

        /// <summary>Raised once per use when its record is final: a pick, the next use of the machine, or the visit's end.</summary>
        public event Action<ShopEvent> EventClosed;

        public int UsesThisVisit(ShopMachineKind m) => _usesThisVisit.TryGetValue(m, out int n) ? n : 0;

        /// <summary>Opens the next visit with this many free uses per machine and discount stickers.</summary>
        public void BeginVisit(int freeUsesPerMachine, int discountStickers)
        {
            Visit++;
            _usesThisVisit.Clear();
            Ledger.BeginVisit(freeUsesPerMachine, discountStickers);
        }

        /// <summary>Closes the visit: open records are closed, strips and rejections go, pity stays.</summary>
        public void EndVisit()
        {
            CloseOpen();
            Gacha.EndVisit();
            Special.EndVisit();
            Printer.EndVisit();
        }

        public void ResetRun()
        {
            CloseOpen();
            Gacha.ResetRun();
            Special.ResetRun();
            Printer.ResetRun();
            Weights.Reset();
            Events.Clear();
            _closed.Clear();
            Visit = 0;
            _usesThisVisit.Clear();
        }

        /// <summary>Charges and draws a new strip; an unpicked previous strip counts as passed over.</summary>
        /// <returns>The new strip, or null when the use cannot be paid.</returns>
        public OfferStrip<T> Use<T>(OfferStation<T> s, ref int credits)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (!Charge(s.Kind, ref credits, out ShopEvent e)) return null;

            Close(s.LastEvent);
            // "Machine has strategy" is the drawer's own rule: some category its pool reaches is raised above 1.
            bool hasStrategy = s.Strongest(Weights).Count > 0;
            OfferStrip<T> strip = s.Machine.Use(Weights, (pity, rejections) => ShopOfferDrawer.Draw(s.Pool, s.BaseWeight,
                s.Affinity, Weights, pity, rejections, _offers, s.AllowRepeats, s.Count, _random), hasStrategy);

            s.StripPool = s.Pool;
            s.LastEvent = e;
            e.PityBefore = strip.PityAtDraw;
            e.Weights = DescribeWeights(Weights);
            e.Shown = strip.Shown.Select(s.Name).ToArray();
            e.BaseProbs = strip.BaseProbs;
            e.FinalProbs = strip.FinalProbs;
            e.TopProbBase = strip.TopProbBase;
            e.TopProbFinal = strip.TopProbFinal;
            e.Modules = strip.Modules.ToArray();
            e.HadTop = strip.HadTop;
            return strip;
        }

        /// <summary>Takes item <paramref name="index"/> of the station's unpicked strip (strategy, pity and the log follow).</summary>
        public bool Take<T>(OfferStation<T> s, int index)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            // Top is judged against the strongest categories before the pick raises them.
            IReadOnlyCollection<YachtPointEnum> strongest = s.StripStrongest(Weights);
            if (!s.Machine.TryPick(index, Weights, s.PencilSlot, strongest, out T picked)) return false;

            if (s.LastEvent != null)
            {
                s.LastEvent.Picked = s.Name(picked);
                s.LastEvent.PickedTop = strongest.Count > 0 && StrategyWeights.IsTop(s.Affinity(picked), strongest);
                Close(s.LastEvent);
            }
            return true;
        }

        /// <summary>
        /// A pencil use that draws nothing (number or face pencil): charges, raises the strategy weights by
        /// <paramref name="affinity"/> and records <paramref name="written"/>. Validate the write first.
        /// </summary>
        public bool UsePencil(ShopMachineKind m, ref int credits, CategoryAffinity affinity, bool pencilSlot, string written)
        {
            if (!Charge(m, ref credits, out ShopEvent e)) return false;

            Weights.Pick(affinity ?? CategoryAffinity.None, pencilSlot);
            e.Picked = written ?? string.Empty;
            Close(e);
            return true;
        }

        /// <summary>Index of the first top item on the machine's current strip, or -1 (none, no strip, or already picked).</summary>
        public int TopIndex(ShopMachineKind m)
        {
            switch (m)
            {
                case ShopMachineKind.Gacha: return Gacha.TopIndex(Weights);
                case ShopMachineKind.SpecialPencil: return Special.TopIndex(Weights);
                case ShopMachineKind.Printer: return Printer.TopIndex(Weights);
                default: return -1;
            }
        }

        bool Charge(ShopMachineKind m, ref int credits, out ShopEvent e)
        {
            e = null;
            bool free = Ledger.FreeUsesLeft(m) > 0;
            if (!Ledger.TryCharge(m, ref credits, out int cost)) return false;

            int used = UsesThisVisit(m);
            _usesThisVisit[m] = used + 1;
            e = new ShopEvent { Machine = m, Visit = Visit, UseIndex = used, Cost = cost, Free = free };
            e.Weights = DescribeWeights(Weights);
            Events.Add(e);
            return true;
        }

        void CloseOpen()
        {
            Close(Gacha.LastEvent);
            Close(Special.LastEvent);
            Close(Printer.LastEvent);
        }

        void Close(ShopEvent e)
        {
            if (e == null || !_closed.Add(e)) return;
            EventClosed?.Invoke(e);
        }

        static string DescribeWeights(StrategyWeights w)
        {
            var parts = new List<string>();
            foreach (YachtPointEnum c in AllCategories)
            {
                double v = w.Get(c);
                if (v != 1.0)
                    parts.Add(YachtScoreRules.GetLogName(c) + "=" + v.ToString("0.###", CultureInfo.InvariantCulture));
            }
            return string.Join(";", parts);
        }

        /// <summary>Every scoring category (NONE excluded), in enum order.</summary>
        public static readonly IReadOnlyList<YachtPointEnum> AllCategories = Enum.GetValues(typeof(YachtPointEnum))
            .Cast<YachtPointEnum>().Where(c => c != YachtPointEnum.NONE).ToArray();

        /// <summary>Log name of a machine (offers.csv): gacha, number_pencil, special_pencil, face_pencil or printer.</summary>
        public static string LogName(ShopMachineKind m)
        {
            switch (m)
            {
                case ShopMachineKind.Gacha: return "gacha";
                case ShopMachineKind.NumberPencil: return "number_pencil";
                case ShopMachineKind.SpecialPencil: return "special_pencil";
                case ShopMachineKind.FacePencil: return "face_pencil";
                default: return "printer";
            }
        }
    }

    /// <summary>One draw machine: its offer state plus the pool and drawing settings it uses.</summary>
    public sealed class OfferStation<T>
    {
        public readonly OfferMachine<T> Machine;
        public readonly Func<T, CategoryAffinity> Affinity;
        public readonly Func<T, double> BaseWeight;
        public readonly bool AllowRepeats, PencilSlot;
        public readonly int Count;
        public readonly Func<T, string> Name;
        /// <summary>The pool the next draw uses.</summary>
        public IReadOnlyList<T> Pool;
        /// <summary>The pool the current strip was drawn from (the printer's pool can change before the pick).</summary>
        internal IReadOnlyList<T> StripPool;
        internal ShopEvent LastEvent;

        public OfferStation(ShopMachineKind kind, Func<T, CategoryAffinity> affinity, Func<T, double> baseWeight,
            bool allowRepeats, int count, bool pencilSlot, Func<T, string> name)
        {
            Machine = new OfferMachine<T>(kind, affinity);
            Affinity = t => affinity(t) ?? CategoryAffinity.None;
            BaseWeight = baseWeight;
            AllowRepeats = allowRepeats;
            Count = count;
            PencilSlot = pencilSlot;
            Name = name;
        }

        public ShopMachineKind Kind => Machine.Kind;

        /// <summary>The strip on the machine (kept through the visit), or null.</summary>
        public OfferStrip<T> Current => Machine.Current;

        public bool PickedCurrent => Machine.PickedCurrent;

        /// <summary>The current strip's items while it is still unpicked; empty otherwise.</summary>
        public IReadOnlyList<T> Open => Current != null && !PickedCurrent ? Current.Shown : Array.Empty<T>();

        public IReadOnlyCollection<YachtPointEnum> Strongest(StrategyWeights w) => StrongestOver(Pool, w);

        public IReadOnlyCollection<YachtPointEnum> StripStrongest(StrategyWeights w) => StrongestOver(StripPool ?? Pool, w);

        IReadOnlyCollection<YachtPointEnum> StrongestOver(IReadOnlyList<T> pool, StrategyWeights w)
            => w.Strongest(pool.SelectMany(i => Affinity(i).Categories));

        public bool TryPeek(int index, out T item)
        {
            item = default;
            OfferStrip<T> strip = Machine.Current;
            if (strip == null || Machine.PickedCurrent || index < 0 || index >= strip.Shown.Count) return false;
            item = strip.Shown[index];
            return true;
        }

        public int TopIndex(StrategyWeights w)
        {
            OfferStrip<T> strip = Machine.Current;
            if (strip == null || Machine.PickedCurrent) return -1;
            IReadOnlyCollection<YachtPointEnum> strongest = StripStrongest(w);
            if (strongest.Count == 0) return -1;
            for (int i = 0; i < strip.Shown.Count; i++)
                if (StrategyWeights.IsTop(Affinity(strip.Shown[i]), strongest)) return i;
            return -1;
        }

        internal void EndVisit()
        {
            Machine.EndVisit();
            StripPool = null;
            LastEvent = null;
        }

        internal void ResetRun()
        {
            Machine.ResetRun();
            StripPool = null;
            LastEvent = null;
        }
    }
}
