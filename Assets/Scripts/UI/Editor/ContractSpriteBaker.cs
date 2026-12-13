using System;
using System.IO;
using DieDiceDie.UI;
using UnityEditor;
using UnityEngine;

namespace DieDiceDie.UI.Editor
{
    /// <summary>
    /// Draws the Contract UI sprites (DESIGN.md) into Assets/Resources/UI/Art/Contract. The sprites are plain shapes in
    /// theme colours, so they are drawn from the tokens instead of painted: change a token, bake again.
    /// Baking twice gives the same pixels (the paper grain uses a fixed seed).
    /// </summary>
    public static class ContractSpriteBaker
    {
        public const string Folder = "Assets/Resources/UI/Art/Contract";

        static readonly Color Clear = new(0f, 0f, 0f, 0f);

        [MenuItem("DieDiceDie/UI/Bake Contract Sprites")]
        public static void BakeAll()
        {
            Directory.CreateDirectory(Folder);

            // name, size, corner radius, fill, rings from the outside in, 9-slice border (left, bottom, right, top)
            Box("paper", 32, 32, 6f, CasinoTheme.Paper, null, new Vector4(8, 8, 8, 8));
            Box("frame", 48, 48, 10f, CasinoTheme.Paper,
                new[] { (CasinoTheme.GoldDark, 2f), (CasinoTheme.Gold, 4f) }, new Vector4(16, 16, 16, 16));
            Box("pill", 98, 64, 32f, CasinoTheme.Crimson,
                new[] { (CasinoTheme.GoldDark, 2f), (CasinoTheme.Gold, 4f) }, new Vector4(32, 31, 32, 31));
            // White outline: the button tints it (Ink at rest, Crimson under the pointer).
            Box("pill-quiet", 98, 64, 32f, Clear, new[] { (Color.white, 2f) }, new Vector4(32, 31, 32, 31));
            Box("pill-ghost", 98, 64, 32f, new Color32(0x0B, 0x04, 0x05, 140),
                new[] { (CasinoTheme.Gold, 2f) }, new Vector4(32, 31, 32, 31));
            Box("tab", 50, 32, 16f, CasinoTheme.Crimson, new[] { (CasinoTheme.Gold, 3f) }, new Vector4(16, 15, 16, 15));
            Box("stamp", 24, 24, 4f, Clear, new[] { (CasinoTheme.Stamp, 3f) }, new Vector4(8, 8, 8, 8));
            // The die tooltip: a paper pill 48 high with a gold rim, and the little tail under it.
            Box("pill-paper", 74, 48, 24f, CasinoTheme.Paper, new[] { (CasinoTheme.Gold, 3f) }, new Vector4(24, 23, 24, 23));
            Tail();
            // A keyboard key ("Shift", "Space"): white so the label's colour can tint it.
            Box("key", 24, 24, 5f, new Color(1f, 1f, 1f, 0.12f), new[] { (Color.white, 2f) }, new Vector4(8, 8, 8, 8));
            DashedBox("box-dashed", CasinoTheme.InkSoft);
            // A plain white tile for anything whose colour changes at run time (a dice slot: Paper, Paper-hover).
            Box("slot", 32, 32, 8f, Color.white, null, new Vector4(12, 12, 12, 12));
            // On the dark felt tray: an empty dice slot.
            DashedBox("box-dashed-light", CasinoTheme.GoldLight);
            HandCircle();
            NotePaper();
            Dots();
            CircleWhite();
            CircleSelected();
            FeltTray();
            // Pencil shop: a spiral notebook of squared paper, pencils for cards, numbered steps.
            Grid();
            Spiral();
            Memo();
            Pencil();
            Box("tile", 40, 40, 12f, Color.white, null, new Vector4(14, 14, 14, 14));
            Box("tile-line", 40, 40, 12f, Clear, new[] { (Color.white, 2.5f) }, new Vector4(14, 14, 14, 14));
            Disc("step-dot", 44, 0f);
            Disc("step-ring", 44, 2f);
            DashV();
            // Sticker printer: glossy label backing, the printer's mouth and the torn roll, kiss-cut label cards.
            Gloss();
            PrinterSlot();
            TearEdge();
            StickerCard("sticker-card", new Color32(0xFF, 0xFA, 0xF0, 255), CasinoTheme.PaperLine, true);
            StickerCard("sticker-card-selected", new Color32(0xFF, 0xF3, 0xC4, 255), CasinoTheme.GoldDark, false);
            LabelStrip();
            CircleDashed();
            ShadeLeft();
            // Settings: the two halves of a two-way toggle (white, tinted crimson when on), slider track and handle.
            HalfPill("seg-left", true);
            HalfPill("seg-right", false);
            Box("slider-track", 24, 10, 5f, CasinoTheme.PaperShade, new[] { (CasinoTheme.PaperLine, 1.5f) }, new Vector4(6, 4, 6, 4));
            Box("slider-fill", 24, 10, 5f, Color.white, null, new Vector4(6, 4, 6, 4));
            Box("slider-knob", 30, 44, 8f, CasinoTheme.Text, new[] { (CasinoTheme.GoldDark, 1.5f), (CasinoTheme.Gold, 3f) }, Vector4.zero);

            AssetDatabase.Refresh();
        }

