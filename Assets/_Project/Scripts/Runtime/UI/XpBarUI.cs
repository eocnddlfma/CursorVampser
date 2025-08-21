using Project.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

namespace Project.UI
{
    public sealed class XpBarUI : MonoBehaviour
    {
        [SerializeField] private Slider xpBar;
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private TextMeshProUGUI xpMultiplierText; // 시간 기반 경험치 배율 표시용
        
        [Header("Animation Settings")]
        [SerializeField] private float xpFillDuration = 0.5f;
        [SerializeField] private float levelUpScaleDuration = 0.3f;
        [SerializeField] private float multiplierPulseDuration = 0.2f;
        [SerializeField] private Ease xpFillEase = Ease.OutQuart;
        [SerializeField] private Ease levelUpEase = Ease.OutBack;
        
        private RectTransform _levelTextRect;
        private RectTransform _multiplierTextRect;
        private Sequence _levelUpSequence;
        private Tween _xpFillTween;
        private Tween _multiplierPulseTween;

        private void OnEnable()
        {
            LevelUpSystem.OnXpChanged += OnXpChanged;
            LevelUpSystem.OnLeveledUp += OnLeveledUp;
            
            // UI 컴포넌트 캐싱
            if (levelText != null) _levelTextRect = levelText.GetComponent<RectTransform>();
            if (xpMultiplierText != null) _multiplierTextRect = xpMultiplierText.GetComponent<RectTransform>();
            
            // 초기 상태 동기화
            OnXpChanged(LevelUpSystem.GetLevel(), LevelUpSystem.GetCurrentXp(), LevelUpSystem.GetXpForNext());
        }

        private void OnDisable()
        {
            LevelUpSystem.OnXpChanged -= OnXpChanged;
            LevelUpSystem.OnLeveledUp -= OnLeveledUp;
        }
        
        private void OnDestroy()
        {
            // Tween 정리
            _levelUpSequence?.Kill();
            _xpFillTween?.Kill();
            _multiplierPulseTween?.Kill();
        }

        private void OnXpChanged(int level, int current, int required)
        {
            if (xpBar != null)
            {
                xpBar.minValue = 0f;
                xpBar.maxValue = required;
                
                // XP 바 애니메이션
                _xpFillTween?.Kill();
                            _xpFillTween = DOTween.To(() => xpBar.value, x => xpBar.value = x, current, xpFillDuration)
                .SetEase(xpFillEase)
                .SetUpdate(true);
            }
            
            if (levelText != null)
            {
                levelText.text = $"Lv. {level}";
            }
            
            // 시간 기반 경험치 배율 표시
            if (xpMultiplierText != null)
            {
                float multiplier = GlobalStats.TimeBasedXpMul;
                xpMultiplierText.text = $"XP x{multiplier:F1}";
                
                // 배율에 따른 색상 변경 (높을수록 더 밝은 색)
                Color targetColor;
                if (multiplier >= 2.5f)
                    targetColor = Color.yellow;
                else if (multiplier >= 1.5f)
                    targetColor = Color.green;
                else
                    targetColor = Color.white;
                
                // 색상 변경 애니메이션 (TimeScale 무시)
                xpMultiplierText.DOColor(targetColor, 0.3f).SetUpdate(true);
                
                // 배율이 높을 때 펄스 애니메이션 (TimeScale 무시)
                if (multiplier >= 2.0f && _multiplierTextRect != null)
                {
                    _multiplierPulseTween?.Kill();
                    _multiplierPulseTween = _multiplierTextRect.DOScale(Vector3.one * 1.2f, multiplierPulseDuration)
                        .SetEase(Ease.OutQuad)
                        .SetLoops(2, LoopType.Yoyo)
                        .SetUpdate(true);
                }
            }
        }

        private void OnLeveledUp(int newLevel)
        {
            // 레벨업 애니메이션
            if (_levelTextRect != null)
            {
                _levelUpSequence?.Kill();
                _levelUpSequence = DOTween.Sequence();
                
                // 스케일 애니메이션 (TimeScale 무시)
                _levelUpSequence.Append(_levelTextRect.DOScale(Vector3.one * 1.5f, levelUpScaleDuration * 0.5f).SetEase(levelUpEase).SetUpdate(true));
                _levelUpSequence.Append(_levelTextRect.DOScale(Vector3.one, levelUpScaleDuration * 0.5f).SetEase(levelUpEase).SetUpdate(true));
                
                // 색상 애니메이션 (TimeScale 무시)
                _levelUpSequence.Join(levelText.DOColor(Color.yellow, levelUpScaleDuration * 0.5f).SetUpdate(true));
                _levelUpSequence.Append(levelText.DOColor(Color.white, levelUpScaleDuration * 0.5f).SetUpdate(true));
            }
        }
    }
}


