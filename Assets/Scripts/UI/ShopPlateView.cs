using System.Globalization;
using TMPro;
using UnityEngine;

namespace DieDiceDie.UI
{
    /// <summary>
    /// The plate at the top of the shop (Resources/UI/Hud/ShopPlate): "상점 | 크레딧 71". It is as wide as its
    /// contents and stays centred, so a longer number widens it evenly to both sides.
    /// </summary>
    public sealed class ShopPlateView : MonoBehaviour
    {
        public const string PrefabPath = "UI/Hud/ShopPlate";

        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text creditsLabel;
        [SerializeField] TMP_Text creditsValue;

        public void Show(int credits)
        {
            title.text = Localization.Get("ui.shop.title");
            creditsLabel.text = Localization.Get("ui.shop.credits_label");
            creditsValue.text = credits.ToString(CultureInfo.InvariantCulture);
        }
    }
}
