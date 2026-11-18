using DieDiceDie.Dice;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace DieDiceDie.Editor.Dice
{
    public static class EmptyDicePrefabSetup
    {
        const string PrefabPath = "Assets/Prefab/EmptyDice.prefab";

        static readonly (string name, Vector3 localNormal, int value)[] FaceSetup =
        {
            ("Num1", new Vector3(0f, 0f, -1f), 1),
            ("Num2", new Vector3(0f, 1f, 0f), 2),
            ("Num3", new Vector3(1f, 0f, 0f), 3),
            ("Num4", new Vector3(-1f, 0f, 0f), 4),
            ("Num5", new Vector3(0f, -1f, 0f), 5),
            ("Num6", new Vector3(0f, 0f, 1f), 6),
        };

        [MenuItem("DieDiceDie/Setup EmptyDice Prefab")]
        public static void SetupPrefab()
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
            if (prefabRoot == null)
            {
                Debug.LogError($"EmptyDice prefab not found at {PrefabPath}");
                return;
            }

            try
            {
                SetupRoot(prefabRoot);
                SetupDieFaceSlots(prefabRoot);

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
                Debug.Log("EmptyDice prefab updated with Die face slots.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        static void SetupRoot(GameObject root)
        {
            if (!root.TryGetComponent(out Rigidbody body))
                body = root.AddComponent<Rigidbody>();

            body.mass = 0.08f;
            body.linearDamping = 0.35f;
            body.angularDamping = 0.55f;
            body.useGravity = true;
            body.interpolation = RigidbodyInterpolation.None;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            if (!root.TryGetComponent(out Die die))
                die = root.AddComponent<Die>();
        }

        static void SetupDieFaceSlots(GameObject root)
        {
            Die die = root.GetComponent<Die>();
            SerializedObject serializedDie = new SerializedObject(die);
            SerializedProperty faceSlotsProperty = serializedDie.FindProperty("faceSlots");
            SerializedProperty faceValuesProperty = serializedDie.FindProperty("faceValues");

            faceSlotsProperty.arraySize = FaceSetup.Length;
            faceValuesProperty.arraySize = FaceSetup.Length;

            for (int i = 0; i < FaceSetup.Length; i++)
            {
                (string faceName, Vector3 localNormal, int value) = FaceSetup[i];
                Transform faceTransform = root.transform.Find(faceName);
                if (faceTransform == null)
                {
                    Debug.LogWarning($"Face object not found: {faceName}");
                    continue;
                }

                TMP_Text label = faceTransform.GetComponent<TMP_Text>();
                SerializedProperty slotProperty = faceSlotsProperty.GetArrayElementAtIndex(i);
                slotProperty.FindPropertyRelative("localNormal").vector3Value = localNormal;
                slotProperty.FindPropertyRelative("label").objectReferenceValue = label;
                faceValuesProperty.GetArrayElementAtIndex(i).intValue = value;
            }

            serializedDie.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
