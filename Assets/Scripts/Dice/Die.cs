using System;
using TMPro;
using UnityEngine;

namespace DieDiceDie.Dice
{
    [Serializable]
    public struct FaceSlot
    {
        public Vector3 localNormal;
        public TMP_Text label;
        /// <summary>More prints of the same value (a D4 shows its top number on all three upper faces).</summary>
        public TMP_Text[] extraLabels;
    }

    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class Die : MonoBehaviour
    {
        [SerializeField] float mass = 0.08f;
        [SerializeField] float linearDamping = 0.35f;
        [SerializeField] float angularDamping = 0.55f;
        [SerializeField] FaceSlot[] faceSlots = Array.Empty<FaceSlot>();
        [SerializeField] int[] faceValues = { 1, 2, 3, 4, 5, 6 };
        [SerializeField] bool isTemplate;

        const float PlayerPhysicsSeconds = 0.72f;
        const float QuickPhysicsSeconds = 0.38f;
        const float PlayerLandingSeconds = 0.58f;
        const float QuickLandingSeconds = 0.42f;
        const float FloorClearance = 0.002f;

        Rigidbody _body;
        Collider _collider;
        Vector3[] _meshVertices;
        readonly Collider[] _nearbyColliders = new Collider[16];
        float _floorY;
        bool _settled;
        float _rollElapsed;
        bool _quickRoll;
        int _targetFaceIndex = -1;
        float _landingElapsed;
        float _landingDuration;
        Vector3 _landingStart;
        Vector3 _landingVelocity;
        Vector3 _landingTip;
        float _landingStartClearance;
        Quaternion _landingStartRotation;
        Quaternion _landingCorrection;
        Vector3 _landingSpinAxis;
        float _landingSpinSpeed;
        bool _isFixed;
        DiceFixSlot _fixedSlot;
        Transform _restoreParent;
        Vector3 _restoreLocalPosition;
        Quaternion _restoreLocalRotation;

        public Rigidbody Body => _body;
        public bool IsSettled => _settled;
        public bool IsFixed => _isFixed;
        public int FaceCount => GetActiveFaceCount();
        public bool IsRolling => _targetFaceIndex >= 0 && !_settled;
        public int TopValue => _settled ? GetFaceValue(_targetFaceIndex) : 0;
        public int FaceValue => TopValue;
        public bool IsTemplate => isTemplate;

        public static event Action<Die> SettleStateChanged;

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _collider = GetComponent<Collider>();
            ConfigureRigidbody();
            EnsureCollider();
            SyncFaceValuesToSlotCount();
            RefreshAllLabels();

            if (isTemplate)
                ConfigureAsTemplate();
        }

        void OnValidate()
        {
            if (faceSlots == null)
                faceSlots = Array.Empty<FaceSlot>();

            if (faceValues == null)
                faceValues = Array.Empty<int>();

            SyncFaceValuesToSlotCount();
            RefreshAllLabels();

            if (!isActiveAndEnabled)
                return;

            CacheComponentsIfNeeded();

            if (isTemplate)
                ApplyTemplatePresentation();
            else if (!Application.isPlaying)
                ApplyRollPresentation();
        }

        void ConfigureRigidbody()
        {
            _body.mass = mass;
            _body.linearDamping = linearDamping;
            _body.angularDamping = angularDamping;
            _body.maxAngularVelocity = 16f;
            _body.collisionDetectionMode = RollingCollisionMode;
            if (_collider is MeshCollider)
                _body.maxLinearVelocity = 12f;
            if (_meshVertices == null && _collider is MeshCollider mesh && mesh.sharedMesh != null
                && mesh.sharedMesh.isReadable)
                _meshVertices = mesh.sharedMesh.vertices;
        }

        CollisionDetectionMode RollingCollisionMode => _collider is MeshCollider
            ? CollisionDetectionMode.Discrete
            : CollisionDetectionMode.ContinuousDynamic;

        void EnsureCollider()
        {
            if (GetComponent<Collider>() != null)
                return;

            var box = gameObject.AddComponent<BoxCollider>();
            box.size = Vector3.one * 1.4f;
        }

        public int GetFaceValue(int index)
        {
            if (!IsValidFaceIndex(index))
                return 0;

            return faceValues[index];
        }

