using System.Collections;
using System.Collections.Generic;
using DieDiceDie.Dice;
using DieDiceDie.UI;
using GameLogic.Enum;
using TMPro;
using UnityEngine;
using static DieDiceDie.Shop.ShopKit;

namespace DieDiceDie.Shop
{
    /// <summary>
    /// The pencil sharpener on the shop table with its three pencils (<c>Pencil_Number</c> blue, <c>Pencil_Special</c>
    /// red, <c>Pencil_Face</c> green). Clicking a pencil picks it up (it lifts a little) and its targets light up: the
    /// score sheet's slots for the number and special pencils, the die net card's faces for the face pencil. Clicking
    /// a target brings up a <see cref="ShopChoiceCard"/> with what may be written there. The game decides
    /// (<see cref="GameManager.TryWriteNumberCategory"/>, <see cref="GameManager.TryReplaceYachtPointType"/>,
    /// <see cref="GameManager.TrySetTemplateDieFaceValue"/>); if it accepts, the pencil goes back to where it lay, grey
    /// for the rest of the visit. Backing out puts a pencil back without using anything.
    /// The sharpener's own parts (crank, socket, tips) are scenery for now. Only the pencils move (never this root,
    /// which <see cref="ShopMachine"/> scales on hover), and the score slots, net card and labels live in a separate
    /// object next to the machine.
    /// </summary>
    public class PencilSharpenerMachine : ShopMachine
    {
        static readonly ShopAction[] PencilActions =
            { ShopAction.NumberPencil, ShopAction.SpecialPencil, ShopAction.FacePencil };
        static readonly string[] PencilNames = { "Pencil_Number", "Pencil_Special", "Pencil_Face" };
        // Localization keys, indexed by PencilKind.
        static readonly string[] PencilTags = { "ui.shop.pencil.tag.number", "ui.shop.pencil.tag.special", "ui.shop.pencil.tag.face" };
        static readonly string[] PencilTitles = { "ui.shop.pencil.title.number", "ui.shop.pencil.title.special", "ui.shop.pencil.title.face" };
        static readonly string[] PencilUses =
        {
            "ui.shop.pencil.use.number",
            "ui.shop.pencil.use.special",
            "ui.shop.pencil.use.face",
        };
        static readonly string[] PencilUseless =
        {
            "ui.shop.pencil.useless.number",
            "ui.shop.pencil.useless.special",
            "ui.shop.pencil.useless.face",
        };
        const string UsedKey = "ui.shop.pencil.used";

        // Positions and sizes are in the machine's own units (its anchor frame, ×28 into the world). From the shop
        // camera the machine's +x points at the player and +z to the player's right; the table top is y = 0.
        // Text lying on the table reads with its top away from the player.
        static readonly Quaternion Flat = Quaternion.LookRotation(Vector3.down, Vector3.left);
        // Score slots on the sheet's red strip, in the sheet's own frame (rows along its x, far to near).
        const float SheetSlotsZ = -0.072f;
        const float SheetSlotsWidth = 0.072f;
        const float SheetSlotsSpan = 0.144f;
        const float SheetSlotsLift = 0.0026f;
        const float SheetSlotFont = 3.2f;
        // Die net card on the felt in front of the machine.
        static readonly Vector3 NetCardOrigin = new(0.118f, 0.0012f, -0.03f);

        // A picked pencil rises a little and leans toward the score sheet (machine units).
        static readonly Vector3 PickedOffset = new(0f, 0.012f, -0.015f);
        // Length of a pencil's point below its pivot, for placing its tag.
        const float TipLength = 0.0195f;

        // Labels (world units).
        const float HintFont = 4.2f;
        const float HintLift = 0.6f;
        const float TagFont = 3f;
        const float TagLift = 0.35f;
        // Machine units past the point of a lying pencil.
        const float TagBeyondTip = 0.02f;
        // Choice card width as a share of the view's width (ShopChoiceCard.ShowInView).
        const float CardViewShare = 0.17f;
        const float GridCardViewShare = 0.21f;
        static readonly Color UsedPencilColor = new(0.5f, 0.5f, 0.5f, 1f);
        static readonly Color UsedTagColor = new(0.62f, 0.6f, 0.56f, 1f);

