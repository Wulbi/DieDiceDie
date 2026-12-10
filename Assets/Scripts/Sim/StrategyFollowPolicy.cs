using System;
using DieDiceDie.Shop;
using DieDiceDie.Shop.Offers;
using GameLogic.Enum;

namespace DieDiceDie.Sim
{
    /// <summary>
    /// "Strategy follow" shop policy (spec 5.6). While the run has no strategy (in practice: the first visit) it uses
    /// the special pencil once and writes the first strip's first category into slot 0, which sets the direction.
    /// Then, per draw machine (gacha, special pencil, printer — the special pencil is skipped in the visit that set
    /// the direction): a strip with a top item → take the first top item and leave the machine; otherwise use it
    /// again only while the next price is at most half the credits left. The first use of a machine only needs to be
    /// affordable. Gacha dice are added when there is room, else they replace the die with the fewest faces; later
    /// special categories go into the first slot still holding a number; with no number slot left the special pencil
    /// is not used at all (it would be paid for with nothing to write).
    /// Never uses the number or face pencils. Deterministic (does not draw from the random stream).
    /// </summary>
    public sealed class StrategyFollowPolicy : IShopPolicy
    {
        public void Visit(SimShop shop, PlayerLoadout loadout, ref int credits, Random r)
        {
            if (shop == null) throw new ArgumentNullException(nameof(shop));
            if (loadout == null) throw new ArgumentNullException(nameof(loadout));

            bool specialUsed = false;
            if (!shop.Weights.HasStrategy)
            {
                OfferStrip<YachtPointEnum> strip = shop.UseSpecialPencil(ref credits);
                if (strip != null)
                {
                    specialUsed = true;
                    if (strip.Shown.Count > 0)
                        shop.TakeSpecial(0, loadout, 0);
                }
            }

            Follow(shop, ShopMachineKind.Gacha, loadout, ref credits);
            if (!specialUsed)
                Follow(shop, ShopMachineKind.SpecialPencil, loadout, ref credits);
            Follow(shop, ShopMachineKind.Printer, loadout, ref credits);
        }

        static void Follow(SimShop shop, ShopMachineKind m, PlayerLoadout loadout, ref int credits)
        {
            // A special category needs a number slot to go into; without one every take would be refused.
            if (m == ShopMachineKind.SpecialPencil && NumberSlot(loadout) < 0)
                return;
            if (!Use(shop, m, loadout, ref credits))
                return;

            while (true)
            {
                int top = shop.TopIndex(m);
                if (top >= 0)
                {
                    Take(shop, m, top, loadout);
                    return;
                }

                if (2L * shop.Ledger.NextPrice(m) > credits || !Use(shop, m, loadout, ref credits))
                    return;
            }
        }

        static bool Use(SimShop shop, ShopMachineKind m, PlayerLoadout loadout, ref int credits)
        {
            switch (m)
            {
                case ShopMachineKind.Gacha: return shop.UseGacha(ref credits) != null;
                case ShopMachineKind.SpecialPencil: return shop.UseSpecialPencil(ref credits) != null;
                case ShopMachineKind.Printer: return shop.UsePrinter(ref credits, loadout) != null;
                default: return false;
            }
        }

        static void Take(SimShop shop, ShopMachineKind m, int index, PlayerLoadout loadout)
        {
            switch (m)
            {
                case ShopMachineKind.Gacha:
                    shop.TakeGacha(index, loadout,
                        PlayerDiceRules.CanAdd(loadout.DiceFaces.Count) ? -1 : FewestFacesDie(loadout));
                    break;
                case ShopMachineKind.SpecialPencil:
                    shop.TakeSpecial(index, loadout, NumberSlot(loadout));
                    break;
                case ShopMachineKind.Printer:
                    shop.TakeSticker(index, loadout);
                    break;
            }
        }

        /// <summary>The die with the fewest faces (first one on a tie).</summary>
        static int FewestFacesDie(PlayerLoadout l)
        {
            int best = 0;
            for (int i = 1; i < l.DiceFaces.Count; i++)
            {
                if (l.DiceFaces[i].Length < l.DiceFaces[best].Length)
                    best = i;
            }

            return best;
        }

        /// <summary>The first slot still holding a number category, or -1 (the take is then refused).</summary>
        static int NumberSlot(PlayerLoadout l)
        {
            for (int i = 0; i < l.Categories.Count; i++)
            {
                if (YachtScoreRules.IsNumberCategory(l.Categories[i]))
                    return i;
            }

            return -1;
        }
    }
}
