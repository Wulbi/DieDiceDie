namespace DieDiceDie.Shop
{
    /// <summary>
    /// The pencil sharpener on the shop table: a prop that is hovered and focused. The three pencils are used in the
    /// pencil shop panel (<see cref="UIPanelType.PENCIL_SHOP_PANEL"/>).
    /// </summary>
    public class PencilSharpenerMachine : ShopMachine
    {
        static readonly ShopAction[] PencilActions =
            { ShopAction.NumberPencil, ShopAction.SpecialPencil, ShopAction.FacePencil };

        public override ShopAction[] Actions => PencilActions;
        public override UIPanelType PanelType => UIPanelType.PENCIL_SHOP_PANEL;

        /// <summary>
        /// Spent once no pencil has anything to do: each one either has nothing it could write or no waiting strip and
        /// a next use that costs more than the credits (uses are paid and repeatable, spec 5.4.2).
        /// </summary>
        public override bool IsSpent
        {
            get
            {
                var game = GameManager.Instance;
                if (game == null)
                    return false;

                foreach (ShopAction pencil in PencilActions)
                {
                    if (!game.IsShopActionSpent(pencil) && HasChoice(game, pencil))
                        return false;
                }

                return true;
            }
        }

        static bool HasChoice(GameManager game, ShopAction pencil) =>
            PencilRules.IsUsable(pencil, game.MaxPlayerFace, game.YachtPointTypes, game.PencilOffers,
                game.TemplateDieCount);
    }
}