        // Animation timings (unscaled seconds).
        const float LiftSeconds = 0.15f;
        const float ReturnSeconds = 0.25f;
        const float RefusedHintSeconds = 1.6f;

        [Tooltip("Plain paper for the score slots and the die net card (Casino_Paper).")]
        [SerializeField] Material paperMaterial;

        readonly PencilFlow _flow = new();
        readonly PencilView[] _pencils = new PencilView[3];
        readonly bool[] _used = new bool[3];
        readonly bool[] _usable = new bool[3];

        Transform _sheet;
        bool _partsFound;

        Transform _output;
        PaperCells _slots;
        DieNetCard _netCard;
        ShopChoiceCard _card;
        TextMeshPro _hint;
        ShopStage _stage;
        ShopInteraction _interaction;

        GameManager _game;
        ShopVisitState _visit;

        bool _focused;
        int _hovered = -1;
        Coroutine _animation;
        bool _animating;
        bool _callingGame;
        (string title, string reason)? _refusedHint;
        float _refusedUntil;

        sealed class PencilView
        {
            public Transform Root;
            public Collider Collider;
            public Renderer Body;
            public Material[] Materials;
            public Material[] UsedMaterials;
            public Vector3 RestPosition;
            public Quaternion RestRotation;
            public TextMeshPro Tag;
        }

        public override ShopAction[] Actions => PencilActions;

        /// <summary>
        /// Spent once each pencil is used this visit or has nothing it could write; never while a pencil is out.
        /// </summary>
        public override bool IsSpent
        {
            get
            {
                if (_game == null || _flow.HasPencil || _animating)
                    return false;
                for (int k = 0; k < 3; k++)
                {
                    if (!_used[k] && _usable[k])
                        return false;
                }

                return true;
            }
        }

        /// <summary>Where the controls are (for checks in play mode).</summary>
        public PencilStep Step => _flow.Step;
        public PencilKind? PencilOut => _flow.HasPencil ? _flow.Pencil : null;

        Camera ViewCamera => Camera.main;

        // ---- Unity ----

        void Awake() => FindParts();

        void OnEnable()
        {
            // Also here: a script reload in play mode re-enables without running Awake again.
            FindParts();
            Localization.Changed += OnLanguageChanged;
            Subscribe();
            Sync();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Localization.Changed -= OnLanguageChanged;
            Unsubscribe();
            StopAnimation();
            _focused = false;
            _flow.Restore();
            ClearTable();
            ResetPencils();
        }

        void OnDestroy()
        {
            foreach (PencilView view in _pencils)
            {
                if (view?.UsedMaterials == null)
                    continue;
                foreach (Material m in view.UsedMaterials)
                {
                    if (m != null && System.Array.IndexOf(view.Materials, m) < 0)
                        Destroy(m);
                }
            }
        }

        void Update()
        {
            if (_game == null && GameManager.Instance != null)
            {
                Subscribe();
                Sync();
            }

            int under = -1;
            PencilKind? pencilUnder = null;
            if (_focused && RaycastPointer(ViewCamera, out RaycastHit hit))
            {
                under = TargetAt(hit.collider);
                pencilUnder = PencilAt(hit.collider);
            }

            _hovered = under;
            RefreshTargets();
            UpdateHint(pencilUnder);
        }

        void LateUpdate() => PlaceLabels();

        // ---- ShopMachine ----

        public override void OnFocus()
        {
            _focused = true;
            Sync();
            BuildTargets();
        }

        public override void OnBack()
        {
            _focused = false;
            HideCard();
            if (_flow.Cancel())
                StartAnimation(SendHome(_flow.Pencil));
            else if (!_animating)
                ClearTargets();
        }

        public override void OnPointerDown(RaycastHit hit)
        {
            if (_animating)
                return;

            PencilKind? pencil = PencilAt(hit.collider);
            switch (_flow.Step)
            {
                case PencilStep.Idle:
                    if (pencil.HasValue)
                        TryPick(pencil.Value);
                    break;
                case PencilStep.Picked:
                case PencilStep.Choose:
                    if (pencil.HasValue)
                    {
                        if (pencil.Value == _flow.Pencil)
                            PutBack();
                        else
                            Swap(pencil.Value);
                        break;
                    }

                    int target = TargetAt(hit.collider);
                    if (target >= 0 && IsTargetFor(_flow.Pencil, target))
                    {
                        if (_flow.Select(target))
                            ShowChoice();
                    }
                    else if (_flow.Step == PencilStep.Choose)
                    {
                        CancelChoice();
                    }

                    break;
            }
        }

