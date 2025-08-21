using UnityEngine;
using Project.Enemies;

namespace Project.Core
{
    public sealed class BossTestSpawner : MonoBehaviour
    {
        [Header("Test Boss Settings")]
        [SerializeField] private GameObject bossPrefab;
        [SerializeField] private float spawnDistance = 20f;
        [SerializeField] private KeyCode spawnKey = KeyCode.F1;
        
        [Header("Game Speed Settings")]
        [SerializeField] private KeyCode speedUpKey = KeyCode.F2;
        [SerializeField] private float speedUpMultiplier = 3f;
        [SerializeField] private bool isSpeedUpActive = false;
        
        [Header("Debug")]
        [SerializeField] private bool enableDebugLogs = true;
        
        private void Update()
        {
            // F1 키를 누르면 테스트 보스 스폰
            if (Input.GetKeyDown(spawnKey))
            {
                SpawnTestBoss();
            }
            
            // F2 키를 누르면 게임 속도 토글
            if (Input.GetKeyDown(speedUpKey))
            {
                ToggleGameSpeed();
            }
        }
        
        private void SpawnTestBoss()
        {
            if (bossPrefab == null)
            {
                Debug.LogError("BossTestSpawner: 보스 프리팹이 설정되지 않았습니다!");
                return;
            }
            
            // 플레이어 찾기
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                Debug.LogError("BossTestSpawner: 플레이어를 찾을 수 없습니다!");
                return;
            }
            
            // 스폰 위치 계산 (플레이어로부터 spawnDistance만큼 떨어진 곳)
            Vector3 playerPos = player.transform.position;
            Vector3 randomDir = Random.onUnitSphere;
            randomDir.y = 0; // Y축은 0으로 고정
            randomDir.Normalize();
            Vector3 spawnPosition = playerPos + randomDir * spawnDistance;
            Quaternion spawnRotation = Quaternion.LookRotation(-randomDir); // 플레이어를 향하도록
            
            if (enableDebugLogs)
            {
                Debug.Log($"BossTestSpawner: 테스트 보스 스폰 시작 - 위치: {spawnPosition}");
            }
            
            // 보스 생성
            GameObject bossInstance = Instantiate(bossPrefab, spawnPosition, spawnRotation);
            
            if (bossInstance == null)
            {
                Debug.LogError("BossTestSpawner: 보스 생성에 실패했습니다!");
                return;
            }
            
            // 보스 체력을 1로 설정
            var bossController = bossInstance.GetComponent<BossController>();
            if (bossController != null)
            {
                var healthComponent = bossInstance.GetComponent<Project.Combat.HealthComponent>();
                if (healthComponent != null)
                {
                    // 체력을 1로 설정 (Awake에서 자동으로 설정된 maxHp를 덮어씀)
                    healthComponent.SetTestHealth(1f);
                    
                    if (enableDebugLogs)
                    {
                        Debug.Log($"BossTestSpawner: 테스트 보스 생성 완료 - 체력: {healthComponent.Current}/{healthComponent.Max}");
                    }
                }
                else
                {
                    Debug.LogError("BossTestSpawner: 보스에 HealthComponent가 없습니다!");
                }
            }
            else
            {
                Debug.LogError("BossTestSpawner: 보스에 BossController가 없습니다!");
            }
            
            // 보스 이름 설정
            bossInstance.name = "TestBoss_F1";
            
            if (enableDebugLogs)
            {
                Debug.Log($"BossTestSpawner: 테스트 보스 스폰 완료 - {bossInstance.name}");
            }
        }
        
        private void ToggleGameSpeed()
        {
            if (isSpeedUpActive)
            {
                // 게임 속도 정상화
                Time.timeScale = 1f;
                isSpeedUpActive = false;
                
                if (enableDebugLogs)
                {
                    Debug.Log($"BossTestSpawner: 게임 속도 정상화 - TimeScale: {Time.timeScale}");
                }
            }
            else
            {
                // 게임 속도 3배 증가
                Time.timeScale = speedUpMultiplier;
                isSpeedUpActive = true;
                
                if (enableDebugLogs)
                {
                    Debug.Log($"BossTestSpawner: 게임 속도 3배 증가 - TimeScale: {Time.timeScale}");
                }
            }
        }
        
        // 에디터에서 보스 프리팹 자동 찾기
        [ContextMenu("Auto Find Boss Prefab")]
        private void AutoFindBossPrefab()
        {
            if (bossPrefab != null) return;
            
            // WaveManager에서 보스 프리팹 찾기
            var waveManager = FindFirstObjectByType<WaveManager>();
            if (waveManager != null)
            {
                // WaveManager의 bossPrefab 필드에 접근 (리플렉션 사용)
                var waveManagerType = typeof(WaveManager);
                var bossPrefabField = waveManagerType.GetField("bossPrefab", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                
                if (bossPrefabField != null)
                {
                    bossPrefab = bossPrefabField.GetValue(waveManager) as GameObject;
                    if (bossPrefab != null)
                    {
                        Debug.Log($"BossTestSpawner: WaveManager에서 보스 프리팹을 자동으로 찾았습니다: {bossPrefab.name}");
                    }
                }
            }
            
            // 여전히 없으면 씬에서 BossController를 가진 오브젝트 찾기
            if (bossPrefab == null)
            {
                var bossControllers = FindObjectsByType<BossController>(FindObjectsSortMode.None);
                if (bossControllers.Length > 0)
                {
                    // 첫 번째 보스를 프리팹으로 사용 (실제로는 프리팹이어야 하지만 테스트용)
                    Debug.LogWarning("BossTestSpawner: 씬의 BossController를 프리팹으로 사용합니다. 실제 프리팹을 설정하는 것을 권장합니다.");
                }
            }
        }
    }
}
