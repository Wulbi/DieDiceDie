using System.Collections.Generic;
using UnityEngine;

namespace DieDiceDie.Dice
{
    public class DiceTray : MonoBehaviour
    {
        const string BoundsRootName = "TrayBounds";
        const string StagingRootName = "DieStaging";
        const string DiceFixRootName = "DiceFix";
        const string FloorName = "Floor";

        [SerializeField] Transform dieRoot;
        [SerializeField] Transform stagingRoot;
        [SerializeField] Transform trayBoundsRoot;
        [SerializeField] DiceFixController diceFix;
        [SerializeField] Vector2 traySize = new(12f, 8f);
        [SerializeField] float wallHeight = 1.2f;
        [SerializeField] float dieHalfHeight = 0.7f;
        [SerializeField] float wallThickness = 0.25f;
        [SerializeField] float rollForce = 3f;
        [SerializeField] float rollTorque = 10f;
        [SerializeField] PhysicsMaterial trayPhysicsMaterial;

        readonly List<Die> _dice = new();
        PoolManager _pool;
        readonly System.Random _faceRandom = new();

        public Transform DieRoot => dieRoot;
        public Transform StagingRoot => stagingRoot;
        public IReadOnlyList<Die> Dice => _dice;

        public bool HasActiveDice
        {
            get
            {
                ResolveHierarchy();

                if (dieRoot != null)
                {
                    foreach (Die die in dieRoot.GetComponentsInChildren<Die>(false))
                    {
                        if (die != null && !die.IsTemplate)
                            return true;
                    }
                }

                foreach (Die die in GetFixedDice())
                {
                    if (die != null)
                        return true;
                }

                return false;
            }
        }

        void Awake()
        {
            ResolveHierarchy();
        }

        void EnsurePool()
        {
            if (_pool != null)
                return;
            var storage = new GameObject("DicePool");
            storage.SetActive(false);
            storage.transform.SetParent(transform, false);
            _pool = new PoolManager(storage.transform);
        }

        public void PrewarmDice(IReadOnlyList<Die> templates)
        {
            if (templates == null)
                return;
            EnsurePool();
            var counts = new Dictionary<Die, int>();
            foreach (Die template in templates)
            {
                if (template != null)
                    counts[template] = counts.TryGetValue(template, out int count) ? count + 1 : 1;
            }
            foreach (var pair in counts)
                _pool.Prewarm(pair.Key.gameObject, pair.Value);
        }

        public void ReturnDie(Die die)
        {
            if (die == null)
                return;
            die.ResetForPool();
            if (_pool != null && _pool.Owns(die.gameObject))
            {
                _pool.Return(die.gameObject);
                return;
            }
            // Scene-authored dice are not leased from this pool.
            die.gameObject.SetActive(false);
            DestroyDieObject(die.gameObject);
        }

        void ResolveHierarchy()
        {
            if (dieRoot == null)
            {
                Transform found = transform.Find("DiceRoot");
                if (found != null)
                    dieRoot = found;
            }

            if (stagingRoot == null)
            {
                Transform found = transform.Find(StagingRootName);
                if (found != null)
                    stagingRoot = found;
            }

            if (trayBoundsRoot == null)
            {
                Transform found = transform.Find(BoundsRootName);
                if (found != null)
                    trayBoundsRoot = found;
            }

            if (diceFix == null)
            {
                Transform found = transform.Find(DiceFixRootName);
                if (found != null)
                    diceFix = found.GetComponent<DiceFixController>();
            }

            if (trayBoundsRoot == null)
                EnsureTrayBoundsInHierarchy();
        }

        public void SyncActiveDice()
        {
            _dice.Clear();
            ResolveHierarchy();

            if (dieRoot != null)
            {
                foreach (Die die in dieRoot.GetComponentsInChildren<Die>(false))
                {
                    if (die != null && !die.IsTemplate)
                        _dice.Add(die);
                }
            }

            foreach (Die die in GetFixedDice())
            {
                if (die != null && !_dice.Contains(die))
                    _dice.Add(die);
            }
        }

        public IReadOnlyList<Die> GetFixedDice()
        {
            ResolveHierarchy();
            return diceFix != null ? diceFix.GetFixedDice() : System.Array.Empty<Die>();
        }

