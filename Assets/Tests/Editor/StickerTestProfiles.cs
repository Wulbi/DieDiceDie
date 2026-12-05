using DieDiceDie.Stickers;
using GameLogic.Enum;

/// <summary>Shared scorecard profiles for sticker tests (default StickerTuning).</summary>
public static class StickerTestProfiles
{
    public static readonly YachtPointEnum[] Original =
    {
        YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES,
        YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES,
    };

    /// <summary>Run start: current == original, no strategy.</summary>
    public static StrategyProfile RunStart()
    {
        return StrategyProfile.Evaluate(Original, Original, new StickerTuning());
    }

    /// <summary>ONES->FOURKIND, TWOS->YACHT via pencil: FOURKIND/YACHT 2, THREES..SIXES 1.</summary>
    public static StrategyProfile PencilTwoSlots()
    {
        var current = (YachtPointEnum[])Original.Clone();
        current[0] = YachtPointEnum.FOURKIND;
        current[1] = YachtPointEnum.YACHT;
        return StrategyProfile.Evaluate(current, Original, new StickerTuning());
    }
}
