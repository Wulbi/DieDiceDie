using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace DieDiceDie.UI
{
    /// <summary>
    /// Places the shared UI elements (Resources/UI/Elements) for screens whose layout depends on data, such as the
    /// shop grids. Fixed layouts live in their panel prefabs instead.
    /// </summary>
    public static class CasinoUI
    {
        public const string LabelPrefabPath = "UI/Elements/CasinoLabel";
        public const string ButtonPrefabPath = "UI/Elements/CasinoButton";

        static GameObject labelPrefab;
        static GameObject buttonPrefab;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => labelPrefab = buttonPrefab = null;

        public static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            if (parent != null)
                rect.gameObject.layer = parent.gameObject.layer;
            Place(rect, min, max);
            return rect;
        }

        public static RectTransform Panel(string name, Transform parent, Vector2 min, Vector2 max, bool paper = false)
        {
            var rect = Rect(name, parent, min, max);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            CasinoTheme.ApplySurface(image, paper);
            return rect;
        }

        public static TMP_Text Label(string name, Transform parent, Vector2 min, Vector2 max, string text,
            float size, Color? color = null, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var rect = Spawn(ref labelPrefab, LabelPrefabPath, name, parent, min, max);
            var label = rect.GetComponent<TMP_Text>();
            label.font = CasinoTheme.FontFor(name);
            label.text = text;
            label.fontSize = size;
            label.fontSizeMin = Mathf.Min(14f, size);
            label.fontSizeMax = size;
            bool onButton = parent != null && parent.GetComponentInParent<UnityEngine.UI.Button>() != null;
            label.color = color ?? (CasinoTheme.Current == CasinoStyle.Contract && !onButton
                ? CasinoTheme.Ink : CasinoTheme.Text);
            label.alignment = align;
            return label;
        }

        public static UnityEngine.UI.Button Button(string name, Transform parent, Vector2 min, Vector2 max,
            string text, UnityAction onClick)
        {
            var rect = Spawn(ref buttonPrefab, ButtonPrefabPath, name, parent, min, max);
            var button = rect.GetComponent<UnityEngine.UI.Button>();
            CasinoTheme.ApplyButton(button);
            if (onClick != null)
                button.onClick.AddListener(onClick);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            label.font = CasinoTheme.FontFor(label.name);
            label.text = text;
            label.color = CasinoTheme.Text;
            return button;
        }

        /// <summary>Stretches <paramref name="rect"/> over the anchor box from <paramref name="min"/> to <paramref name="max"/>.</summary>
        public static void Place(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        /// <summary>Instantiates an element prefab under <paramref name="parent"/> on the parent's layer.</summary>
        public static RectTransform Spawn(GameObject prefab, string name, Transform parent, Vector2 min, Vector2 max)
        {
            var instance = Object.Instantiate(prefab, parent, false);
            instance.name = name;
            if (parent != null)
                SetLayer(instance.transform, parent.gameObject.layer);
            var rect = (RectTransform)instance.transform;
            Place(rect, min, max);
            return rect;
        }

        static RectTransform Spawn(ref GameObject cache, string path, string name, Transform parent, Vector2 min, Vector2 max)
        {
            if (cache == null)
                cache = Resources.Load<GameObject>(path);
            if (cache == null)
                throw new System.InvalidOperationException($"UI element prefab missing: Resources/{path}");
            return Spawn(cache, name, parent, min, max);
        }

        static void SetLayer(Transform target, int layer)
        {
            target.gameObject.layer = layer;
            for (int i = 0; i < target.childCount; i++)
                SetLayer(target.GetChild(i), layer);
        }
    }
}
