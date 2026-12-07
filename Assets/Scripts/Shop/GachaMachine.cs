using System.Collections;
using System.Collections.Generic;
using DieDiceDie.Dice;
using DieDiceDie.UI;
using TMPro;
using UnityEngine;

namespace DieDiceDie.Shop
{
    /// <summary>
    /// The dice gacha on the shop table. While it is focused the player drags the <c>Handle</c> round in a circle
    /// (a click alone does nothing); a full turn rolls this visit's offers (<see cref="GameManager.TryRollGacha"/>),
    /// the <c>Outlet/Lid</c> opens and three capsules roll out onto the table and open on the offered dice. Clicking
    /// a die brings up a <see cref="ShopChoiceCard"/> ("추가" / "교체"); for "교체" the player's own dice are laid out
    /// in a row in front and the one clicked is given up. The take goes through
    /// <see cref="GameManager.TryTakeGachaDie"/>: if it is refused everything stays selectable; if it succeeds the
    /// chosen die flies into the row and the others go back into the dome.
    /// Only child parts move (never this root, which <see cref="ShopMachine"/> scales on hover), and the capsules,
    /// dice and card live in a separate object next to the machine, so the hover and spent looks never touch them.
    /// </summary>
    public class GachaMachine : ShopMachine
    {
        static readonly ShopAction[] GachaActions = { ShopAction.Gacha };

        // Positions and sizes are in the machine's own units (its anchor frame, scaled ×28 into the world). The
        // machine faces the player along +z, so the player's right is -x. The table top is y = 0.
        static readonly Vector3 OutletMouth = new(0f, 0.016f, 0.1f);
        const float OfferZ = 0.155f;
        const float OfferSpacing = 0.075f;
        // Copies keep the duel dice's relative sizes: one world unit of a duel die becomes this many machine units.
        const float OfferDieScale = 0.042f;
        const float CapsuleDiameter = 0.056f;
        const float CapsuleDieScale = 0.55f;
        const float RowZ = 0.228f;
        const float RowSpacing = 0.05f;
        const float RowDieScale = 0.034f;
        const float SelectedLift = 0.014f;
        const float SelectedSpinDegreesPerSecond = 70f;
        // Kind labels ("D8") above the dice: text size, and how far above the die's top they sit on screen (world
        // units along the camera's up, so the label clears the die from the shop camera's high angle).
        const float LabelFontSize = 5f;
        const float LabelLiftWorld = 0.3f;
        // Card next to the machine, in world units.
        const float CardWorldWidth = 5.4f;
        const float CardMargin = 0.4f;

        // Crank: press within this many handle radii (on screen) of the handle's centre to grab it.
        const float GrabRadiusFactor = 1.8f;
        const float HandleRadius = 0.035f;
        const float LidOpenDegrees = 105f;

        // Animation timings (unscaled seconds, like the shop camera).
        const float HandleSettleSeconds = 0.15f;
        const float LidSeconds = 0.2f;
        const float CapsuleRollSeconds = 0.55f;
        const float CapsuleStagger = 0.15f;
        const float CapsuleOpenSeconds = 0.3f;
        const float FlySeconds = 0.5f;
        const float HoldSeconds = 0.8f;
        const float ClearSeconds = 0.3f;

        static Mesh s_hemisphere;

        [Tooltip("Shell colours of the three capsules (top halves); the body material is used when empty.")]
        [SerializeField] Material[] capsuleShellMaterials = System.Array.Empty<Material>();
        [Tooltip("Clear lower half of the capsules; the dome glass in the scene.")]
        [SerializeField] Material capsuleBaseMaterial;

        readonly GachaFlow _flow = new();
        readonly List<OfferView> _offers = new();
        readonly List<RowView> _row = new();
        readonly List<(Transform Label, Transform Die, float AboveDie)> _labels = new();

        Transform _handle;
        Transform _lid;
        Transform _diceInside;
        Quaternion _handleRest;
        Quaternion _lidRest;
        bool _partsFound;

        Transform _output;
        ShopChoiceCard _card;
        ShopStage _stage;
        ShopInteraction _interaction;
        DieKindCatalog _catalog;

        GameManager _game;
        ShopVisitState _visit;

        bool _cranking;
        bool _hasLastMouse;
        Vector2 _lastMouse;
        Coroutine _animation;
        bool _dispensing;
        bool _takingAway;
        // Set while this machine itself calls into the game, so the change events it raises do not rebuild the table.
        bool _callingGame;

        public override ShopAction[] Actions => GachaActions;

        /// <summary>Where the controls are (for checks and tests in play mode).</summary>
        public GachaStep Step => _flow.Step;

