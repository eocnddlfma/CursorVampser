using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using Project.Core;

namespace Project.Editor
{
    public static class GameOverUISetupUtility
    {
        [MenuItem("Tools/Setup Game Over UI")]
        public static void SetupGameOverUI()
        {
            // Canvas 찾기 또는 생성
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                var canvasGO = new GameObject("Canvas");
                canvas = canvasGO.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvasGO.AddComponent<CanvasScaler>();
                canvasGO.AddComponent<GraphicRaycaster>();
            }

            // 게임오버 패널 생성
            var gameOverPanel = CreateGameOverPanel(canvas.transform);
            
            // 일시정지 패널 생성
            var pausePanel = CreatePausePanel(canvas.transform);
            
            // GameOverManager 컴포넌트 추가
            var gameOverManager = Object.FindFirstObjectByType<GameOverManager>();
            if (gameOverManager == null)
            {
                var managerGO = new GameObject("GameOverManager");
                gameOverManager = managerGO.AddComponent<GameOverManager>();
            }
            
            // PauseManager 컴포넌트 추가
            var pauseManager = Object.FindFirstObjectByType<PauseManager>();
            if (pauseManager == null)
            {
                var managerGO = new GameObject("PauseManager");
                pauseManager = managerGO.AddComponent<PauseManager>();
            }
            
                         // 매니저에 UI 참조 연결
             var gameOverManagerSO = new SerializedObject(gameOverManager);
             gameOverManagerSO.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
             gameOverManagerSO.FindProperty("restartButton").objectReferenceValue = gameOverPanel.transform.Find("RestartButton").GetComponent<Button>();
             gameOverManagerSO.FindProperty("survivalTimeText").objectReferenceValue = gameOverPanel.transform.Find("StatsPanel/SurvivalTimeText").GetComponent<TextMeshProUGUI>();
             gameOverManagerSO.FindProperty("levelReachedText").objectReferenceValue = gameOverPanel.transform.Find("StatsPanel/LevelReachedText").GetComponent<TextMeshProUGUI>();
             gameOverManagerSO.FindProperty("enemiesKilledText").objectReferenceValue = gameOverPanel.transform.Find("StatsPanel/EnemiesKilledText").GetComponent<TextMeshProUGUI>();
             gameOverManagerSO.ApplyModifiedProperties();
            
                         var pauseManagerSO = new SerializedObject(pauseManager);
             pauseManagerSO.FindProperty("pausePanel").objectReferenceValue = pausePanel;
             pauseManagerSO.FindProperty("resumeButton").objectReferenceValue = pausePanel.transform.Find("ResumeButton").GetComponent<Button>();
             pauseManagerSO.FindProperty("restartButton").objectReferenceValue = pausePanel.transform.Find("RestartButton").GetComponent<Button>();
             pauseManagerSO.FindProperty("quitButton").objectReferenceValue = pausePanel.transform.Find("QuitButton").GetComponent<Button>();
             pauseManagerSO.ApplyModifiedProperties();
            
            Debug.Log("Game Over UI setup completed!");
        }
        
        private static GameObject CreateGameOverPanel(Transform parent)
        {
            // 게임오버 패널
            var panel = new GameObject("GameOverPanel");
            panel.transform.SetParent(parent, false);
            
            var panelImage = panel.AddComponent<Image>();
            panelImage.color = new Color(0, 0, 0, 0.8f);
            
            var rectTransform = panel.GetComponent<RectTransform>();
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            
            // 제목
            var titleGO = new GameObject("Title");
            titleGO.transform.SetParent(panel.transform, false);
            var titleText = titleGO.AddComponent<TextMeshProUGUI>();
            titleText.text = "GAME OVER";
            titleText.fontSize = 48;
            titleText.color = Color.red;
            titleText.alignment = TextAlignmentOptions.Center;
            
            var titleRect = titleGO.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.1f, 0.7f);
            titleRect.anchorMax = new Vector2(0.9f, 0.9f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;
            
                         // 통계 패널
             var statsPanel = new GameObject("StatsPanel");
             statsPanel.transform.SetParent(panel.transform, false);
             statsPanel.AddComponent<RectTransform>();
             var statsRect = statsPanel.GetComponent<RectTransform>();
             statsRect.anchorMin = new Vector2(0.1f, 0.4f);
             statsRect.anchorMax = new Vector2(0.9f, 0.65f);
             statsRect.offsetMin = Vector2.zero;
             statsRect.offsetMax = Vector2.zero;
            
                         // 생존 시간
             var survivalTimeGO = new GameObject("SurvivalTimeText");
             survivalTimeGO.transform.SetParent(statsPanel.transform, false);
             survivalTimeGO.AddComponent<RectTransform>();
             var survivalTimeText = survivalTimeGO.AddComponent<TextMeshProUGUI>();
             survivalTimeText.text = "생존 시간: 00:00";
             survivalTimeText.fontSize = 24;
             survivalTimeText.color = Color.white;
             survivalTimeText.alignment = TextAlignmentOptions.Center;
             
             var survivalRect = survivalTimeGO.GetComponent<RectTransform>();
             survivalRect.anchorMin = new Vector2(0, 0.6f);
             survivalRect.anchorMax = new Vector2(1, 1);
             survivalRect.offsetMin = Vector2.zero;
             survivalRect.offsetMax = Vector2.zero;
            
                         // 도달 레벨
             var levelReachedGO = new GameObject("LevelReachedText");
             levelReachedGO.transform.SetParent(statsPanel.transform, false);
             levelReachedGO.AddComponent<RectTransform>();
             var levelReachedText = levelReachedGO.AddComponent<TextMeshProUGUI>();
             levelReachedText.text = "도달 레벨: 1";
             levelReachedText.fontSize = 24;
             levelReachedText.color = Color.white;
             levelReachedText.alignment = TextAlignmentOptions.Center;
             
             var levelRect = levelReachedGO.GetComponent<RectTransform>();
             levelRect.anchorMin = new Vector2(0, 0.3f);
             levelRect.anchorMax = new Vector2(1, 0.7f);
             levelRect.offsetMin = Vector2.zero;
             levelRect.offsetMax = Vector2.zero;
            
                         // 처치한 적
             var enemiesKilledGO = new GameObject("EnemiesKilledText");
             enemiesKilledGO.transform.SetParent(statsPanel.transform, false);
             enemiesKilledGO.AddComponent<RectTransform>();
             var enemiesKilledText = enemiesKilledGO.AddComponent<TextMeshProUGUI>();
             enemiesKilledText.text = "처치한 적: 0";
             enemiesKilledText.fontSize = 24;
             enemiesKilledText.color = Color.white;
             enemiesKilledText.alignment = TextAlignmentOptions.Center;
             
             var enemiesRect = enemiesKilledGO.GetComponent<RectTransform>();
             enemiesRect.anchorMin = new Vector2(0, 0);
             enemiesRect.anchorMax = new Vector2(1, 0.4f);
             enemiesRect.offsetMin = Vector2.zero;
             enemiesRect.offsetMax = Vector2.zero;
            
                         // 버튼 패널
             var buttonPanel = new GameObject("ButtonPanel");
             buttonPanel.transform.SetParent(panel.transform, false);
             buttonPanel.AddComponent<RectTransform>();
             var buttonRect = buttonPanel.GetComponent<RectTransform>();
             buttonRect.anchorMin = new Vector2(0.1f, 0.1f);
             buttonRect.anchorMax = new Vector2(0.9f, 0.35f);
             buttonRect.offsetMin = Vector2.zero;
             buttonRect.offsetMax = Vector2.zero;
            
                         // 재시작 버튼 (전체 너비)
             var restartButton = CreateButton(buttonPanel.transform, "RestartButton", "재시작", new Vector2(0, 0.5f), new Vector2(1, 1));
            
            return panel;
        }
        
