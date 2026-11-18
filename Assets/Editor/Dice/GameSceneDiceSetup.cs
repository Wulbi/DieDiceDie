using DieDiceDie.Dice;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DieDiceDie.Editor.Dice
{
    public static class GameSceneDiceSetup
    {
        const string ScenePath = "Assets/Scenes/Game.unity";
        const string DiePrefabPath = "Assets/Prefab/EmptyDice.prefab";
        const int DefaultDiceCount = 5;

        [MenuItem("DieDiceDie/Setup Game Scene Dice")]
        public static void SetupGameSceneDice()
        {
            if (!System.IO.File.Exists(ScenePath))
            {
                Debug.LogError($"Scene not found: {ScenePath}");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            DiceTray tray = Object.FindAnyObjectByType<DiceTray>();
            GameManager gameManager = Object.FindAnyObjectByType<GameManager>();

            if (tray == null || gameManager == null)
            {
                Debug.LogError("Game scene must contain DiceTray and GameManager.");
                return;
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DiePrefabPath);
            if (prefab == null)
            {
                Debug.LogError($"Die prefab not found: {DiePrefabPath}");
                return;
            }

            Transform stagingRoot = EnsureStagingRoot(tray.transform);
            ClearChildren(stagingRoot);
            tray.ClearSpawnedDice();

            var templateDice = new Die[DefaultDiceCount];
            for (int i = 0; i < DefaultDiceCount; i++)
            {
                GameObject instance = PrefabUtility.InstantiatePrefab(prefab, stagingRoot) as GameObject;
                if (instance == null)
                    continue;

                instance.name = $"Die_{i + 1}";
                instance.transform.localPosition = new Vector3(i * 1.6f, 0f, 0f);

                if (!instance.TryGetComponent(out Die die))
                    die = instance.AddComponent<Die>();

                SerializedObject serializedDie = new SerializedObject(die);
                serializedDie.FindProperty("isTemplate").boolValue = true;
                serializedDie.ApplyModifiedPropertiesWithoutUndo();
                die.ConfigureAsTemplate();

                templateDice[i] = die;
            }

            SerializedObject serializedTray = new SerializedObject(tray);
            serializedTray.FindProperty("stagingRoot").objectReferenceValue = stagingRoot;
            serializedTray.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject serializedManager = new SerializedObject(gameManager);
            SerializedProperty templateDiceProperty = serializedManager.FindProperty("templateDice");
            templateDiceProperty.arraySize = templateDice.Length;
            for (int i = 0; i < templateDice.Length; i++)
                templateDiceProperty.GetArrayElementAtIndex(i).objectReferenceValue = templateDice[i];
            serializedManager.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"Game scene dice setup complete: {templateDice.Length} template dice under {stagingRoot.name}.");
        }

        static Transform EnsureStagingRoot(Transform trayTransform)
        {
            Transform existing = trayTransform.Find("DieStaging");
            if (existing != null)
                return existing;

            var stagingObject = new GameObject("DieStaging");
            stagingObject.transform.SetParent(trayTransform, false);
            stagingObject.transform.localPosition = new Vector3(0f, 0f, -3f);
            return stagingObject.transform;
        }

        static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(parent.GetChild(i).gameObject);
        }
    }
}
