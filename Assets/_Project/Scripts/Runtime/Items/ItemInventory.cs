using System.Collections.Generic;
using UnityEngine;

namespace Project.Items
{
    public sealed class ItemInventory : MonoBehaviour
    {
        [SerializeField] private int maxTotalSlots = 8; // 사용자 요구사항

        private readonly List<ItemInstance> _items = new List<ItemInstance>(16);

        public IReadOnlyList<ItemInstance> Items => _items;
        public int MaxTotalSlots => maxTotalSlots;

        public bool IsFull => _items.Count >= maxTotalSlots;

        public System.Action OnInventoryChanged;

        public ItemInstance Find(string itemId)
        {
            return _items.Find(i => i.definition != null && i.definition.itemId == itemId);
        }

        public bool Has(string itemId) => Find(itemId) != null;

        public bool TryAdd(ItemDefinition def, out ItemInstance inst)
        {
            inst = null;
            if (def == null) return false;
            if (IsFull) return false;
            if (Has(def.itemId)) return false;
            inst = new ItemInstance(def, 1);
            _items.Add(inst);
            OnInventoryChanged?.Invoke();
            // 패시브 아이템이 추가되면 플레이어 효과 업데이트
            if (def is PassiveItemDefinition)
            {
                ActiveItemsRunner.UpdatePlayerPassiveEffects(this);
            }
            return true;
        }

        public bool TryLevelUp(string itemId)
        {
            var it = Find(itemId); 
            if (it == null) return false;
            if (it.level >= it.definition.maxLevel) return false;
            
            it.level += 1;
            
            Debug.Log($"[ItemInventory] 아이템 강화 - {itemId}, 레벨: {it.level}/{it.definition.maxLevel}");
            
            // ApplyLevelEffects() 제거 - 패시브 효과는 실시간으로 계산됨
            OnInventoryChanged?.Invoke();
            // 패시브 아이템이 강화되면 플레이어 효과 업데이트
            if (it.definition is PassiveItemDefinition)
            {
                ActiveItemsRunner.UpdatePlayerPassiveEffects(this);
            }
            return true;
        }

        public bool Remove(string itemId)
        {
            var it = Find(itemId); if (it == null) return false;
            _items.Remove(it);
            OnInventoryChanged?.Invoke();
            return true;
        }

        // 합성: 기존 액티브 제거 후 합성 아이템 추가 + 슬롯 1칸 증가
        public bool ReplaceActiveWithComposite(CompositeItemDefinition comp)
        {
            if (comp == null) return false;
            
            Debug.Log($"[ItemInventory] 합성 시작 - {comp.itemId}, 원본 액티브: {comp.originActiveId}");
            
            // remove active origin
            var act = Find(comp.originActiveId);
            if (act == null) 
            {
                Debug.LogWarning($"[ItemInventory] 원본 액티브 아이템을 찾을 수 없음: {comp.originActiveId}");
                return false;
            }
            
            _items.Remove(act);
            Debug.Log($"[ItemInventory] 원본 액티브 제거됨: {comp.originActiveId}");
            
            // add composite with level 5
            var inst = new ItemInstance(comp, 5); // 합성 아이템은 5레벨로 생성
            _items.Add(inst);
            
            Debug.Log($"[ItemInventory] 합성 아이템 추가됨: {comp.itemId}, 레벨: {inst.level}");
            
            // 합성 성공 시 슬롯 1칸 증가
            maxTotalSlots += 1;
            
            OnInventoryChanged?.Invoke();
            Debug.Log($"[ItemInventory] 합성 완료 - 현재 아이템 수: {_items.Count}, 최대 슬롯: {maxTotalSlots}");
            
            return true;
        }
    }
}


