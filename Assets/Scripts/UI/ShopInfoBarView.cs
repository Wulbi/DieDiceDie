using System.Globalization;
using DieDiceDie.Shop;
using DieDiceDie.Shop.Offers;
using TMPro;
using UnityEngine;

namespace DieDiceDie.UI
{
    /// <summary>
    /// The info box at the bottom of the shop (Resources/UI/Hud/ShopInfoBar): the name of the machine under the
    /// pointer, one line on what it does and what its next use costs. With nothing hovered it asks to hover a machine.
    /// </summary>
    public sealed class ShopInfoBarView : MonoBehaviour
    {
        public const string PrefabPath = "UI/Hud/ShopInfoBar";

        [SerializeField] TMP_Text nameLabel;
        [SerializeField] TMP_Text descriptionLabel;
        [SerializeField] TMP_Text valueLabel;
        [SerializeField] TMP_Text idleLabel;
        [Tooltip("The chip beside the price; hidden when the machine is spent and the value is words.")]
        [SerializeField] GameObject valueIcon;
        [Tooltip("The rule between the text and the price.")]
        [SerializeField] GameObject divider;

        ShopInteraction _shop;

        void OnEnable()
        {
            Localization.Changed += Refresh;
            Bind(FindAnyObjectByType<ShopInteraction>());
            var game = GameManager.Instance;
            if (game != null)
            {
                game.ShopChanged += Refresh;
                game.Growth.Changed += Refresh;
            }
            Refresh();
        }

        void OnDisable()
        {
            Localization.Changed -= Refresh;
            Bind(null);
            var game = GameManager.Instance;
            if (game != null)
            {
                game.ShopChanged -= Refresh;
                game.Growth.Changed -= Refresh;
            }
        }

        void Bind(ShopInteraction shop)
        {
            if (_shop != null)
                _shop.HoverChanged -= Refresh;
            _shop = shop;
            if (_shop != null)
                _shop.HoverChanged += Refresh;
        }

        void Refresh()
        {
            ShopMachine machine = _shop != null ? _shop.Hovered : null;
            var game = GameManager.Instance;
            if (machine == null || game == null)
                ShowIdle();
            else
                Show(ShopInfoBar.For(machine.PanelType, NextPrice(game, machine), machine.IsSpent));
        }

        /// <summary>What the machine's panel charges next: the cheapest of its actions (the pencil shop has three).</summary>
        static int NextPrice(GameManager game, ShopMachine machine)
        {
            ShopAction[] actions = machine.Actions;
            if (actions == null || actions.Length == 0)
                return game.ShopPrice(ShopMachineKind.Printer);

            int cheapest = int.MaxValue;
            foreach (ShopAction action in actions)
                cheapest = Mathf.Min(cheapest, game.ShopPrice(GameManager.MachineOf(action)));
            return cheapest;
        }

        public void Show(ShopInfo info)
        {
            SetIdle(false);
            nameLabel.text = Localization.Get(info.NameKey);
            descriptionLabel.text = Localization.Get(info.DescriptionKey);
            valueLabel.text = info.Cost.HasValue
                ? info.Cost.Value.ToString(CultureInfo.InvariantCulture)
                : Localization.Get("ui.shop.info.spent");
            valueIcon.SetActive(info.Cost.HasValue);
        }

        public void ShowIdle()
        {
            SetIdle(true);
            idleLabel.text = Localization.Get("ui.shop.info.idle");
        }

        void SetIdle(bool idle)
        {
            idleLabel.gameObject.SetActive(idle);
            divider.SetActive(!idle);
            if (idle)
                valueIcon.SetActive(false);
            nameLabel.gameObject.SetActive(!idle);
            descriptionLabel.gameObject.SetActive(!idle);
            valueLabel.gameObject.SetActive(!idle);
        }
    }
}
