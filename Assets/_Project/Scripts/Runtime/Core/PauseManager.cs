using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Project.Core
{
    public sealed class PauseManager : MonoBehaviour
    {
        private static PauseManager s_instance;
        
        [Header("Pause Settings")]
        [SerializeField] private KeyCode pauseKey = KeyCode.Escape;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private bool pauseOnGameOver = true;
        
        [Header("UI References")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button quitButton;
        
        private bool _isPaused = false;
        private bool _wasPausedBeforeGameOver = false;
        private bool _isInitialized = false;
        
        public bool IsPaused => _isPaused;
        
        public event System.Action OnPause;
        public event System.Action OnResume;
        
        public static PauseManager Instance => s_instance;
        
        private void Awake()
        {
            // 싱글톤 패턴 적용 (더 나은 인스턴스 유지)
            if (s_instance != null && s_instance != this)
            {
                // 기존 인스턴스가 더 나은지 확인 (인스펙터에서 연결된 것이 더 좋음)
                bool shouldKeepExisting = s_instance.pausePanel != null && this.pausePanel == null;
                
                if (shouldKeepExisting)
                {
                    Debug.LogWarning("Duplicate PauseManager found - destroying this instance (keeping existing with connected UI)");
                    DestroyImmediate(gameObject);
                    return;
                }
                else
                {
                    Debug.LogWarning("Duplicate PauseManager found - destroying existing instance (this one has better UI connection)");
                    DestroyImmediate(s_instance.gameObject);
                }
            }
            
            s_instance = this;
            
            // 루트 오브젝트가 아니면 루트로 이동
            if (transform.parent != null)
            {
                transform.SetParent(null);
            }
            DontDestroyOnLoad(gameObject); // 씬 전환 시에도 유지
            
            // Awake에서도 UI 연결 시도
            TryConnectUI();
            
            // 버튼 이벤트 연결
            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveAllListeners(); // 기존 리스너 제거
                resumeButton.onClick.AddListener(() => {
                    Debug.Log("=== ResumeButton clicked! ===");
                    ResumeGame();
                });
                Debug.Log("ResumeButton connected in Awake with lambda");
            }
            else
            {
                Debug.LogWarning("ResumeButton is null in Awake");
            }
            
            if (restartButton != null)
            {
                restartButton.onClick.AddListener(RestartGame);
                // Debug.Log("RestartButton connected in Awake");
            }
            else
            {
                // Debug.LogWarning("RestartButton is null in Awake");
            }
            
            if (quitButton != null)
            {
                quitButton.onClick.AddListener(QuitGame);
            }
            
            // UI 초기 상태 설정
            if (pausePanel != null)
                pausePanel.SetActive(false);
        }
        
        private void Start()
        {
            // UI 참조 재확인 (실행 순서 문제 해결)
            TryConnectUI();
            
            // UI 초기 상태 설정
            if (pausePanel != null)
                pausePanel.SetActive(false);
            
            // 버튼 상태 확인
            Debug.Log("=== Start() - Button Status Check ===");
            Debug.Log("resumeButton: " + (resumeButton != null ? "Found" : "NULL"));
            Debug.Log("pausePanel: " + (pausePanel != null ? "Found" : "NULL"));
            
            if (resumeButton != null)
            {
                Debug.Log("resumeButton.interactable: " + resumeButton.interactable);
                Debug.Log("resumeButton.gameObject.activeInHierarchy: " + resumeButton.gameObject.activeInHierarchy);
            }
            
            // 게임오버 매니저 이벤트 구독
            var gameOverManager = FindFirstObjectByType<GameOverManager>();
            if (gameOverManager != null)
            {
                gameOverManager.OnGameOver += OnGameOver;
                gameOverManager.OnRestart += OnGameRestart;
            }
            
            // 초기화 완료 표시
            _isInitialized = true;
        }
        
        private void TryConnectUI()
        {
            if (pausePanel != null) return;
            
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null)
            {
                var foundPanel = canvas.transform.Find("PausePanel");
                if (foundPanel != null)
                {
                    pausePanel = foundPanel.gameObject;
                }
            }
            
            // 버튼 참조 재확인
            if (resumeButton == null && pausePanel != null)
            {
                Debug.Log("=== TryConnectUI - Looking for ResumeButton ===");
                
                // 여러 가능한 경로 시도
                var possiblePaths = new string[] {
                    "ButtonPanel/ResumeButton",
                    "ResumeButton",
                    "Buttons/ResumeButton",
                    "ResumeBtn",
                    "ContinueButton",
                    "ContinueBtn"
                };
                
                foreach (var path in possiblePaths)
                {
                    var foundButton = pausePanel.transform.Find(path);
                    if (foundButton != null)
                    {
                        Debug.Log($"Found button at path: {path}");
                        resumeButton = foundButton.GetComponent<Button>();
                        if (resumeButton != null)
                        {
                            resumeButton.onClick.RemoveAllListeners(); // 기존 리스너 제거
                            resumeButton.onClick.AddListener(() => {
                                Debug.Log("=== ResumeButton clicked! (TryConnectUI) ===");
                                ResumeGame();
                            });
                            Debug.Log($"ResumeButton connected in TryConnectUI with lambda at path: {path}");
                            break;
                        }
                        else
                        {
                            Debug.LogWarning($"Button found at {path} but no Button component!");
                        }
                    }
                    else
                    {
                        Debug.Log($"Button not found at path: {path}");
                    }
                }
                
                // 모든 자식 오브젝트에서 Button 컴포넌트 찾기
                if (resumeButton == null)
                {
                    Debug.Log("=== Searching all children for Button components ===");
                    var allButtons = pausePanel.GetComponentsInChildren<Button>(true);
                    Debug.Log($"Found {allButtons.Length} buttons in pausePanel");
                    
                    foreach (var button in allButtons)
                    {
                        Debug.Log($"Button found: {button.name} at path: {GetGameObjectPath(button.gameObject)}");
                        if (button.name.ToLower().Contains("resume") || 
                            button.name.ToLower().Contains("continue") ||
                            button.name.ToLower().Contains("계속"))
                        {
                            resumeButton = button;
                            resumeButton.onClick.RemoveAllListeners();
                            resumeButton.onClick.AddListener(() => {
                                Debug.Log("=== ResumeButton clicked! (Found by name search) ===");
                                ResumeGame();
                            });
                            Debug.Log($"ResumeButton connected by name search: {button.name}");
                            break;
                        }
                    }
                }
            }
            
            if (restartButton == null && pausePanel != null)
            {
                var foundButton = pausePanel.transform.Find("ButtonPanel/RestartButton");
                if (foundButton != null)
                {
                    restartButton = foundButton.GetComponent<Button>();
                    if (restartButton != null)
                    {
                        restartButton.onClick.AddListener(RestartGame);
                    }
                }
            }
            
            if (quitButton == null && pausePanel != null)
            {
                var foundButton = pausePanel.transform.Find("ButtonPanel/QuitButton");
                if (foundButton != null)
                {
                    quitButton = foundButton.GetComponent<Button>();
                    if (quitButton != null)
                    {
                        quitButton.onClick.AddListener(QuitGame);
                    }
                }
            }
        }
        
        private void Update()
        {
            // pausePanel이 연결되지 않았으면 ESC 입력 무시
            if (pausePanel == null)
            {
                // 초기화가 완료되지 않았으면 로그 출력 안함
                if (_isInitialized)
                {
                    Debug.LogWarning("PausePanel not connected yet - ignoring ESC input");
                }
                return;
            }
            
            // 게임오버 상태가 아닐 때만 일시정지 가능
            var gameOverManager = FindFirstObjectByType<GameOverManager>();
            if (gameOverManager != null && gameOverManager.IsGameOver)
                return;
            
            if (Input.GetKeyDown(pauseKey))
            {
                Debug.Log("ESC key pressed - TogglePause called");
                TogglePause();
            }
            
            // 일시정지 상태일 때 버튼 상태 확인 (10초마다)
            if (_isPaused && Time.frameCount % 600 == 0) // 60fps 기준 10초
            {
                Debug.Log("=== Paused State Button Check ===");
                Debug.Log("resumeButton: " + (resumeButton != null ? "Found" : "NULL"));
                if (resumeButton != null)
                {
                    Debug.Log("resumeButton.interactable: " + resumeButton.interactable);
                    Debug.Log("resumeButton.gameObject.activeInHierarchy: " + resumeButton.gameObject.activeInHierarchy);
                    Debug.Log("resumeButton.onClick.GetPersistentEventCount(): " + resumeButton.onClick.GetPersistentEventCount());
                }
            }
        }
        
        private void OnDestroy()
        {
            // 이벤트 구독 해제
            var gameOverManager = FindFirstObjectByType<GameOverManager>();
            if (gameOverManager != null)
            {
                gameOverManager.OnGameOver -= OnGameOver;
                gameOverManager.OnRestart -= OnGameRestart;
            }
        }
        
        public void TogglePause()
        {
            Debug.Log("=== TogglePause called ===");
            Debug.Log("Current isPaused: " + _isPaused);
            
            if (_isPaused)
            {
                Debug.Log("Currently paused - calling ResumeGame");
                ResumeGame();
            }
            else
            {
                Debug.Log("Currently not paused - calling PauseGame");
                PauseGame();
            }
        }
        
        public void PauseGame()
        {
            Debug.Log("PauseGame called - isPaused: " + _isPaused);
            
            if (_isPaused) 
            {
                Debug.Log("Already paused - ignoring call");
                return;
            }
            
            _isPaused = true;
            Time.timeScale = 0f;
            
            // UI 표시
            if (pausePanel != null)
            {
                pausePanel.SetActive(true);
                Debug.Log("PausePanel activated");
            }
            else
            {
                Debug.LogWarning("PausePanel is null! UI reference not connected.");
            }
            
            // 이벤트 발행
            OnPause?.Invoke();
        }
        
        // 시간만 멈추고 UI는 표시하지 않는 메서드 (레벨업 UI용)
        public void PauseTimeOnly()
        {
            if (_isPaused) return;
            
            _isPaused = true;
            Time.timeScale = 0f;
            
            // UI는 표시하지 않음 (레벨업 UI가 표시되므로)
            
            // 이벤트 발행
            OnPause?.Invoke();
        }
        
        public void ResumeGame()
        {
            Debug.Log("=== ResumeGame called ===");
            Debug.Log("Current isPaused: " + _isPaused);
            Debug.Log("Current Time.timeScale: " + Time.timeScale);
            Debug.Log("PausePanel active: " + (pausePanel != null ? pausePanel.activeInHierarchy.ToString() : "null"));
            
            if (!_isPaused) 
            {
                Debug.Log("Already resumed - ignoring call");
                return;
            }
            
            _isPaused = false;
            Time.timeScale = 1f;
            
            Debug.Log("After setting - isPaused: " + _isPaused + ", Time.timeScale: " + Time.timeScale);
            
            // UI 숨김
            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
                Debug.Log("PausePanel deactivated successfully");
            }
            else
            {
                Debug.LogWarning("PausePanel is null in ResumeGame!");
            }
            
            // 이벤트 발행
            OnResume?.Invoke();
            Debug.Log("=== ResumeGame completed ===");
        }
        
        private void OnGameOver()
        {
            if (pauseOnGameOver)
            {
                _wasPausedBeforeGameOver = _isPaused;
                if (!_isPaused)
                {
                    PauseGame();
                }
            }
        }
        
        private void OnGameRestart()
        {
            // 재시작 시 일시정지 해제
            _isPaused = false;
            Time.timeScale = 1f;
            
            if (pausePanel != null)
                pausePanel.SetActive(false);
        }
        
        private void RestartGame()
        {
            Debug.Log("PauseManager: RestartGame called");
            ResumeGame();
            
            // GameOverManager를 통한 재시작 (상태 초기화 보장)
            var gameOverManager = FindFirstObjectByType<GameOverManager>();
            if (gameOverManager != null)
            {
                Debug.Log("PauseManager: Using GameOverManager for restart");
                gameOverManager.RestartGame();
            }
            else
            {
                // GameOverManager가 없으면 직접 재시작
                Debug.Log("PauseManager: GameOverManager not found - direct restart");
                
                // DontDestroyOnLoad 오브젝트들 정리
                CleanupDontDestroyOnLoadObjects();
                
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }
        
        private void CleanupDontDestroyOnLoadObjects()
        {
            Debug.Log("PauseManager: DontDestroyOnLoad 오브젝트들 정리 시작");
            
            // DontDestroyOnLoad 씬의 모든 오브젝트 찾기
            var dontDestroyOnLoadScene = UnityEngine.SceneManagement.SceneManager.GetSceneByName("DontDestroyOnLoad");
            if (dontDestroyOnLoadScene.isLoaded)
            {
                var rootObjects = dontDestroyOnLoadScene.GetRootGameObjects();
                foreach (var rootObject in rootObjects)
                {
                    if (rootObject != null)
                    {
                        Debug.Log($"PauseManager: DontDestroyOnLoad 오브젝트 정리 - {rootObject.name}");
                        DestroyImmediate(rootObject);
                    }
                }
            }
            
            // 현재 씬의 DontDestroyOnLoad 오브젝트들도 정리
            var allObjects = FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            foreach (var obj in allObjects)
            {
                if (obj != null && obj.scene.name == "DontDestroyOnLoad")
                {
                    Debug.Log($"PauseManager: DontDestroyOnLoad 오브젝트 정리 - {obj.name}");
                    DestroyImmediate(obj);
                }
            }
            
            Debug.Log("PauseManager: DontDestroyOnLoad 오브젝트들 정리 완료");
        }
        
        private void QuitGame()
        {
            ResumeGame();
            
            // 게임오버 매니저를 통한 게임 종료
            var gameOverManager = FindFirstObjectByType<GameOverManager>();
            if (gameOverManager != null)
            {
                gameOverManager.QuitGame();
            }
        }
        
        // 테스트용 메서드 - 버튼 클릭 확인
        public void TestResumeButton()
        {
            Debug.Log("=== TestResumeButton called ===");
            ResumeGame();
        }
        
        // GameObject의 전체 경로를 반환하는 헬퍼 메서드
        private string GetGameObjectPath(GameObject obj)
        {
            string path = obj.name;
            Transform parent = obj.transform.parent;
            
            while (parent != null)
            {
                path = parent.name + "/" + path;
                parent = parent.parent;
            }
            
            return path;
        }
        

    }
}
