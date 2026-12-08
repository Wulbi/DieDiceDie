using System.Collections;
using System.Collections.Generic;
using DieDiceDie.Growth;
using DieDiceDie.Stickers;
using DieDiceDie.UI;
using TMPro;
using UnityEngine;
using static DieDiceDie.Shop.ShopKit;

namespace DieDiceDie.Shop
{
    /// <summary>
    /// The label printer on the shop table. Clicking it (focus) opens the printer for this visit
    /// (<see cref="GameManager.TryOpenStickerPrinter"/>: the first open prints, later opens show the same strip) and
    /// the three printed stickers lie on the paper strip, each with its picture and, while focused, its effect written
    /// beside it. The key on top of the printer reprints (<see cref="GameManager.TryReprintStickers"/>); the screen
    /// behind it reads only "무료" or the credit cost, and the key turns grey when a reprint is not possible. Clicking a
    /// sticker brings up a <see cref="ShopChoiceCard"/> ("붙이기"/"취소"); <see cref="GameManager.TryPickSticker"/>
    /// decides. The picked sticker leaves the strip and the other two are dimmed; the printer is then spent for the
    /// visit. Odds, strategy and pity are never shown.
    /// The stickers, key and labels live in an object next to the machine that copies the machine's hover scale, so
    /// the machine's own renderers and root are never touched.
    /// </summary>
    public class StickerPrinterMachine : ShopMachine
    {
        const int SlotCount = 3;
        static readonly string[] SegmentNames = { "Seg0", "Seg1", "Seg2" };
        static readonly string[] DecorNames = { "Sticker_Circle", "Sticker_Star", "Sticker_Square" };
        const string KeyKey = "ui.shop.reprint";

        // Machine units (the anchor frame; ×37.8 into the world). The printer's +z points at the player and the
        // strip runs out along it; the body top is at y = 0.08, the green screen's top at 0.084.
        // Things lying flat read with their top toward the printer.
        static readonly Quaternion Flat = Quaternion.LookRotation(Vector3.down, Vector3.back);
        // A sticker lies on its strip segment where the model's placeholder sticker was (the strip is 0.05 wide).
        static readonly Vector2 StickerSize = new(0.046f, 0.046f);
        const float StickerLift = 0.0002f;
        const float ArtSize = 0.04f;
        // Effect captions beside the strip, facing the camera (world font units; offset in machine units).
        const float CaptionFont = 3.2f;
        static readonly Vector2 CaptionSize = new(0.2f, 0.03f);
        const float CaptionBeside = 0.032f;
        // Reprint key: a flat key across the body top in front of the screen; the cost shows on the screen.
        static readonly Vector3 KeyCenter = new(0f, 0.084f, 0.033f);
        static readonly Vector3 KeySize = new(0.1f, 0.008f, 0.03f);
        const float KeyFont = 4.4f;
        static readonly Vector3 ScreenCenter = new(0f, 0.0843f, 0f);
        static readonly Vector2 ScreenSize = new(0.056f, 0.026f);
        const float ScreenFont = 4.4f;

        static readonly Color StickerTint = new(1f, 0.96f, 0.86f, 1f);
        static readonly Color HoverTint = new(1f, 0.86f, 0.5f, 1f);
        const float HoverGlow = 0.22f;
        const float DimBrightness = 0.35f;
        static readonly Color DimArt = new(0.38f, 0.38f, 0.38f, 1f);
        static readonly Color DimCaption = new(0.55f, 0.52f, 0.48f, 0.7f);
        static readonly Color DisabledKey = new(0.24f, 0.22f, 0.21f, 1f);
        static readonly Color DisabledKeyText = new(0.5f, 0.47f, 0.44f, 1f);
        static readonly Color ScreenText = new(0.78f, 1f, 0.74f, 1f);
        static readonly Color DisabledScreenText = new(0.5f, 0.62f, 0.5f, 1f);

