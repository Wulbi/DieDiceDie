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
    }

    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class Die : MonoBehaviour
    {
        [SerializeField] float mass = 0.08f;
        [SerializeField] float linearDamping = 0.35f;
        [SerializeField] float angularDamping = 0.55f;
        [SerializeField] float settleSpeedThreshold = 0.12f;
        [SerializeField] float settleAngularThreshold = 0.45f;
        [SerializeField] float settleHoldTime = 0.3f;
        [SerializeField] float settleSnapDegreesPerSecond = 540f;
        [SerializeField] FaceSlot[] faceSlots = Array.Empty<FaceSlot>();
        [SerializeField] int[] faceValues = { 1, 2, 3, 4, 5, 6 };
        [SerializeField] bool isTemplate;

        Rigidbody _body;
        Collider _collider;
        float _fixedLocalY;
        bool _yLocked;
        bool _settled;
        const float MaxFreeRollSeconds = 3f;
        const float QuickRollSeconds = 0.7f;
        const float QuickSettleDegreesPerSecond = 900f;

        float _settleTimer;
        float _rollElapsed;
        bool _quickRoll;
        int _targetFaceIndex = -1;
        Quaternion? _settleRotation;
        bool _isFixed;
        DiceFixSlot _fixedSlot;
        Transform _restoreParent;
        Vector3 _restoreLocalPosition;
        Quaternion _restoreLocalRotation;
        float _restoreLockedY;
        bool _restoreYLocked;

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
            _body.interpolation = RigidbodyInterpolation.None;
            _body.collisionDetectionMode = RollingCollisionMode;
            if (_collider is MeshCollider)
                _body.maxLinearVelocity = 12f;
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

            _body.isKinematic = true;
            _body.useGravity = false;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;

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
            _restoreLockedY = 0f;
            _restoreYLocked = false;
            _fixedLocalY = 0f;
            _yLocked = false;
            ClearSettleState();
            if (!_body.isKinematic)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }
            _body.isKinematic = true;
            _body.useGravity = false;
            _body.constraints = RigidbodyConstraints.None;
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

            transform.SetParent(fixRoot, true);
            transform.localPosition = slotLocalPosition;
            transform.rotation = faceUpRotation;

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

            _yLocked = _restoreYLocked;
            _fixedLocalY = _restoreLockedY;
            if (_yLocked)
            {
                _body.constraints = RigidbodyConstraints.FreezePositionY;
                SnapToFixedY();
            }
            else
            {
                _body.constraints = RigidbodyConstraints.None;
            }

            _isFixed = false;
            _fixedSlot = null;
            return true;
        }

        void SaveRestorePose()
        {
            _restoreParent = transform.parent;
            _restoreLocalPosition = transform.localPosition;
            _restoreLocalRotation = transform.localRotation;
            _restoreLockedY = _fixedLocalY;
            _restoreYLocked = _yLocked;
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

        public void LockLocalY(float localY)
        {
            _fixedLocalY = localY;
            _yLocked = true;
            _body.constraints = RigidbodyConstraints.FreezePositionY;
            SnapToFixedY();
            ResetSettleState();
        }

        public void Roll(int faceIndex, Vector3 force, Vector3 torque, bool quick)
        {
            if (!IsValidFaceIndex(faceIndex))
                throw new ArgumentOutOfRangeException(nameof(faceIndex));

            ResetSettleState();
            _targetFaceIndex = faceIndex;
            _quickRoll = quick;
            _body.rotation = transform.rotation;
            SetFixedPhysics(false);
            _body.WakeUp();
            _body.AddForce(force, ForceMode.Impulse);
            _body.AddTorque(torque, ForceMode.Impulse);
        }

        public void ResetPhysics()
        {
            if (!_body.isKinematic)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }
            ResetSettleState();

            if (_yLocked)
                SnapToFixedY();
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
            _settleTimer = 0f;
            _rollElapsed = 0f;
            _targetFaceIndex = -1;
            _settleRotation = null;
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
            if (!IsValidFaceIndex(index) || faceSlots[index].label == null)
                return;

            faceSlots[index].label.text = faceValues[index].ToString();
        }

        void RefreshAllLabels()
        {
            int count = GetActiveFaceCount();
            for (int i = 0; i < count; i++)
                RefreshLabel(i);
        }

        void FixedUpdate()
        {
            if (!_yLocked || !IsRolling)
                return;

            float worldY = GetFixedWorldY();
            if (!_body.isKinematic)
            {
                Vector3 velocity = _body.linearVelocity;
                if (velocity.y != 0f)
                    _body.linearVelocity = new Vector3(velocity.x, 0f, velocity.z);

                Vector3 position = _body.position;
                if (Mathf.Abs(position.y - worldY) > 0.0001f)
                    _body.MovePosition(new Vector3(position.x, worldY, position.z));
            }

            TrySettle(worldY);
        }

        void TrySettle(float worldY)
        {
            if (!_settleRotation.HasValue)
            {
                _rollElapsed += Time.fixedDeltaTime;
                bool isSlow = _body.linearVelocity.magnitude <= settleSpeedThreshold
                    && _body.angularVelocity.magnitude <= settleAngularThreshold;
                _settleTimer = isSlow ? _settleTimer + Time.fixedDeltaTime : 0f;
                float maxRollTime = _quickRoll ? QuickRollSeconds : MaxFreeRollSeconds;
                if (_settleTimer < settleHoldTime && _rollElapsed < maxRollTime)
                    return;

                Quaternion current = _body.rotation;
                Vector3 faceUp = current * GetLocalNormal(_targetFaceIndex);
                _settleRotation = Quaternion.FromToRotation(faceUp, Vector3.up) * current;
                SetFixedPhysics(true);
            }

            Quaternion target = _settleRotation.Value;
            float snapSpeed = _quickRoll ? QuickSettleDegreesPerSecond : settleSnapDegreesPerSecond;
            float step = Mathf.Max(1f, snapSpeed) * Time.fixedDeltaTime;
            if (Quaternion.Angle(_body.rotation, target) > step)
            {
                _body.MoveRotation(Quaternion.RotateTowards(_body.rotation, target, step));
                return;
            }

            _body.rotation = target;
            _body.position = ResolveWallOverlap(
                new Vector3(_body.position.x, GetMeshSettleY(worldY, target), _body.position.z), target);
            if (_collider is MeshCollider)
            {
                _fixedLocalY = transform.parent != null
                    ? transform.parent.InverseTransformPoint(_body.position).y
                    : _body.position.y;
            }
            MarkSettled();
        }

        float GetMeshSettleY(float rollY, Quaternion target)
        {
            if (_collider is not MeshCollider meshCollider || meshCollider.sharedMesh == null
                || !meshCollider.sharedMesh.isReadable)
                return rollY;

            Mesh mesh = meshCollider.sharedMesh;
            Vector3 scale = transform.lossyScale;
            float supportHeight = 0f;
            foreach (Vector3 vertex in mesh.vertices)
                supportHeight = Mathf.Max(supportHeight, -(target * Vector3.Scale(vertex, scale)).y);

            // The tray gives a mesh die extra clearance during rotation. Rest it on the lower face.
            return rollY - mesh.bounds.extents.y * Mathf.Abs(scale.y) + supportHeight + 0.002f;
        }

        void MarkSettled()
        {
            if (_settled)
                return;

            _settled = true;
            SettleStateChanged?.Invoke(this);
        }

        Vector3 ResolveWallOverlap(Vector3 desiredPosition, Quaternion rotation)
        {
            if (_collider == null)
                return desiredPosition;

            Vector3 resolved = desiredPosition;
            Vector3 halfExtents = _collider.bounds.extents;

            for (int iteration = 0; iteration < 6; iteration++)
            {
                bool moved = false;
                Collider[] overlaps = Physics.OverlapBox(
                    resolved,
                    halfExtents,
                    rotation,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore);

                foreach (Collider other in overlaps)
                {
                    if (other == _collider || !IsTrayCollider(other))
                        continue;

                    if (!Physics.ComputePenetration(
                            _collider, resolved, rotation,
                            other, other.transform.position, other.transform.rotation,
                            out Vector3 direction, out float distance))
                    {
                        continue;
                    }

                    resolved += direction * (distance + 0.01f);
                    moved = true;
                }

                if (!moved)
                    break;
            }

            return resolved;
        }

        static bool IsTrayCollider(Collider collider)
        {
            return collider.name is "Floor"
                or "Wall_North"
                or "Wall_South"
                or "Wall_East"
                or "Wall_West";
        }

        void SnapToFixedY()
        {
            Vector3 localPos = transform.localPosition;
            localPos.y = _fixedLocalY;
            Vector3 worldPos = transform.parent != null
                ? transform.parent.TransformPoint(localPos)
                : localPos;

            _body.position = worldPos;
        }

        float GetFixedWorldY()
        {
            if (transform.parent == null)
                return _fixedLocalY;

            return transform.parent.TransformPoint(new Vector3(0f, _fixedLocalY, 0f)).y;
        }
    }
}
