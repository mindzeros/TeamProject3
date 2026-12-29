using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CellGame.EditorTools
{
    /// <summary>DNA, 테크, 맵, 연구 노드 파일을 만들거나 지우면 GameDatabase 목록을 자동으로 맞춘다.</summary>
    public class GameDatabaseUpdater : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool relevant = deleted.Length > 0 || moved.Length > 0;
            foreach (string path in imported)
                if (path.EndsWith(".asset") && AssetDatabase.LoadAssetAtPath<GameDataAsset>(path) != null) { relevant = true; break; }
            if (relevant) EditorApplication.delayCall += Refresh;
        }

        [MenuItem("세포게임/데이터 목록 다시 모으기")]
        public static void Refresh()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:GameDatabase"))
            {
                var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(AssetDatabase.GUIDToAssetPath(guid));
                if (db == null) continue;
                bool changed = Collect(db.techs) | Collect(db.dnas) | Collect(db.stages) | Collect(db.metaUpgrades);
                if (changed) { EditorUtility.SetDirty(db); AssetDatabase.SaveAssetIfDirty(db); }
            }
        }

        static bool Collect<T>(List<T> list) where T : GameDataAsset
        {
            var found = new List<T>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) found.Add(asset);
            }
            found.Sort((a, b) => string.CompareOrdinal(AssetDatabase.GetAssetPath(a), AssetDatabase.GetAssetPath(b)));

            bool same = found.Count == list.Count;
            for (int i = 0; same && i < found.Count; i++) same = found[i] == list[i];
            if (same) return false;
            list.Clear();
            list.AddRange(found);
            return true;
        }
    }
}
