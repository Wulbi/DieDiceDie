using DieDiceDie.Dice;
using UnityEditor;
using UnityEngine;

namespace DieDiceDie.Editor.Dice
{
    [CustomEditor(typeof(Die))]
    [CanEditMultipleObjects]
    public class DieEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawDefaultInspector();

            SerializedProperty faceSlotsProperty = serializedObject.FindProperty("faceSlots");
            SerializedProperty faceValuesProperty = serializedObject.FindProperty("faceValues");
            if (faceSlotsProperty != null && faceValuesProperty != null
                && faceSlotsProperty.arraySize != faceValuesProperty.arraySize)
            {
                EditorGUILayout.HelpBox(
                    $"Face Slots({faceSlotsProperty.arraySize})와 Face Values({faceValuesProperty.arraySize}) 크기가 다릅니다. " +
                    "Face Slots Size에 맞춰 Face Values를 조정하세요.",
                    MessageType.Warning);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Runtime", EditorStyles.boldLabel);

            using (new EditorGUI.DisabledScope(true))
            {
                if (!Application.isPlaying)
                {
                    EditorGUILayout.TextField("Top Value", "— (Play 모드)");
                    return;
                }

                if (targets.Length == 1)
                {
                    var die = (Die)target;
                    EditorGUILayout.IntField("Top Value", die.TopValue);
                    EditorGUILayout.Toggle("Is Settled", die.IsSettled);
                    EditorGUILayout.Toggle("Is Fixed", die.IsFixed);
                }
                else
                {
                    foreach (Object obj in targets)
                    {
                        var die = (Die)obj;
                        EditorGUILayout.IntField(die.name, die.TopValue);
                    }
                }
            }

            if (Application.isPlaying)
                Repaint();
        }
    }
}
