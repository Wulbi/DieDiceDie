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

        /// <summary>Spent once each pencil is used this visit or has nothing it could write.</summary>
        public override bool IsSpent
        {
            get
            {
                var game = GameManager.Instance;
                if (game == null)
                    return false;

                foreach (ShopAction pencil in PencilActions)
                {
                    if (!game.ShopVisit.IsUsed(pencil) && HasChoice(game, pencil))
                        return false;
                }

                return true;
            }
        }

        static bool HasChoice(GameManager game, ShopAction pencil)
        {
            switch (pencil)
            {
                case ShopAction.NumberPencil:
                    return PencilRules.HasNumberChoice(game.MaxPlayerFace, game.YachtPointTypes);
                case ShopAction.SpecialPencil:
                    return PencilRules.HasSpecialChoice(game.PencilOffers, game.YachtPointTypes);
                default:
                    return game.TemplateDieCount > 0;
            }
        }
    }
}
