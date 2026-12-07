using System.Collections.Generic;
using DieDiceDie.UI;
using TMPro;
using UnityEngine;

namespace DieDiceDie.Shop
{
    /// <summary>
    /// Flat paper cells lying on the shop table, each with a written label and a box collider for the pencil, keyed by
    /// a target id. Positions and sizes are in this object's parent's units (the machine's frame). The cells are the
    /// controller's own objects, so their look is set directly: a warm tint while they are targets, brighter under the
    /// cursor and while chosen.
    /// </summary>
    public class PaperCells : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");

        static readonly Color TargetTint = new(1f, 0.93f, 0.62f, 1f);
        static readonly Color HoverTint = new(1f, 0.85f, 0.38f, 1f);
        const float TargetGlow = 0.12f;
        const float HoverGlow = 0.28f;
        const float PulsePerSecond = 1.2f;
        // Thickness of the click box and lift of the text above the paper (parent units).
        const float ColliderDepth = 0.004f;
        const float TextLift = 0.0006f;

        sealed class Cell
        {
            public int Id;
            public Transform Root;
            public Renderer Paper;
            public Collider Collider;
        }

        readonly List<Cell> _cells = new();
        readonly List<TextMeshPro> _texts = new();
        Material _paperMaterial;
        MaterialPropertyBlock _block;
        Color _paperColor = Color.white;

        public int Count => _cells.Count;

        /// <summary>A new empty set of cells under <paramref name="parent"/>, in its frame.</summary>
        public static T Create<T>(Transform parent, string name, Material paper) where T : PaperCells
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            var cells = go.AddComponent<T>();
            cells._paperMaterial = paper;
            if (paper != null && paper.HasProperty(BaseColorId))
                cells._paperColor = paper.GetColor(BaseColorId);
            return cells;
        }

        public void Clear()
        {
            foreach (Cell cell in _cells)
            {
                if (cell.Root != null)
                    Destroy(cell.Root.gameObject);
            }

            foreach (TextMeshPro text in _texts)
            {
                if (text != null)
                    Destroy(text.gameObject);
            }

            _cells.Clear();
            _texts.Clear();
        }

        /// <summary>
        /// Adds a cell centred on <paramref name="center"/>, lying in the plane of <paramref name="rotation"/> (its
        /// local -z is the face, +y the top of the text), <paramref name="size"/> wide and deep. Text height is
        /// <paramref name="maxFontSize"/> at most (world font units); long text shrinks to fit.
        /// </summary>
        public void AddCell(int id, Vector3 center, Quaternion rotation, Vector2 size, string text, float maxFontSize)
        {
            var root = new GameObject("Cell" + id).transform;
            root.SetParent(transform, false);
            root.SetLocalPositionAndRotation(center, rotation);

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Paper";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(root, false);
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = quad.GetComponent<Renderer>();
            if (_paperMaterial != null)
                renderer.sharedMaterial = _paperMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var box = quad.AddComponent<BoxCollider>();
            box.size = new Vector3(1f, 1f, ColliderDepth);

            CreateText(root, new Vector3(0f, 0f, -TextLift), Quaternion.identity, size * 0.9f, text, maxFontSize);
            ShopKit.SetLayer(root, gameObject.layer);
            _cells.Add(new Cell { Id = id, Root = root, Paper = renderer, Collider = box });
        }

        /// <summary>Text that is not a target (a heading), lying like the cells.</summary>
        public TextMeshPro AddText(Vector3 center, Quaternion rotation, Vector2 size, string text, float maxFontSize)
        {
            TextMeshPro label = CreateText(transform, center, rotation, size, text, maxFontSize);
            label.color = CasinoTheme.Text;
            _texts.Add(label);
            return label;
        }

        TextMeshPro CreateText(Transform parent, Vector3 position, Quaternion rotation, Vector2 size, string text,
            float maxFontSize)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(position, rotation);
            var label = go.AddComponent<TextMeshPro>();
            label.font = CasinoTheme.Font;
            label.text = text;
            label.color = CasinoTheme.Ink;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = 0.5f;
            label.fontSizeMax = maxFontSize;
            // World-unit text: the rect is in world units, so sizes do not depend on the machine's scale.
            Vector3 parentScale = parent.lossyScale;
            float scale = Mathf.Max(parentScale.x, 1e-4f);
            go.transform.localScale = new Vector3(1f / scale, 1f / Mathf.Max(parentScale.y, 1e-4f),
                1f / Mathf.Max(parentScale.z, 1e-4f));
            label.rectTransform.sizeDelta = size * scale;
            go.layer = gameObject.layer;
            return label;
        }

        public bool TryGetId(Collider collider, out int id)
        {
            id = -1;
            if (collider == null)
                return false;
            foreach (Cell cell in _cells)
            {
                if (cell.Collider == collider)
                {
                    id = cell.Id;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Draws this frame's look: every cell tinted as a target while <paramref name="targeted"/>, the one under the
        /// cursor (<paramref name="hovered"/>) and the chosen one (<paramref name="selected"/>) brighter.
        /// </summary>
        public void Refresh(bool targeted, int hovered, int selected, float time)
        {
            if (_block == null)
                _block = new MaterialPropertyBlock();

            float pulse = 0.5f + 0.5f * Mathf.Sin(time * PulsePerSecond * 2f * Mathf.PI);
            foreach (Cell cell in _cells)
            {
                if (cell.Paper == null)
                    continue;

                _block.Clear();
                if (targeted)
                {
                    bool hot = cell.Id == hovered || cell.Id == selected;
                    Color tint = hot ? HoverTint : TargetTint;
                    float glow = hot ? HoverGlow : TargetGlow * (0.6f + 0.4f * pulse);
                    _block.SetColor(BaseColorId, _paperColor * tint);
                    _block.SetColor(EmissionColorId, new Color(glow, glow * 0.8f, glow * 0.35f, 1f));
                }

                _block.SetFloat(OutlineWidthId, 0f);
                cell.Paper.SetPropertyBlock(_block);
            }
        }
    }
}
