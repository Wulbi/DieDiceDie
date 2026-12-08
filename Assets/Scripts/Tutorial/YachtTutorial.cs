using System;
using System.Collections.Generic;
using DieDiceDie.Dice;
using GameLogic.Enum;

namespace DieDiceDie.Tutorial
{
    internal sealed class YachtTutorial
    {
        public enum Step { Inactive, FirstRoll, RollingFirst, Keep, Reroll, RollingAgain, Score, Complete }

        static readonly int[] FirstHand = { 3, 3, 1, 4, 6 };
        static readonly int[] RerolledValues = { 3, 2, 5 };

        public Step Current { get; private set; }
        public bool Active => Current != Step.Inactive;
        public bool CanRoll => Current is Step.FirstRoll or Step.Reroll;
        public bool CanKeep => Current is Step.Keep or Step.Reroll;
        public bool CanScore => Current == Step.Score;
        public bool Complete => Current == Step.Complete;

        public string Instruction => Current switch
        {
            Step.FirstRoll => Localization.Get("tutorial.first_roll"),
            Step.RollingFirst or Step.RollingAgain => Localization.Get("tutorial.rolling"),
            Step.Keep => Localization.Get("tutorial.keep"),
            Step.Reroll => Localization.Get("tutorial.reroll"),
            Step.Score => Localization.Get("tutorial.score", YachtScoreRules.GetDisplayName(YachtPointEnum.THREES)),
            Step.Complete => Localization.Get("tutorial.complete"),
            _ => string.Empty
        };

        public bool CanUseTemplates(IReadOnlyList<Die> templates)
        {
            if (templates == null || templates.Count != FirstHand.Length)
                return false;

            for (int i = 0; i < templates.Count; i++)
            {
                if (templates[i] == null || FindFace(templates[i], FirstHand[i]) < 0)
                    return false;
                if (i >= 2 && FindFace(templates[i], RerolledValues[i - 2]) < 0)
                    return false;
            }
            return true;
        }

        public void Start() => Current = Step.FirstRoll;
        public void Stop() => Current = Step.Inactive;
        public void FinishScore() => Current = Step.Complete;

        public int[] GetSelectedFaces(IReadOnlyList<Die> dice)
        {
            int[] values = Current == Step.FirstRoll ? FirstHand : RerolledValues;
            var faces = new int[values.Length];
            int next = 0;
            foreach (Die die in dice)
            {
                if (die == null || die.IsFixed)
                    continue;
                if (next >= faces.Length)
                    return null;
                int face = FindFace(die, values[next]);
                if (face < 0)
                    return null;
                faces[next++] = face;
            }
            return next == faces.Length ? faces : null;
        }

        public void StartRoll()
        {
            Current = Current == Step.FirstRoll ? Step.RollingFirst : Step.RollingAgain;
        }

        public bool SettleRoll(int resultCount)
        {
            if (resultCount != FirstHand.Length)
                return false;
            switch (Current)
            {
                case Step.RollingFirst:
                    Current = Step.Keep;
                    return true;
                case Step.RollingAgain:
                    Current = Step.Score;
                    return true;
                default:
                    return false;
            }
        }

        public bool UpdateKeeps(IReadOnlyList<Die> fixedDice)
        {
            if (!CanKeep)
                return false;
            bool correctKeeps = fixedDice.Count == 2;
            foreach (Die die in fixedDice)
                correctKeeps &= die != null && die.TopValue == 3;

            Step next = correctKeeps ? Step.Reroll : Step.Keep;
            if (next == Current)
                return false;
            Current = next;
            return true;
        }

        static int FindFace(Die die, int value)
        {
            for (int i = 0; i < die.FaceCount; i++)
                if (die.GetFaceValue(i) == value)
                    return i;
            return -1;
        }
    }
}
