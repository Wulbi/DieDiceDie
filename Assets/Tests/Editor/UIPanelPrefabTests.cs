using System;
using System.Collections.Generic;
using DieDiceDie.UI;
using NUnit.Framework;
using UnityEngine;

namespace DieDiceDie.Tests
{
    public sealed class UIPanelPrefabTests
    {
        [Serializable]
        sealed class Registry
        {
            public List<UIPanelInfo> infoList;
        }

        static Dictionary<UIPanelType, string> LoadRegistry()
        {
            var json = Resources.Load<TextAsset>("UIPanelType");
            Assert.That(json, Is.Not.Null, "Resources/UIPanelType.json");
            var paths = new Dictionary<UIPanelType, string>();
            foreach (var info in JsonUtility.FromJson<Registry>(json.text).infoList)
                paths.Add((UIPanelType)Enum.Parse(typeof(UIPanelType), info.panelTypeString), info.path);
            return paths;
        }

        [Test]
        public void EveryPanelTypeHasAPrefabOfThatType()
        {
            var paths = LoadRegistry();
            foreach (UIPanelType type in Enum.GetValues(typeof(UIPanelType)))
            {
                Assert.That(paths.TryGetValue(type, out string path), Is.True, $"{type} is not in UIPanelType.json");
                var prefab = Resources.Load<GameObject>(path);
                Assert.That(prefab, Is.Not.Null, $"{type}: no prefab at Resources/{path}");
                var panel = prefab.GetComponent<BasePanel>();
                Assert.That(panel, Is.Not.Null, $"{type}: prefab has no BasePanel");
                Assert.That(panel.TypeOfPanel, Is.EqualTo(type));
            }
        }

        [TestCase(UIPanelType.SETTINGS_PANEL)]
        [TestCase(UIPanelType.DIALOGUE_PANEL)]
        [TestCase(UIPanelType.RUN_RESULT_PANEL)]
        [TestCase(UIPanelType.RETURN_TO_MENU_PANEL)]
        public void ScreenOverlaysUseTheOverlayLayer(UIPanelType type)
        {
            var prefab = Resources.Load<GameObject>(LoadRegistry()[type]);
            Assert.That(prefab.GetComponent<BasePanel>().Layer, Is.EqualTo(UIPanelLayer.Overlay),
                "PanelRoot is hidden during dialogue beats and the run result; overlays must not live under it.");
        }

        [TestCase(CasinoUI.LabelPrefabPath)]
        [TestCase(CasinoUI.ButtonPrefabPath)]
        [TestCase(ShopPanelView.CardPrefabPath)]
        [TestCase(RerollDiceIcons.PrefabPath)]
        [TestCase(DieDiceDie.Shop.ShopChoiceCard.PrefabPath)]
        [TestCase(CasinoShell.SettingsButtonPrefabPath)]
        [TestCase(CasinoShell.BackToMenuButtonPrefabPath)]
        [TestCase(DieDiceDie.UI.BonusProgressView.PrefabPath)]
        public void ElementPrefabExists(string path)
        {
            Assert.That(Resources.Load<GameObject>(path), Is.Not.Null, "Resources/" + path);
        }

        [Test]
        public void PanelPrefabsKeepEveryReferenceTheyNeed()
        {
            foreach (var path in LoadRegistry().Values)
                AssertNoMissingReferences(Resources.Load<GameObject>(path), path);
            AssertNoMissingReferences(Resources.Load<GameObject>("UI/Containers/YachtPointContainerOnes"),
                "UI/Containers/YachtPointContainerOnes");
        }