        // ---- Game state ----

        // Redraws the sheet's category names and an open card; the hint and pencil tags are worded every frame.
        void OnLanguageChanged()
        {
            Sync();
            if (_flow.Step == PencilStep.Choose && _game != null)
                ShowChoice();
        }

        void Subscribe()
        {
            Unsubscribe();
            _game = GameManager.Instance;
            if (_game == null)
                return;

            _visit = _game.ShopVisit;
            _visit.Changed += Sync;
            _game.YachtPointTypesChanged += Sync;
            _game.PlayerDiceChanged += Sync;
            _game.DuelChanged += Sync;
        }

        void Unsubscribe()
        {
            if (_game != null)
            {
                _game.YachtPointTypesChanged -= Sync;
                _game.PlayerDiceChanged -= Sync;
                _game.DuelChanged -= Sync;
            }

            if (_visit != null)
                _visit.Changed -= Sync;
            _game = null;
            _visit = null;
        }

        /// <summary>Makes the pencils and targets match the game: which pencils are used or useless, current values.</summary>
        void Sync()
        {
            if (_callingGame || !isActiveAndEnabled)
                return;

            for (int k = 0; k < 3; k++)
            {
                var kind = (PencilKind)k;
                _used[k] = _game != null && _game.ShopVisit.IsUsed(PencilFlow.ActionOf(kind));
                _usable[k] = _game != null && HasChoice(kind);
            }

            // The pencil that is out was used or lost its targets elsewhere: put it back.
            if (_flow.HasPencil && !_animating && !CanWrite(_flow.Pencil))
                PutBack();

            for (int k = 0; k < 3; k++)
            {
                if (!_flow.HasPencil || (int)_flow.Pencil != k)
                    ApplyPencilLook((PencilKind)k);
            }

            if (_slots != null)
                BuildTargets();
        }

        bool HasChoice(PencilKind kind)
        {
            switch (kind)
            {
                case PencilKind.Number:
                    return PencilFlow.HasNumberChoice(_game.MaxPlayerFace, _game.YachtPointTypes);
                case PencilKind.Special:
                    return PencilFlow.HasSpecialChoice(_game.PencilOffers, _game.YachtPointTypes);
                default:
                    return _game.TemplateDieCount > 0;
            }
        }

        bool CanWrite(PencilKind kind) => !_used[(int)kind] && _usable[(int)kind];

        // ---- Flow ----

        void TryPick(PencilKind kind)
        {
            if (!CanWrite(kind) || _game == null || !_game.CanUseShopAction(PencilFlow.ActionOf(kind)))
            {
                Refuse(PencilTitles[(int)kind], _used[(int)kind] ? UsedKey : PencilUseless[(int)kind]);
                return;
            }

            if (_flow.Pick(kind, true))
                StartAnimation(Lift(kind));
        }

        void PutBack()
        {
            HideCard();
            if (_flow.Cancel())
                StartAnimation(SendHome(_flow.Pencil));
        }

        void Swap(PencilKind next)
        {
            if (!CanWrite(next))
            {
                TryPick(next);
                return;
            }

            PencilKind current = _flow.Pencil;
            HideCard();
            if (_flow.Cancel())
                StartAnimation(SwapRoutine(current, next));
        }

        void CancelChoice()
        {
            HideCard();
            _flow.CancelChoice();
        }