        sealed class OfferView
        {
            public Transform Root;
            public Transform Die;
            public Collider Collider;
            public Transform Label;
            public Vector3 Rest;
            public float RestHeight;
            public float Spin;
        }

        sealed class RowView
        {
            public Transform Root;
            public Transform Die;
            public Collider Collider;
            public int DieIndex;
        }

        Camera ViewCamera => Camera.main;

        void Awake() => FindParts();

        void OnEnable()
        {
            Subscribe();
            Sync();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Unsubscribe();
            StopAnimation();
            ClearTable();
            ResetParts();
            _cranking = false;
            _flow.Restore(false, 0);
        }

        void Update()
        {
            if (_game == null && GameManager.Instance != null)
            {
                Subscribe();
                Sync();
            }

            AnimateSelection();
        }

        void LateUpdate() => FaceLabels();

        // ---- ShopMachine ----

        public override void OnFocus()
        {
            Sync();
            if (_offers.Count > 0)
                FrameTable();
        }

        public override void OnBack()
        {
            _cranking = false;
            if (_flow.Step == GachaStep.Card || _flow.Step == GachaStep.PickReplace)
            {
                _flow.Deselect();
                ClearRow();
                ShowChoice();
            }
        }

        public override void OnPointerDown(RaycastHit hit)
        {
            switch (_flow.Step)
            {
                case GachaStep.Crank:
                    _cranking = hit.collider != null && IsOnHandle(hit.point);
                    _hasLastMouse = false;
                    break;
                case GachaStep.Choose:
                case GachaStep.Card:
                case GachaStep.PickReplace:
                    Click(hit.collider);
                    break;
            }
        }

        public override void OnDrag(Vector2 mouse)
        {
            if (!_cranking || _flow.Step != GachaStep.Crank || _handle == null)
                return;

            Camera cam = ViewCamera;
            if (cam == null)
                return;

            Vector2 pivot = cam.WorldToScreenPoint(_handle.position);
            if (!_hasLastMouse || CrankMath.IsTooCloseToPivot(pivot, mouse) || CrankMath.IsTooCloseToPivot(pivot, _lastMouse))
            {
                // Near the pivot the angle is noise; just follow the mouse until it is clear again.
                _lastMouse = mouse;
                _hasLastMouse = true;
                return;
            }

            float delta = CrankMath.DeltaDegrees(pivot, _lastMouse, mouse);
            _lastMouse = mouse;
            if (Mathf.Approximately(delta, 0f))
                return;

            bool turned = _flow.Turn(delta);
            SetHandleAngle(_flow.CrankDegrees);
            if (turned)
            {
                _cranking = false;
                Roll();
            }
        }

        public override void OnPointerUp()
        {
            _cranking = false;
            _hasLastMouse = false;
        }

        // ---- Game state ----

        void Subscribe()
        {
            Unsubscribe();
            _game = GameManager.Instance;
            if (_game == null)
                return;

            _visit = _game.ShopVisit;
            _game.GachaOffersChanged += Sync;
            _game.PlayerDiceChanged += OnPlayerDiceChanged;
            _visit.Changed += Sync;
        }

        void Unsubscribe()
        {
            if (_game != null)
            {
                _game.GachaOffersChanged -= Sync;
                _game.PlayerDiceChanged -= OnPlayerDiceChanged;
            }

            if (_visit != null)
                _visit.Changed -= Sync;
            _game = null;
            _visit = null;
        }

        /// <summary>Makes the table match the game: nothing rolled, offers waiting, or gacha used this visit.</summary>
        void Sync()
        {
            if (_callingGame || !isActiveAndEnabled)
                return;

            bool used = _game != null && _game.ShopVisit.IsUsed(ShopAction.Gacha);
            int offerCount = _game != null ? _game.GachaOffers.Count : 0;
            if (used)
            {
                if (_takingAway)
                    return;
                if (_flow.Step != GachaStep.Done || _offers.Count > 0)
                {
                    StopAnimation();
                    ClearTable();
                    ResetParts();
                }

                _flow.Restore(true, offerCount);
                return;
            }

            if (offerCount > 0)
            {
                if (_dispensing || _offers.Count == offerCount)
                    return;

                // Rolled somewhere else (or the table was cleared while hidden): lay the offers out at rest.
                StopAnimation();
                ClearTable();
                ResetParts();
                _flow.Restore(false, offerCount);
                for (int i = 0; i < offerCount; i++)
                {
                    OfferView offer = CreateOffer(i, _game.GachaOffers[i]);
                    if (offer != null)
                    {
                        offer.Root.localPosition = offer.Rest;
                        offer.Die.localPosition = Vector3.up * offer.RestHeight;
                    }
                }

                ShowChoice();
                return;
            }

            if (_flow.Step != GachaStep.Crank || _offers.Count > 0 || _dispensing)
            {
                StopAnimation();
                ClearTable();
                ResetParts();
            }

            _flow.Restore(false, 0);
        }

