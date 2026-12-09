using DieDiceDie.Shop;
using NUnit.Framework;
using UnityEngine;

public class ShopPanelRoutingTests
{
    [TestCase(typeof(GachaMachine), UIPanelType.DICE_SHOP_PANEL)]
    [TestCase(typeof(PencilSharpenerMachine), UIPanelType.PENCIL_SHOP_PANEL)]
    [TestCase(typeof(StickerPrinterMachine), UIPanelType.STICKER_SHOP_PANEL)]
    public void EachMachineOpensItsMatchingSelectionPanel(System.Type machineType, UIPanelType expected)
    {
        var host = new GameObject("Shop routing test");
        host.SetActive(false);
        try
        {
            var machine = (ShopMachine)host.AddComponent(machineType);
            Assert.That(ShopInteraction.TryGetPanelType(machine, out var actual), Is.True);
            Assert.That(actual, Is.EqualTo(expected));
        }
        finally
        {
            Object.DestroyImmediate(host);
        }
    }

    [Test]
    public void MissingOrUnsupportedMachineDoesNotRouteToAnUnrelatedPanel()
    {
        Assert.That(ShopInteraction.TryGetPanelType(null, out _), Is.False);
        var host = new GameObject("Unconfigured shop machine");
        host.SetActive(false);
        try
        {
            Assert.That(ShopInteraction.TryGetPanelType(host.AddComponent<BasicShopMachine>(), out _), Is.False);
        }
        finally
        {
            Object.DestroyImmediate(host);
        }
    }
}
