using UnityEngine;

namespace DieDiceDie.Shop
{
    /// <summary>Screen-space math for turning a crank or handle by dragging the mouse in a circle around it.</summary>
    public static class CrankMath
    {
        /// <summary>
        /// Signed change in the mouse's angle around <paramref name="pivotScreen"/>, in -180..180 degrees; clockwise
        /// on screen (y up) is positive. Callers skip steps where <see cref="IsTooCloseToPivot"/> is true: there the
        /// angle is noise.
        /// </summary>
        public static float DeltaDegrees(Vector2 pivotScreen, Vector2 prevMouse, Vector2 mouse)
        {
            Vector2 from = prevMouse - pivotScreen;
            Vector2 to = mouse - pivotScreen;
            // Atan2 angles grow counter-clockwise; DeltaAngle wraps the step to -180..180.
            float counterClockwise = Mathf.DeltaAngle(Mathf.Atan2(from.y, from.x) * Mathf.Rad2Deg,
                Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg);
            return -counterClockwise;
        }

        /// <summary>True when <paramref name="mouse"/> is within <paramref name="minPixels"/> of the pivot.</summary>
        public static bool IsTooCloseToPivot(Vector2 pivot, Vector2 mouse, float minPixels = 12f) =>
            (mouse - pivot).sqrMagnitude < minPixels * minPixels;
    }
}
