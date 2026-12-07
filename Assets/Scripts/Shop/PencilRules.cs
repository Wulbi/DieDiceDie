using System.Collections.Generic;
using DieDiceDie.Score;

namespace DieDiceDie.Shop
{
    /// <summary>Validation shared by the number, special and face pencils.</summary>
    public static class PencilRules
    {
        /// <summary>A number category can be written for 1..min(maxFace, MaxNumberFace).</summary>
        public static bool IsValidNumber(int n, int maxFace) =>
            n >= 1 && n <= System.Math.Min(maxFace, YachtScoreRules.MaxNumberFace);

        public static bool IsValidFaceValue(int value, int faceCount) => value >= 1 && value <= faceCount;

        /// <summary>The special-pencil pool: every weighted category except number slots (those belong to the number pencil).</summary>
        public static CategoryOfferWeight[] SpecialWeights(IReadOnlyList<CategoryOfferWeight> all)
        {
            var result = new List<CategoryOfferWeight>();
            if (all == null)
                return result.ToArray();
            foreach (CategoryOfferWeight w in all)
            {
                if (!YachtScoreRules.IsNumberCategory(w.category))
                    result.Add(w);
            }

            return result.ToArray();
        }
    }
}
