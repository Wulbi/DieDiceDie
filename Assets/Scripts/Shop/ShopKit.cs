using System;
using System.Collections;
using UnityEngine;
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
