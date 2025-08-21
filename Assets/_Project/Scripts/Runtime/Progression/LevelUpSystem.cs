using UnityEngine;

namespace Project.Progression
{
    public sealed class LevelUpSystem : MonoBehaviour
    {
        [SerializeField] private int level = 1;
        [SerializeField] private int currentXp = 0;
        [SerializeField] private int baseXpForLevel = 10; // 레벨 1 필요량(기본값)
        [SerializeField] private float xpGrowth = 1.3f;    // 레벨업마다 요구량 * 1.3 (30% 증가)
        private int xpForNext = 100;

        private static LevelUpSystem s_instance;

        public static System.Action<int,int,int> OnXpChanged; // level, current, required
        public static System.Action<int> OnLeveledUp; // new level

        private void Awake()
        {
            s_instance = this;
            DontDestroyOnLoad(gameObject);
            // 초기 동기화 이벤트 발행
            // 지수 성장을 적용: xpForNext = base * growth^(level-1)
            xpForNext = Mathf.Max(1, Mathf.CeilToInt(baseXpForLevel * Mathf.Pow(Mathf.Max(1.0001f, xpGrowth), Mathf.Max(0, level - 1))));
            OnXpChanged?.Invoke(level, currentXp, xpForNext);
        }

        private static void Ensure()
        {
            if (s_instance != null) return;
            var go = new GameObject("~LevelUpSystem");
            DontDestroyOnLoad(go);
            s_instance = go.AddComponent<LevelUpSystem>();
        }

        public static void AddXp(int amount)
        {
            Ensure();
            s_instance.currentXp += Mathf.Max(0, amount);
            OnXpChanged?.Invoke(s_instance.level, s_instance.currentXp, s_instance.xpForNext);
            while (s_instance.currentXp >= s_instance.xpForNext)
            {
                s_instance.currentXp -= s_instance.xpForNext;
                s_instance.level++;
                // 30%씩 증가: xpForNext = ceil(prev * growth)
                s_instance.xpForNext = Mathf.Max(1, Mathf.CeilToInt(s_instance.xpForNext * Mathf.Max(1.0001f, s_instance.xpGrowth)));
                OnLeveledUp?.Invoke(s_instance.level);
                OnXpChanged?.Invoke(s_instance.level, s_instance.currentXp, s_instance.xpForNext);
                // 아이템 피커만 사용 (레거시 업그레이드 피커 제거)
                var itemPicker = UnityEngine.Object.FindFirstObjectByType<Project.UI.ItemPickerUI>();
                if (itemPicker != null) 
                {
                    itemPicker.Show();
                }
                else
                {
                    CreateItemPickerUI();
                }
            }
        }

        public static int GetLevel() => s_instance != null ? s_instance.level : 1;
        public static int GetCurrentXp() => s_instance != null ? s_instance.currentXp : 0;
        public static int GetXpForNext() => s_instance != null ? s_instance.xpForNext : 100;
        
        private static void CreateItemPickerUI()
        {
            // Canvas 찾기
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                return;
            }
            
            // ItemPickerUI 생성
            var itemPickerGO = new GameObject("ItemPickerUI");
            itemPickerGO.transform.SetParent(canvas.transform, false);
            
            var itemPicker = itemPickerGO.AddComponent<Project.UI.ItemPickerUI>();
            
            // 기본 UI 요소들 생성
            CreateItemPickerElements(itemPickerGO, canvas);
        }
        
        private static void CreateItemPickerElements(GameObject parent, Canvas canvas)
        {
            // 패널 생성
            var panel = new GameObject("Panel");
            panel.transform.SetParent(parent.transform, false);
            var panelRect = panel.AddComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            
            var panelImage = panel.AddComponent<UnityEngine.UI.Image>();
            panelImage.color = new Color(0, 0, 0, 0.8f);
            
            // 옵션 버튼들 생성
            for (int i = 0; i < 3; i++)
            {
                CreateOptionButton(parent, i);
            }
        }
        
        private static void CreateOptionButton(GameObject parent, int index)
        {
            var buttonGO = new GameObject($"Option{index + 1}");
            buttonGO.transform.SetParent(parent.transform, false);
            
            var buttonRect = buttonGO.AddComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0.1f + index * 0.25f, 0.3f);
            buttonRect.anchorMax = new Vector2(0.3f + index * 0.25f, 0.7f);
            buttonRect.offsetMin = Vector2.zero;
            buttonRect.offsetMax = Vector2.zero;
            
            var button = buttonGO.AddComponent<UnityEngine.UI.Button>();
            var buttonImage = buttonGO.AddComponent<UnityEngine.UI.Image>();
            buttonImage.color = new Color(0.2f, 0.2f, 0.2f, 0.9f);
            
            // 아이콘 생성
            var iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(buttonGO.transform, false);
            var iconRect = iconGO.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.1f, 0.6f);
            iconRect.anchorMax = new Vector2(0.9f, 0.9f);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
            
            var iconImage = iconGO.AddComponent<UnityEngine.UI.Image>();
            iconImage.color = new Color(0.5f, 0.5f, 0.5f, 0.8f);
            
            // 이름 텍스트 생성
            var nameGO = new GameObject("Name");
            nameGO.transform.SetParent(buttonGO.transform, false);
            var nameRect = nameGO.AddComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0.1f, 0.4f);
            nameRect.anchorMax = new Vector2(0.9f, 0.55f);
            nameRect.offsetMin = Vector2.zero;
            nameRect.offsetMax = Vector2.zero;
            
            var nameText = nameGO.AddComponent<TMPro.TextMeshProUGUI>();
            nameText.text = $"Option {index + 1}";
            nameText.fontSize = 16f;
            nameText.alignment = TMPro.TextAlignmentOptions.Center;
            nameText.color = Color.white;
            
            // 정보 텍스트 생성
            var infoGO = new GameObject("Info");
            infoGO.transform.SetParent(buttonGO.transform, false);
            var infoRect = infoGO.AddComponent<RectTransform>();
            infoRect.anchorMin = new Vector2(0.1f, 0.1f);
            infoRect.anchorMax = new Vector2(0.9f, 0.35f);
            infoRect.offsetMin = Vector2.zero;
            infoRect.offsetMax = Vector2.zero;
            
            var infoText = infoGO.AddComponent<TMPro.TextMeshProUGUI>();
            infoText.text = "Select an item";
            infoText.fontSize = 12f;
            infoText.alignment = TMPro.TextAlignmentOptions.Center;
            infoText.color = Color.gray;
        }
    }
}


