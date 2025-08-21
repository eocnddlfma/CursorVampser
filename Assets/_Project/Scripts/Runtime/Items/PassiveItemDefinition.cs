using UnityEngine;

namespace Project.Items
{
    [CreateAssetMenu(menuName = "Items/Passive", fileName = "PassiveItem")]
    public sealed class PassiveItemDefinition : ItemDefinition
    {
        public override ItemKind Kind => ItemKind.Passive;

        [System.Serializable]
        public struct LevelBonus
        {
            public float damageMul;    // +% 누적 (1.0 = +0%)
            public float radiusMul;    // +%
            public float cooldownMul;  // -% (0.9 = -10%)
            public float moveSpeedAdd; // +m/s
            public float pickupRangeAdd; // +m
			// 확장 스탯
			public float maxHpMul;          // Max HP 배수(1.1 = +10%)
			public float armorAdd;          // 방어력 가산(+)
			public float regenAdd;          // 초당 회복(+)
			public float attackRangeMul;    // 타겟팅 사거리 배수
			public float attackDistanceMul; // 공격 거리/사정거리 배수(옵션)
			public float projectileSpeedMul;// 투사체 속도 배수
			public float durationMul;       // 아이템/효과 지속시간 배수
			public int projectileCountAdd;  // 투사체 추가 개수(+)
			public float xpGainMul;         // 경험치 획득 배수
        }

        public LevelBonus[] bonuses; // length = maxLevel
    }
}



