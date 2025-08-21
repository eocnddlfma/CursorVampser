using System.Collections.Generic;
using UnityEngine;

namespace Project.Core
{
    public sealed class Spawner : MonoBehaviour, ITickable
    {
        [System.Serializable]
        public class SpawnEntry
        {
            public GameObject prefab;
            public float weight = 1f;
        }

        [SerializeField] private List<Transform> spawnPoints = new List<Transform>();
        [SerializeField] private List<SpawnEntry> entries = new List<SpawnEntry>();
        [SerializeField] private float spawnPerSecond = 1f;
        [SerializeField] private int maxAlive = 120;
        [SerializeField] private float safeRadiusFromPlayer = 15f;
        [SerializeField] private float spawnJitterRadius = 2.0f;

        // 웨이브별 적 가중치 (동적으로 변경됨)
        private float _meleeWeight = 1.0f;
        private float _fastWeight = 0.3f;
        private float _rangedWeight = 0.5f;
        private float _bossWeight = 0.0f;

        private float _accum;
        private Transform _player;
        private readonly List<GameObject> _alive = new List<GameObject>(256);
        
        // 성능 최적화를 위한 캐싱
        private float _lastCleanupTime = 0f;
        private const float CLEANUP_INTERVAL = 2f; // 2초마다 정리
        private readonly List<int> _deadIndices = new List<int>(64); // 죽은 적 인덱스 캐싱

        private void Awake()
        {
            _player = GameObject.FindGameObjectWithTag("Player")?.transform;
            UnityEngine.Object.FindFirstObjectByType<TickBus>()?.Register(this);
        }

        public void Tick(float dt)
        {
            if (_player == null || entries.Count == 0 || spawnPoints.Count == 0) return;
            if (_alive.Count >= maxAlive) return;

            _accum += spawnPerSecond * dt;
            
            // 140-160초 구간에서 상세 로그
            var waveManager = FindFirstObjectByType<WaveManager>();
            if (waveManager != null)
            {
                var sessionTimer = waveManager.GetSessionTimer();
                if (sessionTimer >= 140f && sessionTimer <= 160f && Mathf.FloorToInt(sessionTimer) % 5 == 0)
                {
                    Debug.Log($"[Spawner] Tick - 시간: {sessionTimer:F1}s, 스폰률: {spawnPerSecond:F2}, 누적: {_accum:F2}, " +
                        $"생존적: {_alive.Count}/{maxAlive}, 플레이어: {(_player != null ? "존재" : "NULL")}, " +
                        $"엔트리: {entries.Count}, 스폰포인트: {spawnPoints.Count}");
                }
            }
            
            int spawnCount = 0;
            while (_accum >= 1f)
            {
                _accum -= 1f;
                SpawnOne();
                spawnCount++;
                if (_alive.Count >= maxAlive) break;
            }
            
            // 140-160초 구간에서 스폰 결과 로그
            if (waveManager != null)
            {
                var sessionTimer = waveManager.GetSessionTimer();
                if (sessionTimer >= 140f && sessionTimer <= 160f && spawnCount > 0)
                {
                    Debug.Log($"[Spawner] 스폰 완료 - 시간: {sessionTimer:F1}s, 스폰된 적: {spawnCount}개, 누적: {_accum:F2}");
                }
            }
            
            // cleanup dead (주기적으로만)
            if (Time.time - _lastCleanupTime >= CLEANUP_INTERVAL)
            {
                _lastCleanupTime = Time.time;
                CleanupDeadEnemies();
            }
        }

