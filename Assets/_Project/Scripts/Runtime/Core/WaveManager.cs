using UnityEngine;
using Project.Combat;
using Project.Infrastructure;

namespace Project.Core
{
    public sealed class WaveManager : MonoBehaviour, ITickable
    {
        [SerializeField] private Spawner spawner;
        [SerializeField] private float sessionTimer;
        [SerializeField] private float stopAtSeconds = 300f;
        
        [Header("전체 난이도 곡선")]
        [SerializeField] private AnimationCurve spawnPerSecondOverTime = AnimationCurve.Linear(0, 1f, 300f, 1.8f);
        [SerializeField] private AnimationCurve enemyHpMulOverTime = AnimationCurve.Linear(0, 1f, 300f, 3.0f);
        [SerializeField] private AnimationCurve enemyDamageMulOverTime = AnimationCurve.Linear(0, 1f, 300f, 2.5f);
        [SerializeField] private AnimationCurve enemySpeedMulOverTime = AnimationCurve.Linear(0, 1f, 300f, 1.5f);
        [SerializeField] private AnimationCurve xpMultiplierOverTime = AnimationCurve.Linear(0, 1f, 300f, 3.0f);
        
        [Header("카메라 설정")]
        [SerializeField] private AnimationCurve cameraOffsetOverTime = AnimationCurve.Linear(0, 10f, 300f, 25f);
        [SerializeField] private Vector3 baseOffset = new Vector3(0f, 10f, -10f);
        [SerializeField] private float safeRadiusMultiplier = 0.8f; // 카메라 거리에 곱할 배수 (1.5에서 0.8로 감소)
        
        [Header("30초 웨이브별 적 가중치")]
        [Tooltip("각 웨이브(30초)마다 생성할 적들의 가중치 배열. 배열 인덱스가 웨이브 번호입니다.")]
        [SerializeField] private WaveEnemyWeights[] waveEnemyWeights = new WaveEnemyWeights[10];
        
        [Header("Boss Spawning")]
        [SerializeField] private float bossSpawnTime = 300f; // 5분 후 보스 스폰
        [SerializeField] private GameObject bossPrefab;
        [SerializeField] private Transform[] bossSpawnPoints;
        [Header("UI")]
        [SerializeField] private TMPro.TMP_FontAsset bossWarningFont; // 보스 워닝 폰트 (예: Assets/TextMesh Pro/Fonts/PretendardVariable SDF.asset)

        private TickBus _tick;
        private bool _bossSpawned = false;
        private Project.CameraSys.SimpleCameraFollow _cameraFollow;
        private Spawner _spawner;
        
        // 성능 최적화를 위한 캐싱
        private float _lastCameraUpdateTime = 0f;
        private const float CAMERA_UPDATE_INTERVAL = 0.1f; // 0.1초마다 카메라 업데이트
        private float _lastEnemyWeightUpdateTime = 0f;
        private const float ENEMY_WEIGHT_UPDATE_INTERVAL = 1f; // 1초마다 적 가중치 업데이트

        [System.Serializable]
        public class WaveEnemyWeights
        {
            [Tooltip("일반 근접 적 가중치")]
            public float meleeWeight = 1.0f;
            [Tooltip("빠른 근접 적 가중치")]
            public float fastWeight = 0.3f;
            [Tooltip("원거리 적 가중치")]
            public float rangedWeight = 0.5f;
            [Tooltip("보스 가중치")]
            public float bossWeight = 0.0f;
        }

        private void Awake()
        {
            _tick = UnityEngine.Object.FindFirstObjectByType<TickBus>();
            _tick?.Register(this);
            
            // 카메라 팔로우 스크립트 찾기
            _cameraFollow = UnityEngine.Object.FindFirstObjectByType<Project.CameraSys.SimpleCameraFollow>();
            
            // 스포너 찾기
            _spawner = UnityEngine.Object.FindFirstObjectByType<Spawner>();
            
            // 초기 카메라 오프셋 설정
            if (_cameraFollow != null)
            {
                _cameraFollow.SetBaseOffset(baseOffset);
            }
        }

        private void OnDestroy()
        {
            _tick?.Unregister(this);
        }

