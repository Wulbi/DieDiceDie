using System.Globalization;
using UnityEngine;

namespace DieDiceDie.UI
{
    /// <summary>What the die tooltip says, when it shows, and where it sits.</summary>
    public static class DieTooltip
    {
        public static string Kind(int faceCount) => "D" + faceCount.ToString(CultureInfo.InvariantCulture);

        /// <summary>Only a die that has landed has a face to report: a rolling die shows nothing rather than 0.</summary>
        public static bool ShouldShow(bool isSettled, bool isRolling, int topValue)
            => isSettled && !isRolling && topValue > 0;

        /// <summary>
        /// The tooltip's bottom-left corner, in the same space as <paramref name="die"/> (origin bottom-left of
        /// <paramref name="screen"/>). Centred above the die, <paramref name="offset"/> away; below it when there is no
        /// room above; never off the left or right edge.
        /// </summary>
        public static Vector2 Place(Vector2 die, Vector2 size, Vector2 screen, float offset)
        {
            float x = Mathf.Clamp(die.x - size.x * 0.5f, 0f, Mathf.Max(0f, screen.x - size.x));
            return new Vector2(x, IsBelow(die, size, screen, offset) ? die.y - offset - size.y : die.y + offset);
        }

        public static bool IsBelow(Vector2 die, Vector2 size, Vector2 screen, float offset)
            => die.y + offset + size.y > screen.y;
    }
}