        void ShowChoice()
        {
            if (_game == null)
                return;

            int target = _flow.Target;
            var options = new List<ShopChoiceCard.Option>();
            string title;
            switch (_flow.Pencil)
            {
                case PencilKind.Number:
                {
                    YachtPointEnum current = SlotCategory(target);
                    title = Localization.Get("ui.shop.pencil.to_number", YachtScoreRules.GetDisplayName(current));
                    foreach (PencilFlow.Choice<int> c in PencilFlow.NumberChoices(_game.MaxPlayerFace, _game.YachtPointTypes, target))
                    {
                        int n = c.Value;
                        options.Add(new ShopChoiceCard.Option(n.ToString(), c.Enabled, () => Commit(n)));
                    }

                    break;
                }
                case PencilKind.Special:
                {
                    YachtPointEnum current = SlotCategory(target);
                    title = Localization.Get("ui.shop.pencil.to_special", YachtScoreRules.GetDisplayName(current));
                    foreach (PencilFlow.Choice<YachtPointEnum> c in PencilFlow.SpecialChoices(_game.PencilOffers, current))
                    {
                        YachtPointEnum type = c.Value;
                        options.Add(new ShopChoiceCard.Option(YachtScoreRules.GetDisplayName(type), c.Enabled,
                            () => Commit((int)type)));
                    }

                    break;
                }
                default:
                {
                    Die die = FaceDie(target, out int faceIndex);
                    if (die == null)
                    {
                        CancelChoice();
                        return;
                    }

                    int value = die.GetFaceValue(faceIndex);
                    title = Localization.Get("ui.shop.pencil.to_face", die.FaceCount, value);
                    foreach (PencilFlow.Choice<int> c in PencilFlow.FaceChoices(die.FaceCount, value))
                    {
                        int v = c.Value;
                        options.Add(new ShopChoiceCard.Option(v.ToString(), c.Enabled, () => Commit(v)));
                    }

                    break;
                }
            }

            options.Add(new ShopChoiceCard.Option(Localization.Get("ui.shop.cancel"), true, CancelChoice));

            Camera cam = ViewCamera;
            if (cam == null || !TryGetFocusBounds(out Bounds bounds))
                return;
            if (_card == null)
                _card = ShopChoiceCard.Create(Output, "PencilChoiceCard");

            int columns = PencilFlow.ChoiceColumns(options.Count);
            _card.ShowInView(title, options, cam, bounds, columns > 1 ? GridCardViewShare : CardViewShare, columns);
        }

        /// <summary>Offers the picked value to the game; the pencil goes home if it is accepted.</summary>
        void Commit(int value)
        {
            if (_flow.Step != PencilStep.Choose || _game == null)
                return;

            int target = _flow.Target;
            PencilKind kind = _flow.Pencil;
            bool accepted;
            _callingGame = true;
            try
            {
                switch (kind)
                {
                    case PencilKind.Number:
                        accepted = _game.TryWriteNumberCategory(target, value);
                        break;
                    case PencilKind.Special:
                        accepted = _game.TryReplaceYachtPointType(target, (YachtPointEnum)value);
                        break;
                    default:
                        DieNetCard.TryDecode(target, out int dieIndex, out int faceIndex);
                        accepted = _game.TrySetTemplateDieFaceValue(dieIndex, faceIndex, value);
                        break;
                }
            }
            finally
            {
                _callingGame = false;
            }

            HideCard();
            if (!_flow.Commit(accepted))
            {
                Refuse(null, "ui.shop.pencil.refused");
                return;
            }

            _used[(int)kind] = true;
            BuildTargets();
            StartAnimation(ReturnWritten(kind));
        }

        // The hint is kept as keys (title key may be null) and worded when shown, so it follows the language.
        void Refuse(string titleKey, string reasonKey)
        {
            _refusedHint = (titleKey, reasonKey);
            _refusedUntil = Time.unscaledTime + RefusedHintSeconds;
        }

        // ---- Targets ----

        Transform Output => _output != null ? _output : _output = CreateOutput(transform, "PencilOutput");

        void BuildTargets()
        {
            if (_game == null || (!_focused && !_animating))
                return;

            if (_slots == null)
                _slots = PaperCells.Create<PaperCells>(Output, "ScoreSlots", paperMaterial);
            if (_netCard == null)
                _netCard = PaperCells.Create<DieNetCard>(Output, "DieNetCard", paperMaterial);

            _slots.Clear();
            IReadOnlyList<YachtPointEnum> types = _game.YachtPointTypes;
            int count = types.Count;
            if (_sheet != null && count > 0)
            {
                float pitch = SheetSlotsSpan / count;
                Quaternion rotation = _sheet.localRotation * Flat;
                for (int i = 0; i < count; i++)
                {
                    float x = -SheetSlotsSpan * 0.5f + (i + 0.5f) * pitch;
                    Vector3 center = _sheet.localPosition + _sheet.localRotation * new Vector3(x, SheetSlotsLift, SheetSlotsZ);
                    _slots.AddCell(i, center, rotation, new Vector2(SheetSlotsWidth, pitch * 0.82f),
                        YachtScoreRules.GetDisplayName(types[i]), SheetSlotFont);
                }
            }

            _netCard.Build(_game.TemplateDice, NetCardOrigin, Vector3.forward, Vector3.right, Flat);
        }

