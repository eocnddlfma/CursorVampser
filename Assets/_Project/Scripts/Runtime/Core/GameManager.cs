using UnityEngine;

namespace Project.Core
{
    public sealed class GameManager : MonoBehaviour, ITickable
    {
        [SerializeField] private WaveManager waveManager;
        private TickBus _tick;
        private GameOverManager _gameOverManager;

        private void Awake()
        {
            _tick = UnityEngine.Object.FindFirstObjectByType<TickBus>();
            _tick?.Register(this);
            _gameOverManager = FindFirstObjectByType<GameOverManager>();
        }

        private void OnDestroy()
        {
            _tick?.Unregister(this);
        }

        public void Tick(float dt)
        {
            // 게임오버 상태면 업데이트 중단
            if (_gameOverManager != null && _gameOverManager.IsGameOver)
                return;
                
            // WaveManager가 모든 게임 로직을 처리하므로 여기서는 추가 로직 불필요
        }
    }
}


