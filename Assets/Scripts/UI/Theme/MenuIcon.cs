using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    public enum MenuIconKind { Settings, Back, Close }

    /// <summary>Consistent, font-independent navigation pictograms rendered directly by uGUI.</summary>
    [AddComponentMenu("UI/DieDiceDie/Menu Icon")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MenuIcon : MaskableGraphic
    {
        [SerializeField] MenuIconKind kind;

        public MenuIconKind Kind
        {
            get => kind;
            set { kind = value; SetVerticesDirty(); }
        }

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            Rect rect = GetPixelAdjustedRect();
            float side = Mathf.Min(rect.width, rect.height);
            var square = new Rect(rect.center - Vector2.one * side * 0.5f, Vector2.one * side);
            if (kind == MenuIconKind.Settings)
                DrawGear(helper, square);
            else if (kind == MenuIconKind.Close)
            {
                DrawStroke(helper, square, new Vector2(0.25f, 0.25f), new Vector2(0.75f, 0.75f), 0.12f);
                DrawStroke(helper, square, new Vector2(0.25f, 0.75f), new Vector2(0.75f, 0.25f), 0.12f);
            }
            else
            {
                AddTriangle(helper, square, new Vector2(0.15f, 0.5f), new Vector2(0.51f, 0.82f),
                    new Vector2(0.51f, 0.18f));
                AddQuad(helper, square, new Vector2(0.45f, 0.42f), new Vector2(0.45f, 0.58f),
                    new Vector2(0.85f, 0.58f), new Vector2(0.85f, 0.42f));
            }
        }

        void DrawGear(VertexHelper helper, Rect rect)
        {
            const int teeth = 8;
            const int count = teeth * 4;
            for (int i = 0; i < count; i++)
            {
                int step = i % 4;
                float angle = (i / 4 * 45f + (step == 0 ? -22.5f : step == 1 ? -12f : step == 2 ? 12f : 22.5f))
                    * Mathf.Deg2Rad;
                float radius = step == 1 || step == 2 ? 0.47f : 0.36f;
                Vector2 axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                helper.AddVert(rect.center + axis * rect.width * radius, color, Vector2.zero);
                helper.AddVert(rect.center + axis * rect.width * 0.18f, color, Vector2.zero);
            }
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                helper.AddTriangle(i * 2, i * 2 + 1, next * 2 + 1);
                helper.AddTriangle(i * 2, next * 2 + 1, next * 2);
            }
        }

        void DrawStroke(VertexHelper helper, Rect rect, Vector2 from, Vector2 to, float width)
        {
            Vector2 direction = (to - from).normalized;
            Vector2 normal = new Vector2(-direction.y, direction.x) * width * 0.5f;
            AddQuad(helper, rect, from - normal, from + normal, to + normal, to - normal);
        }

        void AddQuad(VertexHelper helper, Rect rect, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            int start = helper.currentVertCount;
            AddVertex(helper, rect, a); AddVertex(helper, rect, b);
            AddVertex(helper, rect, c); AddVertex(helper, rect, d);
            helper.AddTriangle(start, start + 1, start + 2);
            helper.AddTriangle(start, start + 2, start + 3);
        }

        void AddTriangle(VertexHelper helper, Rect rect, Vector2 a, Vector2 b, Vector2 c)
        {
            int start = helper.currentVertCount;
            AddVertex(helper, rect, a); AddVertex(helper, rect, b); AddVertex(helper, rect, c);
            helper.AddTriangle(start, start + 1, start + 2);
        }

        void AddVertex(VertexHelper helper, Rect rect, Vector2 position)
            => helper.AddVert(rect.min + Vector2.Scale(position, rect.size), color, Vector2.zero);
    }
}
