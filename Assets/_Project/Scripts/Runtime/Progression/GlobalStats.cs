using UnityEngine;

namespace Project.Progression
{
    public static class GlobalStats
    {
        public static float PlayerMoveSpeedMul = 1f;
        public static float SkillDamageMul = 1f;
        public static float SkillCooldownMul = 1f;
        // public static float SkillRadiusMul = 1f; // RadiusUp 제거로 비사용
        public static float PickupRange = 2.5f;
        // 확장 글로벌 스탯
        public static float MaxHpMul = 1f;
        public static float ArmorAdd = 0f;
        public static float RegenPerSec = 0f;
        public static float AttackRangeMul = 1f;
        public static float AttackDistanceMul = 1f;
        public static float ProjectileSpeedMul = 1f;
        public static float EffectDurationMul = 1f;
        public static int ProjectileCountAdd = 0;
        public static float XpGainMul = 1f;
        // 시간 기반 경험치 배율
        public static float TimeBasedXpMul = 1f;
        // Sentinel 전용 강화 외에는 사용하지 않음(전역 드론 보너스 제거)

        public static void ApplyUpgrade(UpgradeDefinition up)
        {
            if (up.type == UpgradeType.Stat)
            {
                switch (up.statType)
                {
                    case UpgradeStatType.PlayerMoveSpeed: PlayerMoveSpeedMul *= 1f + up.value; break;
                    case UpgradeStatType.SkillDamageAll: SkillDamageMul *= 1f + up.value; break;
                    case UpgradeStatType.SkillCooldownAll: 
                        SkillCooldownMul *= 1f - up.value; 
                        // 최소 쿨다운 배율 제한 (0.1 = 최대 90% 감소)
                        SkillCooldownMul = Mathf.Max(0.1f, SkillCooldownMul);
                        break;
                    case UpgradeStatType.SkillRadiusAll: AttackRangeMul *= 1f + up.value; break; // RadiusUp 대체
                    case UpgradeStatType.PickupRange: PickupRange += up.value; break;
                    case UpgradeStatType.DroneCount:
                        // 드론 증가는 Sentinel 전용 강화에서만 처리. 전역 스탯에서는 무시.
                        break;
                }
            }
            // GainSkill 레거시 경로 제거(아이템 시스템으로 대체)
        }

        // 시간 기반 경험치 배율은 WaveManager의 AnimationCurve로 관리됨

        // 레거시 지원 제거됨
        private static void GrantSkillToPlayer(object _)
        {
            // 레거시 코드 제거
        }
    }
}