        static void Box(string name, int width, int height, float radius, Color fill, (Color color, float width)[] rings,
            Vector4 border)
        {
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float inside = -BoxDistance(x + 0.5f, y + 0.5f, width, height, radius); // > 0 inside the shape

                    // Start with the outermost band and cross each inner boundary in turn; the fill is the last band.
                    int bands = rings?.Length ?? 0;
                    Color color = bands > 0 ? rings[0].color : fill;
                    float boundary = 0f;
                    for (int i = 0; i < bands; i++)
                    {
                        boundary += rings[i].width;
                        Color next = i + 1 < bands ? rings[i + 1].color : fill;
                        color = Mix(color, next, Mathf.Clamp01(inside - boundary + 0.5f));
                    }
                    color.a *= Mathf.Clamp01(inside + 0.5f);
                    pixels[y * width + x] = color;
                }
            Write(name, width, height, pixels, border);
        }

        // Crossing from one band to the next. A clear band fades the other one out instead of darkening it.
        static Color Mix(Color from, Color to, float t)
        {
            if (to.a <= 0f)
                return new Color(from.r, from.g, from.b, from.a * (1f - t));
            if (from.a <= 0f)
                return new Color(to.r, to.g, to.b, to.a * t);
            return Color.Lerp(from, to, t);
        }

        // Signed distance to a rounded box centred in a width x height texture: negative inside.
        static float BoxDistance(float x, float y, float width, float height, float radius)
        {
            float qx = Mathf.Abs(x - width * 0.5f) - (width * 0.5f - radius);
            float qy = Mathf.Abs(y - height * 0.5f) - (height * 0.5f - radius);
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        // 8 on / 6 off along every edge. Use with Image.Type.Tiled so the dashes repeat instead of stretching:
        // the 28px middle holds exactly two periods.
        /// <summary>A gold triangle pointing down, 18 wide and 10 high.</summary>
        static void Tail()
        {
            const int width = 18, height = 10;
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    // Half-width of the triangle at this row: 0 at the bottom tip, width/2 at the top.
                    float half = (y + 0.5f) / height * (width * 0.5f);
                    float inside = half - Mathf.Abs(x + 0.5f - width * 0.5f);
                    Color color = CasinoTheme.Gold;
                    color.a = Mathf.Clamp01(inside + 0.5f);
                    pixels[y * width + x] = color;
                }
            Write("tail", width, height, pixels, Vector4.zero);
        }

