using UnityEngine;

namespace Project.Items
{
    // 인벤토리의 액티브 아이템들을 러너로 구동
    [RequireComponent(typeof(ItemInventory))]
    public sealed class ActiveItemsRunner : MonoBehaviour
    {
        private ItemInventory _inventory;
        private readonly System.Collections.Generic.List<IActiveItemBehaviour> _behaviours = new System.Collections.Generic.List<IActiveItemBehaviour>(16);
        private readonly System.Collections.Generic.List<GameObject> _spawned = new System.Collections.Generic.List<GameObject>(16);

        private void Awake()
        {
            _inventory = GetComponent<ItemInventory>();
            if (_inventory != null) _inventory.OnInventoryChanged += SyncSkills;
        }

        private void Start()
        {
            // 초기 플레이어 패시브 효과 설정
            UpdatePlayerPassiveEffects(_inventory);
            SyncSkills();
            
            // 러너 상태 모니터링 시작
            StartCoroutine(MonitorRunners());
        }
        
        private System.Collections.IEnumerator MonitorRunners()
        {
            while (true)
            {
                yield return new WaitForSeconds(5f); // 5초마다 체크
                
                // 파괴된 러너들 정리
                for (int i = _spawned.Count - 1; i >= 0; i--)
                {
                    if (_spawned[i] == null)
                    {
                        _spawned.RemoveAt(i);
                        Debug.LogWarning("[ActiveItemsRunner] 파괴된 러너 발견 - 정리됨");
                    }
                }
                
                // 러너 상태 로그
                if (_spawned.Count > 0)
                {
                    Debug.Log($"[ActiveItemsRunner] 러너 상태 - 활성 러너: {_spawned.Count}개");
                    for (int i = 0; i < _spawned.Count; i++)
                    {
                        if (_spawned[i] != null)
                        {
                            Debug.Log($"[ActiveItemsRunner] 러너 {i}: {_spawned[i].name} - 활성: {_spawned[i].activeInHierarchy}");
                        }
                    }
                }
                else
                {
                    Debug.LogWarning("[ActiveItemsRunner] 활성 러너가 없습니다!");
                }
            }
        }