        // Choice card width as a share of the view's width (ShopChoiceCard.ShowInView).
        const float CardViewShare = 0.17f;
        // After a pick the result stays in view this long before the camera returns to the overview.
        const float ResultSeconds = 0.9f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");

        [Tooltip("Plain paper for the printed stickers (Casino_Paper).")]
        [SerializeField] Material paperMaterial;
        [Tooltip("The reprint key's lacquer (Casino_ChipRed).")]
        [SerializeField] Material keyMaterial;

        sealed class StickerView
        {
            public Transform Root;
            public Renderer Paper;
            public Collider Collider;
            public SpriteRenderer Art;
            public TextMeshPro Caption;
            public bool HasId;
            public StickerId Id;
        }

        readonly StickerView[] _views = new StickerView[SlotCount];
        readonly Vector3[] _slotPositions = new Vector3[SlotCount];
        readonly Quaternion[] _slotRotations = new Quaternion[SlotCount];
        readonly List<Transform> _decor = new();
        readonly Dictionary<Rect, Sprite> _sprites = new();
        bool _partsFound;

        Transform _output;
        Transform _key;
        Collider _keyCollider;
        Renderer _keyRenderer;
        Material _keyDisabledMaterial;
        TextMeshPro _keyLabel;
        TextMeshPro _screenLabel;
        ShopChoiceCard _card;
        MaterialPropertyBlock _block;
        ShopInteraction _interaction;

        GameManager _game;
        RunGrowthState _growth;

        bool _focused;
        bool _callingGame;
        int _chosen = -1;
        int _hovered = -1;
        bool _keyHovered;
        // The strip this machine saw picked from, and the slot; GameManager does not expose the picked index.
        IReadOnlyList<StickerId> _pickedStrip;
        int _pickedSlot = -1;
        Coroutine _result;
        bool _showingResult;

        public override ShopAction[] Actions => System.Array.Empty<ShopAction>();

        /// <summary>Spent once a sticker was picked this visit (after the result has been shown).</summary>
        public override bool IsSpent => _game != null && _game.StickerPicked && !_showingResult;

        Camera ViewCamera => Camera.main;

        // ---- Unity ----

        void Awake() => FindParts();

        void OnEnable()
        {
            // Also here: a script reload in play mode re-enables without running Awake again.
            FindParts();
            SetDecorVisible(false);
            Localization.Changed += OnLanguageChanged;
            Subscribe();
            Sync();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Localization.Changed -= OnLanguageChanged;
            Unsubscribe();
            StopResult();
            _focused = false;
            ClearTable();
            SetDecorVisible(true);
        }

        void OnDestroy()
        {
            foreach (Sprite sprite in _sprites.Values)
            {
                if (sprite != null)
                    Destroy(sprite);
            }

            _sprites.Clear();
            if (_keyDisabledMaterial != null)
                Destroy(_keyDisabledMaterial);
        }

        void Update()
        {
            if (_game == null && GameManager.Instance != null)
            {
                Subscribe();
                Sync();
            }

            _hovered = -1;
            _keyHovered = false;
            if (_focused && !_showingResult && RaycastPointer(ViewCamera, out RaycastHit hit))
            {
                _hovered = SlotAt(hit.collider);
                _keyHovered = _keyCollider != null && hit.collider == _keyCollider;
            }

            RefreshLooks();
        }

        void LateUpdate()
        {
            // Follow the machine's hover pop (ShopInteraction sets it earlier in the frame).
            if (_output != null && _output.localScale != transform.localScale)
                _output.localScale = transform.localScale;
            PlaceCaptions();
        }

        // ---- ShopMachine ----

        public override void OnFocus()
        {
            _focused = true;
            if (_game != null)
            {
                _callingGame = true;
                try
                {
                    _game.TryOpenStickerPrinter();
                }
                finally
                {
                    _callingGame = false;
                }
            }

            Sync();
        }

        public override void OnBack()
        {
            _focused = false;
            CancelChoice();
            Sync();
        }

