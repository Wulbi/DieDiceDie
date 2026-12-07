using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class UIResourceTests
{
    [Serializable]
    class PanelRegistry
    {
        public List<PanelRegistration> infoList = new();
    }

    [Serializable]
    class PanelRegistration
    {
        public string panelTypeString = string.Empty;
        public string path = string.Empty;
    }

    [Test]
    public void YachtPointPanelCatalog_HasPanelForEveryCategory()
    {
        var catalog = Resources.Load<DieDiceDie.YachtPointPanelCatalog>("YachtPointPanelCatalog");
        Assert.That(catalog, Is.Not.Null);
        foreach (GameLogic.Enum.YachtPointEnum category in Enum.GetValues(typeof(GameLogic.Enum.YachtPointEnum)))
        {
            // NUM7..NUM20 have no own prefab; YachtPaperPanel falls back to the ONES prefab.
            if (category == GameLogic.Enum.YachtPointEnum.NONE || category >= GameLogic.Enum.YachtPointEnum.NUM7)
                continue;
            Assert.That(catalog.TryGetPanelPrefab(category, out _), Is.True, category.ToString());
        }
    }

    [Test]
    public void RegisteredPanelTypesAreDefinedAndUnique()
    {
        var types = new HashSet<UIPanelType>();
        foreach (PanelRegistration registration in LoadRegistry().infoList)
        {
            UIPanelType type = ReadPanelType(registration);
            Assert.That(types.Add(type), Is.True,
                $"Panel type '{registration.panelTypeString}' is registered more than once.");
            Assert.That(string.IsNullOrWhiteSpace(registration.path), Is.False,
                $"Panel '{type}' needs a Resources path.");
        }
    }

    [Test]
    public void RegisteredPanelPrefabsLoadAndMatchTheirDeclaredTypes()
    {
        foreach (PanelRegistration registration in LoadRegistry().infoList)
        {
            UIPanelType expectedType = ReadPanelType(registration);
            var prefab = Resources.Load<GameObject>(registration.path);
            Assert.That(prefab, Is.Not.Null,
                $"Panel '{expectedType}' cannot load from Resources path '{registration.path}'. Check its path and prefab import.");

            var panel = prefab.GetComponent<BasePanel>();
            Assert.That(panel, Is.Not.Null,
                $"Panel prefab '{registration.path}' needs a BasePanel component on its root.");
            Assert.That(panel.TypeOfPanel, Is.EqualTo(expectedType),
                $"Panel prefab '{registration.path}' does not match registration '{registration.panelTypeString}'.");
        }
    }

    static PanelRegistry LoadRegistry()
    {
        var asset = Resources.Load<TextAsset>("UIPanelType");
        Assert.That(asset, Is.Not.Null, "Resources/UIPanelType.json must be importable.");
        var registry = JsonUtility.FromJson<PanelRegistry>(asset.text);
        Assert.That(registry, Is.Not.Null, "UI panel registry must deserialize.");
        Assert.That(registry.infoList, Is.Not.Null.And.Not.Empty,
            "UI panel registry must contain panel registrations.");
        return registry;
    }

    static UIPanelType ReadPanelType(PanelRegistration registration)
    {
        Assert.That(registration, Is.Not.Null, "UI panel registrations cannot be null.");
        Assert.That(Enum.TryParse(registration.panelTypeString, true, out UIPanelType type)
            && Enum.IsDefined(typeof(UIPanelType), type), Is.True,
            $"'{registration.panelTypeString}' is not a defined UIPanelType.");
        return type;
    }
}
