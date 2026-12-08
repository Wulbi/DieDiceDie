using System;

namespace DieDiceDie.Sim
{
    /// <summary>How the simulated player spends one shop visit. Credits change only through the shop's actions.</summary>
    public interface IShopPolicy
    {
        void Visit(SimShop shop, PlayerLoadout loadout, ref int credits, Random r);
    }
}
