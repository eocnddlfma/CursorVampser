using UnityEngine;
using System.Collections.Generic;
using System.Text;

namespace Project.Core
{
	/// <summary>
	/// 게임 성능을 모니터링하고 병목 지점을 찾는 시스템
	/// </summary>
	public sealed class PerformanceMonitor : MonoBehaviour
	{
		private static PerformanceMonitor _instance;
		public static PerformanceMonitor Instance
		{
			get
			{
				if (_instance == null)
				{
					_instance = FindFirstObjectByType<PerformanceMonitor>();
					if (_instance == null)
					{
						var go = new GameObject("PerformanceMonitor");
						_instance = go.AddComponent<PerformanceMonitor>();
						DontDestroyOnLoad(go);
					}
				}
				return _instance;
			}
		}

		[Header("Performance Settings")]
		[SerializeField] private bool enableMonitoring = true;
		[SerializeField] private float updateInterval = 1f; // 1초마다 업데이트
		[SerializeField] private int maxFrameTimeHistory = 60; // 60프레임 기록
		
		[Header("Thresholds")]
		[SerializeField] private float fpsWarningThreshold = 30f;
		[SerializeField] private float fpsCriticalThreshold = 20f;
		[SerializeField] private float memoryWarningThreshold = 0.8f; // 80% 메모리 사용
		
		// 성능 데이터
		private float _deltaTime;
		private float _fps;
		private float _avgFps;
		private float _minFps = float.MaxValue;
		private float _maxFps;
		private float _frameTime;
		private float _avgFrameTime;
		
		// 메모리 데이터
		private long _totalMemory;
		private long _usedMemory;
		private float _memoryUsagePercent;
		
		// 히스토리
		private Queue<float> _frameTimeHistory = new Queue<float>();
		private Queue<float> _fpsHistory = new Queue<float>();
		
		// 타이머
		private float _updateTimer;
		private float _frameCount;
		private float _timeAccumulator;
		
		// 경고 플래그
		private bool _fpsWarningShown;
		private bool _memoryWarningShown;
		
		// 오브젝트 카운트
		private int _activeEnemies;
		private int _activeProjectiles;
		private int _activeVFX;
		
		private void Awake()
		{
			if (_instance == null)
			{
				_instance = this;
				DontDestroyOnLoad(gameObject);
			}
			else if (_instance != this)
			{
				Destroy(gameObject);
			}
		}
		
		private void Update()
		{
			if (!enableMonitoring) return;
			
			// 프레임 데이터 수집
			_deltaTime = Time.unscaledDeltaTime;
			_frameTime = _deltaTime * 1000f; // ms로 변환
			_fps = 1f / _deltaTime;
			
			// 누적 데이터
			_frameCount++;
			_timeAccumulator += _deltaTime;
			
			// 히스토리 업데이트
			_frameTimeHistory.Enqueue(_frameTime);
			_fpsHistory.Enqueue(_fps);
			
			if (_frameTimeHistory.Count > maxFrameTimeHistory)
			{
				_frameTimeHistory.Dequeue();
				_fpsHistory.Dequeue();
			}
			
			// 평균 계산
			CalculateAverages();
			
			// 주기적 업데이트
			_updateTimer += _deltaTime;
			if (_updateTimer >= updateInterval)
			{
				_updateTimer = 0f;
				UpdateMemoryInfo();
				UpdateObjectCounts();
				CheckPerformanceWarnings();
			}
		}
		
		private void CalculateAverages()
		{
			float totalFrameTime = 0f;
			float totalFps = 0f;
			int count = _frameTimeHistory.Count;
			
			foreach (float frameTime in _frameTimeHistory)
			{
				totalFrameTime += frameTime;
			}
			
			foreach (float fps in _fpsHistory)
			{
				totalFps += fps;
			}
			
			_avgFrameTime = count > 0 ? totalFrameTime / count : 0f;
			_avgFps = count > 0 ? totalFps / count : 0f;
			
			// 최소/최대 FPS 업데이트
			if (_fps < _minFps) _minFps = _fps;
			if (_fps > _maxFps) _maxFps = _fps;
		}
		
		private void UpdateMemoryInfo()
		{
			_totalMemory = System.GC.GetTotalMemory(false);
			_usedMemory = System.GC.GetTotalMemory(true);
			_memoryUsagePercent = (float)_usedMemory / (float)_totalMemory;
		}
		
		private void UpdateObjectCounts()
		{
			// 활성 오브젝트 카운트
			_activeEnemies = GameObject.FindGameObjectsWithTag("Enemy").Length;
			_activeProjectiles = GameObject.FindGameObjectsWithTag("Projectile").Length;
			_activeVFX = GameObject.FindGameObjectsWithTag("VFX").Length;
		}
		
