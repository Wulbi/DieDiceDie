using System.Collections.Generic;
using GameLogic.Enum;
using TMPro;
using UnityEngine;

namespace DieDiceDie
{
    public class YachtPaperPanel : BasePanel
    {
        [Header("Point Layout")]
        readonly List<YachtPointEnum> _pointTypes = new();

        [Header("Point Roots")]
        [SerializeField] RectTransform[] yachtPointContainerRoots = System.Array.Empty<RectTransform>();
        [SerializeField] YachtPointPanelCatalog panelCatalog;
        
        [SerializeField] TMP_Text totalPointText;
        [SerializeField] DieDiceDie.UI.BonusProgressView bonusProgress;

        // The sticker strip between the rows and the bonus, and the list it opens to the right of the card.
        [SerializeField] DieDiceDie.UI.StickerStripView stickerStrip;
        [SerializeField] DieDiceDie.UI.StickerSheetView stickerSheet;

        readonly List<GameObject> _spawnedPanels = new();

        public override UIPanelType TypeOfPanel => UIPanelType.YACHT_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.PANEL;

        void ApplyPointTypes(IReadOnlyList<YachtPointEnum> pointTypes)
        {
            _pointTypes.Clear();

            if (pointTypes == null || pointTypes.Count == 0)
                return;

            _pointTypes.AddRange(pointTypes);
        }

        void ApplyPointTypesFromGameManager()
        {
            if (GameManager.Instance == null)
                return;

            ApplyPointTypes(GameManager.Instance.YachtPointTypes);
        }

        void RebuildPointPanels()
        {
            ClearSpawnedPanels();
            ResolvePointRoots();

            if (panelCatalog == null)
            {
                Debug.LogWarning("YachtPaperPanel: assign YachtPointPanelCatalog.");
                return;
            }

            if (_pointTypes.Count == 0)
                return;

            if (yachtPointContainerRoots == null || yachtPointContainerRoots.Length == 0)
            {
                Debug.LogWarning("YachtPaperPanel: no PointRoot transforms found.");
                return;
            }

            int spawnCount = Mathf.Min(_pointTypes.Count, yachtPointContainerRoots.Length);
            for (int i = 0; i < spawnCount; i++)
            {
                YachtPointEnum pointType = _pointTypes[i];
                if (pointType == YachtPointEnum.NONE)
                    continue;

                RectTransform root = yachtPointContainerRoots[i];
                if (root == null)
                {
                    Debug.LogWarning($"YachtPaperPanel: PointRoot at index {i} is missing.");
                    continue;
                }

                bool found = panelCatalog.TryGetPanelPrefab(pointType, out GameObject prefab) && prefab != null;
                if (!found && YachtScoreRules.IsNumberCategory(pointType))
                    found = panelCatalog.TryGetPanelPrefab(YachtPointEnum.ONES, out prefab) && prefab != null;
                if (!found)
                {
                    Debug.LogWarning($"YachtPaperPanel: missing panel prefab for {pointType}.");
                    continue;
                }

                GameObject instance = Instantiate(prefab, root, false);
                instance.name = $"{prefab.name}_{pointType}";

                if (instance.TryGetComponent(out YachtPointContainer container))
                    container.Setup(pointType, i);

                _spawnedPanels.Add(instance);
            }
        }

        public override void OnEnter(params object[] datas)
        {
            base.OnEnter(datas);
            gameObject.SetActive(true);
        }

        void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.CategoryScoresChanged += RefreshTotalPoint;
                GameManager.Instance.YachtPointTypesChanged += HandleYachtPointTypesChanged;
            }

            EventManager.Instance.AddListener(GameProgressEventType.LOOP_ENDED, RefreshTotalPoint);
            if (GameManager.Instance != null && GameManager.Instance.Stickers != null)
                GameManager.Instance.Stickers.ModifiersChanged += RefreshStickers;
            Localization.Changed += RefreshStickers;
            stickerStrip.Clicked += ToggleStickerSheet;
            RefreshStickers();

