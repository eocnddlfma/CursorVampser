using System.Collections.Generic;
using System.Linq;
using System.Text;
using Project.Items;
using Project.Core;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

namespace Project.UI
{
    public sealed class ItemPickerUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button option1, option2, option3;
        [SerializeField] private ItemsCatalog catalog;
        [SerializeField] private ItemInventory inventory;
        [SerializeField] private ItemSynthesisSystem synthesis;

        // UI 요소 추가
        [Header("UI Elements")]
        [SerializeField] private Image itemIcon1, itemIcon2, itemIcon3;
        [SerializeField] private TMP_Text itemName1, itemName2, itemName3;
        [SerializeField] private TMP_Text itemInfo1, itemInfo2, itemInfo3;
        
        [Header("Animation Settings")]
        [SerializeField] private float showDuration = 0.5f;
        [SerializeField] private float hideDuration = 0.3f;
        [SerializeField] private float optionDelay = 0.1f;
        [SerializeField] private Ease showEase = Ease.OutBack;
        [SerializeField] private Ease hideEase = Ease.InBack;

        private System.Random _rng = new System.Random();
        private CanvasGroup _panelCanvasGroup;
        private RectTransform _rectTransform;
        private Sequence _showSequence;
        private Sequence _hideSequence;

        private void Awake()
        {
            // DOTween 초기화 확인 (안전한 방법)
            try
            {
                DOTween.Init();
            }
            catch (System.Exception)
            {
                // DOTween 초기화 실패 시 조용히 처리
            }
            
            // 컴포넌트 자동 찾기 (한 번만 실행)
            if (inventory == null) inventory = UnityEngine.Object.FindFirstObjectByType<ItemInventory>();
            if (synthesis == null) synthesis = UnityEngine.Object.FindFirstObjectByType<ItemSynthesisSystem>();
            if (catalog == null) catalog = UnityEngine.Object.FindFirstObjectByType<ItemsCatalog>();
            
            // UI 요소들 자동 찾기 (없으면 생성)
            AutoFindUIElements();
            
            // UI 상호작용을 위한 EventSystem과 Canvas 설정 확인
            EnsureUIInteractionSetup();
            
            // UI 컴포넌트 캐싱
            if (panel != null)
            {
                _panelCanvasGroup = panel.GetComponent<CanvasGroup>();
                if (_panelCanvasGroup == null)
                    _panelCanvasGroup = panel.AddComponent<CanvasGroup>();
                _rectTransform = panel.GetComponent<RectTransform>();
                
                // 초기 상태 설정 (애니메이션 없이)
                _panelCanvasGroup.alpha = 0f;
                _rectTransform.localScale = Vector3.zero;
                panel.SetActive(false);
            }
        }
        
        private void EnsureUIInteractionSetup()
        {
            // EventSystem 확인 및 생성
            var eventSystem = UnityEngine.Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (eventSystem == null)
            {
                var eventSystemGO = new GameObject("EventSystem");
                eventSystem = eventSystemGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
                eventSystemGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }
            
            // Canvas 확인 및 설정
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                // 부모에 Canvas가 없으면 현재 GameObject에 Canvas 추가
                canvas = gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 100; // 높은 우선순위
                
                // GraphicRaycaster 추가
                if (canvas.GetComponent<GraphicRaycaster>() == null)
                {
                    canvas.gameObject.AddComponent<GraphicRaycaster>();
                }
            }
            
