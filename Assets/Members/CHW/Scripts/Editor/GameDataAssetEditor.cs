using UnityEditor;
using UnityEngine;

namespace CellGame.EditorTools
{
    /// <summary>임시값이 들어 있는 파일은 Inspector 맨 위에 알려 준다.</summary>
    [CustomEditor(typeof(GameDataAsset), true)]
    [CanEditMultipleObjects]
    public class GameDataAssetEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var flag = serializedObject.FindProperty("isPlaceholder");
            if (flag.boolValue)
            {
                EditorGUILayout.HelpBox("임시값입니다. 실행을 확인하려고 넣어 둔 숫자이니 팀에서 정한 값으로 바꾸고, 다 정했으면 아래 체크를 끄세요.", MessageType.Warning);
            }
            EditorGUILayout.PropertyField(flag, new GUIContent("임시값"));
            EditorGUILayout.Space(4);
            DrawPropertiesExcluding(serializedObject, "m_Script", "isPlaceholder");
            serializedObject.ApplyModifiedProperties();
        }
    }
}
