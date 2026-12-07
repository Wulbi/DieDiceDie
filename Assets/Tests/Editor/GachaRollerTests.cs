using System;
using System.Collections.Generic;
using System.Linq;
using DieDiceDie.Dice;
using DieDiceDie.Shop;
using NUnit.Framework;

public class GachaRollerTests
{
    [Test]
    public void RollReturnsThree()
    {
        Assert.AreEqual(ShopTuning.GachaOfferCount, GachaRoller.Roll(new Random(1)).Length);
        Assert.AreEqual(3, GachaRoller.Roll(new Random(1)).Length);
    }

    [Test]
    public void SameSeedSameOffers()
    {
        CollectionAssert.AreEqual(GachaRoller.Roll(new Random(42)), GachaRoller.Roll(new Random(42)));
    }

    [Test]
    public void OnlyWeightedKinds()
    {
        var random = new Random(7);
        var allowed = new HashSet<DieKind>(ShopTuning.GachaWeights.Select(w => w.Kind));
        int d6 = 0, d20 = 0;
        for (int i = 0; i < 10000; i++)
        {
            foreach (DieKind kind in GachaRoller.Roll(random))
            {
                Assert.IsTrue(allowed.Contains(kind), kind.ToString());
                if (kind == DieKind.D6) d6++;
                if (kind == DieKind.D20) d20++;
            }
        }
        Assert.Greater(d6, d20);
    }

    [Test]
    public void NullRandomThrows()
    {
        Assert.Throws<ArgumentNullException>(() => GachaRoller.Roll(null));
    }
}
