using DieDiceDie.Rolls.Adjust;
using GameLogic.Enum;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class IntentReaderTests
    {
        [Test] public void Numbers_AllHeldMustMatch() => CollectionAssert.AreEquivalent(new[] { YachtPointEnum.THREES },
            IntentReader.Candidates(new[] { 3, 3 }, new[] { YachtPointEnum.THREES, YachtPointEnum.FOURS }));

        [Test] public void Straights_DistinctWithinWindow() => CollectionAssert.AreEquivalent(new[] { YachtPointEnum.SSTRAIGHT, YachtPointEnum.LSTRAIGHT },
            IntentReader.Candidates(new[] { 2, 3, 4 }, new[] { YachtPointEnum.SSTRAIGHT, YachtPointEnum.LSTRAIGHT, YachtPointEnum.THREES }));

        [Test] public void Straight_RejectsDuplicates() => CollectionAssert.IsEmpty(IntentReader.Candidates(new[] { 3, 3, 4 }, new[] { YachtPointEnum.SSTRAIGHT }));

        [Test] public void FullHouse_TwoValuesMaxThree()
        {
            Assert.Contains(YachtPointEnum.FULLHOUSE, IntentReader.Candidates(new[] { 3, 3, 5, 5 }, new[] { YachtPointEnum.FULLHOUSE }));
            CollectionAssert.IsEmpty(IntentReader.Candidates(new[] { 3, 3, 3, 3, 5 }, new[] { YachtPointEnum.FULLHOUSE }));
        }

        [Test] public void Choice_OnlyWhenAlone()
        {
            CollectionAssert.DoesNotContain(IntentReader.Candidates(new[] { 6 }, new[] { YachtPointEnum.CHOICE, YachtPointEnum.SIXES }), YachtPointEnum.CHOICE);
            CollectionAssert.AreEqual(new[] { YachtPointEnum.CHOICE }, IntentReader.Candidates(new[] { 6 }, new[] { YachtPointEnum.CHOICE }));
        }

        [Test] public void NoHeld_NoCandidates() => CollectionAssert.IsEmpty(IntentReader.Candidates(new int[0], new[] { YachtPointEnum.SIXES }));

        // Extra edges (spec §5.3.3): the brief's six tests do not pin these.

        [Test] public void FullHouse_FourOfOneValueStillCountsViaYacht() =>
            Assert.Contains(YachtPointEnum.FULLHOUSE, IntentReader.Candidates(new[] { 3, 3, 3, 3 }, new[] { YachtPointEnum.FULLHOUSE }));

        [Test] public void FourKindAndYacht_AllHeldEqual()
        {
            var open = new[] { YachtPointEnum.FOURKIND, YachtPointEnum.YACHT };
            CollectionAssert.AreEquivalent(open, IntentReader.Candidates(new[] { 5, 5 }, open));
            CollectionAssert.IsEmpty(IntentReader.Candidates(new[] { 5, 6 }, open));
        }

        [Test] public void Numbers_BeyondSix() => CollectionAssert.AreEqual(new[] { YachtPointEnum.NUM8 },
            IntentReader.Candidates(new[] { 8, 8 }, new[] { YachtPointEnum.NUM7, YachtPointEnum.NUM8, YachtPointEnum.SIXES }));

        [Test] public void Straights_UseExistingWindowsOnly()
        {
            // 1 and 5 span five values: large window 1-5 fits, no small window does.
            CollectionAssert.AreEqual(new[] { YachtPointEnum.LSTRAIGHT },
                IntentReader.Candidates(new[] { 1, 5 }, new[] { YachtPointEnum.SSTRAIGHT, YachtPointEnum.LSTRAIGHT }));
            // Straights are checked on values 1..6 (YachtScoreRules), so a 7 never fits.
            CollectionAssert.IsEmpty(IntentReader.Candidates(new[] { 5, 6, 7 }, new[] { YachtPointEnum.SSTRAIGHT, YachtPointEnum.LSTRAIGHT }));
        }

        [Test] public void DuplicateOpenSlots_ListedOnce() => CollectionAssert.AreEqual(new[] { YachtPointEnum.SIXES },
            IntentReader.Candidates(new[] { 6 }, new[] { YachtPointEnum.SIXES, YachtPointEnum.SIXES }));

        [Test] public void ChoiceOnly_DuplicatesStillAlone() => CollectionAssert.AreEqual(new[] { YachtPointEnum.CHOICE },
            IntentReader.Candidates(new[] { 2 }, new[] { YachtPointEnum.CHOICE, YachtPointEnum.CHOICE }));
    }
}
