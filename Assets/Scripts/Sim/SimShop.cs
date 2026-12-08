using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DieDiceDie.Dice;
using DieDiceDie.Score;
using DieDiceDie.Shop;
using DieDiceDie.Shop.Offers;
using DieDiceDie.Stickers;
using GameLogic.Enum;

namespace DieDiceDie.Sim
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
    /// One run's shop for the simulator: the gacha, special pencil and printer offer machines, the visit ledger,
    /// the run's strategy weights and the five shop actions (spec 5.4). Uses the game's offer code
    /// (<see cref="OfferMachine{T}"/>, <see cref="ShopOfferDrawer"/>, <see cref="ShopVisitLedger"/>) and its
    /// shop rules (<see cref="PlayerDiceRules"/>, <see cref="PencilRules"/>). Every Use charges first; a use that
    /// cannot be paid changes nothing.
    /// </summary>
    public sealed class SimShop
    {
        readonly OfferTuning _offers;
        readonly Random _random;
        readonly Station<DieKind> _gacha;
        readonly Station<YachtPointEnum> _special;
        readonly Station<StickerId> _printer;
        readonly Dictionary<ShopMachineKind, int> _usesThisVisit = new Dictionary<ShopMachineKind, int>();

        public SimShop(OfferTuning t, StrategyTuning st, ShopPricing p, Random shopRandom)
        {
            _offers = t ?? throw new ArgumentNullException(nameof(t));
            if (p == null) throw new ArgumentNullException(nameof(p));
            _random = shopRandom ?? throw new ArgumentNullException(nameof(shopRandom));
            Weights = new StrategyWeights(st);
            Ledger = new ShopVisitLedger(p);

            var gachaWeights = ShopTuning.GachaWeights.ToDictionary(w => w.Kind, w => (double)w.Weight);
            _gacha = new Station<DieKind>(ShopMachineKind.Gacha, ItemAffinity.Of, k => gachaWeights[k],
                allowRepeats: true, ShopTuning.GachaOfferCount, pencilSlot: false, k => k.ToString());
            _gacha.Pool = ShopTuning.GachaWeights.Select(w => w.Kind).ToList();

            CategoryOfferWeight[] special = PencilRules.SpecialWeights(CategoryOfferDrawer.CreateDefaultWeights());
            var specialWeights = special.ToDictionary(w => w.category, w => (double)w.weight);
            _special = new Station<YachtPointEnum>(ShopMachineKind.SpecialPencil, ItemAffinity.OfSlot,
                c => specialWeights[c], allowRepeats: false, CategoryOfferDrawer.DefaultOfferCount, pencilSlot: true,
                YachtScoreRules.GetLogName);
            _special.Pool = special.Select(w => w.category).ToList();

            double stickerWeight = new StickerTuning().baseWeight;
            _printer = new Station<StickerId>(ShopMachineKind.Printer, ItemAffinity.Of, _ => stickerWeight,
                allowRepeats: false, StickerOfferDrawer.OfferCount, pencilSlot: false, s => s.Key);
            _printer.Pool = StickerCatalog.All;
        }

        public StrategyWeights Weights { get; }
        public ShopVisitLedger Ledger { get; }

        /// <summary>The current visit's number (the duel just won); 0 before the run's first visit.</summary>
        public int Visit { get; private set; }

        public List<ShopEvent> Events { get; } = new List<ShopEvent>();

        /// <summary>Opens the next visit: ledger free uses / discount from the loadout's stickers.</summary>
        public void BeginVisit(PlayerLoadout l)
        {
            if (l == null) throw new ArgumentNullException(nameof(l));
            Visit++;
            _usesThisVisit.Clear();
            Ledger.BeginVisit(Count(l, StickerEffect.ShopFreeReprint), Count(l, StickerEffect.ShopDiscount));
        }

        /// <summary>Closes the visit: strips and rejections go, pity stays.</summary>
        public void EndVisit()
        {
            _gacha.EndVisit();
            _special.EndVisit();
            _printer.EndVisit();
        }

        public void ResetRun()
        {
            _gacha.ResetRun();
            _special.ResetRun();
            _printer.ResetRun();
            Weights.Reset();
            Events.Clear();
            Visit = 0;
            _usesThisVisit.Clear();
        }

        // ---- Draw machines ----

        /// <returns>The new strip, or null when the use cannot be paid.</returns>
        public OfferStrip<DieKind> UseGacha(ref int credits) => Use(_gacha, ref credits);

        /// <param name="replaceIndex">-1 adds the die; otherwise the die at that index is replaced.</param>
        public bool TakeGacha(int index, PlayerLoadout l, int replaceIndex)
        {
            if (l == null) throw new ArgumentNullException(nameof(l));
            if (!_gacha.TryPeek(index, out DieKind kind)) return false;
            bool ok = replaceIndex < 0
                ? PlayerDiceRules.CanAdd(l.DiceFaces.Count)
                : PlayerDiceRules.CanReplace(l.DiceFaces.Count, replaceIndex);
            if (!ok || !Take(_gacha, index)) return false;

            int[] faces = PlayerLoadout.FacesOf(kind);
            if (replaceIndex < 0) l.DiceFaces.Add(faces);
            else l.DiceFaces[replaceIndex] = faces;
            return true;
        }

        public OfferStrip<YachtPointEnum> UseSpecialPencil(ref int credits) => Use(_special, ref credits);

        /// <summary>Writes the offer into <paramref name="slot"/>; refused when the slot already holds it (game rule).</summary>
        public bool TakeSpecial(int index, PlayerLoadout l, int slot)
        {
            if (l == null) throw new ArgumentNullException(nameof(l));
            if (!_special.TryPeek(index, out YachtPointEnum category)) return false;
            if (slot < 0 || slot >= l.Categories.Count || l.Categories[slot] == category) return false;
            if (!Take(_special, index)) return false;

            l.Categories[slot] = category;
            return true;
        }

        /// <summary>Draws from the game's pool for this loadout (<see cref="StickerCatalog.PoolFor"/>).</summary>
        public OfferStrip<StickerId> UsePrinter(ref int credits, PlayerLoadout l)
        {
            if (l == null) throw new ArgumentNullException(nameof(l));
            if (Ledger.NextPrice(ShopMachineKind.Printer) > credits) return null;
            _printer.Pool = StickerCatalog.PoolFor(MaxFace(l), l.Categories);
            return Use(_printer, ref credits);
        }

        public bool TakeSticker(int index, PlayerLoadout l)
        {
            if (l == null) throw new ArgumentNullException(nameof(l));
            if (!_printer.TryPeek(index, out StickerId sticker) || !Take(_printer, index)) return false;

            l.Stickers.Add(sticker);
            return true;
        }

        /// <summary>Index of the first top item on the machine's current strip, or -1 (none, no strip, or already picked).</summary>
        public int TopIndex(ShopMachineKind m)
        {
            switch (m)
            {
                case ShopMachineKind.Gacha: return _gacha.TopIndex(Weights);
                case ShopMachineKind.SpecialPencil: return _special.TopIndex(Weights);
                case ShopMachineKind.Printer: return _printer.TopIndex(Weights);
                default: return -1;
            }
        }

        // ---- Pencils without a draw ----

        /// <summary>Writes number <paramref name="n"/> into <paramref name="slot"/>; on success W rises as a pencil slot.</summary>
        public bool UseNumberPencil(ref int credits, PlayerLoadout l, int slot, int n)
        {
            if (l == null) throw new ArgumentNullException(nameof(l));
            if (!PencilRules.CanWriteNumber(l.Categories, slot, n, MaxFace(l))) return false;
            if (!Charge(ShopMachineKind.NumberPencil, ref credits, out ShopEvent e)) return false;

            YachtPointEnum category = YachtScoreRules.NumberCategory(n);
            l.Categories[slot] = category;
            Weights.Pick(ItemAffinity.OfSlot(category), true);
            e.Picked = YachtScoreRules.GetLogName(category);
            return true;
        }

        /// <summary>Sets one face of one die (game rule: a valid value that differs); on success W rises by the face-edit affinity.</summary>
        public bool UseFacePencil(ref int credits, PlayerLoadout l, int die, int face, int value)
        {
            if (l == null) throw new ArgumentNullException(nameof(l));
            if (die < 0 || die >= l.DiceFaces.Count) return false;
            int[] faces = l.DiceFaces[die];
            if (face < 0 || face >= faces.Length || !PencilRules.IsValidFaceValue(value, faces.Length)
                || faces[face] == value) return false;
            if (!Charge(ShopMachineKind.FacePencil, ref credits, out ShopEvent e)) return false;

            int old = faces[face];
            faces[face] = value;
            Weights.Pick(ItemAffinity.OfFaceEdit(old, value), false);
            e.Picked = string.Format(CultureInfo.InvariantCulture, "die{0}.face{1}:{2}->{3}", die, face, old, value);
            return true;
        }

        // ---- Shared ----

        OfferStrip<T> Use<T>(Station<T> s, ref int credits)
        {
            if (!Charge(s.Kind, ref credits, out ShopEvent e)) return null;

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

        bool Take<T>(Station<T> s, int index)
        {
            // Top is judged against the strongest categories before the pick raises them.
            IReadOnlyCollection<YachtPointEnum> strongest = s.StripStrongest(Weights);
            if (!s.Machine.TryPick(index, Weights, s.PencilSlot, strongest, out T picked)) return false;

            if (s.LastEvent != null)
            {
                s.LastEvent.Picked = s.Name(picked);
                s.LastEvent.PickedTop = strongest.Count > 0 && StrategyWeights.IsTop(s.Affinity(picked), strongest);
            }
            return true;
        }

        bool Charge(ShopMachineKind m, ref int credits, out ShopEvent e)
        {
            e = null;
            if (!Ledger.TryCharge(m, ref credits, out int cost)) return false;

            _usesThisVisit.TryGetValue(m, out int used);
            _usesThisVisit[m] = used + 1;
            e = new ShopEvent { Machine = m, Visit = Visit, UseIndex = used, Cost = cost };
            e.Weights = DescribeWeights(Weights);
            Events.Add(e);
            return true;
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

        static int MaxFace(PlayerLoadout l) => PlayerDiceRules.MaxFace(l.DiceFaces.Select(f => f.Length));

        static int Count(PlayerLoadout l, StickerEffect effect) => l.Stickers.Count(s => s.Effect == effect);

        /// <summary>One draw machine: its offer state plus the pool and drawing settings it uses.</summary>
        sealed class Station<T>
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
            public IReadOnlyList<T> StripPool;
            public ShopEvent LastEvent;

            public Station(ShopMachineKind kind, Func<T, CategoryAffinity> affinity, Func<T, double> baseWeight,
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

            public void EndVisit()
            {
                Machine.EndVisit();
                StripPool = null;
                LastEvent = null;
            }

            public void ResetRun()
            {
                Machine.ResetRun();
                StripPool = null;
                LastEvent = null;
            }
        }
    }
}
