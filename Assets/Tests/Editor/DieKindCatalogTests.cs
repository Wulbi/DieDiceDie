using DieDiceDie.Dice;
using NUnit.Framework;
using UnityEngine;

public class DieKindCatalogTests
{
    [Test]
    public void EveryKind_HasRollablePrefabWithMatchingFaces()
    {
        DieKindCatalog catalog = DieKindCatalog.Load();
        Assert.IsNotNull(catalog, "Resources/DieKindCatalog.asset");
        foreach (DieKind kind in System.Enum.GetValues(typeof(DieKind)))
        {
            Die prefab = catalog.GetPrefab(kind);
            Assert.IsNotNull(prefab, kind.ToString());
            Assert.AreEqual((int)kind, prefab.FaceCount, kind + " face count");
            Assert.IsNotNull(prefab.GetComponent<Rigidbody>(), kind + " Rigidbody");
            Assert.IsNotNull(prefab.GetComponent<Collider>(), kind + " Collider");
        }
    }

    [Test]
    public void GachaWeights_ListEachKindOnceWithSpecWeights()
    {
        var expected = new (DieKind, int)[]
        {
            (DieKind.D4, 2), (DieKind.D6, 5), (DieKind.D8, 4), (DieKind.D10, 3), (DieKind.D12, 2), (DieKind.D20, 1),
        };
        Assert.AreEqual(expected.Length, DieDiceDie.Shop.ShopTuning.GachaWeights.Count);
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.AreEqual(expected[i].Item1, DieDiceDie.Shop.ShopTuning.GachaWeights[i].Kind);
            Assert.AreEqual(expected[i].Item2, DieDiceDie.Shop.ShopTuning.GachaWeights[i].Weight);
        }
    }
}
