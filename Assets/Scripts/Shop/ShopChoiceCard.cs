using System;
using System.Collections.Generic;
using DieDiceDie.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.Shop
{
    /// <summary>
    /// A paper card standing in the world next to a shop machine: a title over a column of buttons. It is a
    /// world-space canvas, so its buttons take clicks through the EventSystem (and <see cref="ShopInteraction"/> sees
    /// the pointer as over UI and leaves the machine alone). It turns to face the camera every frame.
    /// </summary>
    public class ShopChoiceCard : MonoBehaviour
    {
        /// <summary>One button on the card.</summary>
        public readonly struct Option
        {
            public readonly string Label;
            public readonly bool Interactable;
            public readonly Action OnClick;

            public Option(string label, bool interactable, Action onClick)
            {
                Label = label;
                Interactable = interactable;
                OnClick = onClick;
            }
        }

        // Canvas units; the whole card is scaled to the requested world width.
        const float CanvasWidth = 360f;
        const float Padding = 22f;
        const float TitleHeight = 70f;
        const float ButtonHeight = 64f;
        const float ButtonGap = 12f;
        // ShowInView: on the right of the view, nearer the camera than what it frames.
        const float ViewViewportX = 0.78f;
        const float ViewViewportY = 0.6f;
        const float ViewDepthShare = 0.7f;

        Canvas _canvas;
        RectTransform _rect;
        TMP_Text _title;
        RectTransform _buttons;
        Camera _camera;

        public bool IsShown => gameObject.activeSelf;

        /// <summary>Makes a hidden card under <paramref name="parent"/>.</summary>
        public static ShopChoiceCard Create(Transform parent, string name = "ChoiceCard")
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            var card = go.AddComponent<ShopChoiceCard>();
            card.Build();
            return card;
        }

        void Build()
        {
            _rect = (RectTransform)transform;
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            gameObject.AddComponent<GraphicRaycaster>();

            // The paper itself also catches clicks, so a click between the buttons does not reach the machine.
            var paper = gameObject.AddComponent<Image>();
            Sprite sprite = CasinoTheme.PaperSprite;
            if (sprite != null)
            {
                paper.sprite = sprite;
                paper.type = sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
                paper.color = Color.white;
            }
            else
            {
                paper.color = CasinoTheme.Paper;
            }

            _title = CasinoUI.Label("CardTitle", transform, Vector2.zero, Vector2.one, string.Empty, 34f,
                CasinoTheme.Ink, TextAlignmentOptions.Center);
            _buttons = CasinoUI.Rect("Buttons", transform, Vector2.zero, Vector2.one);
        }

        /// <summary>
        /// Shows the card centred on <paramref name="worldCenter"/>, <paramref name="worldWidth"/> wide, facing
        /// <paramref name="viewCamera"/>. Replaces any buttons shown before. With more than one
        /// <paramref name="columns"/> the buttons fill a grid, row by row.
        /// </summary>
        public void Show(string title, IReadOnlyList<Option> options, Vector3 worldCenter, float worldWidth,
            Camera viewCamera, int columns = 1)
        {
            int count = options?.Count ?? 0;
            columns = Math.Max(1, columns);
            int rows = (count + columns - 1) / columns;
            float height = Padding * 2f + TitleHeight + rows * ButtonHeight + Math.Max(0, rows - 1) * ButtonGap
                + (rows > 0 ? ButtonGap : 0f);
            _rect.sizeDelta = new Vector2(CanvasWidth, height);
            _camera = viewCamera;
            _canvas.worldCamera = viewCamera;

            _title.text = title;
            Place(_title.rectTransform, Padding, TitleHeight, height);

            ClearButtons();
            for (int i = 0; i < count; i++)
            {
                Option option = options[i];
                Button button = CasinoUI.Button("Option" + i, _buttons, Vector2.zero, Vector2.one, option.Label,
                    option.OnClick != null ? new UnityEngine.Events.UnityAction(option.OnClick) : null);
                button.interactable = option.Interactable;
                float top = Padding + TitleHeight + ButtonGap + i / columns * (ButtonHeight + ButtonGap);
                if (columns == 1)
                    Place((RectTransform)button.transform, top, ButtonHeight, height);
                else
                    PlaceCell((RectTransform)button.transform, top, ButtonHeight, height, i % columns, columns);
            }

            transform.position = worldCenter;
            Vector3 parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            float scale = worldWidth / CanvasWidth;
            transform.localScale = new Vector3(scale / Mathf.Max(parentScale.x, 1e-4f),
                scale / Mathf.Max(parentScale.y, 1e-4f), scale / Mathf.Max(parentScale.z, 1e-4f));
            FaceCamera();
            gameObject.SetActive(true);
        }

        /// <summary>
        /// Shows the card on the right of the view, between the camera and <paramref name="focus"/> (so no machine
        /// hides it), <paramref name="viewShare"/> of the view's width wide: the same place and size on screen whatever
        /// the camera is framing.
        /// </summary>
        public void ShowInView(string title, IReadOnlyList<Option> options, Camera viewCamera, Bounds focus,
            float viewShare, int columns = 1)
        {
            if (viewCamera == null)
                return;

            Transform cam = viewCamera.transform;
            float depth = Vector3.Dot(focus.center - cam.position, cam.forward) * ViewDepthShare;
            float viewWidth = 2f * depth * Mathf.Tan(viewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad) * viewCamera.aspect;
            Vector3 center = viewCamera.ViewportToWorldPoint(new Vector3(ViewViewportX, ViewViewportY, depth));
            Show(title, options, center, viewWidth * viewShare, viewCamera, columns);
        }

        public void Hide()
        {
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        void LateUpdate() => FaceCamera();

        void FaceCamera()
        {
            if (_camera != null)
                transform.rotation = _camera.transform.rotation;
        }

        // Top-anchored strip inside the card, inset by the padding on both sides.
        static void Place(RectTransform rect, float top, float stripHeight, float cardHeight)
        {
            rect.anchorMin = new Vector2(0f, 1f - (top + stripHeight) / cardHeight);
            rect.anchorMax = new Vector2(1f, 1f - top / cardHeight);
            rect.offsetMin = new Vector2(Padding, 0f);
            rect.offsetMax = new Vector2(-Padding, 0f);
        }

        // One column of a top-anchored strip split into equal columns with a gap between them.
        static void PlaceCell(RectTransform rect, float top, float stripHeight, float cardHeight, int column,
            int columns)
        {
            float inner = CanvasWidth - 2f * Padding;
            float width = (inner - (columns - 1) * ButtonGap) / columns;
            float left = Padding + column * (width + ButtonGap);
            rect.anchorMin = new Vector2(left / CanvasWidth, 1f - (top + stripHeight) / cardHeight);
            rect.anchorMax = new Vector2((left + width) / CanvasWidth, 1f - top / cardHeight);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        void ClearButtons()
        {
            for (int i = _buttons.childCount - 1; i >= 0; i--)
            {
                GameObject old = _buttons.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }
        }
    }
}
