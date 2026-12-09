using System.Collections.Generic;
using DieDiceDie.UI;
using TMPro;
using UnityEngine;

namespace DieDiceDie.Shop
{
    /// <summary>
    /// A shop machine on the shop table. <see cref="ShopInteraction"/> hovers and focuses it and forwards the mouse
    /// to it while it is focused; subclasses run the machine itself.
    /// The hover highlight and the spent look are drawn with per-material <see cref="MaterialPropertyBlock"/>s on the
    /// machine's renderers (shared materials are never changed): this class owns those blocks, and clearing them
    /// returns every renderer to its plain materials.
    /// </summary>
    public abstract class ShopMachine : MonoBehaviour
    {
        const string SpentKey = "ui.shop.spent";
        const string SpentLabelName = "SpentLabel";

        static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
        static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // Hover: a thick pale-yellow outline that breathes, a warm glow on the whole body and a small pop in size,
        // so the machine reads as selectable from the overview.
        static readonly Color HoverOutline = new(1f, 0.96f, 0.62f, 1f);
        const float HoverOutlineMinPx = 6f;
        const float HoverOutlineMaxPx = 9f;
        const float HoverGlowMin = 0.16f;
        const float HoverGlowMax = 0.3f;
        const float HoverPulsePerSecond = 1.4f;
        const float HoverScale = 1.04f;
        // Spent: base colors scaled down.
        const float SpentBrightness = 0.4f;
        // Spent label world scale per unit of machine width.
        const float SpentLabelScale = 0.1f;

        readonly List<Renderer> _renderers = new();
        MaterialPropertyBlock _block;
        bool _lookApplied;
        bool _scaled;
        Vector3 _baseScale;
        TextMeshPro _spentLabel;

        /// <summary>The once-per-visit actions this machine performs.</summary>
        public abstract ShopAction[] Actions { get; }

        /// <summary>
        /// True once every one of <see cref="Actions"/> is used this visit (a machine with no actions is never spent
        /// here; the sticker printer overrides this). A spent machine is dimmed, labelled and cannot be focused.
        /// </summary>
        public virtual bool IsSpent
        {
            get
            {
                var game = GameManager.Instance;
                ShopAction[] actions = Actions;
                if (game == null || actions == null || actions.Length == 0)
                    return false;

                foreach (ShopAction a in actions)
                {
                    if (!game.IsShopActionSpent(a))
                        return false;
                }

                return true;
            }
        }

        /// <summary>The camera has started moving in on this machine.</summary>
        public virtual void OnFocus() { }

        /// <summary>The player went back to the overview (or left the shop) while this machine was focused.</summary>
        public virtual void OnBack() { }

        /// <summary>Left button pressed while focused; <paramref name="hit"/> is the nearest hit (collider null if none).</summary>
        public virtual void OnPointerDown(RaycastHit hit) { }

        /// <summary>Every frame between <see cref="OnPointerDown"/> and <see cref="OnPointerUp"/>, in screen pixels.</summary>
        public virtual void OnDrag(Vector2 mouse) { }

        /// <summary>The press ended: button released, input blocked (settings, dialogue), back, or the shop closed.</summary>
        public virtual void OnPointerUp() { }

        /// <summary>Draws the hover highlight and the spent look for this frame. Called by <see cref="ShopInteraction"/>.</summary>
        internal void RefreshLook(bool hovered, float time, Camera viewCamera)
        {
            bool spent = IsSpent;
            UpdateSpentLabel(spent, viewCamera);
            if (!hovered && !spent)
            {
                ClearLook();
                return;
            }

            SetHoverScale(hovered);

            if (_block == null)
                _block = new MaterialPropertyBlock();
            if (!_lookApplied)
            {
                // Gathered when the look starts, so parts a controller added since are included. Machine parts
                // only: not the spent label's text meshes.
                GetComponentsInChildren(true, _renderers);
                _renderers.RemoveAll(IsLabelPart);
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(time * HoverPulsePerSecond * 2f * Mathf.PI);
            foreach (Renderer r in _renderers)
            {
                Material[] materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material m = materials[i];
                    if (m == null)
                        continue;

                    _block.Clear();
                    if (hovered)
                    {
                        if (m.HasProperty(OutlineColorId))
                            _block.SetColor(OutlineColorId, HoverOutline);
                        if (m.HasProperty(OutlineWidthId))
                            _block.SetFloat(OutlineWidthId, Mathf.Lerp(HoverOutlineMinPx, HoverOutlineMaxPx, pulse));
                        if (m.HasProperty(EmissionColorId))
                        {
                            float glow = Mathf.Lerp(HoverGlowMin, HoverGlowMax, pulse);
                            _block.SetColor(EmissionColorId, m.GetColor(EmissionColorId) + new Color(glow, glow * 0.85f, glow * 0.5f, 0f));
                        }
                    }

                    if (spent && m.HasProperty(BaseColorId))
                    {
                        Color c = m.GetColor(BaseColorId);
                        _block.SetColor(BaseColorId, new Color(c.r * SpentBrightness, c.g * SpentBrightness, c.b * SpentBrightness, c.a));
                    }

                    r.SetPropertyBlock(_block, i);
                }
            }

            _lookApplied = true;
        }

