using System;
using System.Collections.Generic;

namespace DieDiceDie.Shop.Offers
{
    [Flags]
    public enum OfferModules { None = 0, Strategy = 1, Pity = 2, Reject = 4, All = 7 }

    /// <summary>Offer-drawing numbers shared by the gacha, special pencil and printer (spec 5.4.2).</summary>
    [Serializable]
    public sealed class OfferTuning
    {
        public OfferModules modules = OfferModules.All;
        public double alpha = 1.0, pityStep = 0.5, pityMax = 3.0, rejectFactor = 0.6, rejectFloor = 0.2;

        /// <summary>none / strategy / pity / reject / all; combinations join with '+' (e.g. "strategy+pity").</summary>
        public string ConditionName
        {
            get
            {
                if (modules == OfferModules.None) return "none";
                if (modules == OfferModules.All) return "all";
                var parts = new List<string>(3);
                if ((modules & OfferModules.Strategy) != 0) parts.Add("strategy");
                if ((modules & OfferModules.Pity) != 0) parts.Add("pity");
                if ((modules & OfferModules.Reject) != 0) parts.Add("reject");
                return string.Join("+", parts);
            }
        }
    }
}
