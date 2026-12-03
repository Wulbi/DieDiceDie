using System.Collections.Generic;
using DieDiceDie.Dice;
using NUnit.Framework;

public class DiceTrayRollingTests
{
    static bool Collect(List<(string name, bool @fixed, bool rolling, int faces)> dice,
        List<(string name, bool @fixed, bool rolling, int faces)> rolling)
    {
        return DiceTray.CollectRolling(dice, d => d.@fixed, d => d.rolling, d => d.faces, rolling);
    }

    [Test]
    public void CollectRollingDice_SkipsFixedDiceInTrayOrder()
    {
        var dice = new List<(string, bool, bool, int)>
        {
            ("A", false, false, 6), ("B", true, false, 6), ("C", false, false, 6)
        };
        var rolling = new List<(string name, bool @fixed, bool rolling, int faces)>();
        Assert.That(Collect(dice, rolling), Is.True);
        Assert.That(rolling.ConvertAll(d => d.name), Is.EqualTo(new[] { "A", "C" }));
    }

    [Test]
    public void CollectRollingDice_FailsWhileAnyDieIsRolling()
    {
        var dice = new List<(string, bool, bool, int)>
        {
            ("A", false, false, 6), ("B", false, true, 6), ("C", true, false, 6)
        };
        Assert.That(Collect(dice, new List<(string, bool, bool, int)>()), Is.False);
    }

    [Test]
    public void CollectRollingDice_FailsWhenNothingToRoll()
    {
        var dice = new List<(string, bool, bool, int)>
        {
            ("A", true, false, 6), ("B", true, false, 6)
        };
        Assert.That(Collect(dice, new List<(string, bool, bool, int)>()), Is.False);
    }
}
