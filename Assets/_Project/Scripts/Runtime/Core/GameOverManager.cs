using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Project.Combat;
using Project.Progression;

namespace Project.Core
{
    public sealed class GameOverManager : MonoBehaviour
    {
        // 싱글톤 패턴으로 중복 인스턴스 방지
        private static GameOverManager _instance;
        public static GameOverManager Instance => _instance;
        [Header("Game Over Settings")]
        [SerializeField] private GameObject gameOverPanel;
        // [SerializeField] private float gameOverDelay = 1f; // 사용되지 않는 필드 제거
        [SerializeField] private bool autoRestart = false;
        [SerializeField] private float autoRestartDelay = 5f;
        
        [Header("UI References")]
        [SerializeField] private UnityEngine.UI.Button restartButton;
        [SerializeField] private TMPro.TextMeshProUGUI survivalTimeText;
        [SerializeField] private TMPro.TextMeshProUGUI levelReachedText;
        [SerializeField] private TMPro.TextMeshProUGUI enemiesKilledText;
        [SerializeField] private TMPro.TextMeshProUGUI resultText; // 승리/패배 텍스트
        
        private bool _isGameOver = false;
        private bool _isVictory = false;
        private float _gameStartTime;
        private int _enemiesKilled = 0;
        private int _levelReached = 1;
        
        public bool IsGameOver => _isGameOver;
        
        public event System.Action OnGameOver;
        public event System.Action OnRestart;
        
        private void Awake()
        {
            // 싱글톤 패턴 구현
            if (_instance == null)
            {
                _instance = this;
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
                return;
            }
            
            _gameStartTime = Time.time;
            
            // 플레이어 사망 이벤트 구독
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                var health = player.GetComponent<HealthComponent>();
                if (health != null)
                {
                    health.OnDied += OnPlayerDied;
                }
            }
            
            // gameOverPanel 자동 찾기
            if (gameOverPanel == null)
            {
                gameOverPanel = GameObject.Find("GameOverPanel");
                if (gameOverPanel == null)
                {
                    var canvas = FindFirstObjectByType<UnityEngine.Canvas>();
                    if (canvas != null)
                    {
                        var panel = canvas.transform.Find("GameOverPanel");
                        if (panel != null)
                        {
                            gameOverPanel = panel.gameObject;
                        }
                    }
                }
            }
            
            // 버튼 이벤트 연결
            if (restartButton != null)
                restartButton.onClick.AddListener(RestartGame);
            
            // UI 초기 상태 설정
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }
        }
        
        private void Start()
        {
            // 레벨업 이벤트 구독
            LevelUpSystem.OnLeveledUp += OnLevelUp;
        }
        
        private void OnDestroy()
        {
            // 이벤트 구독 해제
            LevelUpSystem.OnLeveledUp -= OnLevelUp;
        }
        
        private void OnPlayerDied()
        {
            if (_isGameOver) return;
            
            _isGameOver = true;
            _isVictory = false; // 패배
            _levelReached = LevelUpSystem.GetLevel();
            
            // 게임 일시정지
            Time.timeScale = 0f;
            
            // 게임오버 이벤트 발행
            OnGameOver?.Invoke();
            
            // UI 표시
            ShowGameOverUI();
            
            // 자동 재시작 설정
            if (autoRestart)
            {
                Invoke(nameof(RestartGame), autoRestartDelay);
            }
        }
        
        private void OnLevelUp(int newLevel)
        {
            _levelReached = newLevel;
        }
        
        public void AddEnemyKill()
        {
            _enemiesKilled++;
            Debug.Log($"[GameOverManager] 적 처치 카운트 증가: {_enemiesKilled}");
        }
        
        public int EnemiesKilled => _enemiesKilled;
        
        public void OnBossDefeated()
        {
            if (_isGameOver) return;
            
            _isGameOver = true;
            _isVictory = true;
            _levelReached = LevelUpSystem.GetLevel();
            
            OnGameOver?.Invoke();
            ShowGameOverUI();
            StartCoroutine(DelayedPause());
            
            if (autoRestart)
            {
                Invoke(nameof(RestartGame), autoRestartDelay);
            }
        }
        
        private System.Collections.IEnumerator DelayedPause()
        {
            // 1초 대기 후 게임 일시정지
            yield return new WaitForSeconds(1f);
            Time.timeScale = 0f;
        }
        
        private void ShowGameOverUI()
        {
            UpdateStatsUI();
            
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);
                return;
            }
            
            gameOverPanel = GameObject.Find("GameOverPanel");
            if (gameOverPanel == null)
            {
                var canvas = FindFirstObjectByType<UnityEngine.Canvas>();
                if (canvas != null)
                {
                    var panel = canvas.transform.Find("GameOverPanel");
                    if (panel != null)
                    {
                        gameOverPanel = panel.gameObject;
                    }
                }
            }
            
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);
            }
        }
        
        private void UpdateStatsUI()
        {
            float survivalTime = Time.time - _gameStartTime;
            int minutes = Mathf.FloorToInt(survivalTime / 60f);
            int seconds = Mathf.FloorToInt(survivalTime % 60f);
            
            Debug.Log($"[GameOverManager] UpdateStatsUI - 생존시간: {survivalTime:F1}s, 레벨: {_levelReached}, 처치수: {_enemiesKilled}");
            
            if (resultText != null)
            {
                if (_isVictory)
                {
                    resultText.text = "승리!";
                    resultText.color = Color.green;
                }
                else
                {
                    resultText.text = "패배...";
                    resultText.color = Color.red;
                }
            }
            else
            {
                Debug.LogWarning("[GameOverManager] resultText가 null입니다!");
            }
            
            if (survivalTimeText != null)
            {
                survivalTimeText.text = $"생존 시간: {minutes:00}:{seconds:00}";
            }
            else
            {
                Debug.LogWarning("[GameOverManager] survivalTimeText가 null입니다!");
            }
            
            if (levelReachedText != null)
            {
                levelReachedText.text = $"도달 레벨: {_levelReached}";
            }
            else
            {
                Debug.LogWarning("[GameOverManager] levelReachedText가 null입니다!");
            }
            
            if (enemiesKilledText != null)
            {
                enemiesKilledText.text = $"처치한 적: {_enemiesKilled}";
                Debug.Log($"[GameOverManager] 처치한 적 텍스트 설정: {_enemiesKilled}");
            }
            else
            {
                Debug.LogWarning("[GameOverManager] enemiesKilledText가 null입니다!");
            }
        }
        
        public void RestartGame()
        {
            OnRestart?.Invoke();
            Time.timeScale = 1f;
            CleanupDontDestroyOnLoadObjects();
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
        
        private void CleanupDontDestroyOnLoadObjects()
        {
            var dontDestroyOnLoadScene = UnityEngine.SceneManagement.SceneManager.GetSceneByName("DontDestroyOnLoad");
            if (dontDestroyOnLoadScene.isLoaded)
            {
                var rootObjects = dontDestroyOnLoadScene.GetRootGameObjects();
                foreach (var rootObject in rootObjects)
                {
                    if (rootObject != null)
                    {
                        DestroyImmediate(rootObject);
                    }
                }
            }
            
            var allObjects = FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            foreach (var obj in allObjects)
            {
                if (obj != null && obj.scene.name == "DontDestroyOnLoad")
                {
                    DestroyImmediate(obj);
                }
            }
        }
        

        
        public void QuitGame()
        {
            #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
            #else
                Application.Quit();
            #endif
        }
    }
}
