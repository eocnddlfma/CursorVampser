using UnityEngine;
using UnityEditor;
using Project.Core;

namespace Project.Editor
{
    public static class BossTestSpawnerSetupUtility
    {
        [MenuItem("Tools/Setup Boss Test Spawner")]
        public static void SetupBossTestSpawner()
        {
            // 기존 BossTestSpawner 찾기
            var existingSpawner = Object.FindFirstObjectByType<BossTestSpawner>();
            if (existingSpawner != null)
            {
                Debug.Log("BossTestSpawner가 이미 씬에 존재합니다.");
                Selection.activeGameObject = existingSpawner.gameObject;
                return;
            }
            
            // 새로운 GameObject 생성
            var spawnerGO = new GameObject("BossTestSpawner");
            var bossTestSpawner = spawnerGO.AddComponent<BossTestSpawner>();
            
            // WaveManager에서 보스 프리팹 자동 찾기
            var waveManager = Object.FindFirstObjectByType<WaveManager>();
            if (waveManager != null)
            {
                // WaveManager의 bossPrefab 필드에 접근 (리플렉션 사용)
                var waveManagerType = typeof(WaveManager);
                var bossPrefabField = waveManagerType.GetField("bossPrefab", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                
                if (bossPrefabField != null)
                {
                    var bossPrefab = bossPrefabField.GetValue(waveManager) as GameObject;
                    if (bossPrefab != null)
                    {
                        // SerializedObject를 사용하여 필드 설정
                        var serializedObject = new SerializedObject(bossTestSpawner);
                        var bossPrefabProperty = serializedObject.FindProperty("bossPrefab");
                        if (bossPrefabProperty != null)
                        {
                            bossPrefabProperty.objectReferenceValue = bossPrefab;
                            serializedObject.ApplyModifiedProperties();
                            
                            Debug.Log($"BossTestSpawner 설정 완료! 보스 프리팹: {bossPrefab.name}");
                        }
                    }
                }
            }
            
            // 선택 상태로 설정
            Selection.activeGameObject = spawnerGO;
            
            Debug.Log("BossTestSpawner가 씬에 추가되었습니다. F1 키를 눌러 테스트 보스를 스폰할 수 있습니다.");
        }
        
        [MenuItem("Tools/Remove Boss Test Spawner")]
        public static void RemoveBossTestSpawner()
        {
            var existingSpawner = Object.FindFirstObjectByType<BossTestSpawner>();
            if (existingSpawner != null)
            {
                Object.DestroyImmediate(existingSpawner.gameObject);
                Debug.Log("BossTestSpawner가 제거되었습니다.");
            }
            else
            {
                Debug.Log("BossTestSpawner가 씬에 존재하지 않습니다.");
            }
        }
    }
}
