using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Project.Combat;
using Project.Enemies;
using DG.Tweening;

namespace Project.UI
{
    public sealed class BossHealthBar : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Image hpBarImage;
        
        [Header("Settings")]
        [SerializeField] private Color fullHpColor = Color.green;
        [SerializeField] private Color lowHpColor = Color.red;
        
        [Header("Animation Settings")]
        [SerializeField] private float hideDuration = 0.3f;
        [SerializeField] private Ease hideEase = Ease.InBack;
        
        private HealthComponent _bossHealth;
        private float _maxHp;
        private float _currentHp;
        private CanvasGroup _canvasGroup;
        private RectTransform _rectTransform;
        private Tween _hideTween;
        
        private void Start()
        {
            
            // UI 참조 자동 찾기 (더 강력한 검색)
            if (hpBarImage == null)
            {
                // HPBar라는 이름의 자식 찾기
                var hpBarChild = transform.Find("HPBar");
                if (hpBarChild != null)
                {
                    hpBarImage = hpBarChild.GetComponent<Image>();
                    Debug.Log($"BossHealthBar: HPBar 자식에서 Image 찾음: {hpBarImage?.name ?? "null"}");
                }
                else
                {
                    // Image 컴포넌트가 있는 자식 찾기
                    var images = GetComponentsInChildren<Image>();
                    Debug.Log($"BossHealthBar: 자식에서 {images.Length}개의 Image 컴포넌트 발견");
                    if (images.Length > 0)
                    {
                        hpBarImage = images[0];

                    }
                }
            }

            
            // UI 컴포넌트 캐싱
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            _rectTransform = GetComponent<RectTransform>();
            
            // 초기에는 UI 숨기기
            _canvasGroup.alpha = 0f;
            _rectTransform.localScale = Vector3.zero;
            gameObject.SetActive(true);
            

            
            // 보스 찾기
            FindBoss();
        }
        
        private void Update()
        {
            if (_bossHealth == null)
            {
                FindBoss();
                return;
            }
            
            // HP가 변경되었을 때만 업데이트 (더 큰 임계값으로 최적화)
            if (Mathf.Abs(_currentHp - _bossHealth.Current) > 1f)
            {
                UpdateHealthBar();
            }
        }
        
        private float _lastBossCheckTime = 0f;
        private const float BOSS_CHECK_INTERVAL = 1f; // 1초마다 보스 체크
        
        private void FindBoss()
        {
            // 주기적으로만 보스 체크 (성능 최적화)
            if (Time.time - _lastBossCheckTime < BOSS_CHECK_INTERVAL)
                return;
                
            _lastBossCheckTime = Time.time;
            
            // Boss 태그로 먼저 찾기
            var bossObjects = GameObject.FindGameObjectsWithTag("Boss");
            if (bossObjects.Length > 0)
            {
                var bossHealth = bossObjects[0].GetComponent<HealthComponent>();
                if (bossHealth != null)
                {
                    // 기존 이벤트 구독 해제
                    if (_bossHealth != null)
                    {
                        _bossHealth.OnDied -= AnimateHide;
                    }
                    
                    _bossHealth = bossHealth;
                    _maxHp = _bossHealth.Max;
                    _currentHp = _bossHealth.Current;
                    
                    Debug.Log($"BossHealthBar: 보스 발견! HP: {_currentHp}/{_maxHp}");
                    
                    // 보스가 등장하면 UI 보이기
                    AnimateShow();
                    
                    // 초기 상태 설정
                    UpdateHealthBar();
                    
                    // 보스가 사망하면 UI 숨기기
                    _bossHealth.OnDied += AnimateHide;
                }
                else
                {
                    Debug.LogWarning("BossHealthBar: 보스에서 HealthComponent를 찾을 수 없습니다!");
                }
            }
            else
            {
                // 보스가 없으면 UI 숨기기
                if (_bossHealth != null)
                {
                    _bossHealth.OnDied -= AnimateHide;
                    _bossHealth = null;
                }
                AnimateHide();
            }
        }
        
        private void UpdateHealthBar()
        {
            if (_bossHealth == null) return;
            
            _currentHp = _bossHealth.Current;
            float healthPercent = _currentHp / _maxHp;
            
            // HP 바 애니메이션
            if (hpBarImage != null)
            {
                // 즉시 값 변경 (애니메이션 없이)
                hpBarImage.fillAmount = healthPercent;
                
                // HP에 따른 색상 변경 (즉시)
                Color targetColor = Color.Lerp(lowHpColor, fullHpColor, healthPercent);
                hpBarImage.color = targetColor;
                
                Debug.Log($"BossHealthBar: HP 업데이트 - {_currentHp:F0}/{_maxHp:F0} ({healthPercent:P0})");
            }
            else
            {
                Debug.LogError("BossHealthBar: hpBarImage가 null입니다! UI가 제대로 연결되지 않았습니다.");
            }
        }
        
        private void AnimateShow()
        {
            _hideTween?.Kill();
            
            // 즉시 UI 보이기 (애니메이션 없이)
            _canvasGroup.alpha = 1f;
            _rectTransform.localScale = Vector3.one;
            gameObject.SetActive(true);
            

        }
        
        private void AnimateHide()
        {
            _hideTween?.Kill();
            
            _hideTween = DOTween.Sequence()
                .Join(_canvasGroup.DOFade(0f, hideDuration).SetEase(hideEase).SetUpdate(true))
                .Join(_rectTransform.DOScale(Vector3.zero, hideDuration).SetEase(hideEase).SetUpdate(true));
        }
        

        

        
        private void OnDestroy()
        {
            // Tween 정리
            _hideTween?.Kill();
            
            // 이벤트 구독 해제
            if (_bossHealth != null)
            {
                _bossHealth.OnDied -= AnimateHide;
            }
        }
    }
}