        private void SpawnOne()
        {
            var point = PickSpawnPoint();
            if (point == null) 
            {
                Debug.LogWarning("[Spawner] 스폰 포인트를 찾을 수 없습니다!");
                return;
            }
            
            var entry = PickEntry();
            if (entry?.prefab == null) 
            {
                Debug.LogWarning("[Spawner] 스폰 엔트리를 찾을 수 없습니다!");
                return;
            }
            
            // 위치 지터링으로 겹침/단조로움 완화
            Vector2 rnd = Random.insideUnitCircle * spawnJitterRadius;
            Vector3 pos = point.position + new Vector3(rnd.x, 0f, rnd.y);
            
            // Y값을 0으로 강제 설정
            pos.y = 0f;
            
            var go = Instantiate(entry.prefab, pos, point.rotation);
            
            if (go == null)
            {
                Debug.LogError("[Spawner] 적 생성에 실패했습니다!");
                return;
            }
            
            _alive.Add(go);
            
            // 140-160초 구간에서 스폰 상세 로그
            var waveManager = FindFirstObjectByType<WaveManager>();
            if (waveManager != null)
            {
                var sessionTimer = waveManager.GetSessionTimer();
                if (sessionTimer >= 140f && sessionTimer <= 160f)
                {
                    Debug.Log($"[Spawner] 적 스폰 성공 - 시간: {sessionTimer:F1}s, 적: {entry.prefab.name}, 위치: {pos}");
                }
            }
        }

        public void SetSpawnRate(float perSecond)
        {
            float oldRate = spawnPerSecond;
            spawnPerSecond = Mathf.Max(0f, perSecond);
            
            // 140-160초 구간에서 상세 로그
            var waveManager = FindFirstObjectByType<WaveManager>();
            if (waveManager != null)
            {
                var sessionTimer = waveManager.GetSessionTimer();
                if (sessionTimer >= 140f && sessionTimer <= 160f)
                {
                    Debug.Log($"[Spawner] 스폰률 변경 - 시간: {sessionTimer:F1}s, 이전: {oldRate:F2}, 새로운: {spawnPerSecond:F2}");
                }
            }
        }

        public float GetSpawnRate() => spawnPerSecond;
        
        private void CleanupDeadEnemies()
        {
            _deadIndices.Clear();
            
            // 죽은 적 인덱스 수집
            for (int i = 0; i < _alive.Count; i++)
            {
                if (_alive[i] == null)
                {
                    _deadIndices.Add(i);
                }
            }
            
            // 뒤에서부터 제거 (인덱스 변화 방지)
            for (int i = _deadIndices.Count - 1; i >= 0; i--)
            {
                _alive.RemoveAt(_deadIndices[i]);
            }
        }

        public void SetEntries(List<SpawnEntry> newEntries)
        {
            if (newEntries == null)
            {
                entries = new List<SpawnEntry>();
            }
            else
            {
                entries = newEntries;
            }
        }

        public void SetMaxAlive(int value)
        {
            maxAlive = Mathf.Max(0, value);
        }
        
        public void SetSafeRadius(float radius)
        {
            safeRadiusFromPlayer = Mathf.Max(5f, radius);
        }
        
        public float GetSafeRadius() => safeRadiusFromPlayer;

        public void SetEnemyWeights(float meleeWeight, float fastWeight, float rangedWeight, float bossWeight)
        {
            _meleeWeight = Mathf.Max(0f, meleeWeight);
            _fastWeight = Mathf.Max(0f, fastWeight);
            _rangedWeight = Mathf.Max(0f, rangedWeight);
            _bossWeight = Mathf.Max(0f, bossWeight);
            
            // entries의 가중치를 동적으로 업데이트
            UpdateEntryWeights();
        }

        		private void UpdateEntryWeights()
		{
			foreach (var entry in entries)
			{
				if (entry.prefab == null) continue;
				
				// 1. 컴포넌트 기반 판별 (가장 정확)
				var enemyType = DetermineEnemyTypeByComponent(entry.prefab);
				
				// 2. 이름 기반 판별 (백업)
				if (enemyType == EnemyType.Unknown)
				{
					enemyType = DetermineEnemyTypeByName(entry.prefab.name);
				}
				
				// 가중치 적용
				switch (enemyType)
				{
					case EnemyType.Boss:
						entry.weight = _bossWeight;
						break;
					case EnemyType.Ranged:
						entry.weight = _rangedWeight;
						break;
					case EnemyType.Fast:
						entry.weight = _fastWeight;
						break;
					case EnemyType.Melee:
					default:
						entry.weight = _meleeWeight;
						break;
				}
			}
		}
        