        // Emptied rather than hidden: the camera frames the anchor's renderers, inactive ones included.
        void ClearTargets()
        {
            if (_slots != null)
                _slots.Clear();
            if (_netCard != null)
                _netCard.Clear();
        }

        void RefreshTargets()
        {
            bool picked = _flow.Step == PencilStep.Picked || _flow.Step == PencilStep.Choose;
            bool sheet = picked && _flow.Pencil != PencilKind.Face;
            bool faces = picked && _flow.Pencil == PencilKind.Face;
            float time = Time.unscaledTime;
            if (_slots != null)
                _slots.Refresh(sheet, sheet ? _hovered : -1, sheet ? _flow.Target : -1, time);
            if (_netCard != null)
                _netCard.Refresh(faces, faces ? _hovered : -1, faces ? _flow.Target : -1, time);
        }

        int TargetAt(Collider collider)
        {
            if (collider == null)
                return -1;
            if (_slots != null && _slots.TryGetId(collider, out int slot))
                return slot;
            if (_netCard != null && _netCard.TryGetId(collider, out int face))
                return face;
            return -1;
        }

        static bool IsTargetFor(PencilKind kind, int target) =>
            kind == PencilKind.Face ? DieNetCard.TryDecode(target, out _, out _) : target >= 0 && !DieNetCard.TryDecode(target, out _, out _);

        YachtPointEnum SlotCategory(int slot) =>
            _game != null && slot >= 0 && slot < _game.YachtPointTypes.Count ? _game.YachtPointTypes[slot] : YachtPointEnum.NONE;

        Die FaceDie(int target, out int faceIndex)
        {
            faceIndex = -1;
            if (_game == null || !DieNetCard.TryDecode(target, out int dieIndex, out faceIndex))
                return null;
            Die die = _game.GetTemplateDie(dieIndex);
            return die != null && faceIndex < die.FaceCount ? die : null;
        }

        // ---- Pencils ----

        void FindParts()
        {
            if (_partsFound)
                return;

            _sheet = transform.Find("ScoreSheet");
            for (int k = 0; k < 3; k++)
            {
                Transform root = transform.Find(PencilNames[k]);
                if (root == null)
                    continue;

                var view = new PencilView
                {
                    Root = root,
                    Collider = root.GetComponent<Collider>(),
                    Body = root.GetComponent<Renderer>(),
                    RestPosition = root.localPosition,
                    RestRotation = root.localRotation,
                };
                if (view.Body != null)
                {
                    view.Materials = view.Body.sharedMaterials;
                    view.UsedMaterials = (Material[])view.Materials.Clone();
                    if (view.UsedMaterials.Length > 0 && view.UsedMaterials[0] != null)
                        view.UsedMaterials[0] = GreyCopy(view.UsedMaterials[0]);
                }

                _pencils[k] = view;
            }

            _stage = GetComponentInParent<ShopStage>(true);
            _interaction = GetComponentInParent<ShopInteraction>(true);
            _partsFound = true;
        }

        static Material GreyCopy(Material source)
        {
            var grey = new Material(source) { name = source.name + " (used)" };
            if (grey.HasProperty("_BaseColor"))
                grey.SetColor("_BaseColor", UsedPencilColor);
            if (grey.HasProperty("_OutlineColor"))
                grey.SetColor("_OutlineColor", UsedPencilColor * 0.25f);
            return grey;
        }

