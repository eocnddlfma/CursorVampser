using System.Linq;
using UnityEngine;

namespace Project.Items
{
    public sealed class ItemSynthesisSystem : MonoBehaviour
    {
        [SerializeField] private ItemInventory inventory;
        [SerializeField] private CompositeItemDefinition[] composites; // 카탈로그에서 주입

        public bool CanSynthesize(out CompositeItemDefinition result)
        {
            result = null;
            if (inventory == null) inventory = GetComponent<ItemInventory>();
            if (inventory == null) return false;

            foreach (var comp in composites)
            {
                if (comp == null) continue;
                var act = inventory.Find(comp.originActiveId);
                var pas = inventory.Find(comp.originPassiveId);
                if (act != null && pas != null && act.level >= act.definition.maxLevel && pas.level >= pas.definition.maxLevel)
                {
                    result = comp; return true;
                }
            }
            return false;
        }

        public bool TrySynthesize(CompositeItemDefinition comp)
        {
            if (inventory == null || comp == null) return false;
            // 기존 액티브 제거(패시브 유지)
            var act = inventory.Items.FirstOrDefault(i => i.definition != null && i.definition.itemId == comp.originActiveId);
            var pas = inventory.Items.FirstOrDefault(i => i.definition != null && i.definition.itemId == comp.originPassiveId);
            if (act == null || pas == null) return false;
            if (act.level < act.definition.maxLevel || pas.level < pas.definition.maxLevel) return false;

            // 간단 제거: 새 리스트로 재구성(실제 구현에서는 Remove API 제공)
            var list = inventory.Items.ToList();
            list.Remove(act);
            // 인벤토리에 직접 접근 Setter 없으므로, 실사용에서는 별도 Remove/Replace API 추가 권장
            // 여기서는 합성 성공 신호만 반환하고, PickerUI가 교체(Add composite, remove active)를 수행하도록 설계
            return true;
        }

        public void SetComposites(CompositeItemDefinition[] list)
        {
            composites = list;
        }
    }
}