        public void SyncSkills()
        {
            if (_inventory == null) return;
            
            Debug.Log($"[ActiveItemsRunner] SyncSkills 시작 - 인벤토리 아이템 수: {_inventory.Items.Count}");
            
            // cleanup existing
            _behaviours.Clear();
            for (int i = 0; i < _spawned.Count; i++)
            {
                if (_spawned[i] != null) Destroy(_spawned[i]);
            }
            _spawned.Clear();
            
            foreach (var it in _inventory.Items)
            {
                if (it?.definition is ActiveItemDefinition act)
                {
                    // runnerId 또는 itemId로 분기
                    var id = string.IsNullOrEmpty(act.runnerId) ? act.itemId : act.runnerId;
                    Debug.Log($"[ActiveItemsRunner] 액티브 아이템 발견 - ID: {id}, 레벨: {it.level}, 최대레벨: {act.maxLevel}");
                    
                    // 레벨별 효과 적용
                    var stats = ComputeStats(act, it.level);
                    if (id == "ClockLaser")
                    {
                        var go = new GameObject("ClockLaserRunner");
                        var runner = go.AddComponent<Project.Items.CompositeRunners.ClockLaserRunner>();
                        // ClockLaser의 반지름도 더 크게 설정
                        float clockRadius = Mathf.Max(4.0f, stats.radius * 1.3f);
                        runner.Configure(transform, clockRadius, stats.damage, 180f, 6, 0.25f);
                        _behaviours.Add(new ClockLaserAdapter(runner));
                        _spawned.Add(go);
                    }
                    else if (id == "BuzzsawOrbit")
                    {
                        var go = new GameObject("BuzzsawOrbitRunner");
                        var runner = go.AddComponent<Project.Items.CompositeRunners.BuzzsawOrbitRunner>();
                        // BuzzsawOrbit의 반지름도 더 크게 설정
                        runner.Configure(transform, radius: 4.5f, dps: 90f, rotSpeedDeg: 220f, segments: 3, hitRadius: 0.35f);
                        _behaviours.Add(new ClockLaserAdapter(null)); // adapter not required, runner self-updates
                        _spawned.Add(go);
                    }
                    else if (id == "ThunderNova")
                    {
                        var go = new GameObject("ThunderNovaRunner");
                        var runner = go.AddComponent<Project.Items.CompositeRunners.ThunderNovaRunner>();
                        if (act is CompositeItemDefinition compositeDef)
                        {
                            runner.Configure(transform, compositeDef.GetStats());
                        }
                        _behaviours.Add(new ClockLaserAdapter(null));
                        _spawned.Add(go);
                    }
                    else if (id == "PhantomBlade")
                    {
                        var go = new GameObject("PhantomBladeRunner");
                        var runner = go.AddComponent<Project.Items.CompositeRunners.PhantomBladeRunner>();
                        if (act is CompositeItemDefinition compositeDef)
                        {
                            runner.Configure(transform, compositeDef.GetStats());
                        }
                        _behaviours.Add(new ClockLaserAdapter(null));
                        _spawned.Add(go);
                    }
                    else if (id == "PlasmaOrb")
                    {
                        var go = new GameObject("PlasmaOrbRunner");
                        var runner = go.AddComponent<Project.Items.CompositeRunners.PlasmaOrbRunner>();
                        if (act is CompositeItemDefinition compositeDef)
                        {
                            runner.Configure(transform, compositeDef.GetStats());
                        }
                        _behaviours.Add(new ClockLaserAdapter(null));
                        _spawned.Add(go);
                    }
                    else if (id == "VoidRift")
                    {
                        var go = new GameObject("VoidRiftRunner");
                        var runner = go.AddComponent<Project.Items.CompositeRunners.VoidRiftRunner>();
                        if (act is CompositeItemDefinition compositeDef)
                        {
                            runner.Configure(transform, compositeDef.GetStats());
                        }
                        _behaviours.Add(new ClockLaserAdapter(null));
                        _spawned.Add(go);
                    }
                    else if (id == "SuperNova")
                    {
                        var go = new GameObject("SuperNovaRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.NovaRunner>();
                        r.Configure(transform, radius: stats.radius * 1.6f, damage: stats.damage * 1.6f, cooldown: Mathf.Max(0.4f, stats.cooldown * 0.8f));
                        _spawned.Add(go);
                    }
                    else if (id == "HunterDrones")
                    {
                        var go = new GameObject("HunterDronesRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.SentinelOrbRunner>();
                        float targetRange = Mathf.Max(18f, stats.radius * 7f);
                        r.Configure(transform, orbitRadius: 3.8f, damage: stats.damage * 1.2f, fireCooldown: Mathf.Max(0.2f, stats.cooldown * 0.75f), droneCount: 2, orbitSpeedDeg: 60f, maxTargetRange: targetRange, projectileSpeed: 34f);
                        _spawned.Add(go);
                    }
                    else if (id == "StormChain")
                    {
                        var go = new GameObject("StormChainRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.ChainSeekerRunner>();
                        r.Configure(transform, damage: stats.damage * 1.2f, cooldown: Mathf.Max(0.7f, stats.cooldown * 0.85f), searchRadius: 12f, chainRadius: 6f, maxChains: 6, falloff: 0.75f);
                        _spawned.Add(go);
                    }
                    else if (id == "EventHorizon")
                    {
                        var go = new GameObject("EventHorizonRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.GravityWellRunner>();
                        r.Configure(transform, radius: stats.radius * 1.3f, dps: stats.damage * 1.1f, duration: 3.5f, cooldown: Mathf.Max(1.0f, stats.cooldown * 0.9f), slowMultiplier: 0.4f, slowDuration: 3.0f);
                        _spawned.Add(go);
                    }
                    else if (id == "PinballField")
                    {
                        var go = new GameObject("PinballFieldRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.BounceBoxRunner>();
                        r.Configure(transform, damage: stats.damage, cooldown: Mathf.Max(0.2f, stats.cooldown * 0.8f), range: 5.5f);
                        _spawned.Add(go);
                    }
                    else if (id == "ReaperScythe")
                    {
                        var go = new GameObject("ReaperScytheRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.BoomerangRunner>();
                        r.Configure(transform, damage: stats.damage * 1.3f, cooldown: Mathf.Max(0.3f, stats.cooldown * 0.8f), maxDistance: Mathf.Max(10f, stats.radius * Project.Progression.GlobalStats.AttackDistanceMul * 1.8f), speed: 16f * Project.Progression.GlobalStats.ProjectileSpeedMul);
                        _spawned.Add(go);
                    }
                    else if (id == "QuickDraw")
                    {
                        var go = new GameObject("QuickDrawRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.SwordSlashRunner>();
                        r.Configure(transform, damage: stats.damage * 1.1f, cooldown: Mathf.Max(0.2f, stats.cooldown * 0.6f), radius: stats.radius * 1.2f, angleDeg: 100f);
                        _spawned.Add(go);
                    }
                    else if (id == "ClusterBombs")
                    {
                        var go = new GameObject("ClusterBombsRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.BombTrailRunner>();
                        r.Configure(transform, damage: stats.damage * 1.4f, cooldown: Mathf.Max(0.25f, stats.cooldown * 0.6f), triggerRadius: 1.1f, explosionRadius: Mathf.Max(2.2f, stats.radius * 1.4f));
                        _spawned.Add(go);
                    }
                    else if (id == "TurboPickaxe")
                    {
                        var go = new GameObject("TurboPickaxeRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.PickaxeRunner>();
                        r.Configure(transform, damage: stats.damage * 1.15f, speed: 14f * Project.Progression.GlobalStats.ProjectileSpeedMul, roamRadius: 14f, bounceRandomness: 45f);
                        _spawned.Add(go);
                    }
                    else if (id == "NovaPulse")
                    {
                        var go = new GameObject("NovaRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.NovaRunner>();
                        r.Configure(transform, stats.radius, stats.damage, stats.cooldown);
                        
                        // 러너 보호 설정
                        DontDestroyOnLoad(go);
                        go.transform.SetParent(transform);
                        
                        _spawned.Add(go);
                    }
                    else if (id == "OrbitalBlade")
                    {
                        var go = new GameObject("OrbitalRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.OrbitalRunner>();
                        // 반지름을 더 크게 설정 (기본 radius의 1.5배)
                        float orbitRadius = Mathf.Max(4.5f, stats.radius * 1.5f);
                        r.Configure(transform, orbitRadius, stats.damage, 360f, 2, 0.35f);
                        
                        // 러너 보호 설정
                        DontDestroyOnLoad(go);
                        go.transform.SetParent(transform);
                        
                        _spawned.Add(go);
                    }
                    else if (id == "ArcBarrage")
                    {
                        var go = new GameObject("BarrageRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.BarrageRunner>();
                        r.Configure(transform, bullets: 3, spreadDeg: 10f, cooldown: stats.cooldown, damage: stats.damage);
                        _spawned.Add(go);
                    }
                    else if (id == "Laser")
                    {
                        var go = new GameObject("LaserRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.LaserRunner>();
                        r.Configure(transform, damage: stats.damage, cooldown: stats.cooldown, range: stats.radius);
                        ProtectRunner(go);
                        _spawned.Add(go);
                    }
                    else if (id == "SentinelOrb")
                    {
                        var go = new GameObject("SentinelOrbRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.SentinelOrbRunner>();
                        // 기본 파라미터 조정: 반경 3.6, 드론 2, 궤도속도 45도/초 (느리게), 발사쿨 def.cooldown, 탄속 18 (24f -> 18f)
                        // 타겟 사거리는 레벨 기반 stats.radius를 반영(확장)
                        float targetRange = Mathf.Max(12f, stats.radius * 6f);
                        r.Configure(transform, orbitRadius: 3.6f, damage: stats.damage, fireCooldown: stats.cooldown, droneCount: 2, orbitSpeedDeg: 45f, maxTargetRange: targetRange, projectileSpeed: 18f);
                        _spawned.Add(go);
                    }
                    else if (id == "GravityWell")
                    {
                        var go = new GameObject("GravityWellRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.GravityWellRunner>();
                        r.Configure(transform, radius: stats.radius, dps: stats.damage, duration: 2f, cooldown: stats.cooldown, slowMultiplier: 0.5f, slowDuration: 2.0f);
                        _spawned.Add(go);
                    }
                    else if (id == "ChainSeeker")
                    {
                        var go = new GameObject("ChainSeekerRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.ChainSeekerRunner>();
                        // 기본 파라미터: 탐색 8m, 체인 4m, 최대 4체인, 폴오프 0.7
                        r.Configure(transform, damage: stats.damage, cooldown: Mathf.Max(0.8f, stats.cooldown), searchRadius: 8f, chainRadius: 4f, maxChains: 4, falloff: 0.7f);
                        _spawned.Add(go);
                    }
                    else if (id == "BounceBox")
                    {
                        var go = new GameObject("BounceBoxRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.BounceBoxRunner>();
                        // 기본 파라미터: 박스 범위 4, 쿨타임 stats.cooldown
                        r.Configure(transform, damage: stats.damage, cooldown: stats.cooldown, range: 4f);
                        _spawned.Add(go);
                    }
                    else if (id == "Boomerang")
                    {
                        var go = new GameObject("BoomerangRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.BoomerangRunner>();
                        r.Configure(transform, damage: stats.damage, cooldown: stats.cooldown, maxDistance: Mathf.Max(6f, stats.radius * Project.Progression.GlobalStats.AttackDistanceMul), speed: 10f * Project.Progression.GlobalStats.ProjectileSpeedMul, sizeMultiplier: Project.Progression.GlobalStats.AttackRangeMul);
                        _spawned.Add(go);
                    }
                    else if (id == "SwordSlash")
                    {
                        var go = new GameObject("SwordSlashRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.SwordSlashRunner>();
                        r.Configure(transform, damage: stats.damage, cooldown: stats.cooldown, radius: stats.radius * Project.Progression.GlobalStats.AttackRangeMul, angleDeg: 70f);
                        _spawned.Add(go);
                    }
                    else if (id == "Bomb")
                    {
                        var go = new GameObject("BombTrailRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.BombTrailRunner>();
                        r.Configure(transform, damage: stats.damage, cooldown: Mathf.Max(0.35f, stats.cooldown * 0.6f), triggerRadius: 1.1f, explosionRadius: Mathf.Max(1.8f, stats.radius));
                        _spawned.Add(go);
                    }
                    else if (id == "Pickaxe")
                    {
                        var go = new GameObject("PickaxeRunner");
                        var r = go.AddComponent<Project.Items.ActiveRunners.PickaxeRunner>();
                        r.Configure(transform, damage: stats.damage, speed: 9f * Project.Progression.GlobalStats.ProjectileSpeedMul, roamRadius: 12f, bounceRandomness: 30f, sizeMultiplier: Project.Progression.GlobalStats.AttackRangeMul);
                        _spawned.Add(go);
                    }
                }
            }
        }

        // 패시브 아이템의 플레이어 관련 효과를 실시간으로 계산
        public static void UpdatePlayerPassiveEffects(ItemInventory inventory)
        {
            if (inventory == null) return;
            
            // 전역 스탯 초기화
            Project.Progression.GlobalStats.PickupRange = 2.5f; // 기본값
            Project.Progression.GlobalStats.MaxHpMul = 1f;
            Project.Progression.GlobalStats.ArmorAdd = 0f;
            Project.Progression.GlobalStats.RegenPerSec = 0f;
            Project.Progression.GlobalStats.XpGainMul = 1f;
            Project.Progression.GlobalStats.SkillDamageMul = 1f;
            Project.Progression.GlobalStats.SkillCooldownMul = 1f;
            Project.Progression.GlobalStats.AttackRangeMul = 1f;
            Project.Progression.GlobalStats.PlayerMoveSpeedMul = 1f;
            Project.Progression.GlobalStats.ProjectileCountAdd = 0;
            Project.Progression.GlobalStats.ProjectileSpeedMul = 1f;
            Project.Progression.GlobalStats.EffectDurationMul = 1f;
            
            // 모든 패시브 아이템의 효과를 누적 적용
            foreach (var item in inventory.Items)
            {
                if (item.definition is PassiveItemDefinition)
                {
                    var bonus = item.GetPassiveBonus();
                    if (bonus.HasValue)
                    {
                        var b = bonus.Value;
                        if (b.pickupRangeAdd != 0f) Project.Progression.GlobalStats.PickupRange += b.pickupRangeAdd;
                        if (b.maxHpMul != 0f) Project.Progression.GlobalStats.MaxHpMul *= (1f + b.maxHpMul);
                        if (b.armorAdd != 0f) Project.Progression.GlobalStats.ArmorAdd += b.armorAdd;
                        if (b.regenAdd != 0f) Project.Progression.GlobalStats.RegenPerSec += b.regenAdd;
                        if (b.xpGainMul != 0f) Project.Progression.GlobalStats.XpGainMul *= (1f + b.xpGainMul);
                        
                        // 전역 스탯 업그레이드 적용
                        if (b.damageMul != 0f) Project.Progression.GlobalStats.SkillDamageMul *= (1f + b.damageMul);
                        if (b.cooldownMul != 0f) 
                        {
                            Project.Progression.GlobalStats.SkillCooldownMul *= (1f - b.cooldownMul);
                            Project.Progression.GlobalStats.SkillCooldownMul = Mathf.Max(0.1f, Project.Progression.GlobalStats.SkillCooldownMul);
                        }
                        if (b.attackRangeMul != 0f) Project.Progression.GlobalStats.AttackRangeMul *= (1f + b.attackRangeMul);
                        if (b.moveSpeedAdd != 0f) Project.Progression.GlobalStats.PlayerMoveSpeedMul += b.moveSpeedAdd;
                        if (b.projectileCountAdd != 0) Project.Progression.GlobalStats.ProjectileCountAdd += b.projectileCountAdd;
                        if (b.projectileSpeedMul != 0f) Project.Progression.GlobalStats.ProjectileSpeedMul *= (1f + b.projectileSpeedMul);
                        if (b.durationMul != 0f) Project.Progression.GlobalStats.EffectDurationMul *= (1f + b.durationMul);
                    }
                }
            }
            
            // SyncSkills 완료

        }
        
        // 러너 보호 설정 헬퍼 메서드
        private void ProtectRunner(GameObject runner)
        {
            if (runner != null)
            {
                DontDestroyOnLoad(runner);
                runner.transform.SetParent(transform);
                runner.name = $"{runner.name}_Protected";
            }
        }

        private (float damage, float radius, float cooldown) ComputeStats(ActiveItemDefinition def, int level)
        {
            float damage = def.baseDamage;
            float radius = def.baseRange;
            float cooldown = def.baseCooldown;
            int lvl = Mathf.Max(1, level);
            
            // 액티브 아이템 자체 강화 적용
            if (def.damageMulPerLevel != null)
            {
                for (int i = 0; i < Mathf.Min(lvl - 1, def.damageMulPerLevel.Length); i++)
                {
                    float m = def.damageMulPerLevel[i]; if (m == 0f) m = 1f;
                    damage *= m;
                }
            }
            if (def.radiusMulPerLevel != null)
            {
                for (int i = 0; i < Mathf.Min(lvl - 1, def.radiusMulPerLevel.Length); i++)
                {
                    float m = def.radiusMulPerLevel[i]; if (m == 0f) m = 1f;
                    radius *= m;
                }
            }
            if (def.cooldownMulPerLevel != null)
            {
                // 쿨다운 감소를 누적 곱셈 대신 누적 감소로 변경
                float totalCooldownReduction = 0f;
                for (int i = 0; i < Mathf.Min(lvl - 1, def.cooldownMulPerLevel.Length); i++)
                {
                    float reduction = def.cooldownMulPerLevel[i];
                    if (reduction < 0f) // 음수는 감소량
                    {
                        totalCooldownReduction += Mathf.Abs(reduction);
                    }
                }
                // 최대 70%까지 감소 가능
                totalCooldownReduction = Mathf.Min(0.7f, totalCooldownReduction);
                cooldown *= (1f - totalCooldownReduction);
                cooldown = Mathf.Max(0.1f, cooldown);
            }
            
            // 패시브 아이템 효과 실시간 계산
            float passiveDamageMul = 1f;
            float passiveCooldownMul = 1f;
            float passiveRadiusMul = 1f;
            
            if (_inventory != null)
            {
                foreach (var item in _inventory.Items)
                {
                    if (item.definition is PassiveItemDefinition)
                    {
                        var bonus = item.GetPassiveBonus();
                        if (bonus.HasValue)
                        {
                            var b = bonus.Value;
                            if (b.damageMul != 0f) passiveDamageMul *= (1f + b.damageMul);
                            if (b.cooldownMul != 0f) passiveCooldownMul *= (1f - b.cooldownMul);
                            if (b.attackRangeMul != 0f) passiveRadiusMul *= (1f + b.attackRangeMul);
                        }
                    }
                }
            }
            
            // 패시브 효과 적용
            damage *= passiveDamageMul;
            cooldown *= Mathf.Max(0.1f, passiveCooldownMul); // 최소 쿨다운 제한
            radius *= passiveRadiusMul;
            
            // 전역 스탯 적용 (SkillDamageMul, SkillCooldownMul, AttackRangeMul)
            damage *= Project.Progression.GlobalStats.SkillDamageMul;
            cooldown *= Project.Progression.GlobalStats.SkillCooldownMul;
            radius *= Project.Progression.GlobalStats.AttackRangeMul;
            

            
            return (damage, radius, cooldown);
        }
    }

    internal sealed class ClockLaserAdapter : IActiveItemBehaviour
    {
        private readonly Project.Items.CompositeRunners.ClockLaserRunner _runner;
        public ClockLaserAdapter(Project.Items.CompositeRunners.ClockLaserRunner runner) { _runner = runner; }
        public void Initialize(Transform owner, ActiveItemDefinition def, ItemInstance instance) { }
        public void Tick(float dt) { /* runner drives itself in Update */ }
        public void OnLevelChanged(int newLevel) { }
    }
}