        public void SetFaceValue(int index, int newValue)
        {
            if (!IsValidFaceIndex(index))
                return;

            faceValues[index] = newValue;
            RefreshLabel(index);
        }

        public DieData ToData()
        {
            var data = new DieData();
            data.SetFaceCount(GetActiveFaceCount());

            for (int i = 0; i < GetActiveFaceCount(); i++)
                data.SetFaceValue(i, faceValues[i]);

            return data;
        }

        public void ApplyFrom(DieData data)
        {
            if (data == null)
                return;

            int count = Mathf.Min(GetActiveFaceCount(), data.FaceCount);
            for (int i = 0; i < count; i++)
                SetFaceValue(i, data.GetFaceValue(i));
        }

        public void CopyFrom(Die template)
        {
            if (template == null)
                return;

            ApplyFrom(template.ToData());
        }

        public void ConfigureAsTemplate()
        {
            isTemplate = true;
            CacheComponentsIfNeeded();

            _body.interpolation = RigidbodyInterpolation.None;
            SetFixedPhysics(true);
            ApplyTemplatePresentation();
        }

        public void ConfigureAsRollInstance()
        {
            isTemplate = false;
            CacheComponentsIfNeeded();

            ApplyRollPresentation();
            _body.isKinematic = false;
            _body.useGravity = true;
            ConfigureRigidbody();
            ResetSettleState();
        }

        public void ResetForPool()
        {
            CacheComponentsIfNeeded();
            if (_fixedSlot != null)
                _fixedSlot.Release();
            _fixedSlot = null;
            _isFixed = false;
            _restoreParent = null;
            _restoreLocalPosition = Vector3.zero;
            _restoreLocalRotation = Quaternion.identity;
            _floorY = 0f;
            ClearSettleState();
            _body.interpolation = RigidbodyInterpolation.None;
            SetFixedPhysics(true);
        }

        void CacheComponentsIfNeeded()
        {
            if (_body == null)
                _body = GetComponent<Rigidbody>();

            if (_collider == null)
                _collider = GetComponent<Collider>();
        }

        void ApplyTemplatePresentation()
        {
            SetRenderersEnabled(false);
            SetCollidersEnabled(false);
        }

        void ApplyRollPresentation()
        {
            SetRenderersEnabled(true);
            SetCollidersEnabled(true);
        }

        void SetRenderersEnabled(bool enabled)
        {
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
                renderer.enabled = enabled;
        }

        void SetCollidersEnabled(bool enabled)
        {
            foreach (Collider collider in GetComponentsInChildren<Collider>(true))
                collider.enabled = enabled;
        }

        public bool TryFixToSlot(DiceFixSlot slot)
        {
            if (slot == null || isTemplate || _isFixed || !_settled)
                return false;

            CacheComponentsIfNeeded();
            SaveRestorePose();

            Transform fixRoot = slot.transform.parent != null ? slot.transform.parent : slot.transform;
            Vector3 slotLocalPosition = slot.transform.localPosition;
            Quaternion faceUpRotation = transform.rotation;

            slot.Occupy(this);
            _body.interpolation = RigidbodyInterpolation.None;

            // The slot transform marks the pocket floor; rest the die on it whatever its size.
            transform.SetParent(fixRoot, true);
            transform.localPosition = slotLocalPosition;
            transform.rotation = faceUpRotation;
            transform.position += Vector3.up * GetSupportHeight(faceUpRotation);

            _body.position = transform.position;
            _body.rotation = transform.rotation;

            SetFixedPhysics(true);
            _isFixed = true;
            _fixedSlot = slot;
            return true;
        }

        public bool TryReturnFromSlot()
        {
            if (!_isFixed || _fixedSlot == null)
                return false;

            CacheComponentsIfNeeded();
            _fixedSlot.Release();

            transform.SetParent(_restoreParent, false);
            transform.localPosition = _restoreLocalPosition;
            transform.localRotation = _restoreLocalRotation;

            _body.position = transform.position;
            _body.rotation = transform.rotation;

            _isFixed = false;
            _fixedSlot = null;
            return true;
        }

        void SaveRestorePose()
        {
            _restoreParent = transform.parent;
            _restoreLocalPosition = transform.localPosition;
            _restoreLocalRotation = transform.localRotation;
        }

