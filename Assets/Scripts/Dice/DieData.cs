using System;
using UnityEngine;

namespace DieDiceDie.Dice
{
    [Serializable]
    public class DieData
    {
        [SerializeField, Min(2)] int faceCount = 6;
        [SerializeField] int[] faceValues = { 1, 2, 3, 4, 5, 6 };

        public int FaceCount => faceCount;
        public int[] FaceValues => faceValues;

        public int this[int faceIndex] => GetFaceValue(faceIndex);

        public int GetFaceValue(int faceIndex)
        {
            if (faceIndex < 0 || faceIndex >= faceCount)
                throw new ArgumentOutOfRangeException(nameof(faceIndex));

            return faceValues[faceIndex];
        }

        public void SetFaceValue(int faceIndex, int value)
        {
            if (faceIndex < 0 || faceIndex >= faceCount)
                throw new ArgumentOutOfRangeException(nameof(faceIndex));

            faceValues[faceIndex] = value;
        }

        public void SetFaceCount(int count)
        {
            faceCount = Mathf.Max(2, count);
            SyncFaceValuesToCount();
        }

        public void SyncFaceValuesToCount()
        {
            faceCount = Mathf.Max(2, faceCount);

            if (faceValues != null && faceValues.Length == faceCount)
                return;

            int[] resized = new int[faceCount];
            for (int i = 0; i < faceCount; i++)
                resized[i] = faceValues != null && i < faceValues.Length ? faceValues[i] : i + 1;

            faceValues = resized;
        }

        public void CopyFrom(DieData other)
        {
            if (other == null)
                return;

            faceCount = other.faceCount;
            faceValues = other.faceValues != null
                ? (int[])other.faceValues.Clone()
                : Array.Empty<int>();
            SyncFaceValuesToCount();
        }
    }
}