        private static GameObject CreatePausePanel(Transform parent)
        {
            // 일시정지 패널
            var panel = new GameObject("PausePanel");
            panel.transform.SetParent(parent, false);
            
            var panelImage = panel.AddComponent<Image>();
            panelImage.color = new Color(0, 0, 0, 0.7f);
            
            var rectTransform = panel.GetComponent<RectTransform>();
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            
            // 제목
            var titleGO = new GameObject("Title");
            titleGO.transform.SetParent(panel.transform, false);
            var titleText = titleGO.AddComponent<TextMeshProUGUI>();
            titleText.text = "일시정지";
            titleText.fontSize = 36;
            titleText.color = Color.white;
            titleText.alignment = TextAlignmentOptions.Center;
            
            var titleRect = titleGO.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.1f, 0.7f);
            titleRect.anchorMax = new Vector2(0.9f, 0.9f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;
            
                         // 버튼 패널
             var buttonPanel = new GameObject("ButtonPanel");
             buttonPanel.transform.SetParent(panel.transform, false);
             buttonPanel.AddComponent<RectTransform>();
             var buttonRect = buttonPanel.GetComponent<RectTransform>();
             buttonRect.anchorMin = new Vector2(0.1f, 0.2f);
             buttonRect.anchorMax = new Vector2(0.9f, 0.65f);
             buttonRect.offsetMin = Vector2.zero;
             buttonRect.offsetMax = Vector2.zero;
            
                         // 계속하기 버튼
             var resumeButton = CreateButton(buttonPanel.transform, "ResumeButton", "계속하기", new Vector2(0, 0.75f), new Vector2(1, 1));
             
             // 재시작 버튼
             var restartButton = CreateButton(buttonPanel.transform, "RestartButton", "재시작", new Vector2(0, 0.5f), new Vector2(1, 0.75f));
             
             // 종료 버튼
             var quitButton = CreateButton(buttonPanel.transform, "QuitButton", "게임 종료", new Vector2(0, 0.25f), new Vector2(1, 0.5f));
            
            return panel;
        }
        
                 private static GameObject CreateButton(Transform parent, string name, string text, Vector2 anchorMin, Vector2 anchorMax)
         {
             var buttonGO = new GameObject(name);
             buttonGO.transform.SetParent(parent, false);
             buttonGO.AddComponent<RectTransform>();
             
             var button = buttonGO.AddComponent<Button>();
             var buttonImage = buttonGO.AddComponent<Image>();
             buttonImage.color = new Color(0.2f, 0.2f, 0.2f, 1f);
             
             var buttonRect = buttonGO.GetComponent<RectTransform>();
             buttonRect.anchorMin = anchorMin;
             buttonRect.anchorMax = anchorMax;
             buttonRect.offsetMin = new Vector2(10, 5);
             buttonRect.offsetMax = new Vector2(-10, -5);
             
             // 텍스트
             var textGO = new GameObject("Text");
             textGO.transform.SetParent(buttonGO.transform, false);
             textGO.AddComponent<RectTransform>();
             var textComponent = textGO.AddComponent<TextMeshProUGUI>();
             textComponent.text = text;
             textComponent.fontSize = 20;
             textComponent.color = Color.white;
             textComponent.alignment = TextAlignmentOptions.Center;
             
             var textRect = textGO.GetComponent<RectTransform>();
             textRect.anchorMin = Vector2.zero;
             textRect.anchorMax = Vector2.one;
             textRect.offsetMin = Vector2.zero;
             textRect.offsetMax = Vector2.zero;
             
             return buttonGO;
         }
    }
}