		private void CheckPerformanceWarnings()
		{
			// FPS 경고
			if (_avgFps < fpsCriticalThreshold && !_fpsWarningShown)
			{
				Debug.LogError($"🚨 CRITICAL FPS DROP: {_avgFps:F1} FPS (Avg: {_avgFps:F1}, Min: {_minFps:F1})");
				_fpsWarningShown = true;
			}
			else if (_avgFps < fpsWarningThreshold && !_fpsWarningShown)
			{
				Debug.LogWarning($"⚠️ FPS WARNING: {_avgFps:F1} FPS (Avg: {_avgFps:F1}, Min: {_minFps:F1})");
				_fpsWarningShown = true;
			}
			else if (_avgFps >= fpsWarningThreshold)
			{
				_fpsWarningShown = false;
			}
			
			// 메모리 경고
			if (_memoryUsagePercent > memoryWarningThreshold && !_memoryWarningShown)
			{
				Debug.LogWarning($"⚠️ MEMORY WARNING: {_memoryUsagePercent:P1} usage ({_usedMemory / 1024 / 1024}MB)");
				_memoryWarningShown = true;
			}
			else if (_memoryUsagePercent <= memoryWarningThreshold)
			{
				_memoryWarningShown = false;
			}
			
			// 오브젝트 수 경고
			if (_activeEnemies > GameConstants.MAX_ENEMIES_ON_SCREEN)
			{
				Debug.LogWarning($"⚠️ TOO MANY ENEMIES: {_activeEnemies} (Max: {GameConstants.MAX_ENEMIES_ON_SCREEN})");
			}
			
			if (_activeProjectiles > GameConstants.MAX_PROJECTILES_ON_SCREEN)
			{
				Debug.LogWarning($"⚠️ TOO MANY PROJECTILES: {_activeProjectiles} (Max: {GameConstants.MAX_PROJECTILES_ON_SCREEN})");
			}
		}
		
		// 성능 리포트 생성
		public string GetPerformanceReport()
		{
			var sb = new StringBuilder();
			
			sb.AppendLine("=== PERFORMANCE REPORT ===");
			sb.AppendLine($"FPS: {_fps:F1} (Avg: {_avgFps:F1}, Min: {_minFps:F1}, Max: {_maxFps:F1})");
			sb.AppendLine($"Frame Time: {_frameTime:F2}ms (Avg: {_avgFrameTime:F2}ms)");
			sb.AppendLine($"Memory: {_memoryUsagePercent:P1} ({_usedMemory / 1024 / 1024}MB / {_totalMemory / 1024 / 1024}MB)");
			sb.AppendLine($"Active Objects: Enemies={_activeEnemies}, Projectiles={_activeProjectiles}, VFX={_activeVFX}");
			sb.AppendLine($"Pool Status: Boomerang={PoolManager.Instance.GetActiveCount("Boomerang")}");
			
			return sb.ToString();
		}
		
		// 성능 최적화 제안
		public string GetOptimizationSuggestions()
		{
			var sb = new StringBuilder();
			sb.AppendLine("=== OPTIMIZATION SUGGESTIONS ===");
			
			if (_avgFps < fpsWarningThreshold)
			{
				sb.AppendLine("• FPS가 낮습니다. 다음을 확인하세요:");
				sb.AppendLine("  - 오브젝트 풀링 사용");
				sb.AppendLine("  - 불필요한 Update() 호출 제거");
				sb.AppendLine("  - VFX 수 줄이기");
			}
			
			if (_memoryUsagePercent > memoryWarningThreshold)
			{
				sb.AppendLine("• 메모리 사용량이 높습니다:");
				sb.AppendLine("  - 오브젝트 풀링 확대");
				sb.AppendLine("  - 텍스처 압축 확인");
				sb.AppendLine("  - 메모리 누수 확인");
			}
			
			if (_activeEnemies > GameConstants.MAX_ENEMIES_ON_SCREEN)
			{
				sb.AppendLine("• 적이 너무 많습니다:");
				sb.AppendLine("  - 스폰률 조정");
				sb.AppendLine("  - 적 제거 로직 개선");
			}
			
			return sb.ToString();
		}
		
		// 성능 모니터링 토글
		public void ToggleMonitoring()
		{
			enableMonitoring = !enableMonitoring;
			Debug.Log($"Performance monitoring: {(enableMonitoring ? "ENABLED" : "DISABLED")}");
		}
		
		// 메모리 정리
		public void ForceGarbageCollection()
		{
			System.GC.Collect();
			System.GC.WaitForPendingFinalizers();
			System.GC.Collect();
			Debug.Log("Garbage collection forced");
		}
		
		// OnGUI에서 성능 정보 표시 (디버그용)
		private void OnGUI()
		{
			if (!enableMonitoring) return;
			
			GUILayout.BeginArea(new Rect(10, 10, 300, 200));
			GUILayout.Label($"FPS: {_fps:F1} (Avg: {_avgFps:F1})");
			GUILayout.Label($"Frame Time: {_frameTime:F2}ms");
			GUILayout.Label($"Memory: {_memoryUsagePercent:P1}");
			GUILayout.Label($"Enemies: {_activeEnemies}");
			GUILayout.Label($"Projectiles: {_activeProjectiles}");
			GUILayout.EndArea();
		}
	}
}
