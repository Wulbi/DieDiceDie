using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DieDiceDie.Dice
{
    public class DiceFixController : MonoBehaviour
    {
        [SerializeField] Camera raycastCamera;
        [SerializeField] DiceTray diceTray;
        [SerializeField] LayerMask dieRaycastMask = Physics.DefaultRaycastLayers;

        DiceFixSlot[] _slots = System.Array.Empty<DiceFixSlot>();

        void Awake()
        {
            CacheSlots();

            if (raycastCamera == null)
                raycastCamera = Camera.main;

            if (diceTray == null)
                diceTray = FindAnyObjectByType<DiceTray>();
        }

        void Update()
        {
            if (GameManager.Instance == null || !GameManager.Instance.CanKeepDice
                || !WasClickThisFrame() || raycastCamera == null)
                return;

            if (UnityEngine.EventSystems.EventSystem.current != null
                && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                return;

            if (!TryRaycastDie(out Die die))
                return;

            HandleDieClick(die);
        }

        void HandleDieClick(Die die)
        {
            diceTray?.SyncActiveDice();

            if (die.IsFixed)
            {
                die.TryReturnFromSlot();
                diceTray?.SyncActiveDice();
                GameManager.Instance.NotifyKeepChanged();
                return;
            }

            if (!CanFixDie(die) || !HoldRules.CanHoldAnother(GetFixedDice().Count))
                return;

            DiceFixSlot slot = GetFirstEmptySlot();
            if (slot == null)
                return;

            die.TryFixToSlot(slot);
            diceTray?.SyncActiveDice();
            GameManager.Instance.NotifyKeepChanged();
        }

        bool CanFixDie(Die die)
        {
            if (die == null || die.IsTemplate || !die.IsSettled)
                return false;

            if (diceTray == null)
                return false;

            diceTray.SyncActiveDice();

            foreach (Die rollDie in diceTray.Dice)
            {
                if (rollDie == die)
                    return true;
            }

            return false;
        }

        /// <summary>How many hold slots have a die in them (GetFixedDice().Count without the list).</summary>
        public int FixedCount
        {
            get
            {
                int count = 0;
                if (_slots != null)
                    foreach (DiceFixSlot slot in _slots)
                        if (slot != null && slot.IsOccupied && slot.OccupyingDie != null)
                            count++;
                return count;
            }
        }

        public IReadOnlyList<Die> GetFixedDice()
        {
            var fixedDice = new List<Die>();
            foreach (DiceFixSlot slot in _slots)
            {
                if (slot == null || !slot.IsOccupied || slot.OccupyingDie == null)
                    continue;

                fixedDice.Add(slot.OccupyingDie);
            }

            return fixedDice;
        }

        public void ClearAllOccupiedDice()
        {
            CacheSlots();

            for (int i = _slots.Length - 1; i >= 0; i--)
            {
                DiceFixSlot slot = _slots[i];
                if (slot == null || !slot.IsOccupied)
                    continue;

                Die die = slot.OccupyingDie;
                if (die != null)
                    die.ClearSettleState();

                slot.Release();

                if (die != null)
                {
                    if (diceTray != null)
                        diceTray.ReturnDie(die);
                    else
                    {
                        die.ResetForPool();
                        die.gameObject.SetActive(false);
                        Destroy(die.gameObject);
                    }
                }
            }
        }

        DiceFixSlot GetFirstEmptySlot()
        {
            foreach (DiceFixSlot slot in _slots)
            {
                if (slot != null && !slot.IsOccupied)
                    return slot;
            }

            return null;
        }

        /// <summary>The camera the dice are picked with: use it to turn a die's position into a screen point.</summary>
        public Camera RaycastCamera => raycastCamera;

        /// <summary>The die under the pointer, if any (the same pick a click makes). Does not change anything.</summary>
        public bool TryGetDieUnderPointer(out Die die)
        {
            die = null;
            return raycastCamera != null && TryRaycastDie(out die);
        }

        bool TryRaycastDie(out Die die)
        {
            die = null;
            Vector2 screenPoint = GetPointerScreenPosition();
            Ray ray = raycastCamera.ScreenPointToRay(screenPoint);

            RaycastHit[] hits = Physics.RaycastAll(ray, 100f, dieRaycastMask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            float closestDistance = float.MaxValue;
            foreach (RaycastHit hit in hits)
            {
                if (IsTrayCollider(hit.collider))
                    continue;

                Die candidate = hit.collider.GetComponentInParent<Die>();
                if (candidate == null || candidate.IsTemplate)
                    continue;

                if (hit.distance >= closestDistance)
                    continue;

                closestDistance = hit.distance;
                die = candidate;
            }

            return die != null;
        }

        static bool IsTrayCollider(Collider collider)
        {
            return collider.name is "Floor"
                or "Wall_North"
                or "Wall_South"
                or "Wall_East"
                or "Wall_West";
        }

        void CacheSlots()
        {
            _slots = GetComponentsInChildren<DiceFixSlot>(true);
            System.Array.Sort(_slots, (a, b) =>
                a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
        }

        static bool WasClickThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }

        static Vector2 GetPointerScreenPosition()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
            return Input.mousePosition;
#endif
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            CacheSlots();
        }
#endif
    }
}
