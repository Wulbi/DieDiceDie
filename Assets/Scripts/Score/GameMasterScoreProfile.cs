using System;
using System.Collections.Generic;
using DieDiceDie.Dice;
using GameLogic.Enum;
using UnityEngine;

namespace DieDiceDie.Score
{
    [CreateAssetMenu(menuName = "DieDiceDie/Game Master Score Profile")]
    public sealed class GameMasterScoreProfile : ScriptableObject
    {
        public const int DefaultDicePerHand = 5;

        [Serializable]
        public sealed class Band
        {
            [Serializable]
            struct DiceGroup
            {
                public Die prefab;
                [Min(1)] public int count;
            }

            [SerializeField] string displayName;
            [SerializeField, Min(0)] int selectionWeight = 1;
            [SerializeField, Min(0)] int minTargetScore;
            [SerializeField, Min(0)] int maxTargetScore;
            [SerializeField, Min(0)] int rerollsPerTurn;
            [Tooltip("Base tolerance ε_band of Null's plausible slack, in expected points (spec 5.2).")]
            [SerializeField, Min(0f)] float epsilon;
            [SerializeField, Min(1)] int minDuel = 1;
            [SerializeField, Min(1)] int maxDuel = 10;
            [SerializeField, Min(1)] int diceCount = DefaultDicePerHand;
            [SerializeField] YachtPointEnum[] categories = (YachtPointEnum[])YachtScoreRules.ContainerCategories.Clone();
            [SerializeField] DiceGroup[] dice = Array.Empty<DiceGroup>();

            public string DisplayName => displayName;
            /// <summary>Translation key for the on-screen band name; <see cref="DisplayName"/> stays the log value.</summary>
            public string LocalizationKey => "band." + displayName.ToLowerInvariant();
            public int SelectionWeight => selectionWeight;
            public int MinTargetScore => minTargetScore;
            public int MaxTargetScore => maxTargetScore;
            public int RerollsPerTurn => rerollsPerTurn;
            /// <summary>Base tolerance ε_band of Null's plausible slack (expected points).</summary>
            public double Epsilon => epsilon;
            public int MinDuel => minDuel;
            public int MaxDuel => maxDuel;
            public int DiceCount => diceCount;
            public IReadOnlyList<YachtPointEnum> Categories => categories;

            public bool HasValidConfiguration(int scoreSlotCount)
            {
                if (string.IsNullOrWhiteSpace(displayName) || minTargetScore < 0
                    || maxTargetScore < minTargetScore || rerollsPerTurn < 0 || maxDuel < minDuel || dice == null)
                    return false;

                if (categories == null || scoreSlotCount <= 0 || categories.Length != scoreSlotCount)
                    return false;
                foreach (YachtPointEnum category in categories)
                    if (category == YachtPointEnum.NONE || !Enum.IsDefined(typeof(YachtPointEnum), category))
                        return false;

                int count = 0;
                foreach (var group in dice)
                {
                    if (group.prefab == null || group.prefab.FaceCount < 2
                        || group.count < 1 || group.count > diceCount - count)
                        return false;
                    count += group.count;
                }

                return count == diceCount;
            }

            /// <summary>Face values of each of the band's dice, in hand order (the input Null's planner takes).</summary>
            public List<int[]> DiceFaceValues()
            {
                var dice = new List<Die>(diceCount);
                CopyDiceTo(dice);
                var faces = new List<int[]>(dice.Count);
                foreach (Die die in dice)
                {
                    var values = new int[die.FaceCount];
                    for (int f = 0; f < values.Length; f++)
                        values[f] = die.GetFaceValue(f);
                    faces.Add(values);
                }

                return faces;
            }

            internal void CopyDiceTo(List<Die> destination)
            {
                destination.Clear();
                foreach (var group in dice)
                    for (int i = 0; i < group.count; i++)
                        destination.Add(group.prefab);
            }
        }

        [SerializeField] Band[] bands = Array.Empty<Band>();

        /// <summary>Every band in asset order (mirrors <c>SimBands.Default()</c>; a test keeps them equal).</summary>
        public IReadOnlyList<Band> Bands => bands ?? Array.Empty<Band>();

        public bool TrySelectBand(System.Random random, int scoreSlotCount, int duelNumber, out Band selected)
        {
            selected = null;
            if (bands == null)
                return false;

            double totalWeight = 0;
            foreach (var band in bands)
            {
                if (band == null || band.SelectionWeight <= 0
                    || duelNumber < band.MinDuel || duelNumber > band.MaxDuel)
                    continue;
                if (!band.HasValidConfiguration(scoreSlotCount))
                    return false;
                totalWeight += band.SelectionWeight;
            }

            double ticket = random.NextDouble() * totalWeight;
            foreach (var band in bands)
            {
                if (band == null || band.SelectionWeight <= 0
                    || duelNumber < band.MinDuel || duelNumber > band.MaxDuel)
                    continue;
                ticket -= band.SelectionWeight;
                if (ticket < 0)
                {
                    selected = band;
                    return true;
                }
            }

            return false;
        }
    }
}
