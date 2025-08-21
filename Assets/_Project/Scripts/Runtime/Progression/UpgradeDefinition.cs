using UnityEngine;
// using Project.Skills; // 레거시 제거

namespace Project.Progression
{
    public enum UpgradeStatType
    {
        PlayerMoveSpeed,
        SkillDamageAll,
        SkillCooldownAll,
        SkillRadiusAll,
        PickupRange,
        DroneCount
    }

    public enum UpgradeType { Stat }

    [CreateAssetMenu(menuName = "Defs/UpgradeDefinition", fileName = "UpgradeDefinition")]
    public sealed class UpgradeDefinition : ScriptableObject
    {
        public string upgradeId;
        public string displayName;
        public UpgradeType type = UpgradeType.Stat;
        public UpgradeStatType statType;
        public float value;
        public int maxStack = 5;
        // 레거시 GainSkill 제거
    }
}