        // The dice changed from elsewhere: "추가" may have filled up, and the replace row must match.
        void OnPlayerDiceChanged()
        {
            if (_callingGame)
                return;
            if (_flow.Step == GachaStep.PickReplace)
                BuildRow(-1);
            if (_flow.Step == GachaStep.Card || _flow.Step == GachaStep.PickReplace)
                ShowChoice();
        }

        void Roll()
        {
            bool rolled;
            _callingGame = true;
            try
            {
                rolled = _game != null && _game.TryRollGacha();
            }
            finally
            {
                _callingGame = false;
            }

            if (!rolled || _game.GachaOffers.Count == 0)
            {
                // The handle already sits a full turn round, which looks the same as at rest.
                _flow.CrankRejected();
                SetHandleAngle(0f);
                return;
            }

            StartAnimation(Dispense());
        }

        void Click(Collider collider)
        {
            int offer = IndexOf(_offers, collider);
            if (offer >= 0)
            {
                if (_flow.Select(offer, _offers.Count))
                {
                    ClearRow();
                    ShowChoice();
                }

                return;
            }

            if (_flow.Step == GachaStep.PickReplace)
            {
                int slot = RowIndexOf(collider);
                if (slot >= 0)
                {
                    Take(_row[slot].DieIndex);
                    return;
                }
            }

            // Anywhere else: put the pick back.
            _flow.Deselect();
            ClearRow();
            ShowChoice();
        }

        void ChooseAdd() => Take(-1);

        void ChooseReplace()
        {
            if (!_flow.BeginReplace())
                return;
            BuildRow(-1);
            ShowChoice();
            FrameTable();
        }

        void CancelReplace()
        {
            if (_flow.Step != GachaStep.PickReplace)
                return;
            _flow.Select(_flow.SelectedOffer, _offers.Count);
            ClearRow();
            ShowChoice();
        }

        void Take(int replaceIndex)
        {
            int offer = _flow.SelectedOffer;
            if (_game == null || offer < 0 || offer >= _offers.Count)
                return;

            // The row as it is before the take; adding flies into one more slot at its end.
            int count = _game.TemplateDieCount;
            if (replaceIndex < 0)
                BuildRow(count + 1);

            bool taken;
            _callingGame = true;
            try
            {
                taken = _game.TryTakeGachaDie(offer, replaceIndex);
            }
            finally
            {
                _callingGame = false;
            }

            if (!taken)
            {
                _flow.TakeFailed();
                ClearRow();
                ShowChoice();
                return;
            }

            _flow.Taken();
            HideCard();
            StartAnimation(TakeAway(offer, replaceIndex < 0 ? count : replaceIndex, replaceIndex >= 0));
        }

        // ---- Card ----

        void ShowChoice()
        {
            int offer = _flow.SelectedOffer;
            if (_game == null || offer < 0 || offer >= _offers.Count || offer >= _game.GachaOffers.Count)
            {
                HideCard();
                return;
            }

            DieKind kind = _game.GachaOffers[offer];
            var options = new List<ShopChoiceCard.Option>(2);
            string title;
            if (_flow.Step == GachaStep.PickReplace)
            {
                title = $"{kind}: 뺄 주사위를 고르세요";
                options.Add(new ShopChoiceCard.Option("취소", true, CancelReplace));
            }
            else
            {
                int count = _game.TemplateDieCount;
                title = $"{kind} 주사위";
                bool canAdd = GachaFlow.AddEnabled(count);
                options.Add(new ShopChoiceCard.Option(canAdd ? "추가" : "추가 (가득 참)",
                    canAdd && _game.CanAddPlayerDie(kind), ChooseAdd));
                options.Add(new ShopChoiceCard.Option("교체", GachaFlow.ReplaceEnabled(count), ChooseReplace));
            }

            Camera cam = ViewCamera;
            if (cam == null || !TryGetBounds(out Bounds bounds))
                return;

            if (_card == null)
                _card = ShopChoiceCard.Create(Output, "GachaChoiceCard");

            // Beside the machine on the player's right, level with its middle.
            Vector3 right = cam.transform.right;
            float half = Mathf.Abs(Vector3.Dot(bounds.extents, new Vector3(Mathf.Abs(right.x), Mathf.Abs(right.y),
                Mathf.Abs(right.z))));
            Vector3 center = bounds.center + right * (half + CardMargin + CardWorldWidth * 0.5f);
            _card.Show(title, options, center, CardWorldWidth, cam);
        }