        void SetFixedPhysics(bool isFixed)
        {
            if (isFixed)
            {
                if (!_body.isKinematic)
                {
                    _body.linearVelocity = Vector3.zero;
                    _body.angularVelocity = Vector3.zero;
                }

                _body.collisionDetectionMode = CollisionDetectionMode.Discrete;
                _body.isKinematic = true;
                _body.useGravity = false;
                return;
            }

            _body.isKinematic = false;
            _body.collisionDetectionMode = RollingCollisionMode;
            _body.useGravity = true;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
        }

        public void PrepareForRoll(Vector3 position, Quaternion rotation, float floorY)
        {
            _floorY = floorY;
            _body.interpolation = RigidbodyInterpolation.None;
            position.y = floorY + GetSupportHeight(rotation) + 0.26f;
            _body.position = position;
            _body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            ResetSettleState();
        }

        public void Roll(int faceIndex, Vector3 velocity, Vector3 spin, bool quick)
        {
            if (!IsValidFaceIndex(faceIndex))
                throw new ArgumentOutOfRangeException(nameof(faceIndex));

            ResetSettleState();
            _targetFaceIndex = faceIndex;
            _quickRoll = quick;
            SetFixedPhysics(false);
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.linearVelocity = velocity;
            _body.angularVelocity = spin;
            _body.WakeUp();
        }

        void ResetSettleState()
        {
            bool wasSettled = _settled;
            ClearSettleState();
            if (wasSettled)
                SettleStateChanged?.Invoke(this);
        }

        public void ClearSettleState()
        {
            _settled = false;
            _rollElapsed = 0f;
            _targetFaceIndex = -1;
            _landingElapsed = 0f;
            _landingDuration = 0f;
        }

        int GetActiveFaceCount()
        {
            if (faceSlots == null || faceValues == null)
                return 0;

            return Mathf.Min(faceSlots.Length, faceValues.Length);
        }

        bool IsValidFaceIndex(int index)
        {
            return index >= 0 && index < GetActiveFaceCount();
        }

        void SyncFaceValuesToSlotCount()
        {
            if (faceSlots == null)
                faceSlots = Array.Empty<FaceSlot>();

            int slotCount = faceSlots.Length;
            if (slotCount < 2)
                return;

            if (faceValues != null && faceValues.Length == slotCount)
                return;

            int[] resized = new int[slotCount];
            for (int i = 0; i < slotCount; i++)
                resized[i] = faceValues != null && i < faceValues.Length ? faceValues[i] : i + 1;

            faceValues = resized;
        }

        Vector3 GetLocalNormal(int index)
        {
            Vector3 normal = faceSlots[index].localNormal;
            return normal.sqrMagnitude > 0.0001f ? normal.normalized : Vector3.up;
        }

        void RefreshLabel(int index)
        {
            if (!IsValidFaceIndex(index))
                return;

            int value = faceValues[index];
            // 6 and 9 read the same upside down, so they carry an underline like casino dice.
            string text = value is 6 or 9 ? $"<u>{value}</u>" : value.ToString();
            if (faceSlots[index].label != null)
                faceSlots[index].label.text = text;
            if (faceSlots[index].extraLabels == null)
                return;
            foreach (TMP_Text extra in faceSlots[index].extraLabels)
            {
                if (extra != null)
                    extra.text = text;
            }
        }

        void RefreshAllLabels()
        {
            int count = GetActiveFaceCount();
            for (int i = 0; i < count; i++)
                RefreshLabel(i);
        }

        void FixedUpdate()
        {
            if (!IsRolling)
                return;
            if (_landingDuration > 0f)
            {
                UpdateLanding();
                return;
            }

            _rollElapsed += Time.fixedDeltaTime;
            float deadline = _quickRoll ? QuickPhysicsSeconds : PlayerPhysicsSeconds;
            bool slowingDown = _rollElapsed >= deadline * 0.45f
                && _body.linearVelocity.sqrMagnitude < 0.85f * 0.85f
                && _body.angularVelocity.sqrMagnitude < 2.4f * 2.4f;
            if (_rollElapsed >= deadline || slowingDown)
                BeginLanding();
        }

