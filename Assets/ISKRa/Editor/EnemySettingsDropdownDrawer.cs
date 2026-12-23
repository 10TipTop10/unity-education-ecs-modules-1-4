using System;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(EnemySettingsDropdownAttribute))]
public sealed class EnemySettingsDropdownDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if (property.propertyType != SerializedPropertyType.ObjectReference)
        {
            EditorGUI.PropertyField(position, property, label);
            return;
        }

        string[] guids = AssetDatabase.FindAssets("t:EnemySettings");
        Array.Sort(guids, (left, right) => string.CompareOrdinal(AssetDatabase.GUIDToAssetPath(left), AssetDatabase.GUIDToAssetPath(right)));

        EnemySettings[] settings = new EnemySettings[guids.Length];
        string[] names = new string[guids.Length + 1];
        names[0] = "None";

        int selected = 0;
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            settings[i] = AssetDatabase.LoadAssetAtPath<EnemySettings>(path);
            names[i + 1] = settings[i] != null ? settings[i].name : path;
            if (property.objectReferenceValue == settings[i]) selected = i + 1;
        }

        EditorGUI.BeginProperty(position, label, property);
        EditorGUI.BeginChangeCheck();

        int choice = EditorGUI.Popup(position, label.text, selected, names);

        if (EditorGUI.EndChangeCheck())
            property.objectReferenceValue = choice == 0 ? null : settings[choice - 1];
        EditorGUI.EndProperty();
    }
}