        void HideCard()
        {
            if (_card != null)
                _card.Hide();
        }

        // ---- Table objects ----

        Transform Output
        {
            get
            {
                if (_output == null)
                {
                    Transform parent = transform.parent != null ? transform.parent : transform;
                    _output = new GameObject("GachaOutput").transform;
                    _output.SetParent(parent, false);
                    // In the anchor's frame: the same frame as the machine at rest.
                    _output.localPosition = transform.parent != null ? transform.localPosition : Vector3.zero;
                    _output.localRotation = transform.parent != null ? transform.localRotation : Quaternion.identity;
                    _output.localScale = Vector3.one;
                }

                return _output;
            }
        }

        OfferView CreateOffer(int index, DieKind kind)
        {
            if (_catalog == null)
                _catalog = DieKindCatalog.Load();
            Die prefab = _catalog != null ? _catalog.GetPrefab(kind) : null;
            if (prefab == null)
                return null;

            var root = new GameObject("Offer" + index).transform;
            root.SetParent(Output, false);
            int count = _game != null ? _game.GachaOffers.Count : ShopTuning.GachaOfferCount;
            // Offer 0 on the player's left: the player's right is -x.
            Vector3 rest = new(-GachaFlow.RowOffset(index, count, OfferSpacing), 0f, OfferZ);
            root.localPosition = rest;

            Transform die = CreateDieCopy(prefab, root, OfferDieScale, out float restHeight);
            die.localRotation = Quaternion.Euler(0f, 20f * (index - 1), 0f);
            var view = new OfferView
            {
                Root = root,
                Die = die,
                Collider = die.GetComponent<Collider>(),
                Rest = rest,
                RestHeight = restHeight,
                Label = CreateLabel(root, die, kind.ToString(), restHeight),
            };
            _offers.Add(view);
            return view;
        }

        void BuildRow(int slots)
        {
            ClearRow();
            if (_game == null)
                return;

            int count = _game.TemplateDieCount;
            if (slots < count)
                slots = count;
            for (int i = 0; i < count; i++)
            {
                Die source = _game.GetTemplateDie(i);
                if (source == null)
                    continue;

                var root = new GameObject("MyDie" + i).transform;
                root.SetParent(Output, false);
                root.localPosition = RowSlot(i, slots);
                Transform die = CreateDieCopy(source, root, RowDieScale, out float restHeight);
                die.localPosition = Vector3.up * restHeight;
                CreateLabel(root, die, "D" + source.FaceCount, restHeight);
                _row.Add(new RowView { Root = root, Die = die, Collider = die.GetComponent<Collider>(), DieIndex = i });
            }
        }

        static Vector3 RowSlot(int index, int slots) => new(-GachaFlow.RowOffset(index, slots, RowSpacing), 0f, RowZ);

        void ClearRow()
        {
            foreach (RowView view in _row)
            {
                if (view.Root != null)
                    Destroy(view.Root.gameObject);
            }

            _row.Clear();
        }

        void ClearTable()
        {
            HideCard();
            ClearRow();
            foreach (OfferView view in _offers)
            {
                if (view.Root != null)
                    Destroy(view.Root.gameObject);
            }

            _offers.Clear();
            if (_output != null)
            {
                // Capsules and anything else left mid-animation.
                for (int i = _output.childCount - 1; i >= 0; i--)
                {
                    Transform child = _output.GetChild(i);
                    if (_card == null || child != _card.transform)
                        Destroy(child.gameObject);
                }
            }
        }

        /// <summary>
        /// A still copy of <paramref name="source"/>'s look under <paramref name="parent"/>: no Die, no physics, all
        /// renderers on, one box collider for clicks. Each world unit of the source becomes <paramref name="scale"/> of
        /// the parent's units, so dice keep the sizes they have in the duel. <paramref name="restHeight"/> is the local
        /// height that puts its bottom on the parent's origin.
        /// </summary>
        Transform CreateDieCopy(Die source, Transform parent, float scale, out float restHeight)
        {
            // Built under an inactive holder so the copy's Awake never runs.
            var holder = new GameObject("DieCopyHolder");
            holder.SetActive(false);
            Die copy = Instantiate(source, holder.transform, false);
            GameObject go = copy.gameObject;
            go.name = "Die (" + source.FaceCount + ")";
            DestroyImmediate(copy);
            foreach (Rigidbody body in go.GetComponentsInChildren<Rigidbody>(true))
                DestroyImmediate(body);
            foreach (Collider collider in go.GetComponentsInChildren<Collider>(true))
                DestroyImmediate(collider);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                r.enabled = true;
            SetLayer(go.transform, gameObject.layer);

            var filter = go.GetComponent<MeshFilter>();
            Bounds mesh = filter != null && filter.sharedMesh != null
                ? filter.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one);
            Vector3 sourceScale = source.transform.lossyScale;
            var box = go.AddComponent<BoxCollider>();
            box.center = mesh.center;
            box.size = mesh.size * 1.15f;