        void BeginLanding()
        {
            _landingDuration = _quickRoll ? QuickLandingSeconds : PlayerLandingSeconds;
            _landingStart = _body.position;
            _landingStartRotation = _body.rotation;
            _landingStartClearance = _landingStart.y - _floorY - GetSupportHeight(_landingStartRotation);
            _landingVelocity = Vector3.ProjectOnPlane(_body.linearVelocity, Vector3.up);
            _landingSpinAxis = _body.angularVelocity.normalized;
            _landingSpinSpeed = _body.angularVelocity.magnitude * Mathf.Rad2Deg;

            // Aim from the pose the incoming spin would reach as it slows down.
            Quaternion carried = GetCarriedRotation(_landingDuration * 0.5f);
            _landingCorrection = Quaternion.FromToRotation(carried * GetLocalNormal(_targetFaceIndex), Vector3.up);
            _landingCorrection.ToAngleAxis(out float angle, out Vector3 axis);
            _landingTip = Vector3.Cross(axis, Vector3.up) * (0.34f * Mathf.Clamp01(angle / 90f));
            SetFixedPhysics(true);
            UpdateLanding();
        }

        Quaternion GetCarriedRotation(float travelTime)
        {
            if (_landingSpinSpeed < 0.01f)
                return _landingStartRotation;
            return Quaternion.AngleAxis(_landingSpinSpeed * travelTime, _landingSpinAxis) * _landingStartRotation;
        }

        void UpdateLanding()
        {
            // The last pose is applied by physics before the result is published.
            if (_landingElapsed >= _landingDuration)
            {
                MarkSettled();
                return;
            }

            _landingElapsed = Mathf.Min(_landingElapsed + Time.fixedDeltaTime, _landingDuration);
            float t = _landingElapsed / _landingDuration;
            float ease = t * t * (3f - 2f * t);
            float travelTime = _landingDuration * (t - 0.5f * t * t);
            Quaternion rotation = Quaternion.Slerp(Quaternion.identity, _landingCorrection, ease)
                * GetCarriedRotation(travelTime);
            Vector3 position = _landingStart + _landingVelocity * travelTime + _landingTip * ease;
            position.y = _floorY + GetSupportHeight(rotation)
                + Mathf.Lerp(_landingStartClearance, FloorClearance, ease);
            _body.MoveRotation(rotation);
            _body.MovePosition(ResolveWallOverlap(position, rotation));
        }

        float GetSupportHeight(Quaternion rotation)
        {
            Vector3 localUp = Quaternion.Inverse(rotation) * Vector3.up;
            Vector3 scale = transform.lossyScale;
            if (_collider is BoxCollider box)
            {
                Vector3 extents = Vector3.Scale(box.size * 0.5f, scale);
                return Mathf.Abs(localUp.x * extents.x) + Mathf.Abs(localUp.y * extents.y)
                    + Mathf.Abs(localUp.z * extents.z) - Vector3.Dot(localUp, Vector3.Scale(box.center, scale));
            }

            if (_meshVertices != null)
            {
                float minimum = float.PositiveInfinity;
                foreach (Vector3 vertex in _meshVertices)
                    minimum = Mathf.Min(minimum, Vector3.Dot(localUp, Vector3.Scale(vertex, scale)));
                return -minimum;
            }

            return _collider.bounds.extents.y;
        }

        void MarkSettled()
        {
            if (_settled)
                return;

            _settled = true;
            SettleStateChanged?.Invoke(this);
        }

        Vector3 ResolveWallOverlap(Vector3 position, Quaternion rotation)
        {
            float radius = _collider.bounds.extents.magnitude + 0.08f;
            for (int iteration = 0; iteration < 3; iteration++)
            {
                bool moved = false;
                int count = Physics.OverlapSphereNonAlloc(position, radius, _nearbyColliders,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    Collider other = _nearbyColliders[i];
                    if (other.name is not ("Wall_North" or "Wall_South" or "Wall_East" or "Wall_West"))
                        continue;
                    if (!Physics.ComputePenetration(_collider, position, rotation,
                            other, other.transform.position, other.transform.rotation,
                            out Vector3 direction, out float distance))
                        continue;

                    Vector3 horizontal = Vector3.ProjectOnPlane(direction, Vector3.up);
                    if (horizontal.sqrMagnitude < 0.5f)
                        continue;
                    position += horizontal * ((distance + FloorClearance) / horizontal.sqrMagnitude);
                    moved = true;
                }

                if (!moved)
                    break;
            }
            return position;
        }
    }
}