        private enum EnemyType
        {
            Unknown,
            Melee,
            Fast,
            Ranged,
            Boss
        }
        
        private EnemyType DetermineEnemyTypeByComponent(GameObject prefab)
        {
            // 컴포넌트 기반으로 적 타입 판별
            if (prefab.GetComponent<Project.Enemies.BossController>() != null)
                return EnemyType.Boss;
            if (prefab.GetComponent<Project.Enemies.RangedShooter>() != null)
                return EnemyType.Ranged;
            if (prefab.GetComponent<Project.Enemies.FastRunner>() != null)
                return EnemyType.Fast;
            if (prefab.GetComponent<Project.Enemies.EnemyBase>() != null)
                return EnemyType.Melee;
                
            return EnemyType.Unknown;
        }
        
        private EnemyType DetermineEnemyTypeByName(string prefabName)
        {
            string name = prefabName.ToLower();
            
            if (name.Contains("boss"))
                return EnemyType.Boss;
            if (name.Contains("ranged") || name.Contains("shooter") || name.Contains("rangedshooter"))
                return EnemyType.Ranged;
            if (name.Contains("fast") || name.Contains("runner") || name.Contains("fastrunner"))
                return EnemyType.Fast;
            if (name.Contains("enemy") || name.Contains("melee"))
                return EnemyType.Melee;
                
            return EnemyType.Unknown;
        }

        private Transform PickSpawnPoint()
        {
            // 안전거리 이상 후보 수집 (최적화된 버전)
            var candidates = new System.Collections.Generic.List<(Transform t, float d)>(spawnPoints.Count);
            var playerPos = _player.position;
            
            foreach (var t in spawnPoints)
            {
                if (t == null) continue;
                
                // 거리 계산 최적화 (Y축 무시)
                var spawnPos = t.position;
                float dx = spawnPos.x - playerPos.x;
                float dz = spawnPos.z - playerPos.z;
                float d = dx * dx + dz * dz; // 제곱 거리 (sqrt 생략)
                
                if (d < safeRadiusFromPlayer * safeRadiusFromPlayer) continue; // 제곱 비교
                candidates.Add((t, d));
            }
            
            if (candidates.Count == 0)
            {
                return spawnPoints[Random.Range(0, Mathf.Max(1, spawnPoints.Count))];
            }
            
            // 거리가 가까운 상위 K개 중 랜덤 선택(더 도전적인 스폰)
            candidates.Sort((a, b) => a.d.CompareTo(b.d));
            int k = Mathf.Min(3, candidates.Count);
            int idx = Random.Range(0, k);
            return candidates[idx].t;
        }

        private SpawnEntry PickEntry()
        {
            float total = 0f; 
            for (int i = 0; i < entries.Count; i++) 
            {
                total += Mathf.Max(0f, entries[i].weight);
            }
            
            // 140-160초 구간에서 가중치 로그
            var waveManager = FindFirstObjectByType<WaveManager>();
            if (waveManager != null)
            {
                var sessionTimer = waveManager.GetSessionTimer();
                if (sessionTimer >= 140f && sessionTimer <= 160f && Mathf.FloorToInt(sessionTimer) % 10 == 0)
                {
                    string weightInfo = "";
                    for (int i = 0; i < entries.Count; i++)
                    {
                        if (entries[i].prefab != null)
                        {
                            weightInfo += $"{entries[i].prefab.name}:{entries[i].weight:F2} ";
                        }
                    }
                    Debug.Log($"[Spawner] 엔트리 가중치 - 시간: {sessionTimer:F1}s, 총합: {total:F2}, {weightInfo}");
                }
            }
            
            if (total <= 0f)
            {
                Debug.LogWarning($"[Spawner] 모든 엔트리 가중치가 0입니다! 총합: {total}");
                return entries.Count > 0 ? entries[0] : null;
            }
            
            float r = Random.Range(0f, total);
            float run = 0f;
            for (int i = 0; i < entries.Count; i++)
            {
                run += Mathf.Max(0f, entries[i].weight);
                if (r <= run) return entries[i];
            }
            return entries[entries.Count - 1];
        }
    }
}