        public void Tick(float dt)
        {
            sessionTimer += dt;
            
            // 상세한 디버그 로그 추가
            if (Mathf.FloorToInt(sessionTimer) % 10 == 0 && Mathf.FloorToInt(sessionTimer * 10) % 10 == 0)
            {
                Debug.Log($"[WaveManager] 시간: {sessionTimer:F1}s, 스포너: {(spawner != null ? "존재" : "NULL")}, 보스스폰: {_bossSpawned}");
            }
            
            if (spawner == null) 
            {
                Debug.LogWarning($"[WaveManager] 스포너가 NULL입니다! 시간: {sessionTimer:F1}s");
                return;
            }
            
            // 시간 기반 경험치 배율 업데이트 (AnimationCurve 사용)
            float xpMul = Mathf.Max(0.1f, xpMultiplierOverTime.Evaluate(sessionTimer));
            Project.Progression.GlobalStats.TimeBasedXpMul = xpMul;
            
            // 현재 웨이브 계산 (30초 단위)
            int currentWave = Mathf.FloorToInt(sessionTimer / 30f);
            
            // 전체 난이도 곡선 적용
            float hpMul = Mathf.Max(0.1f, enemyHpMulOverTime.Evaluate(sessionTimer));
            EnemyScaling.SetEnemyHpMultiplier(hpMul);
            
            float damageMul = Mathf.Max(0.1f, enemyDamageMulOverTime.Evaluate(sessionTimer));
            EnemyScaling.SetEnemyDamageMultiplier(damageMul);
            
            float speedMul = Mathf.Max(0.5f, enemySpeedMulOverTime.Evaluate(sessionTimer));
            EnemyScaling.SetEnemySpeedMultiplier(speedMul);
            
            // 카메라 오프셋 적용 (주기적으로만)
            if (Time.time - _lastCameraUpdateTime >= CAMERA_UPDATE_INTERVAL)
            {
                _lastCameraUpdateTime = Time.time;
                ApplyCameraOffset(sessionTimer);
            }
            
            // 웨이브별 적 가중치 적용 (주기적으로만)
            if (Time.time - _lastEnemyWeightUpdateTime >= ENEMY_WEIGHT_UPDATE_INTERVAL)
            {
                _lastEnemyWeightUpdateTime = Time.time;
                ApplyWaveEnemyWeights(currentWave);
            }
            
            if (sessionTimer >= stopAtSeconds)
            {
                Debug.Log($"[WaveManager] 스폰 중단 조건 만족! 시간: {sessionTimer:F1}s >= {stopAtSeconds}s");
                spawner.SetSpawnRate(0f);
                return;
            }
            
            // 보스 스폰 체크
            CheckBossSpawn();
            
            // 보스가 스폰되면 일반 적 스폰 중단
            if (_bossSpawned)
            {
                spawner.SetSpawnRate(0f);
            }
            else
            {
                // 전체 스폰률 곡선 적용
                float spawnRate = spawnPerSecondOverTime.Evaluate(sessionTimer);
                
                
                spawner.SetSpawnRate(spawnRate);
            }
        }

        		private void ApplyWaveEnemyWeights(int waveIndex)
		{
			// 배열 범위를 벗어나면 마지막 웨이브 가중치 사용
			int safeIndex = Mathf.Clamp(waveIndex, 0, waveEnemyWeights.Length - 1);
			var weights = waveEnemyWeights[safeIndex];
			
			
			// Spawner에 가중치 전달
			if (spawner != null)
			{
				spawner.SetEnemyWeights(weights.meleeWeight, weights.fastWeight, weights.rangedWeight, weights.bossWeight);
			}
		}

        public void StopSpawning()
        {
            spawner?.SetSpawnRate(0f);
        }
        
        public float GetSessionTimer()
        {
            return sessionTimer;
        }
        
        private void CheckBossSpawn()
        {
            // 5분 후 한 번만 보스 스폰 (부동소수점 정밀도 문제 해결)
            if (!_bossSpawned && sessionTimer >= bossSpawnTime - 0.1f)
            {
                // 보스 등장 알림
                ShowBossWarning();
                
                // 3초 후 보스 스폰
                Invoke(nameof(SpawnBoss), 3f);
                _bossSpawned = true;
            }
        }
        