        public IReadOnlyList<Die> SpawnDiceFromTemplates(IReadOnlyList<Die> templates)
        {
            ClearSpawnedDice();
            ResolveHierarchy();

            if (dieRoot == null || templates == null || templates.Count == 0)
                return _dice;

            int activeCount = CountNonNull(templates);
            if (activeCount == 0)
                return _dice;

            float floorTopY = GetFloorTopLocalY();
            int layoutIndex = 0;

            foreach (Die template in templates)
            {
                if (template == null)
                    continue;

                Die rollDie = SpawnRollDieFromTemplate(template, layoutIndex, activeCount, floorTopY);
                if (rollDie == null)
                    continue;

                _dice.Add(rollDie);
                layoutIndex++;
            }

            return _dice;
        }

        Die SpawnRollDieFromTemplate(Die template, int layoutIndex, int count, float floorTopY)
        {
            EnsurePool();
            GameObject instance = _pool.Rent(template.gameObject, dieRoot);
            instance.name = $"{template.gameObject.name}_Roll";

            if (!instance.TryGetComponent(out Die rollDie))
                rollDie = instance.AddComponent<Die>();

            rollDie.ConfigureAsRollInstance();
            rollDie.CopyFrom(template);
            PrepareDieOnTray(rollDie, layoutIndex, count, floorTopY);
            instance.SetActive(true);
            return rollDie;
        }

        void PrepareDieOnTray(Die die, int layoutIndex, int count, float floorTopY)
        {
            Transform dieTransform = die.transform;
            dieTransform.localRotation = RandomRotation();

            float spawnY = floorTopY + GetDieHalfHeight(die.gameObject);
            Vector3 localPos = GetSpawnLocalPosition(layoutIndex, count, floorTopY);
            localPos.y = spawnY;
            dieTransform.localPosition = localPos;

            die.LockLocalY(spawnY);
            die.ResetPhysics();
        }

        public bool TryRollDice(bool reposition, bool quick = false, IReadOnlyList<int> selectedFaces = null)
        {
            var rolls = new List<(Die Die, int FaceIndex)>(_dice.Count);
            foreach (Die die in _dice)
            {
                if (die == null || die.IsFixed)
                    continue;
                if (die.IsRolling)
                    return false;
                if (die.FaceCount == 0)
                {
                    Debug.LogWarning("DiceTray: each rolling die needs configured face slots.", die);
                    return false;
                }

                if (selectedFaces != null && rolls.Count >= selectedFaces.Count)
                    return false;
                int face = selectedFaces == null ? _faceRandom.Next(die.FaceCount) : selectedFaces[rolls.Count];
                if (face < 0 || face >= die.FaceCount)
                    return false;

                rolls.Add((die, face));
            }

            if (rolls.Count == 0 || (selectedFaces != null && rolls.Count != selectedFaces.Count))
                return false;

            if (reposition)
            {
                float floorTopY = GetFloorTopLocalY();
                for (int i = 0; i < rolls.Count; i++)
                    PrepareDieOnTray(rolls[i].Die, i, rolls.Count, floorTopY);
            }

            foreach (var (die, faceIndex) in rolls)
            {
                Vector3 force = new(
                    Random.Range(-rollForce, rollForce),
                    0f,
                    Random.Range(-rollForce, rollForce));
                Vector3 torque = Random.insideUnitSphere * rollTorque;
                die.Roll(faceIndex, force, torque, quick);
            }

            return true;
        }

        public void ClearTrayDice(bool keepFixedDice = true)
        {
            ResolveHierarchy();
            ClearSettleOnTrayDice();

            if (dieRoot != null)
            {
                for (int i = dieRoot.childCount - 1; i >= 0; i--)
                    ReturnDie(dieRoot.GetChild(i).GetComponent<Die>());
            }

            _dice.Clear();

            if (!keepFixedDice)
                return;

            foreach (Die die in GetFixedDice())
            {
                if (die != null)
                    _dice.Add(die);
            }
        }

        void ClearSettleOnTrayDice()
        {
            if (dieRoot == null)
                return;

            foreach (Die die in dieRoot.GetComponentsInChildren<Die>(false))
            {
                if (die != null && !die.IsTemplate)
                    die.ClearSettleState();
            }
        }

        public void ClearSpawnedDice()
        {
            ResolveHierarchy();
            ClearSettleOnTrayDice();

            if (dieRoot == null)
            {
                _dice.Clear();
                return;
            }

            for (int i = dieRoot.childCount - 1; i >= 0; i--)
                ReturnDie(dieRoot.GetChild(i).GetComponent<Die>());

            _dice.Clear();
        }