            // 버튼들의 raycastTarget 확인
            var buttons = new Button[] { option1, option2, option3 };
            foreach (var button in buttons)
            {
                if (button != null)
                {
                    var image = button.GetComponent<Image>();
                    if (image != null)
                    {
                        image.raycastTarget = true;
                    }
                }
            }
        }
        
        private void AutoFindUIElements()
        {
            // 패널 찾기
            if (panel == null)
                panel = transform.Find("Panel")?.gameObject;
            
            // 옵션 버튼들 찾기
            if (option1 == null)
                option1 = transform.Find("Option1")?.GetComponent<Button>();
            if (option2 == null)
                option2 = transform.Find("Option2")?.GetComponent<Button>();
            if (option3 == null)
                option3 = transform.Find("Option3")?.GetComponent<Button>();
            
            // 아이콘들 찾기
            if (itemIcon1 == null)
                itemIcon1 = transform.Find("Option1/Icon")?.GetComponent<Image>();
            if (itemIcon2 == null)
                itemIcon2 = transform.Find("Option2/Icon")?.GetComponent<Image>();
            if (itemIcon3 == null)
                itemIcon3 = transform.Find("Option3/Icon")?.GetComponent<Image>();
            
            // 이름 텍스트들 찾기
            if (itemName1 == null)
                itemName1 = transform.Find("Option1/Name")?.GetComponent<TMP_Text>();
            if (itemName2 == null)
                itemName2 = transform.Find("Option2/Name")?.GetComponent<TMP_Text>();
            if (itemName3 == null)
                itemName3 = transform.Find("Option3/Name")?.GetComponent<TMP_Text>();
            
            // 정보 텍스트들 찾기
            if (itemInfo1 == null)
                itemInfo1 = transform.Find("Option1/Info")?.GetComponent<TMP_Text>();
            if (itemInfo2 == null)
                itemInfo2 = transform.Find("Option2/Info")?.GetComponent<TMP_Text>();
            if (itemInfo3 == null)
                itemInfo3 = transform.Find("Option3/Info")?.GetComponent<TMP_Text>();
        }

        public void Show()
        {
            // 필수 컴포넌트들이 없으면 조용히 리턴
            if (catalog == null || inventory == null)
            {
                return;
            }
            
            // UI 요소들이 연결되지 않았다면 다시 찾기
            if (panel == null || option1 == null || option2 == null || option3 == null)
            {
                AutoFindUIElements();
            }
            
            // 여전히 없다면 조용히 리턴
            if (panel == null)
            {
                return;
            }
            
            // UI 상호작용 설정 재확인
            EnsureUIInteractionSetup();
            
            // 기존 애니메이션 정리
            _showSequence?.Kill();
            _hideSequence?.Kill();
            
            if (panel != null && _panelCanvasGroup != null && _rectTransform != null) 
            {
                panel.SetActive(true);
                _panelCanvasGroup.alpha = 0f;
                _rectTransform.localScale = Vector3.zero;
            }
            else
            {
                return;
            }
            
            var opts = BuildOptions();
            Bind(option1, opts.ElementAtOrDefault(0), itemIcon1, itemName1, itemInfo1);
            Bind(option2, opts.ElementAtOrDefault(1), itemIcon2, itemName2, itemInfo2);
            Bind(option3, opts.ElementAtOrDefault(2), itemIcon3, itemName3, itemInfo3);
            
            // 버튼 상호작용 강제 활성화
            ForceEnableButtonInteraction();
            
            // 애니메이션 시작 (일시정지는 AnimateShow에서 처리)
            AnimateShow();
        }
        
        private void ForceEnableButtonInteraction()
        {
            var buttons = new Button[] { option1, option2, option3 };
            foreach (var button in buttons)
            {
                if (button != null)
                {
                    // 버튼 상호작용 강제 활성화
                    button.interactable = true;
                    
                    // Image 컴포넌트의 raycastTarget 활성화
                    var image = button.GetComponent<Image>();
                    if (image != null)
                    {
                        image.raycastTarget = true;
                    }
                    
                    // 버튼의 모든 자식 UI 요소들의 raycastTarget도 활성화
                    var childImages = button.GetComponentsInChildren<Image>();
                    foreach (var childImage in childImages)
                    {
                        childImage.raycastTarget = true;
                    }
                }
            }
            
            // TMP_Text 폰트 안전성 확인
            EnsureSafeTMPFonts();
        }
        
        private void EnsureSafeTMPFonts()
        {
            // 모든 TMP_Text 컴포넌트의 폰트를 안전한 기본 폰트로 설정
            var tmpTexts = GetComponentsInChildren<TMPro.TMP_Text>();
            foreach (var tmpText in tmpTexts)
            {
                EnsureSafeTMPFont(tmpText);
            }
        }
        
        private void EnsureSafeTMPFont(TMPro.TMP_Text tmpText)
        {
            if (tmpText == null) return;
            
            try
            {
                // Atlas Textures가 없는 폰트인지 확인
                if (tmpText.font != null && (tmpText.font.atlasTextures == null || tmpText.font.atlasTextures.Length == 0 || tmpText.font.atlasTextures[0] == null))
                {
                    // 기본 폰트로 변경
                    var defaultFont = TMPro.TMP_Settings.defaultFontAsset;
                    if (defaultFont != null && defaultFont.atlasTextures != null && defaultFont.atlasTextures.Length > 0)
                    {
                        tmpText.font = defaultFont;
                    }
                    else
                    {
                        // 기본 폰트도 문제가 있으면 폰트를 null로 설정하여 시스템이 자동으로 처리하도록 함
                        tmpText.font = null;
                    }
                }
            }
            catch (System.Exception e)
            {
                // 폰트 관련 오류 발생 시 기본 폰트로 변경
                Debug.LogWarning($"Font error in {tmpText.name}: {e.Message}. Using default font.");
                var defaultFont = TMPro.TMP_Settings.defaultFontAsset;
                if (defaultFont != null)
                {
                    tmpText.font = defaultFont;
                }
                else
                {
                    tmpText.font = null;
                }
            }
        }

        public void Hide()
        {
            // 기존 애니메이션 정리
            _showSequence?.Kill();
            _hideSequence?.Kill();
            
            			// UI 요소들이 없다면 즉시 숨기기
			if (_panelCanvasGroup == null || _rectTransform == null || panel == null)
			{
				if (panel != null) panel.SetActive(false);
				PauseManager.Instance?.ResumeGame();
				return;
			}
            
            AnimateHide();
        }

        private struct Option { public ItemDefinition def; public bool isLevelUp; }

        private List<Option> BuildOptions()
        {
            var options = new List<Option>(8);
            if (catalog == null || inventory == null) return options;

            // 가방이 꽉 찼는지 확인
            bool isInventoryFull = inventory.IsFull;

            // 1) 합성 후보(우선 1개 보장 시도) - 가방이 꽉 찼어도 합성은 가능
            var composite = FindCompositeCandidate();
            if (composite != null)
                options.Add(new Option { def = composite, isLevelUp = false });

            // 2) 보유 중 미만렙 아이템(레벨업) - 가방이 꽉 찼어도 레벨업은 가능
            if (inventory.Items != null)
            {
                foreach (var it in inventory.Items)
                {
                    if (it?.definition != null && it.level < it.definition.maxLevel)
                    {
                        options.Add(new Option { def = it.definition, isLevelUp = true });
                    }
                }
            }

            // 3) 미보유 아이템(액티브/패시브) - 가방이 꽉 찼으면 추천하지 않음
            if (!isInventoryFull)
            {
                if (catalog.activeItems != null)
                {
                    foreach (var a in catalog.activeItems)
                    {
                        if (a != null && !inventory.Has(a.itemId)) 
                            options.Add(new Option { def = a, isLevelUp = false });
                    }
                }
                if (catalog.passiveItems != null)
                {
                    foreach (var p in catalog.passiveItems)
                    {
                        if (p != null && !inventory.Has(p.itemId)) 
                            options.Add(new Option { def = p, isLevelUp = false });
                    }
                }
            }

            // 4) 선택할 아이템이 없으면 체력 회복 옵션 추가
            if (options.Count == 0)
            {
                options.Add(new Option { def = CreateHealOption(), isLevelUp = false });
            }

            // 셔플 후 상위 3개 반환(합성 후보가 있다면 포함)
            options = options.OrderBy(_ => _rng.Next()).ToList();
            return options.Take(3).ToList();
        }

        private CompositeItemDefinition FindCompositeCandidate()
        {
            if (catalog == null || synthesis == null || synthesis.enabled == false) return null;
            if (catalog.compositeItems == null) return null;
            
            foreach (var comp in catalog.compositeItems)
            {
                if (comp == null) continue;
                var act = inventory.Find(comp.originActiveId);
                var pas = inventory.Find(comp.originPassiveId);
                
                // 두 아이템 모두 최대 레벨에 도달했는지 확인
                bool actMaxLevel = act != null && act.level >= act.definition.maxLevel;
                bool pasMaxLevel = pas != null && pas.level >= pas.definition.maxLevel;
                
                if (act != null && pas != null && actMaxLevel && pasMaxLevel)
                {
                    Debug.Log($"ItemPickerUI: 합성 후보 발견 - {comp.displayName} (액티브: {act.definition.displayName} Lv.{act.level}, 패시브: {pas.definition.displayName} Lv.{pas.level})");
                    return comp;
                }
                else if (act != null && pas != null)
                {
                    Debug.Log($"ItemPickerUI: 합성 조건 미충족 - {comp.displayName} (액티브: {act.definition.displayName} Lv.{act.level}/{act.definition.maxLevel}, 패시브: {pas.definition.displayName} Lv.{pas.level}/{pas.definition.maxLevel})");
                }
            }
            return null;
        }

        private ItemDefinition CreateHealOption()
        {
            // 체력 회복을 위한 임시 아이템 정의 생성
            var healItem = ScriptableObject.CreateInstance<PassiveItemDefinition>();
            healItem.itemId = "HealOption";
            healItem.displayName = "체력 회복";
            healItem.description = "체력을 50% 회복합니다.";
            healItem.maxLevel = 1;
            healItem.rarity = ItemRarity.Common;
            
            // 체력 회복 효과 설정
            healItem.bonuses = new PassiveItemDefinition.LevelBonus[]
            {
                new PassiveItemDefinition.LevelBonus
                {
                    damageMul = 0f,
                    radiusMul = 0f,
                    cooldownMul = 0f,
                    moveSpeedAdd = 0f,
                    pickupRangeAdd = 0f,
                    maxHpMul = 0f,
                    armorAdd = 0f,
                    regenAdd = 0f,
                    attackRangeMul = 0f,
                    attackDistanceMul = 0f,
                    projectileSpeedMul = 0f,
                    durationMul = 0f,
                    projectileCountAdd = 0,
                    xpGainMul = 0f
                }
            };
            
            return healItem;
        }

        private void ApplyHealEffect()
        {
            // 플레이어 찾기
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                Debug.LogWarning("ItemPickerUI: 플레이어를 찾을 수 없어 체력 회복을 적용할 수 없습니다.");
                return;
            }

            // 플레이어의 체력 컴포넌트 찾기
            var health = player.GetComponent<Project.Combat.HealthComponent>();
            if (health == null)
            {
                Debug.LogWarning("ItemPickerUI: 플레이어의 HealthComponent를 찾을 수 없어 체력 회복을 적용할 수 없습니다.");
                return;
            }

            // 체력 50% 회복
            float healAmount = health.Max * 0.5f;
            health.ApplyHeal(healAmount);
            
            Debug.Log($"ItemPickerUI: 체력 회복 적용 - {healAmount:F1} HP 회복됨");
            
            // 회복 VFX 생성
            CreateHealVFX(player.transform.position);
        }

        private void CreateHealVFX(Vector3 position)
        {
            // 회복 이펙트 생성
            var healVFX = new GameObject("HealVFX");
            healVFX.transform.position = position + Vector3.up * 1f;
            
            // 파티클 시스템 추가
            var particleSystem = healVFX.AddComponent<ParticleSystem>();
            var main = particleSystem.main;
            main.startLifetime = 2f;
            main.startSpeed = 2f;
            main.startSize = 0.5f;
            main.startColor = new ParticleSystem.MinMaxGradient(Color.green);
            main.maxParticles = 20;
            
            var emission = particleSystem.emission;
            emission.rateOverTime = 10f;
            
            var shape = particleSystem.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1f;
            
            // 2초 후 자동 제거
            Destroy(healVFX, 2f);
        }

        private void RefreshItemHUD()
        {
            var itemHud = UnityEngine.Object.FindFirstObjectByType<ItemHudUI>();
            itemHud?.Refresh();
        }
        
        private void ShowSlotIncreaseEffect()
        {
            // 슬롯 증가 효과를 표시하는 VFX 생성
            var itemHud = UnityEngine.Object.FindFirstObjectByType<ItemHudUI>();
            if (itemHud != null)
            {
                // 슬롯 증가 효과 VFX 생성
                CreateSlotIncreaseVFX(itemHud.transform.position);
            }
            else
            {
                // ItemHudUI가 없으면 플레이어 위치에 생성
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    CreateSlotIncreaseVFX(player.transform.position);
                }
                else
                {
                    // 플레이어도 없으면 월드 원점에 생성
                    CreateSlotIncreaseVFX(Vector3.zero);
                }
            }
        }
        
        private void CreateSlotIncreaseVFX(Vector3 position)
        {
            // VFX 제거 - 간단한 로그만 출력
            Debug.Log("슬롯이 1개 증가했습니다!");
        }

        private void Bind(Button btn, Option opt, Image icon, TMP_Text nameText, TMP_Text infoText)
        {
            if (btn == null)
            {
                return;
            }
            
            btn.onClick.RemoveAllListeners();
            
            if (opt.def == null)
            {
                if (icon != null) icon.gameObject.SetActive(false);
                if (nameText != null) nameText.text = "(없음)";
                if (infoText != null) infoText.text = "";
                btn.interactable = false;
                return;
            }

            // 버튼 활성화
            btn.interactable = true;

            // 아이템 이미지 설정
            if (icon != null)
            {
                if (opt.def.icon != null)
                {
                    icon.gameObject.SetActive(true);
                    icon.sprite = opt.def.icon;
                }
                else
                {
                    // 아이콘이 없으면 기본 아이콘 표시
                    icon.gameObject.SetActive(true);
                    // 기본 아이콘 색상으로 표시 (회색)
                    icon.sprite = null;
                    icon.color = new Color(0.5f, 0.5f, 0.5f, 0.8f);
                }
            }

            // 아이템 이름 설정
            if (nameText != null)
            {
                string tag = opt.def.Kind == ItemKind.Composite ? "[합성] " : (opt.isLevelUp ? "[강화] " : "");
                nameText.text = tag + opt.def.displayName;
                
                // 폰트 안전성 확인
                EnsureSafeTMPFont(nameText);
            }

            // 아이템 설명 설정
            if (infoText != null)
            {
                infoText.text = BuildUpgradeInfo(opt);
                
                // 폰트 안전성 확인
                EnsureSafeTMPFont(infoText);
            }

            // 버튼 클릭 시 즉시 비활성화하여 중복 클릭 방지
            btn.onClick.AddListener(() => { 
                btn.interactable = false; // 즉시 비활성화
                Apply(opt); 
                Hide(); 
            });
        }

        private string BuildUpgradeInfo(Option opt)
        {
            if (opt.def == null) return "";
            
            var sb = new System.Text.StringBuilder(256);
            
            // 기본 설명 추가
            if (!string.IsNullOrEmpty(opt.def.description))
            {
                sb.Append(opt.def.description);
            }
            
            if (opt.isLevelUp)
            {
                // 강화 정보 추가
                if (sb.Length > 0) sb.Append("\n\n");
                sb.Append("다음 레벨 효과:");
                
                if (opt.def is PassiveItemDefinition p)
                {
                    // 현재 인벤에서 레벨 조회
                    int current = 1;
                    var inst = inventory?.Find(p.itemId);
                    if (inst != null) current = inst.level;
                    int next = Mathf.Min(current + 1, p.maxLevel);
                    if (p.bonuses == null || p.bonuses.Length == 0) return sb.ToString();
                    
                    var b = p.bonuses[Mathf.Clamp(next - 1, 0, p.bonuses.Length - 1)];
                    sb.Append($" (레벨 {next}) ");
                    AppendBonus(sb, b.damageMul, "+피해", true);
                    AppendBonus(sb, b.radiusMul, "+범위", true);
                    AppendBonus(sb, b.cooldownMul, "-쿨다운", true);
                    AppendBonus(sb, b.moveSpeedAdd, "+이속", false, "m/s");
                    AppendBonus(sb, b.pickupRangeAdd, "+픽업", false, "m");
                    AppendBonus(sb, b.maxHpMul, "+최대체력", true);
                    AppendBonus(sb, b.armorAdd, "+방어", false);
                    AppendBonus(sb, b.regenAdd, "+재생", false, "/s");
                    AppendBonus(sb, b.attackRangeMul, "+공격범위", true);
                    AppendBonus(sb, b.attackDistanceMul, "+사정거리", true);
                    AppendBonus(sb, b.projectileSpeedMul, "+투사체속도", true);
                    AppendBonus(sb, b.durationMul, "+지속시간", true);
                    if (b.projectileCountAdd != 0) { if (sb.Length > 0) sb.Append(", "); sb.Append($"투사체 +{b.projectileCountAdd}"); }
                    AppendBonus(sb, b.xpGainMul, "+경험치", true);
                }
                else if (opt.def is ActiveItemDefinition a)
                {
                    // 현재 인벤에서 레벨 조회
                    int current = 1;
                    var inst = inventory?.Find(a.itemId);
                    if (inst != null) current = inst.level;
                    int next = Mathf.Min(current + 1, a.maxLevel);
                    
                    if (a.damageMulPerLevel != null && a.damageMulPerLevel.Length > 0)
                    {
                        var damageMul = a.damageMulPerLevel[Mathf.Clamp(next - 1, 0, a.damageMulPerLevel.Length - 1)];
                        AppendBonus(sb, damageMul, "+피해", true);
                    }
                    if (a.radiusMulPerLevel != null && a.radiusMulPerLevel.Length > 0)
                    {
                        var radiusMul = a.radiusMulPerLevel[Mathf.Clamp(next - 1, 0, a.radiusMulPerLevel.Length - 1)];
                        AppendBonus(sb, radiusMul, "+범위", true);
                    }
                    if (a.cooldownMulPerLevel != null && a.cooldownMulPerLevel.Length > 0)
                    {
                        var cooldownMul = a.cooldownMulPerLevel[Mathf.Clamp(next - 1, 0, a.cooldownMulPerLevel.Length - 1)];
                        // 쿨다운 감소는 음수 값이므로 절댓값으로 표시
                        AppendBonus(sb, Mathf.Abs(cooldownMul), "-쿨다운", true);
                    }
                }
            }
            else
            {
                // 신규 획득: 아이템 종류 정보 추가
                if (sb.Length > 0) sb.Append("\n\n");
                switch (opt.def.Kind)
                {
                    case ItemKind.Active: sb.Append("액티브 아이템 - 주기적으로 발동되는 능력"); break;
                    case ItemKind.Passive: sb.Append("패시브 아이템 - 지속적인 능력치 보너스"); break;
                    case ItemKind.Composite: sb.Append("합성 아이템 - 두 아이템을 조합한 특별한 능력"); break;
                }
            }
            
            return sb.ToString();
        }

        private void AppendBonus(System.Text.StringBuilder sb, float v, string label, bool isPercent, string unit = null)
        {
            if (v == 0f) return;
            if (sb.Length > 0) sb.Append(", ");
            if (isPercent) sb.Append($"{label} {v * 100f:0.#}%");
            else sb.Append($"{label} {v:0.##}{(string.IsNullOrEmpty(unit) ? "" : unit)}");
        }

        private void Apply(Option opt)
        {
            if (inventory == null || opt.def == null) return;
            
            // 업그레이드 적용 전 VFX 정리
            CleanupAllVFX();
            
            // 체력 회복 옵션 처리
            if (opt.def.itemId == "HealOption")
            {
                ApplyHealEffect();
                RefreshItemHUD();
                PauseManager.Instance?.ResumeGame();
                return;
            }
            
            if (opt.def is CompositeItemDefinition comp)
            {
                // 합성: 기존 액티브 제거 + 합성 아이템 추가(패시브 효과 유지)
                if (synthesis.TrySynthesize(comp))
                {
                    Debug.Log($"[ItemPickerUI] 합성 성공 - {comp.itemId}");
                    
                    // 합성 성공 VFX 생성
                    CreateSynthesisVFX();
                    
                    inventory.ReplaceActiveWithComposite(comp);
                    // 합성 러너 자동 스폰
                    SpawnCompositeRunner(comp);
                    
                    // 슬롯 증가 효과 표시
                    ShowSlotIncreaseEffect();
                }
            }
            else if (opt.isLevelUp)
            {
                inventory.TryLevelUp(opt.def.itemId);
            }
            else
            {
                inventory.TryAdd(opt.def, out _);
            }
            
            RefreshItemHUD();
            
            // 아이템 선택 후 시간 다시 흐르게 하기
            PauseManager.Instance?.ResumeGame();
        }
        
        private void AnimateShow()
        {
            if (_panelCanvasGroup == null || _rectTransform == null) 
            {
                			// 애니메이션 없이 즉시 표시
			if (panel != null) panel.SetActive(true);
			if (_panelCanvasGroup != null) _panelCanvasGroup.alpha = 1f;
			if (_rectTransform != null) _rectTransform.localScale = Vector3.one;
			// 시간만 멈추고 일시정지 UI는 표시하지 않음
			PauseManager.Instance?.PauseTimeOnly();
			return;
            }
            
            _showSequence?.Kill();
            _showSequence = DOTween.Sequence();
            
            // TimeScale 무시 설정
            _showSequence.SetUpdate(true);
            
            // 패널 페이드인 + 스케일 애니메이션
            _showSequence.Join(_panelCanvasGroup.DOFade(1f, showDuration).SetEase(showEase).SetUpdate(true));
            _showSequence.Join(_rectTransform.DOScale(Vector3.one, showDuration).SetEase(showEase).SetUpdate(true));
            
            // 옵션 버튼들 순차적으로 나타나기
            var buttons = new Button[] { option1, option2, option3 };
            var icons = new Image[] { itemIcon1, itemIcon2, itemIcon3 };
            var names = new TMP_Text[] { itemName1, itemName2, itemName3 };
            var infos = new TMP_Text[] { itemInfo1, itemInfo2, itemInfo3 };
            
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] != null)
                {
                    var buttonRect = buttons[i].GetComponent<RectTransform>();
                    var iconRect = icons[i]?.GetComponent<RectTransform>();
                    var nameRect = names[i]?.GetComponent<RectTransform>();
                    var infoRect = infos[i]?.GetComponent<RectTransform>();
                    
                    // 초기 상태 설정
                    if (buttonRect != null) buttonRect.localScale = Vector3.zero;
                    if (iconRect != null) iconRect.localScale = Vector3.zero;
                    if (nameRect != null) nameRect.localScale = Vector3.zero;
                    if (infoRect != null) infoRect.localScale = Vector3.zero;
                    
                    // 순차 애니메이션 (TimeScale 무시)
                    _showSequence.Insert(optionDelay * i, buttonRect?.DOScale(Vector3.one, showDuration * 0.5f).SetEase(Ease.OutBack).SetUpdate(true));
                    _showSequence.Insert(optionDelay * i + 0.1f, iconRect?.DOScale(Vector3.one, showDuration * 0.4f).SetEase(Ease.OutBack).SetUpdate(true));
                    _showSequence.Insert(optionDelay * i + 0.15f, nameRect?.DOScale(Vector3.one, showDuration * 0.3f).SetEase(Ease.OutBack).SetUpdate(true));
                    _showSequence.Insert(optionDelay * i + 0.2f, infoRect?.DOScale(Vector3.one, showDuration * 0.3f).SetEase(Ease.OutBack).SetUpdate(true));
                }
            }
            
            			_showSequence.OnComplete(() => {
				// 시간만 멈추고 일시정지 UI는 표시하지 않음
				PauseManager.Instance?.PauseTimeOnly();
			});
        }
        
        private void CleanupAllVFX()
        {
            // 씬의 모든 VFX 오브젝트 정리
            var allObjects = FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            foreach (var obj in allObjects)
            {
                if (obj != null && ShouldCleanupVFX(obj.name))
                {
                    Destroy(obj);
                }
            }
        }
        
        private bool ShouldCleanupVFX(string objectName)
        {
            // VFX 관련 오브젝트 이름 패턴들
            string[] vfxPatterns = {
                "VFX", "Impact", "Pulse", "Slash", "Trail", "Flash", "Ring", "Crack",
                "SlamImpact", "DashSlash", "Volley", "Projectile", "Counter",
                "RadialPulse", "BillboardPulse", "SimpleSlash", "BounceBox",
                "Boomerang", "SwordSlash", "Bomb", "Nova", "Arc", "Chain", "Sentinel",
                "Gravity", "Orbital", "NovaPulse", "ArcBarrage", "ChainSeeker",
                "SentinelOrb", "GravityWell", "OrbitalBlade", "DamageIndicator", "Indicator",
                "LaserBeam", "LaserGlow", "LaserTrail", "LaserCore", "LaserHitSpark",
                "ArcLightning", "ArcBolt", "ArcSpark", "ArcTrail", "ArcEffect",
                "LightningBolt", "ChainLightning", "ThunderNova", "Lightning", "Bolt"
            };
            
            foreach (var pattern in vfxPatterns)
            {
                if (objectName.Contains(pattern))
                {
                    return true;
                }
            }
            
            return false;
        }
        
        private void AnimateHide()
        {
            if (_panelCanvasGroup == null || _rectTransform == null) 
            {
                if (panel != null) panel.SetActive(false);
                Time.timeScale = 1f;
                return;
            }
            
            _hideSequence?.Kill();
            _hideSequence = DOTween.Sequence();
            
            // TimeScale 무시 설정
            _hideSequence.SetUpdate(true);
            
            // 패널 페이드아웃 + 스케일 애니메이션
            _hideSequence.Join(_panelCanvasGroup.DOFade(0f, hideDuration).SetEase(hideEase).SetUpdate(true));
            _hideSequence.Join(_rectTransform.DOScale(Vector3.zero, hideDuration).SetEase(hideEase).SetUpdate(true));
            
            			// 완료 후 패널 비활성화
			_hideSequence.OnComplete(() => {
				if (panel != null) panel.SetActive(false);
				// 게임 재개 제거 - 일시정지하지 않았으므로 재개도 불필요
				// PauseManager.Instance?.ResumeGame();
			});
        }

        private void SpawnCompositeRunner(CompositeItemDefinition comp)
        {
            if (comp == null) return;
            var player = GameObject.FindGameObjectWithTag("Player"); if (player == null) return;
            // 우선 prefab 있으면 사용, 없으면 코드 러너 사용(ClockLaser)
            if (comp.runnerPrefab != null)
            {
                Object.Instantiate(comp.runnerPrefab);
            }
            else if (comp.itemId == "ClockLaser")
            {
                var go = new GameObject("ClockLaserRunner");
                var runner = go.AddComponent<Project.Items.CompositeRunners.ClockLaserRunner>();
                runner.Configure(player.transform, comp.runnerRadius, comp.runnerDps, comp.runnerRotSpeedDeg, comp.runnerSegments, comp.runnerHitRadius);
            }
        }
        
        private void OnDestroy()
        {
            // Tween 정리
            _showSequence?.Kill();
            _hideSequence?.Kill();
        }

        private void CreateSynthesisVFX()
        {
            // 플레이어 위치에서 합성 성공 VFX 생성
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return;
            
            Vector3 synthesisPosition = player.transform.position + Vector3.up * 1.5f;
            
            // 합성 성공 링 효과
            StartCoroutine(SynthesisRingEffect(synthesisPosition));
            
            // 합성 성공 파티클 효과
            StartCoroutine(SynthesisParticleEffect(synthesisPosition));
            
            // 합성 성공 글로우 효과
            StartCoroutine(SynthesisGlowEffect(synthesisPosition));
        }
        
        private System.Collections.IEnumerator SynthesisRingEffect(Vector3 position)
        {
            // 외부 링
            var outerRing = new GameObject("SynthesisOuterRing");
            if (outerRing == null) yield break;
            outerRing.transform.position = position;
            
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            if (ring == null) yield break;
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(outerRing.transform, false);
            ring.transform.localScale = new Vector3(4f, 0.1f, 4f);
            ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            
            var ringMr = ring.GetComponent<MeshRenderer>();
            var ringMat = CreateUltraSafeMaterial();
            if (ringMat != null)
            {
                ringMat.color = new Color(1f, 0.8f, 0.2f, 0.8f); // 골드 색상
                if (ringMr != null) ringMr.material = ringMat;
            }
            
            // 내부 링
            var innerRing = new GameObject("SynthesisInnerRing");
            if (innerRing == null) yield break;
            innerRing.transform.position = position;
            
            var innerRingObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            if (innerRingObj == null) yield break;
            Destroy(innerRingObj.GetComponent<Collider>());
            innerRingObj.transform.SetParent(innerRing.transform, false);
            innerRingObj.transform.localScale = new Vector3(2f, 0.1f, 2f);
            innerRingObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            
            var innerRingMr = innerRingObj.GetComponent<MeshRenderer>();
            var innerRingMat = CreateUltraSafeMaterial();
            if (innerRingMat != null)
            {
                innerRingMat.color = new Color(0.2f, 0.8f, 1f, 0.8f); // 시안 색상
                if (innerRingMr != null) innerRingMr.material = innerRingMat;
            }
            
            float duration = 1.5f;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                // GameObject null 체크
                if (outerRing == null || innerRing == null) yield break;
                
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                // 외부 링 확장 및 페이드아웃
                float outerScale = Mathf.Lerp(4f, 8f, t);
                outerRing.transform.localScale = new Vector3(outerScale, 0.1f, outerScale);
                if (ringMat != null)
                {
                    ringMat.color = new Color(1f, 0.8f, 0.2f, Mathf.Lerp(0.8f, 0f, t));
                }
                
                // 내부 링 회전 및 페이드아웃
                innerRing.transform.Rotate(0f, 360f * Time.deltaTime, 0f);
                if (innerRingMat != null)
                {
                    innerRingMat.color = new Color(0.2f, 0.8f, 1f, Mathf.Lerp(0.8f, 0f, t));
                }
                
                yield return null;
            }
            
            if (outerRing != null) Destroy(outerRing);
            if (innerRing != null) Destroy(innerRing);
        }
        
        private System.Collections.IEnumerator SynthesisParticleEffect(Vector3 position)
        {
            // 합성 파티클 생성
            for (int i = 0; i < 12; i++)
            {
                var particle = new GameObject($"SynthesisParticle_{i}");
                if (particle == null) continue;
                particle.transform.position = position;
                
                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                if (sphere == null) continue;
                Destroy(sphere.GetComponent<Collider>());
                sphere.transform.SetParent(particle.transform, false);
                sphere.transform.localScale = Vector3.one * 0.1f;
                
                var sphereMr = sphere.GetComponent<MeshRenderer>();
                var sphereMat = CreateUltraSafeMaterial();
                if (sphereMat != null)
                {
                    sphereMat.color = new Color(1f, 0.5f, 0.8f, 1f); // 핑크 색상
                    if (sphereMr != null) sphereMr.material = sphereMat;
                }
                
                // 랜덤 방향으로 발사
                Vector3 direction = Random.onUnitSphere;
                direction.y = Mathf.Abs(direction.y); // 위쪽으로만
                
                StartCoroutine(ParticleMovement(particle, direction));
            }
            
            yield return null;
        }
        
        private System.Collections.IEnumerator ParticleMovement(GameObject particle, Vector3 direction)
        {
            if (particle == null) yield break;
            
            float duration = 1.2f;
            float elapsed = 0f;
            Vector3 startPos = particle.transform.position;
            Vector3 endPos = startPos + direction * 3f;
            
            while (elapsed < duration)
            {
                // GameObject null 체크
                if (particle == null) yield break;
                
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                // 부드러운 곡선 운동
                float curveT = Mathf.Sin(t * Mathf.PI * 0.5f);
                particle.transform.position = Vector3.Lerp(startPos, endPos, curveT);
                
                // 크기 및 투명도 변화
                float scale = Mathf.Lerp(0.1f, 0.3f, t);
                particle.transform.localScale = Vector3.one * scale;
                
                var sphere = particle.transform.GetChild(0);
                if (sphere != null)
                {
                    var mr = sphere.GetComponent<MeshRenderer>();
                    if (mr != null && mr.material != null)
                    {
                        var color = mr.material.color;
                        color.a = Mathf.Lerp(1f, 0f, t);
                        mr.material.color = color;
                    }
                }
                
                yield return null;
            }
            
            if (particle != null) Destroy(particle);
        }
        
        private System.Collections.IEnumerator SynthesisGlowEffect(Vector3 position)
        {
            // 중앙 글로우 효과
            var glow = new GameObject("SynthesisGlow");
            glow.transform.position = position;
            
            var glowSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(glowSphere.GetComponent<Collider>());
            glowSphere.transform.SetParent(glow.transform, false);
            glowSphere.transform.localScale = Vector3.one * 0.5f;
            
            var glowMr = glowSphere.GetComponent<MeshRenderer>();
            var glowMat = CreateUltraSafeMaterial();
            glowMat.color = new Color(1f, 1f, 1f, 0.9f); // 흰색 글로우
            glowMr.material = glowMat;
            
            float duration = 1.0f;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                // 펄스 효과
                float pulse = 1f + Mathf.Sin(t * Mathf.PI * 4f) * 0.3f;
                glowSphere.transform.localScale = Vector3.one * 0.5f * pulse;
                
                // 색상 변화
                Color glowColor = Color.Lerp(Color.white, new Color(1f, 0.8f, 0.2f), t);
                glowColor.a = Mathf.Lerp(0.9f, 0f, t);
                glowMat.color = glowColor;
                
                yield return null;
            }
            
            Destroy(glow);
        }
        
        private Material CreateUltraSafeMaterial()
        {
            Material mat = null;
            
            // 6단계 폴백 시스템
            string[] shaderNames = {
                "Universal Render Pipeline/Lit",
                "Standard",
                "Sprites/Default",
                "Unlit/Color",
                "Hidden/InternalErrorShader",
                "Standard"
            };
            
            foreach (string shaderName in shaderNames)
            {
                try
                {
                    Shader shader = Shader.Find(shaderName);
                    if (shader != null)
                    {
                        mat = new Material(shader);
                        break;
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"Failed to create material with shader {shaderName}: {e.Message}");
                    continue;
                }
            }
            
            if (mat == null)
            {
                Debug.LogError("Failed to create any material - using fallback");
                mat = new Material(Shader.Find("Standard"));
            }
            
            return mat;
        }
    }
}