        private void ShowBossWarning()
        {
            // 화면 중앙에 보스 등장 알림 표시
            var notification = new GameObject("BossWarning");
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null)
            {
                notification.transform.SetParent(canvas.transform, false);
                var rectTransform = notification.AddComponent<RectTransform>();
                rectTransform.anchorMin = new Vector2(0.2f, 0.4f);
                rectTransform.anchorMax = new Vector2(0.8f, 0.6f);
                rectTransform.offsetMin = Vector2.zero;
                rectTransform.offsetMax = Vector2.zero;
                
                var text = notification.AddComponent<TMPro.TextMeshProUGUI>();
                text.text = "⚠️ 보스가 등장합니다! ⚠️";
                text.fontSize = 48f;
                text.color = Color.red;
                text.alignment = TMPro.TextAlignmentOptions.Center;
                
                // 지정 폰트 적용 (Inspector > bossWarningFont 우선)
                var fontToUse = bossWarningFont;
#if UNITY_EDITOR
                // 에디터에서는 경로로 직접 로드 시도
                if (fontToUse == null)
                {
                    var path = "Assets/TextMesh Pro/Fonts/PretendardVariable SDF.asset";
                    var viaAssetDb = UnityEditor.AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(path);
                    if (viaAssetDb != null) fontToUse = viaAssetDb;
                }
#endif
                // 런타임 폴백: 메모리에 로드된 폰트 중 이름으로 찾기
                if (fontToUse == null)
                {
                    var all = Resources.FindObjectsOfTypeAll<TMPro.TMP_FontAsset>();
                    for (int i = 0; i < all.Length; i++)
                    {
                        if (all[i] != null && all[i].name == "PretendardVariable SDF")
                        {
                            fontToUse = all[i];
                            break;
                        }
                    }
                }
                // 최종 폴백: TMP 기본 폰트
                if (fontToUse == null)
                {
                    fontToUse = TMPro.TMP_Settings.defaultFontAsset;
                }
                // 폰트 Atlas 안전성 보장
                fontToUse = EnsureValidTMPFontAtlas(fontToUse);
                if (fontToUse != null)
                {
                    text.font = fontToUse;
                }
                
                // 3초 후 알림 제거
                Destroy(notification, 3f);
            }
        }

        private TMPro.TMP_FontAsset EnsureValidTMPFontAtlas(TMPro.TMP_FontAsset font)
        {
            if (font == null) return null;
            try
            {
                var atlases = font.atlasTextures;
                if (atlases == null || atlases.Length == 0 || atlases[0] == null)
                {
                    // 최소 더미 아틀라스 생성 (투명)
                    var tex = new Texture2D(1024, 1024, TextureFormat.Alpha8, false);
                    tex.name = font.name + "_RuntimeAtlas0";
                    font.atlasTextures = new Texture2D[] { tex };
                    font.atlasPopulationMode = TMPro.AtlasPopulationMode.Dynamic;
                }
                else
                {
                    // 아틀라스가 있어도 동적 모드 보장
                    font.atlasPopulationMode = TMPro.AtlasPopulationMode.Dynamic;
                }
            }
            catch
            {
                // 실패 시 기본 폰트로 폴백
                return TMPro.TMP_Settings.defaultFontAsset;
            }
            return font;
        }
        
        private void SpawnBoss()
        {
            Debug.Log("WaveManager: SpawnBoss() 호출됨");
            
            Vector3 spawnPosition;
            Quaternion spawnRotation;
            
            // 보스 스폰 포인트가 있으면 사용, 없으면 기본 위치 사용
            if (bossSpawnPoints != null && bossSpawnPoints.Length > 0)
            {
                // 랜덤 스폰 포인트 선택
                Transform spawnPoint = bossSpawnPoints[Random.Range(0, bossSpawnPoints.Length)];
                spawnPosition = spawnPoint.position;
                spawnRotation = spawnPoint.rotation;
            }
            else
            {
                // 기본 스폰 위치 (플레이어로부터 20미터 떨어진 곳)
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    Vector3 playerPos = player.transform.position;
                    Vector3 randomDir = Random.onUnitSphere;
                    randomDir.y = 0; // Y축은 0으로 고정
                    randomDir.Normalize();
                    spawnPosition = playerPos + randomDir * 20f;
                    spawnRotation = Quaternion.LookRotation(-randomDir); // 플레이어를 향하도록
                }
                else
                {
                    // 플레이어도 없으면 원점에서 스폰
                    spawnPosition = Vector3.zero;
                    spawnRotation = Quaternion.identity;
                }
                
                Debug.LogWarning("보스 스폰 포인트가 설정되지 않아 기본 위치에서 스폰합니다.");
            }
            
            // 보스 스폰
            GameObject boss = Instantiate(bossPrefab, spawnPosition, spawnRotation);
            
            // 보스 등장 VFX 생성
            if (PoolManager.Instance != null)
            {
                var spawnVFX = PoolManager.Instance.Spawn("BossSpawnVFX", spawnPosition, Quaternion.identity);
            }
            
            Debug.Log($"Boss spawned at {spawnPosition}!");
        }
        


        private void ApplyCameraOffset(float time)
        {
            if (_cameraFollow != null)
            {
                float offsetDistance = cameraOffsetOverTime.Evaluate(time);
                Vector3 targetOffset = baseOffset.normalized * offsetDistance;
                _cameraFollow.SetOffset(targetOffset);
                
                // 안전 범위도 카메라 거리에 비례해서 조정 (최대값 제한)
                if (_spawner != null)
                {
                    float safeRadius = offsetDistance * safeRadiusMultiplier;
                    // 최대 25m로 제한하여 스폰 가능 영역 보장
                    safeRadius = Mathf.Min(safeRadius, 25f);
                    _spawner.SetSafeRadius(safeRadius);
                }
            }
        }
    }
}


