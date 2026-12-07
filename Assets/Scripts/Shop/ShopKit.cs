using System;
using System.Collections;
using DieDiceDie.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DieDiceDie.Shop
{
    /// <summary>Small helpers shared by the shop machine controllers (unscaled tweens, the output object, layers, the pointer).</summary>
    public static class ShopKit
    {
        /// <summary>Calls <paramref name="step"/> with 0..1 over <paramref name="seconds"/> of unscaled time, ending on 1.</summary>
        public static IEnumerator Tween(float seconds, Action<float> step)
        {
            for (float elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
            {
                step(Mathf.Clamp01(elapsed / seconds));
                yield return null;
            }

            step(1f);
        }

        public static IEnumerator WaitUnscaled(float seconds)
        {
            for (float elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
                yield return null;
        }

        /// <summary>Smoothstep of <paramref name="t"/> clamped to 0..1.</summary>
        public static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>The mouse position in screen pixels (Input System when it is on, like <see cref="ShopInteraction"/>).</summary>
        public static Vector2 PointerScreenPosition()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
            return Input.mousePosition;
#endif
        }

        /// <summary>
        /// Bold ink text under <paramref name="parent"/> at a pose in its frame, in a box <paramref name="size"/> of
        /// parent units. Font sizes are world units (at most <paramref name="maxFontSize"/>; long text shrinks to fit),
        /// so they do not depend on the machine's scale.
        /// </summary>
        public static TextMeshPro CreateText(Transform parent, Vector3 position, Quaternion rotation, Vector2 size,
            string text, float maxFontSize, int layer)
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
            Vector3 parentScale = parent.lossyScale;
            float scale = Mathf.Max(parentScale.x, 1e-4f);
            go.transform.localScale = new Vector3(1f / scale, 1f / Mathf.Max(parentScale.y, 1e-4f),
                1f / Mathf.Max(parentScale.z, 1e-4f));
            label.rectTransform.sizeDelta = size * scale;
            go.layer = layer;
            return label;
        }

        /// <summary>The nearest collider under the mouse, from <paramref name="viewCamera"/>; none while the pointer is over UI.</summary>
        public static bool RaycastPointer(Camera viewCamera, out RaycastHit hit)
        {
            hit = default;
            if (viewCamera == null || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
                return false;
            Ray ray = viewCamera.ScreenPointToRay(PointerScreenPosition());
            return Physics.Raycast(ray, out hit, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        public static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform child in t)
                SetLayer(child, layer);
        }

        /// <summary>
        /// An empty object next to <paramref name="machine"/> (a sibling under its anchor) in the same frame as the
        /// machine at rest, for the things a controller spawns. Keeping them out of the machine keeps the hover and
        /// spent looks (and the hover scale) off them.
        /// </summary>
        public static Transform CreateOutput(Transform machine, string name)
        {
            Transform parent = machine.parent != null ? machine.parent : machine;
            Transform output = new GameObject(name).transform;
            output.SetParent(parent, false);
            output.localPosition = machine.parent != null ? machine.localPosition : Vector3.zero;
            output.localRotation = machine.parent != null ? machine.localRotation : Quaternion.identity;
            output.localScale = Vector3.one;
            return output;
        }
    }
}
