using DieDiceDie.Dice;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DieDiceDie.Editor.Dice
{
    public static class DiceFixSetup
    {
        const string ScenePath = "Assets/Scenes/Game.unity";
        const string BlackEmptyDicePrefabPath = "Assets/Prefab/BlackEmptyDice.prefab";

        [MenuItem("DieDiceDie/Setup DiceFix")]
        public static void SetupDiceFixInScene()
        {
            if (!System.IO.File.Exists(ScenePath))
            {
                Debug.LogError($"Scene not found: {ScenePath}");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Transform diceFix = FindDiceFixTransform();
            if (diceFix == null)
            {
                Debug.LogError("DiceFix object not found in Game scene.");
                return;
            }

            EnsureDiceFixSlotOnChildren(diceFix);
            EnsureDiceFixController(diceFix);

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("DiceFix setup complete.");
        }

        [MenuItem("DieDiceDie/Setup BlackEmptyDice Prefab")]
        public static void SetupBlackEmptyDicePrefab()
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(BlackEmptyDicePrefabPath);
            if (prefabRoot == null)
            {
                Debug.LogError($"Prefab not found: {BlackEmptyDicePrefabPath}");
                return;
            }

            try
            {
                if (!prefabRoot.TryGetComponent(out DiceFixSlot _))
                    prefabRoot.AddComponent<DiceFixSlot>();

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, BlackEmptyDicePrefabPath);
                Debug.Log("BlackEmptyDice prefab updated with DiceFixSlot.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        static Transform FindDiceFixTransform()
        {
            foreach (GameObject rootObject in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                Transform found = FindChildByName(rootObject.transform, "DiceFix");
                if (found != null)
                    return found;
            }

            return null;
        }

        static Transform FindChildByName(Transform parent, string name)
        {
            if (parent.name == name)
                return parent;

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform found = FindChildByName(parent.GetChild(i), name);
                if (found != null)
                    return found;
            }

            return null;
        }

        static void EnsureDiceFixSlotOnChildren(Transform diceFix)
        {
            for (int i = 0; i < diceFix.childCount; i++)
            {
                Transform child = diceFix.GetChild(i);
                if (!child.TryGetComponent(out DiceFixSlot _))
                    child.gameObject.AddComponent<DiceFixSlot>();
            }
        }

        static void EnsureDiceFixController(Transform diceFix)
        {
            GameObject diceFixObject = diceFix.gameObject;
            if (!diceFixObject.TryGetComponent(out DiceFixController controller))
                controller = diceFixObject.AddComponent<DiceFixController>();

            SerializedObject serializedController = new SerializedObject(controller);
            SerializedProperty trayProperty = serializedController.FindProperty("diceTray");
            if (trayProperty.objectReferenceValue == null)
            {
                DiceTray tray = diceFixObject.GetComponentInParent<DiceTray>();
                trayProperty.objectReferenceValue = tray;
            }

            SerializedProperty cameraProperty = serializedController.FindProperty("raycastCamera");
            if (cameraProperty.objectReferenceValue == null && Camera.main != null)
                cameraProperty.objectReferenceValue = Camera.main;

            serializedController.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