        static void DashedBox(string name, Color ink)
        {
            const int size = 52, corner = 12;
            const float radius = 6f, line = 2f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float inside = -BoxDistance(x + 0.5f, y + 0.5f, size, size, radius);
                    float alpha = Mathf.Clamp01(inside + 0.5f) * Mathf.Clamp01(line - inside + 0.5f);
                    bool middleX = x >= corner && x < size - corner, middleY = y >= corner && y < size - corner;
                    if (middleX && (x - corner) % 14 >= 8 || middleY && (y - corner) % 14 >= 8)
                        alpha = 0f;
                    Color color = ink;
                    color.a = alpha;
                    pixels[y * size + x] = color;
                }
            Write(name, size, size, pixels, new Vector4(corner, corner, corner, corner));
        }

        /// <summary>Squared paper (Image.Type.Tiled): a 34px cell of #F3EFE2 with a faint blue line along its top and
        /// left edge.</summary>
        static void Grid()
        {
            const int size = 34;
            const float line = 1.5f;
            Color paper = new Color32(0xF3, 0xEF, 0xE2, 255), blue = new Color32(0x2A, 0x5F, 0xB0, 255);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float fromTop = size - 1 - y;
                    float cover = Mathf.Max(Mathf.Clamp01(line - fromTop), Mathf.Clamp01(line - x));
                    pixels[y * size + x] = Color.Lerp(paper, blue, 0.13f * cover);
                }
            Write("bg-grid", size, size, pixels, Vector4.zero);
        }

        /// <summary>One turn of a notebook's spiral (tile it down the left edge): a punched hole and the wire loop
        /// that comes round the edge into it.</summary>
        static void Spiral()
        {
            const int width = 56, height = 46;
            Color hole = new Color32(0x2B, 0x1C, 0x14, 255), light = new Color32(0xC9, 0xC4, 0xB8, 255), dark = new Color32(0x77, 0x73, 0x6B, 255);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f, fromTop = height - (y + 0.5f);
                    Color color = hole;
                    color.a = Mathf.Clamp01(9f - new Vector2(px - 42f, fromTop - 22f).magnitude + 0.5f);
                    if (px < 38f && fromTop >= 16f && fromTop < 27f)
                        color = fromTop < 19f ? light : dark;
                    pixels[y * width + x] = color;
                }
            Write("spiral", width, height, pixels, Vector4.zero);
        }

        /// <summary>A yellow memo slip with a hard shadow to its lower right.</summary>
        static void Memo()
        {
            const int width = 43, height = 44, dx = 3, dy = 4;
            Color slip = new Color32(0xFF, 0xF7, 0xC9, 255);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int fromTop = height - 1 - y;
                    bool onSlip = x < width - dx && fromTop < height - dy;
                    bool onShadow = x >= dx && fromTop >= dy;
                    pixels[y * width + x] = onSlip ? slip : onShadow ? new Color(0f, 0f, 0f, 0.14f) : Clear;
                }
            Write("memo", width, height, pixels, new Vector4(8, 8 + dy, 8 + dx, 8));
        }

        /// <summary>
        /// A pencil lying on its side, 112 high, in three layers that slice left/right so it can be any length:
        /// "pencil-card" (pink eraser 26, grey ferrule 18, and the sharpened wood of the 56px tip), "pencil-body"
        /// (the middle of the barrel, white — tint it) and "pencil-bands" (the 9px stripes along the barrel and the
        /// lead at the very tip, white — tint them the pencil's colour).
        /// </summary>
        static void Pencil()
        {
            const int width = 160, height = 112;
            const float eraser = 26f, ferrule = 44f, tip = 56f, lead = 20f, band = 9f;
            Color pink = new Color32(0xE7, 0x9A, 0xA0, 255), grey = new Color32(0xB9, 0xB3, 0xA8, 255), wood = new Color32(0xE8, 0xC7, 0x9A, 255);
            var card = new Color[width * height];
            var body = new Color[width * height];
            var bands = new Color[width * height];
            float slant = tip / Mathf.Sqrt(tip * tip + height * height * 0.25f);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float fromTip = width - px;
                    // Inside the outline: the barrel is a rectangle, the tip narrows to a point at mid-height.
                    float inside = fromTip >= tip ? 1f
                        : Mathf.Clamp01((height * 0.5f * fromTip / tip - Mathf.Abs(py - height * 0.5f)) * slant + 0.5f);
                    bool barrel = px >= ferrule && fromTip >= tip;
                    bool stripe = py < band || py >= height - band;

                    Color c = px < eraser ? pink : px < ferrule ? grey : !barrel && fromTip >= lead ? wood : Clear;
                    c.a *= inside;
                    card[y * width + x] = c;
                    body[y * width + x] = new Color(1f, 1f, 1f, barrel && !stripe ? 1f : 0f);
                    bands[y * width + x] = new Color(1f, 1f, 1f, barrel && stripe ? 1f : fromTip < lead ? inside : 0f);
                }
            var slice = new Vector4(48, 0, 60, 0);
            Write("pencil-card", width, height, card, slice);
            Write("pencil-body", width, height, body, slice);
            Write("pencil-bands", width, height, bands, slice);
        }

        /// <summary>Glossy backing paper (Image.Type.Tiled): #EFE6CF with a 3px white sheen running down-right at 45°,
        /// about every 26px.</summary>
        static void Gloss()
        {
            const int size = 37;
            float period = size * 2f / Mathf.Sqrt(2f) / 2f; // two stripes cross a tile, so it repeats without a seam
            Color paper = new Color32(0xEF, 0xE6, 0xCF, 255);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float along = Mathf.Repeat((x + 0.5f + size - (y + 0.5f)) / Mathf.Sqrt(2f), period);
                    float cover = Mathf.Clamp01(Mathf.Min(along + 0.5f, 3f - along + 0.5f));
                    pixels[y * size + x] = Color.Lerp(paper, Color.white, 0.5f * cover);
                }
            Write("bg-gloss", size, size, pixels, Vector4.zero);
        }

        /// <summary>The label printer's mouth: a dark bar whose lower corners are rounded (14).</summary>
        static void PrinterSlot()
        {
            const int width = 44, height = 22;
            const float radius = 14f;
            Color top = new Color32(0x3A, 0x2A, 0x22, 255), bottom = new Color32(0x14, 0x0C, 0x08, 255);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    // Only the lower corners are round: measure against a box that runs off the top.
                    float inside = -BoxDistance(px, py, width, height + radius, radius);
                    Color color = Color.Lerp(bottom, top, py / height);
                    color.a = Mathf.Clamp01(inside + 0.5f);
                    pixels[y * width + x] = color;
                }
            Write("printer-slot", width, height, pixels, new Vector4(radius, radius, radius, 0f));
        }

        /// <summary>The torn end of the label roll (Image.Type.Tiled): one downward tooth, 16 wide and 10 high.</summary>
        static void TearEdge()
        {
            const int width = 16, height = 10;
            Color paper = new Color32(0xFF, 0xFA, 0xF0, 230);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float fromTop = height - (y + 0.5f);
                    float tooth = height * (1f - Mathf.Abs(x + 0.5f - width * 0.5f) / (width * 0.5f));
                    Color color = paper;
                    color.a *= Mathf.Clamp01(tooth - fromTop + 0.5f);
                    pixels[y * width + x] = color;
                }
            Write("tear-edge", width, height, pixels, Vector4.zero);
        }

        /// <summary>
        /// A label on its backing sheet, at the size the sticker printer shows it (not sliced): rounded 26, a 2px cut
        /// line (dashed = kiss-cut, solid once picked), a hard shadow 5 below, and the top-right 54px corner peeled
        /// back so the backing shows through.
        /// </summary>
        static void StickerCard(string name, Color fill, Color line, bool dashed)
        {
            const int width = 432, height = 470, shadow = 5, peel = 54;
            const float radius = 26f, lineWidth = 2f;
            int body = height - shadow;
            Color flap = new Color32(0xCF, 0xC3, 0xA6, 255);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float inside = -BoxDistance(px, py - shadow, width, body, radius);
                    float under = -BoxDistance(px, py, width, body, radius);
                    float u = px - (width - peel), v = height - py; // inside the peeled corner: u right, v down
                    bool corner = u >= 0f && v < peel;

                    Color color = fill;
                    float alpha = Mathf.Clamp01(inside + 0.5f);
                    float onLine = Mathf.Clamp01(lineWidth - inside + 0.5f);
                    if (dashed && onLine > 0f)
                    {
                        bool straightX = px >= radius && px < width - radius, straightY = py - shadow >= radius && py - shadow < body - radius;
                        if (straightX && Mathf.Repeat(px - radius, 14f) >= 8f || straightY && Mathf.Repeat(py - shadow - radius, 14f) >= 8f)
                            onLine = 0f;
                    }
                    if (corner)
                    {
                        // Above the fold the label is gone; below it is the label's underside, folded over.
                        alpha = u - v > 0.5f ? 0f : Mathf.Clamp01(v - u + 0.5f);
                        color = Mathf.Abs(u - v) < 1.5f ? CasinoTheme.PaperLine : flap;
                        onLine = 0f;
                    }
                    color = Color.Lerp(color, line, onLine);

                    float shade = 0.12f * Mathf.Clamp01(under + 0.5f) * (corner ? 0f : 1f);
                    float outAlpha = alpha + shade * (1f - alpha);
                    Color result = outAlpha > 0f ? Color.Lerp(Color.black, color, alpha / outAlpha) : Clear;
                    result.a = outAlpha;
                    pixels[y * width + x] = result;
                }
            Write(name, width, height, pixels, Vector4.zero);
        }

        /// <summary>The strip of stickers already owned: a white pill 84 high with a 2px ink edge and a 4px shadow.</summary>
        static void LabelStrip()
        {
            const int width = 88, height = 88, shadow = 4;
            const float radius = 42f, lineWidth = 2f;
            int body = height - shadow;
            Color fill = new Color32(0xFF, 0xFA, 0xF0, 255);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float inside = -BoxDistance(px, py - shadow, width, body, radius);
                    float under = -BoxDistance(px, py, width, body, radius);
                    float alpha = Mathf.Clamp01(inside + 0.5f);
                    Color color = Color.Lerp(fill, CasinoTheme.Ink, Mathf.Clamp01(lineWidth - inside + 0.5f));
                    float shade = 0.14f * Mathf.Clamp01(under + 0.5f);
                    float outAlpha = alpha + shade * (1f - alpha);
                    Color result = outAlpha > 0f ? Color.Lerp(Color.black, color, alpha / outAlpha) : Clear;
                    result.a = outAlpha;
                    pixels[y * width + x] = result;
                }
            Write("label-strip", width, height, pixels, new Vector4(43f, radius + shadow, 43f, radius));
        }

        /// <summary>Where the next sticker will go: a 52px crimson circle drawn in twelve dashes.</summary>
        static void CircleDashed()
        {
            const int size = 52;
            const float lineWidth = 2f;
            var pixels = new Color[size * size];
            float radius = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - radius, dy = y + 0.5f - radius;
                    float inside = radius - Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(inside + 0.5f) * Mathf.Clamp01(lineWidth - inside + 0.5f);
                    if (Mathf.Repeat(Mathf.Atan2(dy, dx) / (2f * Mathf.PI) * 12f, 1f) >= 0.6f)
                        alpha = 0f;
                    Color color = CasinoTheme.Crimson;
                    color.a = alpha;
                    pixels[y * size + x] = color;
                }
            Write("circle-dashed", size, size, pixels, Vector4.zero);
        }

        /// <summary>One half of a white pill 56 high (28 radius), cut down the middle: the rounded end plus 4px of flat.</summary>
        static void HalfPill(string name, bool leftHalf)
        {
            const int width = 32, height = 56;
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    // Sample a full pill twice as wide; the right half mirrors the left.
                    float px = (leftHalf ? x : width * 2 - 1 - (x + width)) + 0.5f;
                    float inside = -BoxDistance(px, y + 0.5f, width * 2, height, height * 0.5f);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(inside + 0.5f));
                }
            Write(name, width, height, pixels, leftHalf ? new Vector4(28, 27, 2, 27) : new Vector4(2, 27, 28, 27));
        }

        /// <summary>The title's shade (stretch it over the left 960px): near-black at the left edge, clear at the right.</summary>
        static void ShadeLeft()
        {
            const int width = 240, height = 4;
            // (position, alpha) stops of the mock's gradient across the left half of the screen.
            var stops = new[] { (0f, 0.96f), (0.4f, 0.9f), (0.72f, 0.35f), (1f, 0f) };
            var pixels = new Color[width * height];
            for (int x = 0; x < width; x++)
            {
                float t = x / (width - 1f), alpha = 0f;
                for (int i = 1; i < stops.Length; i++)
                    if (t <= stops[i].Item1)
                    {
                        alpha = Mathf.Lerp(stops[i - 1].Item2, stops[i].Item2, Mathf.InverseLerp(stops[i - 1].Item1, stops[i].Item1, t));
                        break;
                    }
                for (int y = 0; y < height; y++)
                    pixels[y * width + x] = new Color(8f / 255f, 2f / 255f, 3f / 255f, alpha);
            }
            Write("shade-left", width, height, pixels, Vector4.zero);
        }

        /// <summary>A white disc (<paramref name="ring"/> 0) or a white ring that wide.</summary>
        static void Disc(string name, int size, float ring)
        {
            var pixels = new Color[size * size];
            float radius = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float inside = radius - new Vector2(x + 0.5f - radius, y + 0.5f - radius).magnitude;
                    float alpha = Mathf.Clamp01(inside + 0.5f);
                    if (ring > 0f)
                        alpha *= Mathf.Clamp01(ring - inside + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            Write(name, size, size, pixels, Vector4.zero);
        }

        /// <summary>A vertical dash (Image.Type.Tiled): 8 on, 6 off.</summary>
        static void DashV()
        {
            const int width = 2, height = 14;
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = new Color(1f, 1f, 1f, height - 1 - y < 8 ? 1f : 0f);
            Write("dash-v", width, height, pixels, Vector4.zero);
        }

        /// <summary>The dice gacha backdrop tile (use Image.Type.Tiled): a faint crimson dot in the middle and a
        /// gold one split over the four corners, so the two colours alternate every 28px.</summary>
        static void Dots()
        {
            const int size = 56;
            const float radius = 7.5f;
            Color crimson = CasinoTheme.Crimson, gold = CasinoTheme.Gold;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float middle = new Vector2(px - size * 0.5f, py - size * 0.5f).magnitude;
                    float corner = new Vector2(Mathf.Min(px, size - px), Mathf.Min(py, size - py)).magnitude;
                    Color color = middle < corner ? crimson : gold;
                    color.a = (middle < corner ? 0.07f : 0.12f) * Mathf.Clamp01(radius - Mathf.Min(middle, corner) + 0.5f);
                    pixels[y * size + x] = color;
                }
            Write("bg-dots", size, size, pixels, Vector4.zero);
        }

        /// <summary>The white circle an offered die sits in: 196 across, lit from the upper left, a Paper-line rim
        /// and a soft shadow 8px below (so the sprite is 196 x 204 with the circle at the top).</summary>
        static void CircleWhite()
        {
            const int width = 196, height = 204, drop = 8;
            const float radius = 98f, rim = 3f;
            Color edge = new Color32(0xF3, 0xED, 0xE0, 255);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    // Texture rows run bottom-up: the circle's centre is `drop` above the shadow's.
                    float px = x + 0.5f, py = y + 0.5f;
                    float inside = radius - new Vector2(px - radius, py - (radius + drop)).magnitude;
                    float shadow = radius - new Vector2(px - radius, py - radius).magnitude;
                    Color color = new Color(0f, 0f, 0f, 0.14f * Mathf.Clamp01(shadow + 0.5f));

                    // Highlight centred at 38% / 30% from the top left, white out to 55% of the way, then toward the edge tone.
                    float glow = new Vector2(px - width * 0.38f, py - (drop + 2f * radius * 0.70f)).magnitude / (2f * radius);
                    Color face = Color.Lerp(Color.white, edge, Mathf.InverseLerp(0.55f, 1f, glow));
                    Color disc = Color.Lerp(CasinoTheme.PaperLine, face, Mathf.Clamp01(inside - rim + 0.5f));
                    float cover = Mathf.Clamp01(inside + 0.5f);
                    color = new Color(Mathf.Lerp(color.r, disc.r, cover), Mathf.Lerp(color.g, disc.g, cover),
                        Mathf.Lerp(color.b, disc.b, cover), Mathf.Lerp(color.a, 1f, cover));
                    pixels[y * width + x] = color;
                }
            Write("circle-white", width, height, pixels, Vector4.zero);
        }

        /// <summary>The ring around the chosen offer, 240 across with a 196 hole: gold 4, gold-dark 2, then a
        /// Paper-hover band down to the circle's rim.</summary>
        static void CircleSelected()
        {
            const int size = 240;
            const float radius = 120f, hole = 97f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float inside = radius - new Vector2(x + 0.5f - radius, y + 0.5f - radius).magnitude;
                    Color color = Color.Lerp(CasinoTheme.Gold, CasinoTheme.GoldDark, Mathf.Clamp01(inside - 4f + 0.5f));
                    color = Color.Lerp(color, CasinoTheme.PaperHover, Mathf.Clamp01(inside - 6f + 0.5f));
                    color.a = Mathf.Clamp01(inside + 0.5f) * Mathf.Clamp01(radius - hole - inside + 0.5f);
                    pixels[y * size + x] = color;
                }
            Write("circle-selected", size, size, pixels, Vector4.zero);
        }

        /// <summary>The tray the owned dice sit in: deep crimson felt, a gold rim and a shadow falling in from the top edge.</summary>
        static void FeltTray()
        {
            const int size = 64, slice = 24;
            const float radius = 16f, dark = 2f, gold = 3f, shade = 14f;
            Color felt = new Color32(0x5A, 0x08, 0x10, 255);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float inside = -BoxDistance(x + 0.5f, y + 0.5f, size, size, radius);
                    // Depth below the inner top edge (rows run bottom-up); the shadow is strongest right under the rim.
                    float depth = size - (y + 0.5f) - (dark + gold);
                    Color fill = Color.Lerp(felt, Color.black, 0.45f * Mathf.Clamp01(1f - depth / shade));
                    Color color = Color.Lerp(CasinoTheme.GoldDark, CasinoTheme.Gold, Mathf.Clamp01(inside - dark + 0.5f));
                    color = Color.Lerp(color, fill, Mathf.Clamp01(inside - dark - gold + 0.5f));
                    color.a = Mathf.Clamp01(inside + 0.5f);
                    pixels[y * size + x] = color;
                }
            Write("felt-tray", size, size, pixels, new Vector4(slice, slice, slice, slice));
        }

        // A circle drawn by hand around a score: a tilted ellipse whose line swells and thins.
        static void HandCircle()
        {
            const int width = 84, height = 58;
            var pixels = new Color[width * height];
            float rx = width * 0.5f - 4f, ry = height * 0.5f - 5f;
            float cos = Mathf.Cos(-0.07f), sin = Mathf.Sin(-0.07f);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f - width * 0.5f, py = y + 0.5f - height * 0.5f;
                    float ux = px * cos - py * sin, uy = px * sin + py * cos;
                    float angle = Mathf.Atan2(uy / ry, ux / rx);
                    // Approximate distance to the ellipse outline in pixels.
                    float k = Mathf.Sqrt(ux * ux / (rx * rx) + uy * uy / (ry * ry));
                    float distance = Mathf.Abs(k - 1f) * new Vector2(ux, uy).magnitude / Mathf.Max(k, 0.0001f);
                    float half = 1.5f + 0.55f * Mathf.Sin(angle * 2f + 1.1f) + 0.25f * Mathf.Sin(angle * 5f);
                    Color color = CasinoTheme.Stamp;
                    color.a = Mathf.Clamp01(half - distance + 0.5f) * 0.92f;
                    pixels[y * width + x] = color;
                }
            Write("hand-circle", width, height, pixels, Vector4.zero);
        }

        // One whole scorecard sheet, 400 x 964, not sliced: grain, two folds, the red margin line and a folded corner.
        static void NotePaper()
        {
            const int width = 400, height = 964, ear = 44;
            var random = new System.Random(7);
            var edgeTone = new Color32(0xE9, 0xE2, 0xD1, 255);
            var grain = new Color(0.47f, 0.37f, 0.24f);
            var pixels = new Color[width * height];

            // Coarse noise, blurred by sampling a small grid: paper fibres are bigger than a pixel.
            const int cell = 3;
            int gw = width / cell + 2, gh = height / cell + 2;
            var noise = new float[gw * gh];
            for (int i = 0; i < noise.Length; i++)
                noise[i] = (float)random.NextDouble();

            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int fromTop = height - 1 - y;
                    float u = (x + 0.5f) / width - 0.5f, v = (y + 0.5f) / height - 0.5f;
                    Color color = Color.Lerp(CasinoTheme.Note, edgeTone, Mathf.Clamp01((u * u + v * v) * 2.4f));

                    float gx = (float)x / cell, gy = (float)y / cell;
                    int ix = (int)gx, iy = (int)gy;
                    float fx = gx - ix, fy = gy - iy;
                    float coarse = Mathf.Lerp(Mathf.Lerp(noise[iy * gw + ix], noise[iy * gw + ix + 1], fx),
                        Mathf.Lerp(noise[(iy + 1) * gw + ix], noise[(iy + 1) * gw + ix + 1], fx), fy);
                    float fine = (float)random.NextDouble();
                    color = Color.Lerp(color, grain, 0.05f * coarse + 0.03f * fine);

                    // Folds at one third and two thirds: a shadow above the crease, a highlight below it.
                    foreach (int crease in new[] { height / 3, height * 2 / 3 })
                    {
                        int offset = fromTop - crease;
                        if (offset < 0 && offset >= -6)
                            color = Color.Lerp(color, Color.black, 0.07f * (1f + offset / 6f));
                        else if (offset >= 0 && offset < 9)
                            color = Color.Lerp(color, Color.white, 0.55f * (1f - offset / 9f));
                    }

                    if (x >= 27 && x <= 28)
                        color = Color.Lerp(color, CasinoTheme.Stamp, 0.45f);

                    // Bottom-right corner: the outer half is cut away, the inner half is the paper folded over.
                    int right = width - 1 - x;
                    if (right < ear && y < ear)
                    {
                        float diagonal = (ear - right) - y; // > 0 on the cut side
                        if (diagonal > 0.5f)
                            color = Clear;
                        else
                        {
                            float fold = Mathf.Clamp01(-diagonal / ear);
                            color = Color.Lerp(new Color32(0xCF, 0xC6, 0xB2, 255), new Color32(0xEC, 0xE6, 0xD8, 255), fold);
                            color.a = Mathf.Clamp01(-diagonal + 0.5f);
                        }
                    }
                    else if (right < ear + 5 && y < ear + 5 && (right >= ear || y >= ear))
                    {
                        // A soft shadow where the folded corner lies on the sheet.
                        float near = Mathf.Min(right >= ear ? right - ear : 99, y >= ear ? y - ear : 99);
                        color = Color.Lerp(color, Color.black, 0.10f * (1f - near / 5f));
                    }

                    pixels[y * width + x] = color;
                }
            Write("note-paper", width, height, pixels, Vector4.zero);
        }

        static void Write(string name, int width, int height, Color[] pixels, Vector4 border)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply();
            string path = $"{Folder}/{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spritePixelsPerUnit = 100f;
            settings.spriteBorder = border;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.alphaIsTransparency = true;
            settings.mipmapEnabled = false;
            settings.filterMode = FilterMode.Bilinear;
            settings.wrapMode = TextureWrapMode.Clamp;
            settings.npotScale = TextureImporterNPOTScale.None;
            settings.readable = false;
            importer.SetTextureSettings(settings);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }
    }
}