            Transform t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = sourceScale * scale;
            Destroy(holder);
            restHeight = -mesh.min.y * sourceScale.y * scale;
            return t;
        }

        /// <summary>
        /// A kind label <paramref name="aboveDie"/> (local units) over <paramref name="die"/>, so it follows the die when
        /// it is lifted; placed every frame by <see cref="FaceLabels"/>.
        /// </summary>
        Transform CreateLabel(Transform parent, Transform die, string text, float aboveDie)
        {
            var go = new GameObject("KindLabel");
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<TextMeshPro>();
            label.font = CasinoTheme.Font;
            label.text = text;
            label.fontSize = LabelFontSize;
            label.alignment = TextAlignmentOptions.Bottom;
            label.color = CasinoTheme.Text;
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = new Vector2(4f, 1f);
            label.rectTransform.pivot = new Vector2(0.5f, 0f);
            Vector3 parentScale = parent.lossyScale;
            go.transform.localScale = new Vector3(1f / Mathf.Max(parentScale.x, 1e-4f), 1f / Mathf.Max(parentScale.y, 1e-4f),
                1f / Mathf.Max(parentScale.z, 1e-4f));
            SetLayer(go.transform, gameObject.layer);
            _labels.Add((go.transform, die, aboveDie));
            return go.transform;
        }

