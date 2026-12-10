using TMPro;

namespace DieDiceDie.Growth
{
    public sealed class GrowthShopView
    {
        readonly TMP_Text bank;
        RunGrowthState _last;

        /// <summary>The run credits line of the shop hub ("Run Credits" in the ShopPanel prefab). (Its Score Sticker
        /// and Reroll Token cards were removed on 2026-12-07.)</summary>
        public GrowthShopView(TMP_Text creditsLabel)
        {
            bank = creditsLabel;
        }

        public void Refresh(RunGrowthState growth)
        {
            _last = growth;
            bank.text = Localization.Get("ui.shop.credits", growth.Credits.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>Redraws the credits line, e.g. after a language change.</summary>
        public void Redraw()
        {
            if (_last != null)
                Refresh(_last);
        }
    }
}
