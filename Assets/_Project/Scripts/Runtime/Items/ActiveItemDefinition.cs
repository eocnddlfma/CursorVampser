using UnityEngine;

namespace Project.Items
{
    [CreateAssetMenu(menuName = "Items/Active", fileName = "ActiveItem")]
    public class ActiveItemDefinition : ItemDefinition
    {
        public override ItemKind Kind => ItemKind.Active;

        [Header("Base Stats")]
        public float baseDamage = 10f;
        public float baseCooldown = 1f;
        public float baseRange = 3f;

        [Header("Per Level Effects")] // 간단: 누적 배율/가산
        public float[] damageMulPerLevel;   // length = maxLevel, 1.0=동일
        public float[] radiusMulPerLevel;
        public float[] cooldownMulPerLevel; // 1.0=동일 (전역 배율과 곱)

        [Header("Binding")] 
        public string runnerId; // 기존 스킬 클래스 매핑 키(예: NovaPulse, ArcBarrage)
    }
}