        /// <summary>Every pencil lying where it was, in its own colours.</summary>
        void ResetPencils()
        {
            foreach (PencilView view in _pencils)
            {
                if (view == null)
                    continue;
                view.Root.SetLocalPositionAndRotation(view.RestPosition, view.RestRotation);
                if (view.Body != null && view.Materials != null)
                    view.Body.sharedMaterials = view.Materials;
            }
        }

        void ApplyPencilLook(PencilKind kind)
        {
            PencilView view = View(kind);
            if (view?.Body == null || view.Materials == null)
                return;
            bool grey = !CanWrite(kind);
            view.Body.sharedMaterials = grey ? view.UsedMaterials : view.Materials;
            if (view.Tag != null)
                view.Tag.color = grey ? UsedTagColor : CasinoTheme.Text;
        }

        PencilView View(PencilKind kind) => _pencils[(int)kind];

        PencilKind? PencilAt(Collider collider)
        {
            if (collider == null)
                return null;
            for (int k = 0; k < 3; k++)
            {
                if (_pencils[k] != null && _pencils[k].Collider == collider)
                    return (PencilKind)k;
            }

            return null;
        }

        // ---- Labels ----

        void UpdateHint(PencilKind? pencilUnder)
        {
            if (!_focused && !_animating)
            {
                SetHint(string.Empty);
                return;
            }

            string text;
            if (_refusedHint.HasValue && Time.unscaledTime < _refusedUntil)
            {
                (string title, string reason) hint = _refusedHint.Value;
                text = hint.title == null
                    ? Localization.Get(hint.reason)
                    : Localization.Get(hint.title) + ": " + Localization.Get(hint.reason);
            }
            else
            {
                _refusedHint = null;
                text = StepHint(pencilUnder);
            }

            SetHint(text);
        }

        string StepHint(PencilKind? pencilUnder)
        {
            switch (_flow.Step)
            {
                case PencilStep.Idle:
                    if (pencilUnder.HasValue)
                    {
                        int k = (int)pencilUnder.Value;
                        string state = _used[k] ? UsedKey : !_usable[k] ? PencilUseless[k] : PencilUses[k];
                        return Localization.Get(PencilTitles[k]) + ": " + Localization.Get(state);
                    }

                    return Localization.Get("ui.shop.pencil.hint.pick");
                case PencilStep.Picked:
                    return Localization.Get(_flow.Pencil == PencilKind.Face ? "ui.shop.pencil.hint.face" : "ui.shop.pencil.hint.slot");
                case PencilStep.Choose:
                    return Localization.Get("ui.shop.pencil.hint.choose");
                default:
                    return string.Empty;
            }
        }

        // Labels are emptied rather than hidden: the camera frames the anchor's renderers, inactive ones included.
        void SetHint(string text)
        {
            text ??= string.Empty;
            if (_hint == null)
            {
                if (text.Length == 0)
                    return;
                _hint = CreateLabel("Hint", HintFont, new Vector2(16f, 1.4f));
            }

            if (_hint.text != text)
                _hint.text = text;
        }

        TextMeshPro CreateLabel(string name, float fontSize, Vector2 worldSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Output, false);
            var label = go.AddComponent<TextMeshPro>();
            label.font = CasinoTheme.Font;
            label.fontSize = fontSize;
            label.alignment = TextAlignmentOptions.Bottom;
            label.color = CasinoTheme.Text;
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = worldSize;
            label.rectTransform.pivot = new Vector2(0.5f, 0f);
            Vector3 parentScale = Output.lossyScale;
            go.transform.localScale = new Vector3(1f / Mathf.Max(parentScale.x, 1e-4f), 1f / Mathf.Max(parentScale.y, 1e-4f),
                1f / Mathf.Max(parentScale.z, 1e-4f));
            SetLayer(go.transform, gameObject.layer);
            return label;
        }