        public override void OnPointerDown(RaycastHit hit)
        {
            if (_showingResult || _game == null)
                return;

            if (_keyCollider != null && hit.collider == _keyCollider)
            {
                CancelChoice();
                Reprint();
                return;
            }

            int slot = SlotAt(hit.collider);
            if (slot >= 0 && StickerPrinterView.CanChoose(slot, _game.StickerStrip.Count, _game.StickerPicked))
                ShowChoice(slot);
            else
                CancelChoice();
        }

        // ---- Game state ----

        void Subscribe()
        {
            Unsubscribe();
            _game = GameManager.Instance;
            if (_game == null)
                return;

            _game.StickerPrinterChanged += Sync;
            _game.DuelChanged += Sync;
            _growth = _game.Growth;
            if (_growth != null)
                _growth.Changed += Sync;
        }

        void Unsubscribe()
        {
            if (_game != null)
            {
                _game.StickerPrinterChanged -= Sync;
                _game.DuelChanged -= Sync;
            }

            if (_growth != null)
                _growth.Changed -= Sync;
            _growth = null;
            _game = null;
        }

        /// <summary>Makes the strip and the key match the game: printed stickers, the pick, the reprint cost.</summary>
        void Sync()
        {
            if (_callingGame || !isActiveAndEnabled)
                return;

            IReadOnlyList<StickerId> strip = _game != null ? _game.StickerStrip : System.Array.Empty<StickerId>();
            bool picked = _game != null && _game.StickerPicked;
            // A new print (or a new visit) forgets the pick this machine saw.
            if (!ReferenceEquals(strip, _pickedStrip))
            {
                _pickedStrip = null;
                _pickedSlot = -1;
            }

            if (_chosen >= 0 && !StickerPrinterView.CanChoose(_chosen, strip.Count, picked))
                CancelChoice();

            for (int i = 0; i < SlotCount; i++)
            {
                StickerSlotLook look = StickerPrinterView.SlotLook(i, strip.Count, picked, _pickedSlot);
                StickerView view = _views[i];
                bool shown = look == StickerSlotLook.Normal || look == StickerSlotLook.Dimmed;
                if (!shown)
                {
                    if (view != null)
                        ShowView(view, false);
                    continue;
                }

                view ??= _views[i] = CreateSticker(i);
                ShowView(view, true);
                ShowSticker(view, strip[i]);
            }

            SyncKey(strip.Count > 0, picked);
            RefreshLooks();
        }

        // Captions are cached per sticker: forget them so Sync words them again, and redraw an open card.
        void OnLanguageChanged()
        {
            foreach (StickerView view in _views)
            {
                if (view != null)
                    view.HasId = false;
            }

            Sync();
            if (_chosen >= 0 && _game != null && _chosen < _game.StickerStrip.Count)
                ShowChoice(_chosen);
        }

        void SyncKey(bool printed, bool picked)
        {
            if (!printed)
            {
                if (_key != null)
                    _key.gameObject.SetActive(false);
                return;
            }

            if (_key == null)
                CreateKey();
            _key.gameObject.SetActive(true);
            bool enabled = _game != null && _game.CanReprintStickers;
            if (_keyRenderer != null && keyMaterial != null)
                _keyRenderer.sharedMaterial = enabled || _keyDisabledMaterial == null ? keyMaterial : _keyDisabledMaterial;
            _keyLabel.color = enabled ? CasinoTheme.Text : DisabledKeyText;
            string cost = picked || _game == null ? string.Empty : StickerPrinterView.ReprintLabel(_game.NextStickerReprintCost);
            if (_screenLabel.text != cost)
                _screenLabel.text = cost;
            _screenLabel.color = enabled ? ScreenText : DisabledScreenText;
        }

        // ---- Flow ----