        void FaceLabels()
        {
            _labels.RemoveAll(entry => entry.Label == null);
            Camera cam = ViewCamera;
            if (cam == null)
                return;

            Quaternion facing = cam.transform.rotation;
            Vector3 lift = cam.transform.up * LabelLiftWorld;
            foreach (var (label, die, aboveDie) in _labels)
            {
                float dieY = die != null ? die.localPosition.y : aboveDie;
                label.SetPositionAndRotation(label.parent.TransformPoint(Vector3.up * (dieY + aboveDie)) + lift, facing);
            }
        }

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform child in t)
                SetLayer(child, layer);
        }

        static int IndexOf(List<OfferView> views, Collider collider)
        {
            if (collider == null)
                return -1;
            for (int i = 0; i < views.Count; i++)
            {
                if (views[i].Collider == collider)
                    return i;
            }

            return -1;
        }

        int RowIndexOf(Collider collider)
        {
            if (collider == null)
                return -1;
            for (int i = 0; i < _row.Count; i++)
            {
                if (_row[i].Collider == collider)
                    return i;
            }

            return -1;
        }

        // ---- Parts ----

        void FindParts()
        {
            if (_partsFound)
                return;

            _handle = transform.Find("Handle");
            _lid = transform.Find("Outlet/Lid");
            _diceInside = transform.Find("DiceInside");
            if (_handle != null)
                _handleRest = _handle.localRotation;
            if (_lid != null)
                _lidRest = _lid.localRotation;
            _stage = GetComponentInParent<ShopStage>(true);
            _interaction = GetComponentInParent<ShopInteraction>(true);
            _partsFound = true;
        }

        void ResetParts()
        {
            SetHandleAngle(0f);
            SetLidOpen(0f);
        }

        // Positive is clockwise as the player sees it: the handle's local +z points at the player.
        void SetHandleAngle(float degrees)
        {
            if (_handle != null)
                _handle.localRotation = _handleRest * Quaternion.Euler(0f, 0f, degrees);
        }

        // The lid hangs from its top edge; opening swings its bottom out toward the player and up.
        void SetLidOpen(float t)
        {
            if (_lid != null)
                _lid.localRotation = _lidRest * Quaternion.Euler(-LidOpenDegrees * Mathf.Clamp01(t), 0f, 0f);
        }

        bool IsOnHandle(Vector3 worldPoint)
        {
            Camera cam = ViewCamera;
            if (cam == null || _handle == null)
                return false;

            Vector2 pivot = cam.WorldToScreenPoint(_handle.position);
            Vector2 point = cam.WorldToScreenPoint(worldPoint);
            float radiusWorld = HandleRadius * _handle.lossyScale.x;
            Vector2 rim = cam.WorldToScreenPoint(_handle.position + cam.transform.right * radiusWorld);
            float radius = Vector2.Distance(pivot, rim);
            return Vector2.Distance(pivot, point) <= radius * GrabRadiusFactor;
        }

        void FrameTable()
        {
            if (_stage != null && _interaction != null && _interaction.Focused == this && transform.parent != null)
                _stage.Focus(transform.parent);
        }

        // ---- Animation ----

        void StartAnimation(IEnumerator routine)
        {
            StopAnimation();
            _animation = StartCoroutine(routine);
        }

        void StopAnimation()
        {
            if (_animation != null)
                StopCoroutine(_animation);
            _animation = null;
            _dispensing = false;
            _takingAway = false;
        }

        void AnimateSelection()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _offers.Count; i++)
            {
                OfferView view = _offers[i];
                if (view.Die == null || _dispensing || _takingAway)
                    continue;

                bool selected = i == _flow.SelectedOffer;
                float targetHeight = view.RestHeight + (selected ? SelectedLift : 0f);
                Vector3 p = view.Die.localPosition;
                p.y = Mathf.MoveTowards(p.y, targetHeight, SelectedLift * 6f * dt);
                view.Die.localPosition = p;
                if (selected)
                {
                    view.Spin += SelectedSpinDegreesPerSecond * dt;
                    view.Die.localRotation = Quaternion.Euler(0f, 20f * (i - 1) + view.Spin, 0f);
                }
            }
        }

        IEnumerator Dispense()
        {
            _dispensing = true;
            HideCard();

            // The handle clunks home on the full turn.
            float from = _flow.CrankDegrees;
            float home = Mathf.Round(from / GachaFlow.TurnDegrees) * GachaFlow.TurnDegrees;
            yield return Tween(HandleSettleSeconds, t => SetHandleAngle(Mathf.Lerp(from, home, Smooth(t))));
            SetHandleAngle(0f);
            yield return Tween(LidSeconds, t => SetLidOpen(Smooth(t)));

            IReadOnlyList<DieKind> kinds = _game.GachaOffers;
            var capsules = new List<Transform>(kinds.Count);
            for (int i = 0; i < kinds.Count; i++)
            {
                OfferView offer = CreateOffer(i, kinds[i]);
                if (offer == null)
                    continue;
                offer.Die.localScale *= CapsuleDieScale;
                offer.Die.localPosition = Vector3.up * CapsuleDiameter * 0.5f;
                offer.Label.gameObject.SetActive(false);
                offer.Root.localPosition = OutletMouth;
                offer.Root.gameObject.SetActive(false);
                capsules.Add(CreateCapsule(offer.Root, i));
            }

            // Roll out one after another along a short hop onto the table.
            float total = CapsuleRollSeconds + CapsuleStagger * Mathf.Max(0, _offers.Count - 1);
            for (float elapsed = 0f; elapsed < total; elapsed += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < _offers.Count; i++)
                    PlaceRollingCapsule(_offers[i], i, Mathf.Clamp01((elapsed - i * CapsuleStagger) / CapsuleRollSeconds));
                yield return null;
            }

            for (int i = 0; i < _offers.Count; i++)
                PlaceRollingCapsule(_offers[i], i, 1f);

            StartCoroutine(Tween(LidSeconds, t => SetLidOpen(1f - Smooth(t))));

            // The capsules pop open: the shell lifts away, the die grows out onto the table.
            var dieScales = new List<Vector3>(_offers.Count);
            foreach (OfferView offer in _offers)
                dieScales.Add(offer.Die.localScale / CapsuleDieScale);
            yield return Tween(CapsuleOpenSeconds, t =>
            {
                float s = Smooth(t);
                for (int i = 0; i < _offers.Count; i++)
                {
                    OfferView offer = _offers[i];
                    if (i < capsules.Count && capsules[i] != null)
                    {
                        Transform top = capsules[i].GetChild(0);
                        Transform bottom = capsules[i].GetChild(1);
                        top.localPosition = Vector3.up * (0.5f + 0.8f * s);
                        top.localRotation = Quaternion.Euler(0f, 0f, 70f * s);
                        top.localScale = Vector3.one * (1f - s);
                        bottom.localScale = Vector3.one * (1f - s);
                    }

                    offer.Die.localScale = dieScales[i] * Mathf.Lerp(CapsuleDieScale, 1f, s);
                    offer.Die.localPosition = Vector3.up * Mathf.Lerp(CapsuleDiameter * 0.5f, offer.RestHeight, s);
                    offer.Root.localRotation = Quaternion.Slerp(offer.Root.localRotation, Quaternion.identity, s);
                }
            });

            foreach (Transform capsule in capsules)
            {
                if (capsule != null)
                    Destroy(capsule.gameObject);
            }

            foreach (OfferView offer in _offers)
            {
                offer.Root.localRotation = Quaternion.identity;
                offer.Label.gameObject.SetActive(true);
            }

            _dispensing = false;
            _flow.Dispensed();
            _animation = null;
            FrameTable();
        }

        void PlaceRollingCapsule(OfferView offer, int index, float t)
        {
            if (t <= 0f)
                return;
            if (!offer.Root.gameObject.activeSelf)
                offer.Root.gameObject.SetActive(true);

            // Drop out of the outlet, then roll along the table to the rest spot with a small bounce.
            float s = Smooth(t);
            Vector3 p = Vector3.Lerp(OutletMouth, offer.Rest, s);
            float bounce = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)) * (1f - t) * 0.02f;
            p.y = Mathf.Lerp(OutletMouth.y, 0f, Mathf.Clamp01(t * 3f)) + bounce;
            offer.Root.localPosition = p;

            Vector3 travel = offer.Rest - OutletMouth;
            travel.y = 0f;
            float distance = travel.magnitude * s;
            float rollDegrees = distance / (CapsuleDiameter * 0.5f) * Mathf.Rad2Deg;
            Vector3 axis = Vector3.Cross(Vector3.up, travel.normalized);
            offer.Root.localRotation = Quaternion.AngleAxis(rollDegrees, axis.sqrMagnitude > 0f ? axis : Vector3.right);
        }

        Transform CreateCapsule(Transform offerRoot, int index)
        {
            var capsule = new GameObject("Capsule").transform;
            capsule.SetParent(offerRoot, false);
            capsule.localPosition = Vector3.up * CapsuleDiameter * 0.5f;
            capsule.localScale = Vector3.one * CapsuleDiameter;

            Material shell = capsuleShellMaterials != null && capsuleShellMaterials.Length > 0
                ? capsuleShellMaterials[index % capsuleShellMaterials.Length] : null;
            if (shell == null)
                shell = BodyMaterial();
            Material glass = capsuleBaseMaterial != null ? capsuleBaseMaterial : shell;

            CreateHalf(capsule, "Top", shell, Quaternion.identity);
            CreateHalf(capsule, "Bottom", glass, Quaternion.Euler(180f, 0f, 0f));
            return capsule;
        }

        void CreateHalf(Transform capsule, string name, Material material, Quaternion rotation)
        {
            var half = new GameObject(name);
            half.transform.SetParent(capsule, false);
            half.transform.localRotation = rotation;
            half.layer = gameObject.layer;
            half.AddComponent<MeshFilter>().sharedMesh = Hemisphere();
            half.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        Material BodyMaterial()
        {
            Transform body = transform.Find("Body");
            var r = body != null ? body.GetComponent<Renderer>() : null;
            return r != null ? r.sharedMaterial : null;
        }

        IEnumerator TakeAway(int offerIndex, int slot, bool replacing)
        {
            _takingAway = true;
            OfferView chosen = _offers[offerIndex];
            chosen.Label.gameObject.SetActive(false);

            int slots = Mathf.Max(_row.Count, slot + 1);
            Vector3 target = RowSlot(slot, slots);
            RowView replaced = null;
            if (replacing)
            {
                foreach (RowView view in _row)
                {
                    if (view.DieIndex == slot)
                        replaced = view;
                }
            }

            Vector3 replacedScale = replaced != null ? replaced.Root.localScale : Vector3.one;
            Vector3 domeCenter = _diceInside != null && _output != null
                ? _output.InverseTransformPoint(_diceInside.position) : new Vector3(0f, 0.235f, 0f);
            var others = new List<(OfferView View, Vector3 From)>();
            for (int i = 0; i < _offers.Count; i++)
            {
                if (i != offerIndex)
                {
                    _offers[i].Label.gameObject.SetActive(false);
                    others.Add((_offers[i], _offers[i].Root.localPosition));
                }
            }

            Vector3 from = chosen.Root.localPosition;
            float chosenFrom = chosen.Die.localPosition.y;
            float rowDieHeight = chosen.RestHeight * RowDieScale / OfferDieScale;
            Vector3 chosenScale = chosen.Die.localScale;
            yield return Tween(FlySeconds, t =>
            {
                float s = Smooth(t);
                Vector3 p = Vector3.Lerp(from, target, s);
                p.y += Mathf.Sin(t * Mathf.PI) * 0.05f;
                chosen.Root.localPosition = p;
                chosen.Die.localPosition = Vector3.up * Mathf.Lerp(chosenFrom, rowDieHeight, s);
                chosen.Die.localScale = chosenScale * Mathf.Lerp(1f, RowDieScale / OfferDieScale, s);
                chosen.Die.localRotation = Quaternion.Euler(360f * s, chosen.Spin + 20f * (offerIndex - 1), 0f);
                if (replaced != null)
                    replaced.Root.localScale = replacedScale * (1f - Mathf.Clamp01(t * 2f));

                // The others go back up into the dome.
                foreach (var (view, start) in others)
                {
                    Vector3 q = Vector3.Lerp(start, domeCenter, s);
                    q.y += Mathf.Sin(t * Mathf.PI) * 0.06f;
                    view.Root.localPosition = q;
                    view.Root.localScale = Vector3.one * (1f - s * s);
                }
            });

            if (replaced != null)
                replaced.Root.gameObject.SetActive(false);
            foreach (var (view, _) in others)
                view.Root.gameObject.SetActive(false);

            yield return WaitUnscaled(HoldSeconds);

            var shrinking = new List<Transform>();
            shrinking.Add(chosen.Root);
            foreach (RowView view in _row)
                shrinking.Add(view.Root);
            yield return Tween(ClearSeconds, t =>
            {
                foreach (Transform root in shrinking)
                {
                    if (root != null)
                        root.localScale = Vector3.one * (1f - Smooth(t));
                }
            });

            _takingAway = false;
            _animation = null;
            ClearTable();
            if (_interaction != null && _interaction.Focused == this)
                _interaction.Back();
        }

        static IEnumerator Tween(float seconds, System.Action<float> step)
        {
            for (float elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
            {
                step(Mathf.Clamp01(elapsed / seconds));
                yield return null;
            }

            step(1f);
        }

        static IEnumerator WaitUnscaled(float seconds)
        {
            for (float elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
                yield return null;
        }

        static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        // ---- Capsule mesh ----

        /// <summary>A closed half sphere (dome up, flat face down), diameter 1, flat face on the origin.</summary>
        static Mesh Hemisphere()
        {
            if (s_hemisphere != null)
                return s_hemisphere;

            const int Rings = 6;
            const int Segments = 18;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();

            for (int r = 0; r <= Rings; r++)
            {
                float phi = r / (float)Rings * Mathf.PI * 0.5f;
                for (int s = 0; s <= Segments; s++)
                {
                    float theta = s / (float)Segments * Mathf.PI * 2f;
                    Vector3 n = new(Mathf.Cos(phi) * Mathf.Cos(theta), Mathf.Sin(phi), Mathf.Cos(phi) * Mathf.Sin(theta));
                    vertices.Add(n * 0.5f);
                    normals.Add(n);
                }
            }

            for (int r = 0; r < Rings; r++)
            {
                for (int s = 0; s < Segments; s++)
                {
                    int a = r * (Segments + 1) + s;
                    int b = a + 1;
                    int c = a + Segments + 1;
                    int d = c + 1;
                    AddTriangle(vertices, triangles, a, b, c, normals[a]);
                    AddTriangle(vertices, triangles, b, d, c, normals[b]);
                }
            }

            // Flat face.
            int center = vertices.Count;
            vertices.Add(Vector3.zero);
            normals.Add(Vector3.down);
            int ring = vertices.Count;
            for (int s = 0; s <= Segments; s++)
            {
                vertices.Add(vertices[s]);
                normals.Add(Vector3.down);
            }

            for (int s = 0; s < Segments; s++)
                AddTriangle(vertices, triangles, center, ring + s, ring + s + 1, Vector3.down);

            s_hemisphere = new Mesh { name = "GachaCapsuleHalf", hideFlags = HideFlags.DontSave };
            s_hemisphere.SetVertices(vertices);
            s_hemisphere.SetNormals(normals);
            s_hemisphere.SetTriangles(triangles, 0);
            s_hemisphere.RecalculateBounds();
            return s_hemisphere;
        }

        // Unity draws a triangle's front where Cross(v1 - v0, v2 - v0) points; wind each one to face outward.
        static void AddTriangle(List<Vector3> v, List<int> triangles, int i0, int i1, int i2, Vector3 outward)
        {
            Vector3 normal = Vector3.Cross(v[i1] - v[i0], v[i2] - v[i0]);
            if (Vector3.Dot(normal, outward) < 0f)
                (i1, i2) = (i2, i1);
            triangles.Add(i0);
            triangles.Add(i1);
            triangles.Add(i2);
        }
    }
}
