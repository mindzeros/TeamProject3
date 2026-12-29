using UnityEditor;
using UnityEngine;

namespace CellGame.EditorTools
{
    /// <summary>능력치 한 줄을 [능력치] [방식] [값] 가로 한 줄로 보여 준다.</summary>
    [CustomPropertyDrawer(typeof(StatModifier))]
    public class StatModifierDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            float w = position.width;
            var a = new Rect(position.x, position.y, w * 0.55f, position.height);
            var b = new Rect(a.xMax + 4f, position.y, w * 0.25f - 4f, position.height);
            var c = new Rect(b.xMax + 4f, position.y, w * 0.2f - 4f, position.height);
            EditorGUI.PropertyField(a, property.FindPropertyRelative("stat"), GUIContent.none);
            EditorGUI.PropertyField(b, property.FindPropertyRelative("mode"), GUIContent.none);
            EditorGUI.PropertyField(c, property.FindPropertyRelative("value"), GUIContent.none);
            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) => EditorGUIUtility.singleLineHeight;
    }
}
