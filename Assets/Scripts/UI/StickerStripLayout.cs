namespace DieDiceDie.UI
{
    /// <summary>Where the sticker icons sit along the strip on a scorecard.</summary>
    public static class StickerStripLayout
    {
        /// <summary>
        /// The left edge of each of <paramref name="count"/> icons, from the left of an area <paramref name="areaWidth"/>
        /// wide. If they all fit they sit <paramref name="gap"/> apart; if not they overlap evenly so the first starts
        /// at 0 and the last ends at the right edge. Nothing ever leaves the area.
        /// </summary>
        public static float[] Xs(int count, float areaWidth, float iconSize, float gap)
        {
            if (count <= 0)
                return System.Array.Empty<float>();

            var xs = new float[count];
            float room = areaWidth - iconSize; // how far the last icon may start from the left
            float step = iconSize + gap;
            if (count > 1 && step * (count - 1) > room)
                step = room > 0f ? room / (count - 1) : 0f;
            for (int i = 0; i < count; i++)
                xs[i] = step * i;
            return xs;
        }
    }
}