        void Reprint()
        {
            if (!_game.CanReprintStickers)
                return;

            _callingGame = true;
            try
            {
                _game.TryReprintStickers();
            }
            finally
            {
                _callingGame = false;
            }

            Sync();
        }

        void ShowChoice(int slot)
        {
            Camera cam = ViewCamera;
            if (cam == null || !TryGetBounds(out Bounds bounds))
                return;

            _chosen = slot;
            StickerId id = _game.StickerStrip[slot];
            if (_card == null)
                _card = ShopChoiceCard.Create(Output, "StickerChoiceCard");
            var options = new List<ShopChoiceCard.Option>
            {
                new(Localization.Get("ui.shop.stick"), true, () => Commit(slot)),
                new(Localization.Get("ui.shop.cancel"), true, CancelChoice),
            };
            _card.ShowInView(StickerText.Describe(id, _game.StickerTuning), options, cam, bounds, CardViewShare);
        }

        void CancelChoice()
        {
            _chosen = -1;
            if (_card != null)
                _card.Hide();
        }

        /// <summary>Offers the pick to the game; if it is accepted the sticker leaves the strip and the rest dim.</summary>
        void Commit(int slot)
        {
            if (_chosen != slot || _game == null || _showingResult)
                return;

            IReadOnlyList<StickerId> strip = _game.StickerStrip;
            bool accepted;
            _callingGame = true;
            try
            {
                accepted = _game.TryPickSticker(slot);
            }
            finally
            {
                _callingGame = false;
            }

            CancelChoice();
            if (accepted)
            {
                _pickedStrip = strip;
                _pickedSlot = slot;
                _result = StartCoroutine(ShowResultThenBack());
            }

            Sync();
        }

        IEnumerator ShowResultThenBack()
        {
            _showingResult = true;
            yield return WaitUnscaled(ResultSeconds);
            _showingResult = false;
            _result = null;
            if (_interaction != null && _interaction.Focused == this)
                _interaction.Back();
        }

        void StopResult()
        {
            if (_result != null)
                StopCoroutine(_result);
            _result = null;
            _showingResult = false;
        }

        // ---- Parts ----

        Transform Output => _output != null ? _output : _output = CreateOutput(transform, "PrinterOutput");

        void FindParts()
        {
            if (_partsFound)
                return;

            Transform parent = transform;
            for (int i = 0; i < SlotCount; i++)
            {
                Transform segment = FindChild(parent, SegmentNames[i]);
                Transform decor = segment != null ? FindChild(segment, DecorNames[i]) : null;
                if (decor != null)
                    _decor.Add(decor);
                if (segment == null)
                {
                    _slotPositions[i] = new Vector3(0f, 0.05f, 0.08f + 0.05f * i);
                    _slotRotations[i] = Quaternion.identity;
                    continue;
                }

                // The placeholder's spot on its segment, in the machine's frame at rest.
                Vector3 onSegment = decor != null ? decor.localPosition : new Vector3(0f, 0.0015f, 0.03f);
                _slotPositions[i] = transform.InverseTransformPoint(segment.TransformPoint(onSegment + Vector3.up * StickerLift));
                _slotRotations[i] = Quaternion.Inverse(transform.rotation) * segment.rotation;
                parent = segment;
            }

            _interaction = GetComponentInParent<ShopInteraction>(true);
            _partsFound = true;
        }

        static Transform FindChild(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name)
                    return child;
                Transform found = FindChild(child, name);
                if (found != null)
                    return found;
            }

