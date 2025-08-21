using System.Collections.Generic;
using Project.Items;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

namespace Project.UI
{
    public sealed class ItemHudUI : MonoBehaviour
    {
        [SerializeField] private ItemInventory inventory;
        [SerializeField] private RectTransform container;
        [SerializeField] private GameObject slotPrefab; // Image + level badge(Text)
        
        [Header("Animation Settings")]
        [SerializeField] private float slotAppearDuration = 0.3f;
        [SerializeField] private float slotAppearDelay = 0.05f;
        [SerializeField] private Ease slotAppearEase = Ease.OutBack;

        private readonly List<GameObject> _slots = new List<GameObject>(16);
        private Sequence _refreshSequence;

        private void Awake()
        {
            if (inventory == null) inventory = UnityEngine.Object.FindFirstObjectByType<ItemInventory>();
            if (inventory != null) inventory.OnInventoryChanged += Refresh;
            Refresh();
        }

        public void Refresh()
        {
            if (inventory == null || container == null || slotPrefab == null) return;
            
            // 기존 애니메이션 정리
            _refreshSequence?.Kill();
            
            // 기존 슬롯들 제거
            foreach (var go in _slots) if (go != null) Destroy(go);
            _slots.Clear();
            
            // 새 슬롯들 생성
            var newSlots = new List<GameObject>();
            foreach (var it in inventory.Items)
            {
                var go = Instantiate(slotPrefab, container);
                var img = go.GetComponentInChildren<Image>(true);
                var txt = go.GetComponentInChildren<TMPro.TMP_Text>(true);
                
                if (img != null && it.definition != null && it.definition.icon != null) 
                {
                    img.sprite = it.definition.icon;
                    img.gameObject.SetActive(true);
                }
                else if (img != null)
                {
                    img.gameObject.SetActive(false);
                }
                
                if (txt != null) txt.text = it.level.ToString();
                
                // 초기 상태 설정 (애니메이션용)
                var rectTransform = go.GetComponent<RectTransform>();
                if (rectTransform != null)
                {
                    rectTransform.localScale = Vector3.zero;
                }
                
                newSlots.Add(go);
                _slots.Add(go);
            }
            
            // 빈 슬롯들도 표시 (최대 슬롯 수까지)
            var emptySlots = new List<GameObject>();
            for (int i = inventory.Items.Count; i < inventory.MaxTotalSlots; i++)
            {
                var go = Instantiate(slotPrefab, container);
                var img = go.GetComponentInChildren<Image>(true);
                var txt = go.GetComponentInChildren<TMPro.TMP_Text>(true);
                
                if (img != null)
                {
                    img.sprite = null;
                    img.color = new Color(0.3f, 0.3f, 0.3f, 0.5f); // 빈 슬롯 색상
                    img.gameObject.SetActive(true);
                }
                
                if (txt != null) txt.text = "";
                
                var rectTransform = go.GetComponent<RectTransform>();
                if (rectTransform != null)
                {
                    rectTransform.localScale = Vector3.zero;
                }
                
                emptySlots.Add(go);
                _slots.Add(go);
            }
            
            // 순차 애니메이션 (기존 슬롯들 먼저, 그 다음 빈 슬롯들)
            AnimateSlots(newSlots, emptySlots);
        }
        
        private void AnimateSlots(List<GameObject> filledSlots, List<GameObject> emptySlots)
        {
            _refreshSequence = DOTween.Sequence();
            
            // 기존 아이템 슬롯들 먼저 애니메이션
            for (int i = 0; i < filledSlots.Count; i++)
            {
                var slot = filledSlots[i];
                if (slot != null)
                {
                    var rectTransform = slot.GetComponent<RectTransform>();
                    if (rectTransform != null)
                    {
                        _refreshSequence.Insert(i * slotAppearDelay, 
                            rectTransform.DOScale(Vector3.one, slotAppearDuration)
                                .SetEase(slotAppearEase)
                                .SetUpdate(true));
                    }
                }
            }
            
            // 빈 슬롯들 애니메이션 (기존 슬롯들 다음에)
            for (int i = 0; i < emptySlots.Count; i++)
            {
                var slot = emptySlots[i];
                if (slot != null)
                {
                    var rectTransform = slot.GetComponent<RectTransform>();
                    if (rectTransform != null)
                    {
                        _refreshSequence.Insert((filledSlots.Count + i) * slotAppearDelay, 
                            rectTransform.DOScale(Vector3.one, slotAppearDuration)
                                .SetEase(slotAppearEase)
                                .SetUpdate(true));
                    }
                }
            }
        }
        
        private void OnDestroy()
        {
            // Tween 정리
            _refreshSequence?.Kill();
        }
    }
}


