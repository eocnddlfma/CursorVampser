using UnityEngine;
using UnityEditor;
using Project.Enemies;

namespace Project.Editor
{
    public static class EnemySetupUtility
    {
        [MenuItem("Tools/Add EnemyDeathTracker to Enemies")]
        public static void AddEnemyDeathTrackerToEnemies()
        {
            // 씬의 모든 적에 EnemyDeathTracker 추가
            var enemies = Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            int addedCount = 0;
            
            foreach (var enemy in enemies)
            {
                if (enemy.GetComponent<EnemyDeathTracker>() == null)
                {
                    enemy.gameObject.AddComponent<EnemyDeathTracker>();
                    addedCount++;
                }
            }
            
            Debug.Log($"Added EnemyDeathTracker to {addedCount} enemies in scene.");
        }
        
        [MenuItem("Tools/Setup Enemy Prefabs")]
        public static void SetupEnemyPrefabs()
        {
            // 프리팹 폴더에서 적 프리팹들을 찾아서 EnemyDeathTracker 추가
            string[] prefabPaths = {
                "Assets/_Project/Prefabs/Enemy_Melee.prefab",
                "Assets/_Project/Prefabs/Enemy_Ranged.prefab",
                "Assets/_Project/Prefabs/Enemy_Boss.prefab"
            };
            
            int modifiedCount = 0;
            
            foreach (string path in prefabPaths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                {
                    bool modified = false;
                    
                    // 프리팹을 편집 모드로 열기
                    var prefabInstance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
                    
                    if (prefabInstance.GetComponent<EnemyDeathTracker>() == null)
                    {
                        prefabInstance.AddComponent<EnemyDeathTracker>();
                        modified = true;
                    }
                    
                    if (modified)
                    {
                        // 변경사항을 프리팹에 적용
                        PrefabUtility.SaveAsPrefabAsset(prefabInstance, path);
                        modifiedCount++;
                    }
                    
                    // 인스턴스 제거
                    Object.DestroyImmediate(prefabInstance);
                }
            }
            
            Debug.Log($"Modified {modifiedCount} enemy prefabs with EnemyDeathTracker.");
        }
    }
}