        /// <summary>Removes the highlight and spent look: every renderer is back on its plain materials.</summary>
        internal void ClearLook()
        {
            SetHoverScale(false);
            if (!_lookApplied)
                return;

            foreach (Renderer r in _renderers)
            {
                if (r == null)
                    continue;
                int count = r.sharedMaterials.Length;
                for (int i = 0; i < count; i++)
                    r.SetPropertyBlock(null, i);
            }

            _lookApplied = false;
        }

        void UpdateSpentLabel(bool spent, Camera viewCamera)
        {
            if (!spent)
            {
                if (_spentLabel != null && _spentLabel.gameObject.activeSelf)
                    _spentLabel.gameObject.SetActive(false);
                return;
            }

            if (_spentLabel == null)
                _spentLabel = CreateSpentLabel();
            if (!_spentLabel.gameObject.activeSelf)
                _spentLabel.gameObject.SetActive(true);

            // A stamp over the middle of the machine: pulled toward the camera along its line of sight (so it draws
            // in front of the machine at the same screen spot) and facing the camera.
            if (viewCamera != null && TryGetBounds(out Bounds bounds))
            {
                Transform label = _spentLabel.transform;
                Vector3 towardCamera = (viewCamera.transform.position - bounds.center).normalized;
                label.SetPositionAndRotation(bounds.center + towardCamera * bounds.extents.magnitude,
                    viewCamera.transform.rotation);
                SetWorldScale(label, SpentLabelScale * Mathf.Max(bounds.size.x, bounds.size.z));
            }
        }

        TextMeshPro CreateSpentLabel()
        {
            var go = new GameObject(SpentLabelName);
            go.transform.SetParent(transform, false);
            var label = go.AddComponent<TextMeshPro>();
            label.font = CasinoTheme.Font;
            label.gameObject.AddComponent<LocalizedText>().SetKey(SpentKey);
            label.fontSize = 12f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = CasinoTheme.Text;
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = new Vector2(20f, 5f);
            return label;
        }

        void SetHoverScale(bool hovered)
        {
            if (hovered == _scaled)
                return;

            if (hovered)
            {
                _baseScale = transform.localScale;
                transform.localScale = _baseScale * HoverScale;
            }
            else
            {
                transform.localScale = _baseScale;
            }

            _scaled = hovered;
        }

        /// <summary>World bounds of the machine's visible parts (not the spent label).</summary>
        internal bool TryGetBounds(out Bounds bounds) => TryGetVisibleBounds(transform, out bounds);

        /// <summary>
        /// World bounds of the active renderers under <paramref name="root"/>, leaving out every machine's
        /// "사용함" spent label (it sits pulled toward the camera, so it would push any framing back).
        /// </summary>
        internal static bool TryGetVisibleBounds(Transform root, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(false))
            {
                if (IsUnderSpentLabel(r.transform, root))
                    continue;
                if (!any)
                {
                    bounds = r.bounds;
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }

            return any;
        }

        // The label and its TMP sub-meshes (the Korean fallback glyphs render in a child without a TMP_Text).
        bool IsLabelPart(Renderer r) => _spentLabel != null && r.transform.IsChildOf(_spentLabel.transform);

        // By name, so it also works from a root above the machine (the gacha frames its whole anchor).
        static bool IsUnderSpentLabel(Transform t, Transform root)
        {
            for (; t != null; t = t.parent)
            {
                if (t.name == SpentLabelName)
                    return true;
                if (t == root)
                    return false;
            }

            return false;
        }

        static void SetWorldScale(Transform t, float worldScale)
        {
            Vector3 parent = t.parent != null ? t.parent.lossyScale : Vector3.one;
            t.localScale = new Vector3(worldScale / Mathf.Max(parent.x, 1e-4f), worldScale / Mathf.Max(parent.y, 1e-4f),
                worldScale / Mathf.Max(parent.z, 1e-4f));
        }

        protected virtual void OnDisable() => ClearLook();
    }
}
