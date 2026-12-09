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
    /// One run's shop for the simulator: the game's <see cref="ShopSession"/> (offer machines, visit ledger, strategy
    /// weights, use log) applied to a <see cref="PlayerLoadout"/> with the game's shop rules
    /// (<see cref="PlayerDiceRules"/>, <see cref="PencilRules"/>). Every Use charges first; a use that cannot be paid
    /// changes nothing.
    /// </summary>
    public sealed class SimShop
    {
        readonly ShopSession _session;

        public SimShop(OfferTuning t, StrategyTuning st, ShopPricing p, Random shopRandom)
        {
            if (t == null) throw new ArgumentNullException(nameof(t));
            if (p == null) throw new ArgumentNullException(nameof(p));
            if (shopRandom == null) throw new ArgumentNullException(nameof(shopRandom));
            _session = new ShopSession(t, st, p, shopRandom, CategoryOfferDrawer.CreateDefaultWeights(),
                new StickerTuning().baseWeight);
        }

        public StrategyWeights Weights => _session.Weights;
        public ShopVisitLedger Ledger => _session.Ledger;

        /// <summary>The current visit's number (the duel just won); 0 before the run's first visit.</summary>
        public int Visit => _session.Visit;

        public List<ShopEvent> Events => _session.Events;

        /// <summary>Opens the next visit: ledger free uses / discount from the loadout's stickers.</summary>
        public void BeginVisit(PlayerLoadout l)
        {
            if (l == null) throw new ArgumentNullException(nameof(l));
            _session.BeginVisit(Count(l, StickerEffect.ShopFreeReprint), Count(l, StickerEffect.ShopDiscount));
        }

        /// <summary>Closes the visit: strips and rejections go, pity stays.</summary>
        public void EndVisit() => _session.EndVisit();

        public void ResetRun() => _session.ResetRun();

        // ---- Draw machines ----

        /// <returns>The new strip, or null when the use cannot be paid.</returns>
        public OfferStrip<DieKind> UseGacha(ref int credits) => _session.Use(_session.Gacha, ref credits);

        /// <param name="replaceIndex">-1 adds the die; otherwise the die at that index is replaced.</param>
        public bool TakeGacha(int index, PlayerLoadout l, int replaceIndex)
        {
            if (l == null) throw new ArgumentNullException(nameof(l));
            if (!_session.Gacha.TryPeek(index, out DieKind kind)) return false;
            bool ok = replaceIndex < 0
                ? PlayerDiceRules.CanAdd(l.DiceFaces.Count)
                : PlayerDiceRules.CanReplace(l.DiceFaces.Count, replaceIndex);
            if (!ok || !_session.Take(_session.Gacha, index)) return false;

            int[] faces = PlayerLoadout.FacesOf(kind);
            if (replaceIndex < 0) l.DiceFaces.Add(faces);
            else l.DiceFaces[replaceIndex] = faces;
            return true;
        }

        public OfferStrip<YachtPointEnum> UseSpecialPencil(ref int credits) => _session.Use(_session.Special, ref credits);

        /// <summary>Writes the offer into <paramref name="slot"/>; refused when the slot already holds it (game rule).</summary>
        public bool TakeSpecial(int index, PlayerLoadout l, int slot)
        {
            if (l == null) throw new ArgumentNullException(nameof(l));
            if (!_session.Special.TryPeek(index, out YachtPointEnum category)) return false;
            if (slot < 0 || slot >= l.Categories.Count || l.Categories[slot] == category) return false;
            if (!_session.Take(_session.Special, index)) return false;

            l.Categories[slot] = category;
            return true;
        }

        /// <summary>Draws from the game's pool for this loadout (<see cref="StickerCatalog.PoolFor"/>).</summary>
        public OfferStrip<StickerId> UsePrinter(ref int credits, PlayerLoadout l)
        {
            if (l == null) throw new ArgumentNullException(nameof(l));
            if (Ledger.NextPrice(ShopMachineKind.Printer) > credits) return null;
            _session.Printer.Pool = StickerCatalog.PoolFor(MaxFace(l), l.Categories);
            return _session.Use(_session.Printer, ref credits);
        }

        public bool TakeSticker(int index, PlayerLoadout l)
        {
            if (l == null) throw new ArgumentNullException(nameof(l));
            if (!_session.Printer.TryPeek(index, out StickerId sticker) || !_session.Take(_session.Printer, index)) return false;

            l.Stickers.Add(sticker);
            return true;
        }

        /// <summary>Index of the first top item on the machine's current strip, or -1 (none, no strip, or already picked).</summary>
        public int TopIndex(ShopMachineKind m) => _session.TopIndex(m);

        // ---- Pencils without a draw ----

        /// <summary>Writes number <paramref name="n"/> into <paramref name="slot"/>; on success W rises as a pencil slot.</summary>
        public bool UseNumberPencil(ref int credits, PlayerLoadout l, int slot, int n)
        {
            if (l == null) throw new ArgumentNullException(nameof(l));
            if (!PencilRules.CanWriteNumber(l.Categories, slot, n, MaxFace(l))) return false;

            YachtPointEnum category = YachtScoreRules.NumberCategory(n);
            if (!_session.UsePencil(ShopMachineKind.NumberPencil, ref credits, ItemAffinity.OfSlot(category), true,
                    YachtScoreRules.GetLogName(category))) return false;

            l.Categories[slot] = category;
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

            int old = faces[face];
            if (!_session.UsePencil(ShopMachineKind.FacePencil, ref credits, ItemAffinity.OfFaceEdit(old, value), false,
                    string.Format(CultureInfo.InvariantCulture, "die{0}.face{1}:{2}->{3}", die, face, old, value)))
                return false;

            faces[face] = value;
            return true;
        }

        /// <summary>Every scoring category (NONE excluded), in enum order.</summary>
        public static IReadOnlyList<YachtPointEnum> AllCategories => ShopSession.AllCategories;

        static int MaxFace(PlayerLoadout l) => PlayerDiceRules.MaxFace(l.DiceFaces.Select(f => f.Length));

        static int Count(PlayerLoadout l, StickerEffect effect) => l.Stickers.Count(s => s.Effect == effect);
    }
}