        [Test]
        public void NavigationUsesIconsWithSettingsToTheLeftOfReturnToMenu()
        {
            var settings = Resources.Load<GameObject>(CasinoShell.SettingsButtonPrefabPath)
                .GetComponentInChildren<UnityEngine.UI.Button>(true);
            var back = Resources.Load<GameObject>(CasinoShell.BackToMenuButtonPrefabPath)
                .GetComponentInChildren<UnityEngine.UI.Button>(true);
            Assert.That(settings.GetComponentsInChildren<TMPro.TMP_Text>(true), Is.Empty);
            Assert.That(back.GetComponentsInChildren<TMPro.TMP_Text>(true), Is.Empty);
            Assert.That(settings.GetComponentInChildren<MenuIcon>(true).Kind, Is.EqualTo(MenuIconKind.Settings));
            Assert.That(back.GetComponentInChildren<MenuIcon>(true).Kind, Is.EqualTo(MenuIconKind.Back));
            Assert.That(settings.GetComponentInChildren<MenuIcon>(true).GetComponent<CanvasRenderer>(), Is.Not.Null);
            Assert.That(back.GetComponentInChildren<MenuIcon>(true).GetComponent<CanvasRenderer>(), Is.Not.Null);
            var left = (RectTransform)settings.transform;
            var right = (RectTransform)back.transform;
            Assert.That(left.anchorMin, Is.EqualTo(right.anchorMin));
            Assert.That(left.anchoredPosition.x, Is.LessThan(right.anchoredPosition.x));
        }

        [Test]
        public void ReturnQuestionAndBothChoicesHaveExistingLocalizedBindings()
        {
            var prefab = Resources.Load<GameObject>("UI/Panel/ReturnToMenuPanel");
            var keys = new HashSet<string>();
            foreach (var text in prefab.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                var binding = text.GetComponent<DieDiceDie.LocalizedText>();
                Assert.That(binding, Is.Not.Null, text.name);
                Assert.That(DieDiceDie.Localization.Has(binding.Key), Is.True, binding.Key);
                keys.Add(binding.Key);
            }
            Assert.That(keys, Is.EquivalentTo(new[]
            {
                "ui.return_menu.question", "ui.return_menu.yes", "ui.return_menu.no"
            }));
        }

        [Test]
        public void SettingsHeaderAndCloseIconsHaveRenderers()
        {
            var prefab = Resources.Load<GameObject>("UI/Panel/SettingsPanel");
            var kinds = new HashSet<MenuIconKind>();
            foreach (var icon in prefab.GetComponentsInChildren<MenuIcon>(true))
            {
                Assert.That(icon.GetComponent<CanvasRenderer>(), Is.Not.Null, icon.name);
                kinds.Add(icon.Kind);
            }
            Assert.That(kinds, Is.EquivalentTo(new[] { MenuIconKind.Settings, MenuIconKind.Close }));
        }

        // Every serialized object field on the panel's own scripts is set (none were left for code to build).
        static void AssertNoMissingReferences(GameObject prefab, string path)
        {
            foreach (var behaviour in prefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null || !(behaviour is BasePanel || behaviour is YachtPointContainer
                    || behaviour is RerollDiceIcons || behaviour is OpponentScoreRow
                    || behaviour is DieDiceDie.UI.BonusProgressView))
                    continue;
                var type = behaviour.GetType();
                while (type != null && type != typeof(MonoBehaviour))
                {
                    foreach (var field in type.GetFields(System.Reflection.BindingFlags.Instance
                        | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly))
                    {
                        if (field.GetCustomAttributes(typeof(SerializeField), false).Length == 0)
                            continue;
                        if (typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType))
                        {
                            var value = field.GetValue(behaviour) as UnityEngine.Object;
                            Assert.That(value != null, $"{path}: {type.Name}.{field.Name} is not set");
                        }
                        else if (field.FieldType.IsArray
                            && typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType.GetElementType()))
                        {
                            foreach (var item in (Array)field.GetValue(behaviour))
                                Assert.That(item as UnityEngine.Object != null, $"{path}: {type.Name}.{field.Name} has an empty slot");
                        }
                    }
                    type = type.BaseType;
                }
            }
        }
    }
}
