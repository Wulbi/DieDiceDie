using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>Matte rounded UI stock with a fine border and a short contact shadow.</summary>
    [AddComponentMenu("UI/DieDiceDie/Menu Surface")]
    public sealed class MenuSurface : Image
    {
        [SerializeField, Min(0f)] float cornerRadius = 14f;
        [SerializeField, Min(0f)] float borderWidth = 1.5f;
        [SerializeField] Color borderColor = new Color(0.60f, 0.51f, 0.35f);
        [SerializeField, Min(0f)] float shadowDepth = 3f;

        public override Texture mainTexture => Texture2D.whiteTexture;

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            Rect rect = GetPixelAdjustedRect();
            if (rect.width <= 0f || rect.height <= 0f)
                return;

            float radius = Mathf.Clamp(cornerRadius, 0f, Mathf.Min(rect.width, rect.height) * 0.5f);
            if (shadowDepth > 0f)
            {
                var shadow = rect;
                shadow.y -= shadowDepth;
                shadow.xMin -= 1f;
                shadow.xMax += 1f;
                DrawRound(helper, shadow, radius + 1f, new Color(0f, 0f, 0f, color.a * 0.10f));
                shadow = rect;
                shadow.y -= shadowDepth * 0.6f;
                DrawRound(helper, shadow, radius, new Color(0f, 0f, 0f, color.a * 0.18f));
            }

            float width = Mathf.Clamp(borderWidth, 0f, Mathf.Min(rect.width, rect.height) * 0.5f);
            if (width > 0f)
            {
                Color edge = borderColor;
                edge.a *= color.a;
                DrawRound(helper, rect, radius, edge);
                rect.xMin += width;
                rect.xMax -= width;
                rect.yMin += width;
                rect.yMax -= width;
            }
            DrawRound(helper, rect, Mathf.Max(0f, radius - width), color);
        }

        static void DrawRound(VertexHelper helper, Rect rect, float radius, Color tint)
        {
            if (rect.width <= 0f || rect.height <= 0f)
                return;
            const int segments = 8;
            int center = helper.currentVertCount;
            helper.AddVert(rect.center, tint, Vector2.zero);
            for (int corner = 0; corner < 4; corner++)
            {
                Vector2 origin = new Vector2(corner == 0 || corner == 3 ? rect.xMax - radius : rect.xMin + radius,
                    corner < 2 ? rect.yMax - radius : rect.yMin + radius);
                for (int i = 0; i <= segments; i++)
                {
                    float angle = (corner * 90f + i * 90f / segments) * Mathf.Deg2Rad;
                    helper.AddVert(origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius,
                        tint, Vector2.zero);
                }
            }
            int count = 4 * (segments + 1);
            for (int i = 0; i < count; i++)
                helper.AddTriangle(center, center + 1 + i, center + 1 + (i + 1) % count);
        }
    }
}
