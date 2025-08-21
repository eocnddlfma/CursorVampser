using UnityEngine;
using UnityEditor;
using Project.Enemies;
using Project.Combat;
using Project.Progression;

namespace Project.Editor
{
    public static class EnemyPrefabCreator
    {
        [MenuItem("Tools/Enemies/Create Fast Runner Prefab")]
        public static void CreateFastRunnerPrefab()
        {
            // 기본 캡슐 생성
            var fastRunner = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            fastRunner.name = "Enemy_FastRunner";
            fastRunner.tag = "Enemy";
            fastRunner.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);

            // 컴포넌트 추가
            var health = fastRunner.AddComponent<HealthComponent>();
            var healthSO = new SerializedObject(health);
            healthSO.FindProperty("maxHp").floatValue = 20f;
            healthSO.ApplyModifiedProperties();

            var fastRunnerScript = fastRunner.AddComponent<FastRunner>();
            
            var xpDrop = fastRunner.AddComponent<EnemyDeathXpDrop>();
            var xpDropSO = new SerializedObject(xpDrop);
            xpDropSO.FindProperty("amount").intValue = 2;
            xpDropSO.FindProperty("minOrbs").intValue = 1;
            xpDropSO.FindProperty("maxOrbs").intValue = 2;
            xpDropSO.ApplyModifiedProperties();

            // NavMeshAgent 설정
            var agent = fastRunner.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null)
            {
                agent.radius = 0.4f;
                agent.height = 1.6f;
                agent.speed = 6.5f;
                agent.acceleration = 28f;
                agent.angularSpeed = 720f;
                agent.baseOffset = 0.8f;
            }

            // CapsuleCollider 설정
            var collider = fastRunner.GetComponent<CapsuleCollider>();
            if (collider != null)
            {
                collider.radius = 0.4f;
                collider.height = 1.6f;
            }

            // 프리팹으로 저장
            string path = "Assets/_Project/Prefabs/Enemy_FastRunner.prefab";
            PrefabUtility.SaveAsPrefabAsset(fastRunner, path);
            Object.DestroyImmediate(fastRunner);
            
            Debug.Log($"Fast Runner prefab created at: {path}");
        }

        [MenuItem("Tools/Enemies/Create Ranged Shooter Prefab")]
        public static void CreateRangedShooterPrefab()
        {
            // 기본 캡슐 생성
            var rangedShooter = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            rangedShooter.name = "Enemy_RangedShooter";
            rangedShooter.tag = "Enemy";

            // 컴포넌트 추가
            var health = rangedShooter.AddComponent<HealthComponent>();
            var healthSO = new SerializedObject(health);
            healthSO.FindProperty("maxHp").floatValue = 25f;
            healthSO.ApplyModifiedProperties();

            var rangedShooterScript = rangedShooter.AddComponent<RangedShooter>();
            
            var xpDrop = rangedShooter.AddComponent<EnemyDeathXpDrop>();
            var xpDropSO = new SerializedObject(xpDrop);
            xpDropSO.FindProperty("amount").intValue = 3;
            xpDropSO.FindProperty("minOrbs").intValue = 1;
            xpDropSO.FindProperty("maxOrbs").intValue = 3;
            xpDropSO.ApplyModifiedProperties();

            // NavMeshAgent 설정
            var agent = rangedShooter.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null)
            {
                agent.radius = 0.5f;
                agent.height = 2f;
                agent.speed = 4f;
                agent.acceleration = 16f;
                agent.angularSpeed = 540f;
                agent.baseOffset = 1f;
            }

            // CapsuleCollider 설정
            var collider = rangedShooter.GetComponent<CapsuleCollider>();
            if (collider != null)
            {
                collider.radius = 0.5f;
                collider.height = 2f;
            }

            // 프리팹으로 저장
            string path = "Assets/_Project/Prefabs/Enemy_RangedShooter.prefab";
            PrefabUtility.SaveAsPrefabAsset(rangedShooter, path);
            Object.DestroyImmediate(rangedShooter);
            
            Debug.Log($"Ranged Shooter prefab created at: {path}");
        }

        [MenuItem("Tools/Enemies/Create All Enemy Prefabs")]
        public static void CreateAllEnemyPrefabs()
        {
            CreateFastRunnerPrefab();
            CreateRangedShooterPrefab();
            Debug.Log("All enemy prefabs created successfully!");
        }
    }
}
