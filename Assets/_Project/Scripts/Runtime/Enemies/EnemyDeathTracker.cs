using UnityEngine;
using Project.Combat;

namespace Project.Enemies
{
    [RequireComponent(typeof(HealthComponent))]
    public sealed class EnemyDeathTracker : MonoBehaviour
    {
        private HealthComponent _health;
        private bool _hasTracked = false;
        
        private void Awake()
        {
            _health = GetComponent<HealthComponent>();
            _health.OnDied += OnEnemyDied;
        }
        
        private void OnDestroy()
        {
            if (_health != null)
                _health.OnDied -= OnEnemyDied;
        }
        
        private void OnEnemyDied()
        {
            if (_hasTracked) return;
            _hasTracked = true;
            
            // 게임오버 매니저에 적 사망 알림 (싱글톤 패턴 사용)
            var gameOverManager = Project.Core.GameOverManager.Instance;
            if (gameOverManager != null)
            {
                gameOverManager.AddEnemyKill();
                Debug.Log($"[EnemyDeathTracker] 적 처치 카운트 증가 - {gameObject.name}");
            }
            else
            {
                Debug.LogWarning("[EnemyDeathTracker] GameOverManager를 찾을 수 없습니다!");
            }
        }
    }
}
