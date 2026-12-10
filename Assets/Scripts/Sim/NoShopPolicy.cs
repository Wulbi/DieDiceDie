using System;

namespace DieDiceDie.Sim
{
    /// <summary>Never uses the shop: credits only grow and the strategy weights never move (spec 5.6).</summary>
    public sealed class NoShopPolicy : IShopPolicy
    {
        public void Visit(SimShop shop, PlayerLoadout loadout, ref int credits, Random r)
        {
        }
    }
}