        public void ClearAllDice()
        {
            ResolveHierarchy();
            ClearFixedDice();
            ClearTrayDice(keepFixedDice: false);
            _dice.Clear();
        }

        void ClearFixedDice()
        {
            if (diceFix == null)
                return;

            diceFix.ClearAllOccupiedDice();
        }

        static void DestroyDieObject(GameObject dieObject)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                Object.DestroyImmediate(dieObject);
                return;
            }
#endif
            Object.Destroy(dieObject);
        }

        static int CountNonNull(IReadOnlyList<Die> dice)
        {
            int count = 0;
            foreach (Die die in dice)
            {
                if (die != null)
                    count++;
            }

            return count;
        }

        float GetFloorTopLocalY()
        {
            Transform floor = trayBoundsRoot != null
                ? trayBoundsRoot.Find(FloorName)
                : transform.Find($"{BoundsRootName}/{FloorName}");

            if (floor != null && floor.TryGetComponent(out BoxCollider floorCollider))
                return floor.localPosition.y + floorCollider.size.y * 0.5f;

            return 0f;
        }

        Vector3 GetSpawnLocalPosition(int index, int count, float floorTopY)
        {
            float margin = 0.8f;
            float halfW = traySize.x * 0.5f - margin;
            float halfD = traySize.y * 0.5f - margin;
            float spawnY = floorTopY + dieHalfHeight;

            if (count == 1)
                return new Vector3(0f, spawnY, 0f);

            float t = (index + 0.5f) / count;
            float x = Mathf.Lerp(-halfW, halfW, t);
            float z = Random.Range(-halfD * 0.5f, halfD * 0.5f);
            return new Vector3(x, spawnY, z);
        }

        static Quaternion RandomRotation()
        {
            return Quaternion.Euler(
                Random.Range(0f, 360f),
                Random.Range(0f, 360f),
                Random.Range(0f, 360f));
        }

        static float GetDieHalfHeight(GameObject dieInstance)
        {
            if (dieInstance.TryGetComponent(out BoxCollider box))
                return box.size.y * dieInstance.transform.localScale.y * 0.5f;

            if (dieInstance.TryGetComponent(out MeshCollider meshCollider) && meshCollider.sharedMesh != null)
                return meshCollider.sharedMesh.bounds.extents.y * Mathf.Abs(dieInstance.transform.localScale.y);

            if (dieInstance.TryGetComponent(out Collider collider))
                return collider.bounds.extents.y;

            return 0.7f;
        }

        void EnsureTrayBoundsInHierarchy()
        {
            var boundsRoot = new GameObject(BoundsRootName);
            boundsRoot.transform.SetParent(transform, false);
            trayBoundsRoot = boundsRoot.transform;

            BuildTrayColliders(boundsRoot.transform);
        }

        void BuildTrayColliders(Transform parent)
        {
            float halfW = traySize.x * 0.5f;
            float halfD = traySize.y * 0.5f;
            float halfH = wallHeight * 0.5f;

            CreateWall(parent, FloorName,
                new Vector3(0f, -wallThickness * 0.5f, 0f),
                new Vector3(traySize.x, wallThickness, traySize.y));

            CreateWall(parent, "Wall_North",
                new Vector3(0f, halfH, halfD + wallThickness * 0.5f),
                new Vector3(traySize.x + wallThickness * 2f, wallHeight, wallThickness));

            CreateWall(parent, "Wall_South",
                new Vector3(0f, halfH, -halfD - wallThickness * 0.5f),
                new Vector3(traySize.x + wallThickness * 2f, wallHeight, wallThickness));

            CreateWall(parent, "Wall_East",
                new Vector3(halfW + wallThickness * 0.5f, halfH, 0f),
                new Vector3(wallThickness, wallHeight, traySize.y));

            CreateWall(parent, "Wall_West",
                new Vector3(-halfW - wallThickness * 0.5f, halfH, 0f),
                new Vector3(wallThickness, wallHeight, traySize.y));
        }

        void CreateWall(Transform parent, string wallName, Vector3 localPos, Vector3 size)
        {
            var wall = new GameObject(wallName);
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = localPos;

            var box = wall.AddComponent<BoxCollider>();
            box.size = size;
            if (trayPhysicsMaterial != null)
                box.material = trayPhysicsMaterial;
        }
    }
}