            ApplyPointTypesFromGameManager();
            RebuildPointPanels();
            RefreshTotalPoint();
        }

        void OnDisable()
        {
            Localization.Changed -= RefreshStickers;
            stickerStrip.Clicked -= ToggleStickerSheet;
            stickerSheet.Close();
            if (GameManager.Instance != null && GameManager.Instance.Stickers != null)
                GameManager.Instance.Stickers.ModifiersChanged -= RefreshStickers;

            if (EventManager.Instance != null)
            {
                EventManager.Instance.RemoveListener(GameProgressEventType.LOOP_ENDED, RefreshTotalPoint);
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.CategoryScoresChanged -= RefreshTotalPoint;
                GameManager.Instance.YachtPointTypesChanged -= HandleYachtPointTypesChanged;
            }
        }

        /// <summary>An empty strip opens nothing: there is no list to show.</summary>
        internal static bool CanOpenStickerSheet(int count) => count > 0;

        void RefreshStickers()
        {
            var board = GameManager.Instance != null ? GameManager.Instance.Stickers : null;
            stickerStrip.Show(board != null ? board.Applied : null);
            RefreshTotalPoint();
            if (stickerSheet.IsOpen)
                OpenStickerSheet();
        }

        void ToggleStickerSheet()
        {
            if (stickerSheet.IsOpen)
                stickerSheet.Close();
            else
                OpenStickerSheet();
        }

        void OpenStickerSheet()
        {
            var board = GameManager.Instance != null ? GameManager.Instance.Stickers : null;
            if (board == null || !CanOpenStickerSheet(board.Applied.Count))
            {
                stickerSheet.Close();
                return;
            }
            stickerSheet.Open(board.Applied, Localization.Get("ui.stickers.mine"), true);
        }

        void HandleYachtPointTypesChanged()
        {
            ApplyPointTypesFromGameManager();
            RebuildPointPanels();
            RefreshTotalPoint();
        }

        void RefreshTotalPoint()
        {
            if (bonusProgress != null)
                bonusProgress.Show(GameManager.Instance != null ? GameManager.Instance.PlayerBonus : default);

            if (totalPointText == null)
                return;

            int total = GameManager.Instance != null ? GameManager.Instance.TotalPoint : 0;
            double multiplier = GameManager.Instance != null ? GameManager.Instance.PlayerTotalMultiplier : 1.0;
            totalPointText.text = multiplier == 1.0
                ? total.ToString()
                : total + " " + Localization.Get("ui.scorecard.total_multiplier",
                    multiplier.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
        }

        public override void OnExit()
        {
            ClearSpawnedPanels();
            gameObject.SetActive(false);
        }

        public override void OnClose()
        {
            UIManager.Instance.ClosePanel(UIPanelType.YACHT_PANEL);
        }

        void Awake()
        {
            if (panelCatalog == null)
                panelCatalog = Resources.Load<YachtPointPanelCatalog>("YachtPointPanelCatalog");

            // The "Player Heading" label is in the prefab. (The forfeit button is gone: leaving a run will be a
            // main-menu button on the game panel.)
            ResolvePointRoots();
        }

        void OnDestroy()
        {
            ClearSpawnedPanels();
        }

        void ClearSpawnedPanels()
        {
            for (int i = _spawnedPanels.Count - 1; i >= 0; i--)
            {
                GameObject panel = _spawnedPanels[i];
                if (panel == null)
                    continue;

                Destroy(panel);
            }

            _spawnedPanels.Clear();
        }

        void ResolvePointRoots()
        {
            if (HasValidPointRoots())
                return;

            Transform pointZone = transform.Find("PointZone");
            if (pointZone == null)
                return;

            var roots = new List<RectTransform>();
            for (int i = 0; i < pointZone.childCount; i++)
            {
                Transform child = pointZone.GetChild(i);
                if (!child.name.StartsWith("PointRoot"))
                    continue;

                if (child.TryGetComponent(out RectTransform root))
                    roots.Add(root);
            }

            if (roots.Count > 0)
                yachtPointContainerRoots = roots.ToArray();
        }

        bool HasValidPointRoots()
        {
            if (yachtPointContainerRoots == null || yachtPointContainerRoots.Length == 0)
                return false;

            foreach (RectTransform root in yachtPointContainerRoots)
            {
                if (root != null)
                    return true;
            }

            return false;
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (HasValidPointRoots())
                return;

            ResolvePointRoots();
        }
#endif
    }
}