        void PlaceLabels()
        {
            Camera cam = ViewCamera;
            if (cam == null)
                return;

            Quaternion facing = cam.transform.rotation;
            if (_hint != null && TryGetFocusBounds(out Bounds bounds))
            {
                // Just above what the camera is looking at, as seen on screen.
                Vector3 up = cam.transform.up;
                float reach = Vector3.Dot(bounds.extents, new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z)));
                _hint.transform.SetPositionAndRotation(bounds.center + up * (reach + HintLift), facing);
            }

            for (int k = 0; k < 3; k++)
            {
                PencilView view = _pencils[k];
                if (view == null)
                    continue;

                if (view.Tag == null)
                {
                    if (!_focused)
                        continue;
                    view.Tag = CreateLabel("Tag_" + PencilNames[k], TagFont, new Vector2(3f, 0.8f));
                    ApplyPencilLook((PencilKind)k);
                }

                string tag = _focused ? Localization.Get(PencilTags[k]) : string.Empty;
                if (view.Tag.text != tag)
                    view.Tag.text = tag;
                // Just past the point of the pencil as it lies.
                Vector3 tipLocal = view.RestPosition + view.RestRotation * (Vector3.down * (TipLength + TagBeyondTip));
                view.Tag.transform.SetPositionAndRotation(Output.TransformPoint(tipLocal) + cam.transform.up * TagLift,
                    facing);
            }
        }

        /// <summary>The net card while the face pencil is out (the camera is on it), otherwise the machine.</summary>
        bool TryGetFocusBounds(out Bounds bounds)
        {
            if (_flow.HasPencil && _flow.Pencil == PencilKind.Face && _netCard != null && _netCard.Count > 0
                && TryGetRendererBounds(_netCard.transform, out bounds))
                return true;
            return TryGetBounds(out bounds);
        }

        static bool TryGetRendererBounds(Transform root, out Bounds bounds)
        {
            bounds = new Bounds();
            bool any = false;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(false))
            {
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

        // ---- Animation ----

        void StartAnimation(IEnumerator routine)
        {
            StopAnimation();
            _animating = true;
            _animation = StartCoroutine(Run(routine));
        }

        IEnumerator Run(IEnumerator routine)
        {
            yield return routine;
            _animating = false;
            _animation = null;
        }

        void StopAnimation()
        {
            if (_animation != null)
                StopCoroutine(_animation);
            _animation = null;
            _animating = false;
        }

        /// <summary>The picked pencil rises off the table toward the sheet.</summary>
        IEnumerator Lift(PencilKind kind)
        {
            PencilView view = View(kind);
            if (view == null)
            {
                _flow.Restore();
                yield break;
            }

            yield return MovePencil(view, view.RestPosition + PickedOffset, LiftSeconds);
            // The net card lies in front of the machine, outside its framing: move in on it.
            if (kind == PencilKind.Face && _netCard != null)
                Frame(_netCard.transform);
        }

        IEnumerator SendHome(PencilKind kind)
        {
            yield return MovePencil(View(kind), View(kind)?.RestPosition ?? Vector3.zero, ReturnSeconds);
            _flow.Returned();
            ApplyPencilLook(kind);
            if (!_focused)
                ClearTargets();
            else if (kind == PencilKind.Face)
                Frame(transform);
        }

        IEnumerator SwapRoutine(PencilKind current, PencilKind next)
        {
            yield return SendHome(current);
            // Backed out while the first pencil went home: leave the next one on the table.
            if (_focused && _flow.Pick(next, CanWrite(next)))
                yield return Lift(next);
        }

        /// <summary>After a write: the pencil goes home grey; the machine lets go once nothing is left to write.</summary>
        IEnumerator ReturnWritten(PencilKind kind)
        {
            yield return SendHome(kind);
            _animating = false;
            Sync();
            if (IsSpent && _interaction != null && _interaction.Focused == this)
                _interaction.Back();
        }

        static IEnumerator MovePencil(PencilView view, Vector3 to, float seconds)
        {
            if (view == null)
                yield break;
            Vector3 from = view.Root.localPosition;
            yield return Tween(seconds, t => view.Root.localPosition = Vector3.Lerp(from, to, Smooth(t)));
            view.Root.SetLocalPositionAndRotation(to, view.RestRotation);
        }

        void HideCard()
        {
            if (_card != null)
                _card.Hide();
        }

        void ClearTable()
        {
            HideCard();
            ClearTargets();
            SetHint(string.Empty);
        }

        /// <summary>Moves the camera in on <paramref name="target"/>'s renderers while this machine is focused.</summary>
        void Frame(Transform target)
        {
            if (_stage != null && _interaction != null && _interaction.Focused == this && target != null)
                _stage.Focus(target);
        }
    }
}
