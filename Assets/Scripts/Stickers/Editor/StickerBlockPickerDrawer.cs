using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DieDiceDie.Stickers.Editor
{
    /// <summary>Lets a [SerializeReference] condition or reward be chosen from the concrete block types.</summary>
    [CustomPropertyDrawer(typeof(StickerBlockPickerAttribute))]
    public sealed class StickerBlockPickerDrawer : PropertyDrawer
    {
        const string None = "(none)";

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.ManagedReference)
                return EditorGUIUtility.singleLineHeight;

            float height = EditorGUIUtility.singleLineHeight;
            if (property.managedReferenceValue != null && property.isExpanded)
                height += ChildrenHeight(property);
            return height;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.ManagedReference)
            {
                EditorGUI.LabelField(position, label.text, "StickerBlockPicker needs [SerializeReference].");
                return;
            }

            EditorGUI.BeginProperty(position, label, property);
            var line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            Type current = property.managedReferenceValue?.GetType();

            var foldout = new Rect(line.x, line.y, EditorGUIUtility.labelWidth, line.height);
            if (current != null)
                property.isExpanded = EditorGUI.Foldout(foldout, property.isExpanded, label, true);
            else
                EditorGUI.LabelField(foldout, label);

            var button = new Rect(line.x + EditorGUIUtility.labelWidth, line.y,
                line.width - EditorGUIUtility.labelWidth, line.height);
            if (EditorGUI.DropdownButton(button, new GUIContent(current != null ? Nice(current) : None), FocusType.Keyboard))
                ShowMenu(button, property, current);

            if (current != null && property.isExpanded)
            {
                EditorGUI.indentLevel++;
                float y = line.yMax + EditorGUIUtility.standardVerticalSpacing;
                SerializedProperty child = property.Copy();
                SerializedProperty end = property.GetEndProperty();
                bool enter = child.NextVisible(true);
                while (enter && !SerializedProperty.EqualContents(child, end))
                {
                    float h = EditorGUI.GetPropertyHeight(child, true);
                    EditorGUI.PropertyField(new Rect(position.x, y, position.width, h), child, true);
                    y += h + EditorGUIUtility.standardVerticalSpacing;
                    enter = child.NextVisible(false);
                }

                EditorGUI.indentLevel--;
            }

            EditorGUI.EndProperty();
        }

        static float ChildrenHeight(SerializedProperty property)
        {
            float total = 0f;
            SerializedProperty child = property.Copy();
            SerializedProperty end = property.GetEndProperty();
            bool enter = child.NextVisible(true);
            while (enter && !SerializedProperty.EqualContents(child, end))
            {
                total += EditorGUI.GetPropertyHeight(child, true) + EditorGUIUtility.standardVerticalSpacing;
                enter = child.NextVisible(false);
            }

            return total;
        }

        void ShowMenu(Rect button, SerializedProperty property, Type current)
        {
            Type baseType = IsReward(property) ? typeof(StickerReward) : typeof(StickerCondition);
            Type[] types = TypeCache.GetTypesDerivedFrom(baseType)
                .Where(t => !t.IsAbstract && t.GetConstructor(Type.EmptyTypes) != null)
                .OrderBy(t => t.Name, StringComparer.Ordinal)
                .ToArray();

            SerializedObject target = property.serializedObject;
            string path = property.propertyPath;
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent(None), current == null, () => Assign(target, path, null));
            foreach (Type type in types)
            {
                Type picked = type;
                menu.AddItem(new GUIContent(Nice(picked)), picked == current,
                    () => Assign(target, path, Activator.CreateInstance(picked)));
            }

            menu.DropDown(button);
        }

        static void Assign(SerializedObject target, string path, object value)
        {
            target.Update();
            SerializedProperty property = target.FindProperty(path);
            if (property == null)
                return;
            property.managedReferenceValue = value;
            property.isExpanded = true;
            target.ApplyModifiedProperties();
        }

        /// <summary>The field's declared type tells a reward slot from a condition list element.</summary>
        static bool IsReward(SerializedProperty property)
        {
            string type = property.managedReferenceFieldTypename ?? string.Empty;
            return type.EndsWith(nameof(StickerReward), StringComparison.Ordinal);
        }

        static string Nice(Type type)
        {
            string name = type.Name;
            foreach (string suffix in new[] { "Condition", "Reward" })
                if (name.EndsWith(suffix, StringComparison.Ordinal) && name.Length > suffix.Length)
                    return ObjectNames.NicifyVariableName(name.Substring(0, name.Length - suffix.Length));
            return ObjectNames.NicifyVariableName(name);
        }
    }
}
