using UnityEngine;

namespace Project.Items
{
    [CreateAssetMenu(menuName = "Items/Composite", fileName = "CompositeItem")]
    public sealed class CompositeItemDefinition : ActiveItemDefinition
    {
        public override ItemKind Kind => ItemKind.Composite;
        
        [Header("Recipe Origin")]
        public string originActiveId;
        public string originPassiveId;

        [Header("Runner Prefab (optional)")]
        public GameObject runnerPrefab;
        public float runnerRadius = 3.0f;
        public float runnerDps = 80f;
        public float runnerRotSpeedDeg = 180f;
        public int runnerSegments = 6;
        public float runnerHitRadius = 0.25f;
        
        // 추가 러너 설정들
        public float runnerStunDuration = 1.0f;
        public int runnerChainCount = 3;
        public float runnerCritChance = 0.25f;
        public float runnerCritMultiplier = 2.0f;
        public int runnerInvisible = 0;
        public float runnerBurnDuration = 3.0f;
        public float runnerBurnDps = 5f;
        public int runnerOrbCount = 2;
        public float runnerPullForce = 10.0f;
        public float runnerDuration = 2.0f;
        public float runnerExplosionDamage = 30f;
        
        [System.Serializable]
        public class Stats
        {
            public float radius;
            public float dps;
            public float cooldown;
            public float stunDuration;
            public int chainCount;
            public float critChance;
            public float critMultiplier;
            public int invisible;
            public float burnDuration;
            public float burnDps;
            public int orbCount;
            public float pullForce;
            public float duration;
            public float explosionDamage;
        }
        
        public Stats GetStats()
        {
            return new Stats
            {
                radius = runnerRadius,
                dps = runnerDps,
                cooldown = baseCooldown,
                stunDuration = runnerStunDuration,
                chainCount = runnerChainCount,
                critChance = runnerCritChance,
                critMultiplier = runnerCritMultiplier,
                invisible = runnerInvisible,
                burnDuration = runnerBurnDuration,
                burnDps = runnerBurnDps,
                orbCount = runnerOrbCount,
                pullForce = runnerPullForce,
                duration = runnerDuration,
                explosionDamage = runnerExplosionDamage
            };
        }
    }
}