            return null;
        }

        void SetDecorVisible(bool visible)
        {
            foreach (Transform decor in _decor)
            {
                if (decor != null && decor.gameObject.activeSelf != visible)
                    decor.gameObject.SetActive(visible);
            }
        }

        StickerView CreateSticker(int slot)
        {
            var root = new GameObject("Sticker" + slot).transform;
            root.SetParent(Output, false);
            root.SetLocalPositionAndRotation(_slotPositions[slot], _slotRotations[slot] * Flat);

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Paper";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(root, false);
            quad.transform.localScale = new Vector3(StickerSize.x, StickerSize.y, 1f);
            var paper = quad.GetComponent<Renderer>();
            if (paperMaterial != null)
                paper.sharedMaterial = paperMaterial;
            paper.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var box = quad.AddComponent<BoxCollider>();
            box.size = new Vector3(1f, 1f, 0.004f);

            var art = new GameObject("Art").AddComponent<SpriteRenderer>();
            art.transform.SetParent(root, false);
            art.transform.localPosition = new Vector3(0f, 0f, -0.0003f);
            art.sortingOrder = 1;

            // The caption stands beside the strip and faces the camera (placed every frame).
            TextMeshPro caption = CreateText(Output, Vector3.zero, Quaternion.identity, CaptionSize, string.Empty,
                CaptionFont, gameObject.layer);
            caption.name = "Caption" + slot;
            caption.alignment = TextAlignmentOptions.Left;
            caption.rectTransform.pivot = new Vector2(0f, 0.5f);
            caption.color = CasinoTheme.Text;

            SetLayer(root, gameObject.layer);
            return new StickerView { Root = root, Paper = paper, Collider = box, Art = art, Caption = caption };
        }

        static void ShowView(StickerView view, bool shown)
        {
            if (view.Root.gameObject.activeSelf != shown)
                view.Root.gameObject.SetActive(shown);
            if (view.Caption.gameObject.activeSelf != shown)
                view.Caption.gameObject.SetActive(shown);
        }

        void ShowSticker(StickerView view, StickerId id)
        {
            if (view.HasId && view.Id.Equals(id))
                return;

            view.Id = id;
            view.HasId = true;
            Sprite sprite = SpriteFor(StickerArt.Uv(id));
            view.Art.sprite = sprite;
            if (sprite != null)
            {
                Vector2 size = sprite.bounds.size;
                float scale = ArtSize / Mathf.Max(size.x, size.y, 1e-4f);
                view.Art.transform.localScale = new Vector3(scale, scale, 1f);
            }

            view.Caption.text = _game != null ? StickerText.Describe(id, _game.StickerTuning) : string.Empty;
        }

        Sprite SpriteFor(Rect uv)
        {
            if (_sprites.TryGetValue(uv, out Sprite sprite) && sprite != null)
                return sprite;

            Texture2D atlas = StickerArt.Atlas;
            if (atlas == null)
                return null;

            var pixels = new Rect(uv.x * atlas.width, uv.y * atlas.height, uv.width * atlas.width, uv.height * atlas.height);
            sprite = Sprite.Create(atlas, pixels, new Vector2(0.5f, 0.5f), Mathf.Max(pixels.width, pixels.height));
            sprite.name = "Sticker " + uv;
            _sprites[uv] = sprite;
            return sprite;
        }

        void CreateKey()
        {
            _key = new GameObject("ReprintKey").transform;
            _key.SetParent(Output, false);
            _key.SetLocalPositionAndRotation(KeyCenter, Quaternion.identity);
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Key";
            cube.transform.SetParent(_key, false);
            cube.transform.localScale = KeySize;
            _keyCollider = cube.GetComponent<Collider>();
            _keyRenderer = cube.GetComponent<Renderer>();
            if (keyMaterial != null)
            {
                _keyRenderer.sharedMaterial = keyMaterial;
                _keyDisabledMaterial = new Material(keyMaterial) { name = keyMaterial.name + " (disabled)" };
                if (_keyDisabledMaterial.HasProperty(BaseColorId))
                    _keyDisabledMaterial.SetColor(BaseColorId, DisabledKey);
            }

            // The key's word lies on its top; the cost lies on the printer's screen just behind it.
            _keyLabel = CreateText(_key, Vector3.up * (KeySize.y * 0.5f + 0.0003f), Flat,
                new Vector2(KeySize.x * 0.9f, KeySize.z * 0.8f), string.Empty, KeyFont, gameObject.layer);
            _keyLabel.name = "KeyLabel";
            _keyLabel.gameObject.AddComponent<LocalizedText>().SetKey(KeyKey);
            _screenLabel = CreateText(_key, ScreenCenter - KeyCenter, Flat, ScreenSize, string.Empty, ScreenFont,
                gameObject.layer);
            _screenLabel.name = "ScreenLabel";
            SetLayer(_key, gameObject.layer);
        }

        // ---- Looks ----

        /// <summary>Tints the stickers and key for this frame: hovered or chosen brighter, left-over stickers dim.</summary>
        void RefreshLooks()
        {
            if (_block == null)
                _block = new MaterialPropertyBlock();

            bool picked = _game != null && _game.StickerPicked;
            int count = _game != null ? _game.StickerStrip.Count : 0;
            Color paper = paperMaterial != null && paperMaterial.HasProperty(BaseColorId)
                ? paperMaterial.GetColor(BaseColorId) : Color.white;
            for (int i = 0; i < SlotCount; i++)
            {
                StickerView view = _views[i];
                if (view == null || !view.Root.gameObject.activeSelf)
                    continue;

                // Clickable only while focused, so the overview's hover still finds the machine under the strip.
                view.Collider.enabled = _focused;
                bool dim = StickerPrinterView.SlotLook(i, count, picked, _pickedSlot) == StickerSlotLook.Dimmed;
                bool hot = !dim && _focused && (i == _hovered || i == _chosen);
                _block.Clear();
                _block.SetFloat(OutlineWidthId, 0f);
                if (dim)
                {
                    _block.SetColor(BaseColorId, new Color(paper.r * DimBrightness, paper.g * DimBrightness,
                        paper.b * DimBrightness, paper.a));
                }
                else if (hot)
                {
                    _block.SetColor(BaseColorId, paper * HoverTint);
                    _block.SetColor(EmissionColorId, new Color(HoverGlow, HoverGlow * 0.8f, HoverGlow * 0.35f, 1f));
                }
                else
                {
                    _block.SetColor(BaseColorId, paper * StickerTint);
                }

                view.Paper.SetPropertyBlock(_block);
                view.Art.color = dim ? DimArt : Color.white;
                view.Caption.color = dim ? DimCaption : CasinoTheme.Text;
            }

            if (_key != null && _key.gameObject.activeSelf)
            {
                _keyCollider.enabled = _focused;
                _block.Clear();
                if (_keyHovered && _game != null && _game.CanReprintStickers)
                    _block.SetColor(EmissionColorId, new Color(HoverGlow, HoverGlow * 0.8f, HoverGlow * 0.35f, 1f));
                _keyRenderer.SetPropertyBlock(_block);
            }
        }

        /// <summary>Each caption just beside its sticker, as seen on screen, facing the camera; shown while focused.</summary>
        void PlaceCaptions()
        {
            Camera cam = ViewCamera;
            if (cam == null || _output == null)
                return;

            float beside = CaptionBeside * _output.lossyScale.x;
            foreach (StickerView view in _views)
            {
                if (view == null || !view.Root.gameObject.activeSelf)
                    continue;

                bool shown = _focused || _showingResult;
                if (view.Caption.enabled != shown)
                    view.Caption.enabled = shown;
                view.Caption.transform.SetPositionAndRotation(view.Root.position + cam.transform.right * beside,
                    cam.transform.rotation);
            }
        }

        int SlotAt(Collider collider)
        {
            if (collider == null)
                return -1;
            for (int i = 0; i < SlotCount; i++)
            {
                if (_views[i] != null && _views[i].Collider == collider)
                    return i;
            }

            return -1;
        }

        void ClearTable()
        {
            CancelChoice();
            foreach (StickerView view in _views)
            {
                if (view != null)
                    ShowView(view, false);
            }

            if (_key != null)
                _key.gameObject.SetActive(false);
        }
    }
}
