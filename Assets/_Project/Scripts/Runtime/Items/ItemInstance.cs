using UnityEngine;

namespace Project.Items
{
    public sealed class ItemInstance
    {
        public readonly ItemDefinition definition;
        public int level;

        public ItemInstance(ItemDefinition definition, int level)
        {
            this.definition = definition;
            this.level = Mathf.Max(1, level);
            // 패시브 아이템은 전역 스탯을 직접 수정하지 않음
            // 대신 ActiveItemsRunner에서 실시간으로 계산
        }

        // 패시브 아이템의 현재 레벨에 따른 보너스를 반환
        public PassiveItemDefinition.LevelBonus? GetPassiveBonus()
        {
            if (definition is PassiveItemDefinition pass)
            {
                int idx = Mathf.Clamp(level - 1, 0, pass.bonuses.Length - 1);
                return pass.bonuses[idx];
            }
            return null;
        }

        // 레거시 메서드 - 더 이상 사용하지 않음
        public void ApplyLevelEffects()
        {
            // 패시브 아이템은 전역 스탯을 직접 수정하지 않음
            // ActiveItemsRunner에서 실시간으로 계산하도록 변경
        }
    }
}


