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

        [Header("Actions")]
        [SerializeField] SimpleButton gameEndButton;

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
                GameManager.Instance.DuelChanged += RefreshGameEndButton;
            }

            EventManager.Instance.AddListener(GameProgressEventType.LOOP_ENDED, RefreshTotalPoint);

            ApplyPointTypesFromGameManager();
            RebuildPointPanels();
            RefreshTotalPoint();
            BindGameEndButton();
            RefreshGameEndButton();
        }

        void OnDisable()
        {
            if (EventManager.Instance != null)
            {
                EventManager.Instance.RemoveListener(GameProgressEventType.LOOP_ENDED, RefreshTotalPoint);
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.CategoryScoresChanged -= RefreshTotalPoint;
                GameManager.Instance.YachtPointTypesChanged -= HandleYachtPointTypesChanged;
                GameManager.Instance.DuelChanged -= RefreshGameEndButton;
            }

            if (gameEndButton != null)
                gameEndButton.OnClick -= OnGameEndButtonClicked;
        }

        void HandleYachtPointTypesChanged()
        {
            ApplyPointTypesFromGameManager();
            RebuildPointPanels();
            RefreshTotalPoint();
        }

        void RefreshTotalPoint()
        {
            if (totalPointText == null)
                return;

            int total = GameManager.Instance != null ? GameManager.Instance.TotalPoint : 0;
            totalPointText.text = total.ToString();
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

            ResolvePointRoots();
            EnsureGameEndButtonReceivesClicks();
            if (totalPointText != null)
            {
                TMP_Text heading = Instantiate(totalPointText, transform, false);
                heading.name = "Player Heading";
                heading.gameObject.AddComponent<LocalizedText>().SetKey("ui.scorecard.heading");
                heading.alignment = TextAlignmentOptions.Center;
                heading.raycastTarget = false;
                heading.enableAutoSizing = true;
                heading.fontSizeMin = 14f;
                heading.fontSizeMax = 34f;
                var rect = heading.rectTransform;
                rect.anchorMin = new Vector2(0.06f, 0.86f);
                rect.anchorMax = new Vector2(0.94f, 0.97f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
        }

        void EnsureGameEndButtonReceivesClicks()
        {
            if (gameEndButton == null)
                return;

            foreach (TMP_Text label in gameEndButton.GetComponentsInChildren<TMP_Text>(true))
            {
                var localized = label.GetComponent<LocalizedText>();
                if (localized == null)
                    localized = label.gameObject.AddComponent<LocalizedText>();
                localized.SetKey("ui.duel.forfeit");
                label.raycastTarget = false;
            }
        }

        void BindGameEndButton()
        {
            if (gameEndButton == null)
                return;

            gameEndButton.OnClick -= OnGameEndButtonClicked;
            gameEndButton.OnClick += OnGameEndButtonClicked;
        }

        void OnGameEndButtonClicked()
        {
            if (GameManager.Instance == null)
                return;

            GameManager.Instance.ForfeitRun();
        }

        void RefreshGameEndButton()
        {
            if (gameEndButton == null)
                return;

            bool canForfeit = GameManager.Instance != null && GameManager.Instance.CanForfeit;
            gameEndButton.SetInteractable(canForfeit);
            gameEndButton.gameObject.SetActive(canForfeit);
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
