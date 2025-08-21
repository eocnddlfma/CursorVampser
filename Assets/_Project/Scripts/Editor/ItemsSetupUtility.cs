using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Project.Items;
using TMPro;
using UnityEngine.TextCore.LowLevel;
using System.Collections.Generic;
using Project.Infrastructure;

namespace Project.EditorTools
{
    public static class ItemsSetupUtility
    {
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            var name = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        [MenuItem("Tools/Items/Create Item Folders & Templates")] 
        public static void CreateItemFoldersAndTemplates()
        {
            // Folders
            string root = "Assets/_Project/ScriptableObjects/Items";
            string act = root + "/Active";
            string pas = root + "/Passive";
            string comp = root + "/Composite";
            string rec = root + "/Recipes";
            EnsureFolder(root); EnsureFolder(act); EnsureFolder(pas); EnsureFolder(comp); EnsureFolder(rec);

            // Active templates
            var actLaser = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_Laser.asset");
            actLaser.itemId = "Laser"; actLaser.displayName = "Laser"; actLaser.description = "Fires a powerful straight laser beam that instantly hits enemies."; actLaser.maxLevel = 5; actLaser.baseDamage = 20f; actLaser.baseCooldown = 1.0f; actLaser.baseRange = 8f;
            // Legacy 매핑 제거: 완전 전환

            var actNova = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_NovaPulse.asset");
            actNova.itemId = "NovaPulse"; actNova.displayName = "Nova Pulse"; actNova.description = "Periodic radial blast."; actNova.maxLevel = 7; actNova.baseDamage = 40f; actNova.baseCooldown = 1.2f; actNova.baseRange = 3f;
            

            var actOrbital = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_OrbitalBlade.asset");
            actOrbital.itemId = "OrbitalBlade"; actOrbital.displayName = "Orbital Blade"; actOrbital.description = "Orbiting blades hit nearby enemies."; actOrbital.maxLevel = 7; actOrbital.baseDamage = 8f; actOrbital.baseCooldown = 0.2f; actOrbital.baseRange = 2.0f;
            

            // Passive templates
            var pasGloves = CreateOrLoad<PassiveItemDefinition>($"{pas}/Passive_Gloves.asset");
            pasGloves.itemId = "Gloves"; pasGloves.displayName = "Swift Gloves"; pasGloves.description = "Increases attack speed (cooldown reduction)."; pasGloves.maxLevel = 5;
            pasGloves.bonuses = new PassiveItemDefinition.LevelBonus[pasGloves.maxLevel];
            for (int i = 0; i < pasGloves.bonuses.Length; i++)
            {
                pasGloves.bonuses[i] = new PassiveItemDefinition.LevelBonus { cooldownMul = 0.1f }; // -10% per level
            }

            var pasDamage = CreateOrLoad<PassiveItemDefinition>($"{pas}/Passive_DamageUp.asset");
            pasDamage.itemId = "DamageUp"; pasDamage.displayName = "Sharp Edge"; pasDamage.description = "+Damage%"; pasDamage.maxLevel = 5;
            pasDamage.bonuses = new PassiveItemDefinition.LevelBonus[pasDamage.maxLevel];
            for (int i = 0; i < pasDamage.bonuses.Length; i++) pasDamage.bonuses[i] = new PassiveItemDefinition.LevelBonus { damageMul = 0.15f };

            // RadiusUp는 AttackRangeUp과 기능 중복으로 생성하지 않음

            // Composite template (Laser + Gloves -> ClockLaser)
            var compClock = CreateOrLoad<CompositeItemDefinition>($"{comp}/Composite_ClockLaser.asset");
            compClock.itemId = "ClockLaser"; compClock.displayName = "Clock Laser"; compClock.description = "Persistent orbiting laser"; compClock.maxLevel = 5;
            compClock.originActiveId = actLaser.itemId; compClock.originPassiveId = pasGloves.itemId;
            // 사기급 밸런스: 기본 아이템의 4배 정도
            compClock.baseDamage = 40f; compClock.baseRange = 12f; compClock.baseCooldown = 0.25f;

            var recipe = CreateOrLoad<ItemRecipe>($"{rec}/Recipe_ClockLaser.asset");
            recipe.requiresActiveId = actLaser.itemId; recipe.requiresPassiveId = pasGloves.itemId; recipe.resultCompositeId = compClock.itemId;

            // Composite 2: OrbitalBlade + DamageUp => BuzzsawOrbit (공격형 톱날 궤도)
            var compBuzz = CreateOrLoad<CompositeItemDefinition>($"{comp}/Composite_BuzzsawOrbit.asset");
            compBuzz.itemId = "BuzzsawOrbit"; compBuzz.displayName = "버즈쏘 오빗"; compBuzz.description = "강화된 톱날이 궤도를 돌며 높은 DPS를 가합니다."; compBuzz.maxLevel = 5;
            compBuzz.originActiveId = actOrbital.itemId; compBuzz.originPassiveId = pasDamage.itemId;
            // 사기급 밸런스: 기본 아이템의 5배 정도
            compBuzz.runnerRadius = 15f; compBuzz.runnerDps = 300f; compBuzz.runnerRotSpeedDeg = 400f; compBuzz.runnerSegments = 5; compBuzz.runnerHitRadius = 0.8f;

            var recipeBuzz = CreateOrLoad<ItemRecipe>($"{rec}/Recipe_BuzzsawOrbit.asset");
            recipeBuzz.requiresActiveId = actOrbital.itemId; recipeBuzz.requiresPassiveId = pasDamage.itemId; recipeBuzz.resultCompositeId = compBuzz.itemId;

            // [Composite items moved below]

            // Catalog create or update
            var catalog = CreateOrLoad<ItemsCatalog>("Assets/_Project/ScriptableObjects/ItemsCatalog.asset");
            // SentinelOrb 기본 제공 아이템 추가
            var actSentinel = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_SentinelOrb.asset");
            actSentinel.itemId = "SentinelOrb"; actSentinel.displayName = "Sentinel Orb"; actSentinel.description = "A drone that orbits and fires"; actSentinel.maxLevel = 7; actSentinel.baseDamage = 6f; actSentinel.baseCooldown = 0.8f; actSentinel.baseRange = 2.5f; actSentinel.runnerId = "SentinelOrb";
            // 체인 시커/그래비티웰도 템플릿 포함
            var actChain = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_ChainSeeker.asset");
            actChain.itemId = "ChainSeeker"; actChain.displayName = "Chain Seeker"; actChain.description = "Chains damage across enemies"; actChain.maxLevel = 7; actChain.baseDamage = 24f; actChain.baseCooldown = 1.4f; actChain.baseRange = 8f; actChain.runnerId = "ChainSeeker";

            var actGravity = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_GravityWell.asset");
            actGravity.itemId = "GravityWell"; actGravity.displayName = "Gravity Well"; actGravity.description = "Damaging slow field"; actGravity.maxLevel = 7; actGravity.baseDamage = 48f; actGravity.baseCooldown = 3.5f; actGravity.baseRange = 2.5f; actGravity.runnerId = "GravityWell";

            // 바운스 박스 액티브 추가 템플릿
            var actBounce = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_BounceBox.asset");
            actBounce.itemId = "BounceBox"; actBounce.displayName = "Bounce Box"; actBounce.description = "Bullets bounce inside a box around player"; actBounce.maxLevel = 7; actBounce.baseDamage = 10f; actBounce.baseCooldown = 1.0f; actBounce.baseRange = 4.0f; actBounce.runnerId = "BounceBox";

            // New actives: Boomerang, SwordSlash, Bomb, Pickaxe
            var actBoom = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_Boomerang.asset");
            actBoom.itemId = "Boomerang"; actBoom.displayName = "부메랑"; actBoom.description = "전방으로 날아갔다가 되돌아오는 투척 무기"; actBoom.maxLevel = 7; actBoom.baseDamage = 16f; actBoom.baseCooldown = 1.0f; actBoom.baseRange = 6f; actBoom.runnerId = "Boomerang";

            var actSlash = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_SwordSlash.asset");
            actSlash.itemId = "SwordSlash"; 
            actSlash.displayName = "검베기"; 
            actSlash.description = "바라보는 방향으로 전방을 베기"; 
            actSlash.maxLevel = 7; 
            actSlash.baseDamage = 28f; 
            actSlash.baseCooldown = 0.8f; 
            actSlash.baseRange = 2.6f; 
            actSlash.runnerId = "SwordSlash";

            var actBomb = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_Bomb.asset");
            actBomb.itemId = "Bomb"; actBomb.displayName = "폭탄"; actBomb.description = "지나간 자리에 폭탄을 떨어뜨려 닿으면 폭발"; actBomb.maxLevel = 7; actBomb.baseDamage = 36f; actBomb.baseCooldown = 1.2f; actBomb.baseRange = 2.2f; actBomb.runnerId = "Bomb";

            var actPickaxe = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_Pickaxe.asset");
            actPickaxe.itemId = "Pickaxe"; actPickaxe.displayName = "곡괭이"; actPickaxe.description = "화면을 돌아다니며 적과 부딪치면 무작위로 튕김"; actPickaxe.maxLevel = 7; actPickaxe.baseDamage = 14f; actPickaxe.baseCooldown = 0.5f; actPickaxe.baseRange = 8f; actPickaxe.runnerId = "Pickaxe";

            // 추가 패시브 템플릿들(존재하면 스킵)
            var pasMaxHp = CreateOrLoad<PassiveItemDefinition>($"{pas}/Passive_MaxHpUp.asset");
            pasMaxHp.itemId = "MaxHpUp"; pasMaxHp.displayName = "Vital Core"; pasMaxHp.description = "+Max HP%"; pasMaxHp.maxLevel = 5;
            pasMaxHp.bonuses = new PassiveItemDefinition.LevelBonus[pasMaxHp.maxLevel];
            for (int i = 0; i < pasMaxHp.bonuses.Length; i++) pasMaxHp.bonuses[i] = new PassiveItemDefinition.LevelBonus { maxHpMul = 0.1f };

            var pasArmor = CreateOrLoad<PassiveItemDefinition>($"{pas}/Passive_ArmorUp.asset");
            pasArmor.itemId = "ArmorUp"; pasArmor.displayName = "Iron Skin"; pasArmor.description = "+Armor"; pasArmor.maxLevel = 5;
            pasArmor.bonuses = new PassiveItemDefinition.LevelBonus[pasArmor.maxLevel];
            for (int i = 0; i < pasArmor.bonuses.Length; i++) pasArmor.bonuses[i] = new PassiveItemDefinition.LevelBonus { armorAdd = 1f };

            var pasRegen = CreateOrLoad<PassiveItemDefinition>($"{pas}/Passive_RegenUp.asset");
            pasRegen.itemId = "RegenUp"; pasRegen.displayName = "Second Wind"; pasRegen.description = "+HP Regen/s"; pasRegen.maxLevel = 5;
            pasRegen.bonuses = new PassiveItemDefinition.LevelBonus[pasRegen.maxLevel];
            for (int i = 0; i < pasRegen.bonuses.Length; i++) pasRegen.bonuses[i] = new PassiveItemDefinition.LevelBonus { regenAdd = 0.5f };

            var pasAtkRange = CreateOrLoad<PassiveItemDefinition>($"{pas}/Passive_AttackRangeUp.asset");
            pasAtkRange.itemId = "AttackRangeUp"; pasAtkRange.displayName = "Far Sight"; pasAtkRange.description = "+Attack Range%"; pasAtkRange.maxLevel = 5;
            pasAtkRange.bonuses = new PassiveItemDefinition.LevelBonus[pasAtkRange.maxLevel];
            for (int i = 0; i < pasAtkRange.bonuses.Length; i++) pasAtkRange.bonuses[i] = new PassiveItemDefinition.LevelBonus { attackRangeMul = 0.12f };

            var pasAtkDist = CreateOrLoad<PassiveItemDefinition>($"{pas}/Passive_AttackDistanceUp.asset");
            pasAtkDist.itemId = "AttackDistanceUp"; pasAtkDist.displayName = "Long Reach"; pasAtkDist.description = "+Attack Distance%"; pasAtkDist.maxLevel = 5;
            pasAtkDist.bonuses = new PassiveItemDefinition.LevelBonus[pasAtkDist.maxLevel];
            for (int i = 0; i < pasAtkDist.bonuses.Length; i++) pasAtkDist.bonuses[i] = new PassiveItemDefinition.LevelBonus { attackDistanceMul = 0.12f };

            var pasProjSpeed = CreateOrLoad<PassiveItemDefinition>($"{pas}/Passive_ProjectileSpeedUp.asset");
            pasProjSpeed.itemId = "ProjectileSpeedUp"; pasProjSpeed.displayName = "Featherweight"; pasProjSpeed.description = "+Projectile Speed%"; pasProjSpeed.maxLevel = 5;
            pasProjSpeed.bonuses = new PassiveItemDefinition.LevelBonus[pasProjSpeed.maxLevel];
            for (int i = 0; i < pasProjSpeed.bonuses.Length; i++) pasProjSpeed.bonuses[i] = new PassiveItemDefinition.LevelBonus { projectileSpeedMul = 0.12f };

            var pasDuration = CreateOrLoad<PassiveItemDefinition>($"{pas}/Passive_DurationUp.asset");
            pasDuration.itemId = "DurationUp"; pasDuration.displayName = "Lingering Force"; pasDuration.description = "+Effect Duration%"; pasDuration.maxLevel = 5;
            pasDuration.bonuses = new PassiveItemDefinition.LevelBonus[pasDuration.maxLevel];
            for (int i = 0; i < pasDuration.bonuses.Length; i++) pasDuration.bonuses[i] = new PassiveItemDefinition.LevelBonus { durationMul = 0.12f };

            var pasProjCount = CreateOrLoad<PassiveItemDefinition>($"{pas}/Passive_ProjectileCountUp.asset");
            pasProjCount.itemId = "ProjectileCountUp"; pasProjCount.displayName = "Multi Shot"; pasProjCount.description = "+Projectile Count"; pasProjCount.maxLevel = 5;
            pasProjCount.bonuses = new PassiveItemDefinition.LevelBonus[pasProjCount.maxLevel];
            for (int i = 0; i < pasProjCount.bonuses.Length; i++) pasProjCount.bonuses[i] = new PassiveItemDefinition.LevelBonus { projectileCountAdd = 1 };

            var pasXp = CreateOrLoad<PassiveItemDefinition>($"{pas}/Passive_XpGainUp.asset");
            pasXp.itemId = "XpGainUp"; pasXp.displayName = "Wisdom"; pasXp.description = "+XP Gain%"; pasXp.maxLevel = 5;
            pasXp.bonuses = new PassiveItemDefinition.LevelBonus[pasXp.maxLevel];
            for (int i = 0; i < pasXp.bonuses.Length; i++) pasXp.bonuses[i] = new PassiveItemDefinition.LevelBonus { xpGainMul = 0.15f };

            // ===== Composite items (moved here) =====
            // SuperNova: NovaPulse + AttackRangeUp
            var compSuperNova = CreateOrLoad<CompositeItemDefinition>($"{comp}/Composite_SuperNova.asset");
            compSuperNova.itemId = "SuperNova"; compSuperNova.displayName = "슈퍼 노바"; compSuperNova.description = "거대한 반경의 고출력 충격파"; compSuperNova.maxLevel = 5;
            compSuperNova.originActiveId = actNova.itemId; compSuperNova.originPassiveId = pasAtkRange.itemId;
            // 사기급 밸런스: 기본 아이템의 4배 정도
            compSuperNova.baseDamage = 140f; compSuperNova.baseRange = 16f; compSuperNova.baseCooldown = 0.6f;

            var recipeSuperNova = CreateOrLoad<ItemRecipe>($"{rec}/Recipe_SuperNova.asset");
            recipeSuperNova.requiresActiveId = actNova.itemId; recipeSuperNova.requiresPassiveId = pasAtkRange.itemId; recipeSuperNova.resultCompositeId = compSuperNova.itemId;

            // HunterDrones: SentinelOrb + ProjectileSpeedUp
            var compHunter = CreateOrLoad<CompositeItemDefinition>($"{comp}/Composite_HunterDrones.asset");
            compHunter.itemId = "HunterDrones"; compHunter.displayName = "헌터 드론"; compHunter.description = "더 빠르고 먼 사거리의 드론 사격"; compHunter.maxLevel = 5;
            compHunter.originActiveId = actSentinel.itemId; compHunter.originPassiveId = pasProjSpeed.itemId;
            // 사기급 밸런스: 기본 아이템의 5배 정도
            compHunter.baseDamage = 30f; compHunter.baseRange = 12.5f; compHunter.baseCooldown = 0.16f;

            var recipeHunter = CreateOrLoad<ItemRecipe>($"{rec}/Recipe_HunterDrones.asset");
            recipeHunter.requiresActiveId = actSentinel.itemId; recipeHunter.requiresPassiveId = pasProjSpeed.itemId; recipeHunter.resultCompositeId = compHunter.itemId;

            // StormChain: ChainSeeker + AttackRangeUp
            var compStorm = CreateOrLoad<CompositeItemDefinition>($"{comp}/Composite_StormChain.asset");
            compStorm.itemId = "StormChain"; compStorm.displayName = "스톰 체인"; compStorm.description = "더 멀리 더 많이 연쇄되는 번개"; compStorm.maxLevel = 5;
            compStorm.originActiveId = actChain.itemId; compStorm.originPassiveId = pasAtkRange.itemId;
            // 사기급 밸런스: 기본 아이템의 4배 정도
            compStorm.baseDamage = 96f; compStorm.baseRange = 32f; compStorm.baseCooldown = 0.35f;

            var recipeStorm = CreateOrLoad<ItemRecipe>($"{rec}/Recipe_StormChain.asset");
            recipeStorm.requiresActiveId = actChain.itemId; recipeStorm.requiresPassiveId = pasAtkRange.itemId; recipeStorm.resultCompositeId = compStorm.itemId;

            // EventHorizon: GravityWell + DurationUp
            var compHorizon = CreateOrLoad<CompositeItemDefinition>($"{comp}/Composite_EventHorizon.asset");
            compHorizon.itemId = "EventHorizon"; compHorizon.displayName = "이벤트 호라이즌"; compHorizon.description = "더 넓고 오래 지속되는 중력장"; compHorizon.maxLevel = 5;
            compHorizon.originActiveId = actGravity.itemId; compHorizon.originPassiveId = pasDuration.itemId;
            // 사기급 밸런스: 기본 아이템의 3배 정도
            compHorizon.baseDamage = 144f; compHorizon.baseRange = 7.5f; compHorizon.baseCooldown = 1.2f;

            var recipeHorizon = CreateOrLoad<ItemRecipe>($"{rec}/Recipe_EventHorizon.asset");
            recipeHorizon.requiresActiveId = actGravity.itemId; recipeHorizon.requiresPassiveId = pasDuration.itemId; recipeHorizon.resultCompositeId = compHorizon.itemId;

            // PinballField: BounceBox + ProjectileCountUp
            var compPinball = CreateOrLoad<CompositeItemDefinition>($"{comp}/Composite_PinballField.asset");
            compPinball.itemId = "PinballField"; compPinball.displayName = "핀볼 필드"; compPinball.description = "더 많은 탄이 튕기는 넓은 필드"; compPinball.maxLevel = 5;
            compPinball.originActiveId = actBounce.itemId; compPinball.originPassiveId = pasProjCount.itemId;
            // 사기급 밸런스: 기본 아이템의 5배 정도
            compPinball.baseDamage = 50f; compPinball.baseRange = 20f; compPinball.baseCooldown = 0.2f;

            var recipePinball = CreateOrLoad<ItemRecipe>($"{rec}/Recipe_PinballField.asset");
            recipePinball.requiresActiveId = actBounce.itemId; recipePinball.requiresPassiveId = pasProjCount.itemId; recipePinball.resultCompositeId = compPinball.itemId;

            // ReaperScythe: Boomerang + AttackDistanceUp
            var compScythe = CreateOrLoad<CompositeItemDefinition>($"{comp}/Composite_ReaperScythe.asset");
            compScythe.itemId = "ReaperScythe"; compScythe.displayName = "리퍼 사이드"; compScythe.description = "더 멀리 왕복하는 고속 낫"; compScythe.maxLevel = 5;
            compScythe.originActiveId = actBoom.itemId; compScythe.originPassiveId = pasAtkDist.itemId;
            // 사기급 밸런스: 기본 아이템의 4배 정도
            compScythe.baseDamage = 64f; compScythe.baseRange = 24f; compScythe.baseCooldown = 0.25f;

            var recipeScythe = CreateOrLoad<ItemRecipe>($"{rec}/Recipe_ReaperScythe.asset");
            recipeScythe.requiresActiveId = actBoom.itemId; recipeScythe.requiresPassiveId = pasAtkDist.itemId; recipeScythe.resultCompositeId = compScythe.itemId;

            // QuickDraw: SwordSlash + Gloves
            var compQuick = CreateOrLoad<CompositeItemDefinition>($"{comp}/Composite_QuickDraw.asset");
            compQuick.itemId = "QuickDraw"; compQuick.displayName = "퀵 드로우"; compQuick.description = "더 넓고 더 자주 베기"; compQuick.maxLevel = 5;
            compQuick.originActiveId = actSlash.itemId; compQuick.originPassiveId = pasGloves.itemId;
            // 사기급 밸런스: 기본 아이템의 4배 정도
            compQuick.baseDamage = 112f; compQuick.baseRange = 10.4f; compQuick.baseCooldown = 0.2f;

            var recipeQuick = CreateOrLoad<ItemRecipe>($"{rec}/Recipe_QuickDraw.asset");
            recipeQuick.requiresActiveId = actSlash.itemId; recipeQuick.requiresPassiveId = pasGloves.itemId; recipeQuick.resultCompositeId = compQuick.itemId;

            // ClusterBombs: Bomb + DamageUp
            var compCluster = CreateOrLoad<CompositeItemDefinition>($"{comp}/Composite_ClusterBombs.asset");
            compCluster.itemId = "ClusterBombs"; compCluster.displayName = "클러스터 밤"; compCluster.description = "강력한 폭발로 전장을 쓸어버림"; compCluster.maxLevel = 5;
            compCluster.originActiveId = actBomb.itemId; compCluster.originPassiveId = pasDamage.itemId;
            // 사기급 밸런스: 기본 아이템의 4배 정도
            compCluster.baseDamage = 144f; compCluster.baseRange = 8.8f; compCluster.baseCooldown = 0.3f;

            var recipeCluster = CreateOrLoad<ItemRecipe>($"{rec}/Recipe_ClusterBombs.asset");
            recipeCluster.requiresActiveId = actBomb.itemId; recipeCluster.requiresPassiveId = pasDamage.itemId; recipeCluster.resultCompositeId = compCluster.itemId;

            // TurboPickaxe: Pickaxe + ProjectileSpeedUp
            var compTurbo = CreateOrLoad<CompositeItemDefinition>($"{comp}/Composite_TurboPickaxe.asset");
            compTurbo.itemId = "TurboPickaxe"; compTurbo.displayName = "터보 픽액스"; compTurbo.description = "더 빠르고 넓게 움직이는 곡괭이"; compTurbo.maxLevel = 5;
            compTurbo.originActiveId = actPickaxe.itemId; compTurbo.originPassiveId = pasProjSpeed.itemId;
            // 사기급 밸런스: 기본 아이템의 5배 정도
            compTurbo.baseDamage = 70f; compTurbo.baseRange = 40f; compTurbo.baseCooldown = 0.1f;

            var recipeTurbo = CreateOrLoad<ItemRecipe>($"{rec}/Recipe_TurboPickaxe.asset");
            recipeTurbo.requiresActiveId = actPickaxe.itemId; recipeTurbo.requiresPassiveId = pasProjSpeed.itemId; recipeTurbo.resultCompositeId = compTurbo.itemId;

            catalog.activeItems = new[] { actLaser, actNova, actOrbital, actSentinel, actChain, actGravity, actBounce, actBoom, actSlash, actBomb, actPickaxe };
            catalog.passiveItems = new[] { pasGloves, pasDamage, pasMaxHp, pasArmor, pasRegen, pasAtkRange, pasAtkDist, pasProjSpeed, pasDuration, pasProjCount, pasXp };
            catalog.compositeItems = new[] { compClock, compBuzz, compSuperNova, compHunter, compStorm, compHorizon, compPinball, compScythe, compQuick, compCluster, compTurbo };
            catalog.recipes = new[] { recipe, recipeBuzz, recipeSuperNova, recipeHunter, recipeStorm, recipeHorizon, recipePinball, recipeScythe, recipeQuick, recipeCluster, recipeTurbo };

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Item folders & templates created. Assign catalog to ItemPickerUI and slot prefab to ItemHudUI.");
        }

        [MenuItem("Tools/Setup All Items")]
        public static void SetupAllItems()
        {
            SetupActiveItems();
            SetupPassiveItems();
            AssetDatabase.SaveAssets();
            Debug.Log("All items setup complete!");
        }

        private static void SetupActiveItems()
        {
            string act = "Assets/_Project/ScriptableObjects/Items/Active";
            
            // 기존 액티브 아이템들 - 여러 무기 동시 사용을 고려한 균형잡힌 강화량
            var actNova = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_NovaPulse.asset");
            actNova.itemId = "NovaPulse"; actNova.displayName = "Nova Pulse"; actNova.description = "Explosive radial damage"; actNova.maxLevel = 7; actNova.baseDamage = 35f; actNova.baseCooldown = 2.5f; actNova.baseRange = 4f; actNova.runnerId = "NovaPulse";
            // 강화량 조정: 데미지 8%씩 증가, 쿨타임 4%씩 감소, 범위 3%씩 증가 (여러 무기 고려)
            actNova.damageMulPerLevel = new float[] { 1.08f, 1.08f, 1.08f, 1.08f, 1.08f, 1.08f };
            actNova.cooldownMulPerLevel = new float[] { 0.96f, 0.96f, 0.96f, 0.96f, 0.96f, 0.96f };
            actNova.radiusMulPerLevel = new float[] { 1.03f, 1.03f, 1.03f, 1.03f, 1.03f, 1.03f };

            var actOrbital = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_OrbitalBlade.asset");
            actOrbital.itemId = "OrbitalBlade"; actOrbital.displayName = "Orbital Blade"; actOrbital.description = "Rotating blade around player"; actOrbital.maxLevel = 7; actOrbital.baseDamage = 6f; actOrbital.baseCooldown = 0.8f; actOrbital.baseRange = 3f; actOrbital.runnerId = "OrbitalBlade";
            // 강화량 조정: 데미지 7%씩 증가, 쿨타임 3%씩 감소, 범위 2%씩 증가
            actOrbital.damageMulPerLevel = new float[] { 1.07f, 1.07f, 1.07f, 1.07f, 1.07f, 1.07f };
            actOrbital.cooldownMulPerLevel = new float[] { 0.97f, 0.97f, 0.97f, 0.97f, 0.97f, 0.97f };
            actOrbital.radiusMulPerLevel = new float[] { 1.02f, 1.02f, 1.02f, 1.02f, 1.02f, 1.02f };

            var actBarrage = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_ArcBarrage.asset");
            actBarrage.itemId = "ArcBarrage"; actBarrage.displayName = "Arc Barrage"; actBarrage.description = "Fan-shaped projectile barrage"; actBarrage.maxLevel = 7; actBarrage.baseDamage = 10f; actBarrage.baseCooldown = 1.2f; actBarrage.baseRange = 8f; actBarrage.runnerId = "ArcBarrage";
            // 강화량 조정: 데미지 9%씩 증가, 쿨타임 4%씩 감소, 범위 4%씩 증가
            actBarrage.damageMulPerLevel = new float[] { 1.09f, 1.09f, 1.09f, 1.09f, 1.09f, 1.09f };
            actBarrage.cooldownMulPerLevel = new float[] { 0.96f, 0.96f, 0.96f, 0.96f, 0.96f, 0.96f };
            actBarrage.radiusMulPerLevel = new float[] { 1.04f, 1.04f, 1.04f, 1.04f, 1.04f, 1.04f };

            var actLaser = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_Laser.asset");
            actLaser.itemId = "Laser"; actLaser.displayName = "Laser"; actLaser.description = "Penetrating laser beam"; actLaser.maxLevel = 7; actLaser.baseDamage = 12f; actLaser.baseCooldown = 0.6f; actLaser.baseRange = 12f; actLaser.runnerId = "Laser";
            // 강화량 조정: 데미지 10%씩 증가, 쿨타임 5%씩 감소, 범위 5%씩 증가
            actLaser.damageMulPerLevel = new float[] { 1.10f, 1.10f, 1.10f, 1.10f, 1.10f, 1.10f };
            actLaser.cooldownMulPerLevel = new float[] { 0.95f, 0.95f, 0.95f, 0.95f, 0.95f, 0.95f };
            actLaser.radiusMulPerLevel = new float[] { 1.05f, 1.05f, 1.05f, 1.05f, 1.05f, 1.05f };

            var actSentinel = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_SentinelOrb.asset");
            actSentinel.itemId = "SentinelOrb"; actSentinel.displayName = "Sentinel Orb"; actSentinel.description = "Auto-targeting drone orbs"; actSentinel.maxLevel = 7; actSentinel.baseDamage = 8f; actSentinel.baseCooldown = 0.4f; actSentinel.baseRange = 8f; actSentinel.runnerId = "SentinelOrb";
            // 강화량 조정: 데미지 8%씩 증가, 쿨타임 3%씩 감소, 범위 3%씩 증가
            actSentinel.damageMulPerLevel = new float[] { 1.08f, 1.08f, 1.08f, 1.08f, 1.08f, 1.08f };
            actSentinel.cooldownMulPerLevel = new float[] { 0.97f, 0.97f, 0.97f, 0.97f, 0.97f, 0.97f };
            actSentinel.radiusMulPerLevel = new float[] { 1.03f, 1.03f, 1.03f, 1.03f, 1.03f, 1.03f };

            var actChain = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_ChainSeeker.asset");
            actChain.itemId = "ChainSeeker"; actChain.displayName = "Chain Seeker"; actChain.description = "Chains damage across enemies"; actChain.maxLevel = 7; actChain.baseDamage = 18f; actChain.baseCooldown = 1.4f; actChain.baseRange = 8f; actChain.runnerId = "ChainSeeker";
            // 강화량 조정: 데미지 9%씩 증가, 쿨타임 4%씩 감소, 범위 4%씩 증가
            actChain.damageMulPerLevel = new float[] { 1.09f, 1.09f, 1.09f, 1.09f, 1.09f, 1.09f };
            actChain.cooldownMulPerLevel = new float[] { 0.96f, 0.96f, 0.96f, 0.96f, 0.96f, 0.96f };
            actChain.radiusMulPerLevel = new float[] { 1.04f, 1.04f, 1.04f, 1.04f, 1.04f, 1.04f };

            var actGravity = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_GravityWell.asset");
            actGravity.itemId = "GravityWell"; actGravity.displayName = "Gravity Well"; actGravity.description = "Damaging slow field"; actGravity.maxLevel = 7; actGravity.baseDamage = 25f; actGravity.baseCooldown = 3.5f; actGravity.baseRange = 2.5f; actGravity.runnerId = "GravityWell";
            // 강화량 조정: 데미지 8%씩 증가, 쿨타임 4%씩 감소, 범위 3%씩 증가
            actGravity.damageMulPerLevel = new float[] { 1.08f, 1.08f, 1.08f, 1.08f, 1.08f, 1.08f };
            actGravity.cooldownMulPerLevel = new float[] { 0.96f, 0.96f, 0.96f, 0.96f, 0.96f, 0.96f };
            actGravity.radiusMulPerLevel = new float[] { 1.03f, 1.03f, 1.03f, 1.03f, 1.03f, 1.03f };

            // 바운스 박스 액티브 추가 템플릿
            var actBounce = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_BounceBox.asset");
            actBounce.itemId = "BounceBox"; actBounce.displayName = "Bounce Box"; actBounce.description = "Bullets bounce inside a box around player"; actBounce.maxLevel = 7; actBounce.baseDamage = 8f; actBounce.baseCooldown = 1.0f; actBounce.baseRange = 4.0f; actBounce.runnerId = "BounceBox";
            // 강화량 조정: 데미지 7%씩 증가, 쿨타임 3%씩 감소, 범위 2%씩 증가
            actBounce.damageMulPerLevel = new float[] { 1.07f, 1.07f, 1.07f, 1.07f, 1.07f, 1.07f };
            actBounce.cooldownMulPerLevel = new float[] { 0.97f, 0.97f, 0.97f, 0.97f, 0.97f, 0.97f };
            actBounce.radiusMulPerLevel = new float[] { 1.02f, 1.02f, 1.02f, 1.02f, 1.02f, 1.02f };

            // New actives: Boomerang, SwordSlash, Bomb, Pickaxe
            var actBoom = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_Boomerang.asset");
            actBoom.itemId = "Boomerang"; actBoom.displayName = "부메랑"; actBoom.description = "전방으로 날아갔다가 되돌아오는 투척 무기"; actBoom.maxLevel = 7; actBoom.baseDamage = 15f; actBoom.baseCooldown = 1.0f; actBoom.baseRange = 6f; actBoom.runnerId = "Boomerang";
            // 강화량 조정: 데미지 8%씩 증가, 쿨타임 4%씩 감소, 범위 3%씩 증가
            actBoom.damageMulPerLevel = new float[] { 1.08f, 1.08f, 1.08f, 1.08f, 1.08f, 1.08f };
            actBoom.cooldownMulPerLevel = new float[] { 0.96f, 0.96f, 0.96f, 0.96f, 0.96f, 0.96f };
            actBoom.radiusMulPerLevel = new float[] { 1.03f, 1.03f, 1.03f, 1.03f, 1.03f, 1.03f };

            var actSlash = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_SwordSlash.asset");
            actSlash.itemId = "SwordSlash"; 
            actSlash.displayName = "검베기"; 
            actSlash.description = "바라보는 방향으로 전방을 베기"; 
            actSlash.maxLevel = 7; 
            actSlash.baseDamage = 25f; 
            actSlash.baseCooldown = 1.5f; 
            actSlash.baseRange = 3f; 
            actSlash.runnerId = "SwordSlash";
            // 강화량 조정: 데미지 10%씩 증가, 쿨타임 5%씩 감소, 범위 4%씩 증가
            actSlash.damageMulPerLevel = new float[] { 1.10f, 1.10f, 1.10f, 1.10f, 1.10f, 1.10f };
            actSlash.cooldownMulPerLevel = new float[] { 0.95f, 0.95f, 0.95f, 0.95f, 0.95f, 0.95f };
            actSlash.radiusMulPerLevel = new float[] { 1.04f, 1.04f, 1.04f, 1.04f, 1.04f, 1.04f };

            var actBomb = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_Bomb.asset");
            actBomb.itemId = "Bomb"; actBomb.displayName = "폭탄"; actBomb.description = "적과 충돌하면 폭발하는 폭탄"; actBomb.maxLevel = 7; actBomb.baseDamage = 30f; actBomb.baseCooldown = 1.8f; actBomb.baseRange = 8f; actBomb.runnerId = "Bomb";
            // 강화량 조정: 데미지 9%씩 증가, 쿨타임 4%씩 감소, 범위 3%씩 증가
            actBomb.damageMulPerLevel = new float[] { 1.09f, 1.09f, 1.09f, 1.09f, 1.09f, 1.09f };
            actBomb.cooldownMulPerLevel = new float[] { 0.96f, 0.96f, 0.96f, 0.96f, 0.96f, 0.96f };
            actBomb.radiusMulPerLevel = new float[] { 1.03f, 1.03f, 1.03f, 1.03f, 1.03f, 1.03f };

            var actPickaxe = CreateOrLoad<ActiveItemDefinition>($"{act}/Active_Pickaxe.asset");
            actPickaxe.itemId = "Pickaxe"; actPickaxe.displayName = "곡괭이"; actPickaxe.description = "플레이어 주변을 돌며 적을 공격하는 곡괭이"; actPickaxe.maxLevel = 7; actPickaxe.baseDamage = 8f; actPickaxe.baseCooldown = 0.8f; actPickaxe.baseRange = 6f; actPickaxe.runnerId = "Pickaxe";
            // 강화량 조정: 데미지 8%씩 증가, 쿨타임 3%씩 감소, 범위 3%씩 증가
            actPickaxe.damageMulPerLevel = new float[] { 1.08f, 1.08f, 1.08f, 1.08f, 1.08f, 1.08f };
            actPickaxe.cooldownMulPerLevel = new float[] { 0.97f, 0.97f, 0.97f, 0.97f, 0.97f, 0.97f };
            actPickaxe.radiusMulPerLevel = new float[] { 1.03f, 1.03f, 1.03f, 1.03f, 1.03f, 1.03f };
        }

        private static void SetupPassiveItems()
        {
            string pass = "Assets/_Project/ScriptableObjects/Items/Passive";
            
            // 기존 패시브 아이템들 (강화량은 그대로 유지)
            var passSpeed = CreateOrLoad<PassiveItemDefinition>($"{pass}/Passive_MoveSpeed.asset");
            passSpeed.itemId = "MoveSpeed"; passSpeed.displayName = "Movement Speed"; passSpeed.description = "Increases movement speed"; passSpeed.maxLevel = 7;
            passSpeed.bonuses = new PassiveItemDefinition.LevelBonus[]
            {
                new() { moveSpeedAdd = 0.5f },
                new() { moveSpeedAdd = 0.5f },
                new() { moveSpeedAdd = 0.5f },
                new() { moveSpeedAdd = 0.5f },
                new() { moveSpeedAdd = 0.5f },
                new() { moveSpeedAdd = 0.5f },
                new() { moveSpeedAdd = 0.5f }
            };

            var passDamage = CreateOrLoad<PassiveItemDefinition>($"{pass}/Passive_Damage.asset");
            passDamage.itemId = "Damage"; passDamage.displayName = "Damage"; passDamage.description = "Increases all skill damage"; passDamage.maxLevel = 7;
            passDamage.bonuses = new PassiveItemDefinition.LevelBonus[]
            {
                new() { damageMul = 0.15f },
                new() { damageMul = 0.15f },
                new() { damageMul = 0.15f },
                new() { damageMul = 0.15f },
                new() { damageMul = 0.15f },
                new() { damageMul = 0.15f },
                new() { damageMul = 0.15f }
            };

            var passCooldown = CreateOrLoad<PassiveItemDefinition>($"{pass}/Passive_Cooldown.asset");
            passCooldown.itemId = "Cooldown"; passCooldown.displayName = "Cooldown"; passCooldown.description = "Reduces all skill cooldowns"; passCooldown.maxLevel = 7;
            passCooldown.bonuses = new PassiveItemDefinition.LevelBonus[]
            {
                new() { cooldownMul = 0.1f },
                new() { cooldownMul = 0.1f },
                new() { cooldownMul = 0.1f },
                new() { cooldownMul = 0.1f },
                new() { cooldownMul = 0.1f },
                new() { cooldownMul = 0.1f },
                new() { cooldownMul = 0.1f }
            };

            var passRadius = CreateOrLoad<PassiveItemDefinition>($"{pass}/Passive_Radius.asset");
            passRadius.itemId = "Radius"; passRadius.displayName = "Radius"; passRadius.description = "Increases skill radius"; passRadius.maxLevel = 7;
            passRadius.bonuses = new PassiveItemDefinition.LevelBonus[]
            {
                new() { radiusMul = 0.1f },
                new() { radiusMul = 0.1f },
                new() { radiusMul = 0.1f },
                new() { radiusMul = 0.1f },
                new() { radiusMul = 0.1f },
                new() { radiusMul = 0.1f },
                new() { radiusMul = 0.1f }
            };

            var passPickup = CreateOrLoad<PassiveItemDefinition>($"{pass}/Passive_PickupRange.asset");
            passPickup.itemId = "PickupRange"; passPickup.displayName = "Pickup Range"; passPickup.description = "Increases pickup range"; passPickup.maxLevel = 7;
            passPickup.bonuses = new PassiveItemDefinition.LevelBonus[]
            {
                new() { pickupRangeAdd = 0.5f },
                new() { pickupRangeAdd = 0.5f },
                new() { pickupRangeAdd = 0.5f },
                new() { pickupRangeAdd = 0.5f },
                new() { pickupRangeAdd = 0.5f },
                new() { pickupRangeAdd = 0.5f },
                new() { pickupRangeAdd = 0.5f }
            };
        }

        private static T CreateOrLoad<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        [MenuItem("Tools/Items/Convert Legacy Skills To Active Items (Skip Existing)")]
        public static void ConvertLegacySkillsToActiveItems()
        {
            string actFolder = "Assets/_Project/ScriptableObjects/Items/Active";
            EnsureFolder(actFolder);

            // Build existing map by itemId
            var existingMap = new System.Collections.Generic.HashSet<string>();
            var actGuids = AssetDatabase.FindAssets("t:Project.Items.ActiveItemDefinition");
            foreach (var guid in actGuids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var a = AssetDatabase.LoadAssetAtPath<ActiveItemDefinition>(path);
                if (a != null && !string.IsNullOrEmpty(a.itemId)) existingMap.Add(a.itemId);
            }

            // Legacy SkillDefinition 변환 루틴 비활성화(완전 전환)
            int created = 0; int skipped = 0;
            var newActs = new System.Collections.Generic.List<ActiveItemDefinition>();

            // Update catalog if present
            var catalog = AssetDatabase.LoadAssetAtPath<ItemsCatalog>("Assets/_Project/ScriptableObjects/ItemsCatalog.asset");
            if (catalog != null && newActs.Count > 0)
            {
                var merged = new System.Collections.Generic.List<ActiveItemDefinition>();
                if (catalog.activeItems != null) merged.AddRange(catalog.activeItems);
                merged.AddRange(newActs);
                catalog.activeItems = merged.ToArray();
                EditorUtility.SetDirty(catalog);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Converted legacy skills: created {created}, skipped {skipped} (already exists or invalid). ");
        }
        [MenuItem("Tools/Items/Create HUD Slot Prefab")] 
        public static void CreateHudSlotPrefab()
        {
            var go = new GameObject("ItemHudSlot");
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
            var badgeGo = new GameObject("Level");
            badgeGo.transform.SetParent(go.transform, false);
            var badge = badgeGo.AddComponent<TMPro.TextMeshProUGUI>();
            badge.fontSize = 24f; badge.text = "1"; badge.alignment = TMPro.TextAlignmentOptions.BottomRight;
            var rt = go.GetComponent<RectTransform>(); rt.sizeDelta = new Vector2(64, 64);
            var brt = badge.GetComponent<RectTransform>(); brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
            string path = "Assets/_Project/Prefabs/ItemHudSlot.prefab";
            UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            AssetDatabase.Refresh();
            Debug.Log("Created HUD slot prefab at " + path);
        }
        [MenuItem("Tools/Items/Create Sample Catalog From Legacy")] 
        public static void CreateSampleCatalogFromLegacy()
        {
            // Create catalog
            var catalog = ScriptableObject.CreateInstance<ItemsCatalog>();
            AssetDatabase.CreateAsset(catalog, "Assets/_Project/ScriptableObjects/ItemsCatalog.asset");

            // Legacy SkillDefinition 기반 자동 생성 제거
            catalog.activeItems = new ActiveItemDefinition[0];

            // Map legacy upgrades(stat) to passive items (optional: simple one-time)
            var upGuids = AssetDatabase.FindAssets("t:Project.Progression.UpgradeDefinition");
            var pasList = new System.Collections.Generic.List<PassiveItemDefinition>();
            foreach (var guid in upGuids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var up = AssetDatabase.LoadAssetAtPath<Project.Progression.UpgradeDefinition>(path);
                if (up == null || up.type != Project.Progression.UpgradeType.Stat) continue;
                var pi = ScriptableObject.CreateInstance<PassiveItemDefinition>();
                pi.itemId = !string.IsNullOrEmpty(up.upgradeId) ? up.upgradeId : System.Guid.NewGuid().ToString();
                pi.displayName = !string.IsNullOrEmpty(up.displayName) ? up.displayName : up.statType.ToString();
                pi.description = "Auto-migrated from UpgradeDefinition";
                pi.maxLevel = up.maxStack > 0 ? up.maxStack : 5;
                pi.bonuses = new PassiveItemDefinition.LevelBonus[pi.maxLevel];
                for (int i = 0; i < pi.bonuses.Length; i++)
                {
                    var b = new PassiveItemDefinition.LevelBonus();
                    switch (up.statType)
                    {
                        case Project.Progression.UpgradeStatType.SkillDamageAll: b.damageMul = up.value; break;
                        case Project.Progression.UpgradeStatType.SkillRadiusAll: b.radiusMul = up.value; break;
                        case Project.Progression.UpgradeStatType.SkillCooldownAll: b.cooldownMul = up.value; break;
                        case Project.Progression.UpgradeStatType.PickupRange: b.pickupRangeAdd = up.value; break;
                        case Project.Progression.UpgradeStatType.PlayerMoveSpeed: b.moveSpeedAdd = up.value; break;
                    }
                    pi.bonuses[i] = b;
                }
                AssetDatabase.CreateAsset(pi, $"Assets/_Project/ScriptableObjects/Items/Passive_{pi.itemId}.asset");
                pasList.Add(pi);
            }
            catalog.passiveItems = pasList.ToArray();

            // Simple composite example (Laser+Gloves -> ClockLaser) placeholder
            var comp = ScriptableObject.CreateInstance<CompositeItemDefinition>();
            comp.itemId = "ClockLaser";
            comp.displayName = "Clock Laser";
            comp.description = "Persistent orbiting laser";
            comp.maxLevel = 5;
            // 레거시 actList 제거에 따라 기본값으로 설정
            comp.originActiveId = "Laser";
            comp.originPassiveId = "Gloves"; // assume exists if migrated
            AssetDatabase.CreateAsset(comp, "Assets/_Project/ScriptableObjects/Items/Composite_ClockLaser.asset");
            catalog.compositeItems = new[] { comp };

            // Create matching recipe
            var recipe = ScriptableObject.CreateInstance<ItemRecipe>();
            recipe.requiresActiveId = comp.originActiveId;
            recipe.requiresPassiveId = comp.originPassiveId;
            recipe.resultCompositeId = comp.itemId;
            AssetDatabase.CreateAsset(recipe, "Assets/_Project/ScriptableObjects/Items/Recipe_ClockLaser.asset");
            catalog.recipes = new[] { recipe };

            // Attach runner prefab helper (optional): create a GameObject with ClockLaserRunner
            var go = new GameObject("ClockLaserRunner");
            var runner = go.AddComponent<Project.Items.CompositeRunners.ClockLaserRunner>();
            PrefabUtility.SaveAsPrefabAsset(go, "Assets/_Project/Prefabs/ClockLaserRunner.prefab");
            Object.DestroyImmediate(go);

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("ItemsCatalog generated from legacy assets.");
        }

        [MenuItem("Tools/Items/Wire Scene For Items (HUD+Picker+Synthesis)")]
        public static void WireSceneForItems()
        {
            var inv = Object.FindFirstObjectByType<Project.Items.ItemInventory>();
            if (inv == null)
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player == null)
                {
                    Debug.LogWarning("Player not found (tag=Player). Please place Player first.");
                }
                else
                {
                    inv = player.AddComponent<Project.Items.ItemInventory>();
                    player.AddComponent<Project.Items.ActiveItemsRunner>();
                }
            }

            var synth = Object.FindFirstObjectByType<Project.Items.ItemSynthesisSystem>();
            if (synth == null)
            {
                var go = new GameObject("ItemSynthesisSystem");
                synth = go.AddComponent<Project.Items.ItemSynthesisSystem>();
            }

            var picker = Object.FindFirstObjectByType<Project.UI.ItemPickerUI>();
            if (picker == null)
            {
                var canvas = Object.FindFirstObjectByType<Canvas>();
                if (canvas == null)
                {
                    var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                    canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                }
                var goPicker = new GameObject("ItemPickerUI");
                goPicker.transform.SetParent(canvas.transform, false);
                picker = goPicker.AddComponent<Project.UI.ItemPickerUI>();
            }
            // Auto-assign catalog if exists at default path
            {
                var cat = AssetDatabase.LoadAssetAtPath<ItemsCatalog>("Assets/_Project/ScriptableObjects/ItemsCatalog.asset");
                if (cat != null)
                {
                    var f = typeof(Project.UI.ItemPickerUI).GetField("catalog", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
                    f?.SetValue(picker, cat);
                }
            }

            var hud = Object.FindFirstObjectByType<Project.UI.ItemHudUI>();
            if (hud == null)
            {
                var canvas = Object.FindFirstObjectByType<Canvas>();
                var hudGo = new GameObject("ItemHudUI");
                hudGo.transform.SetParent(canvas.transform, false);
                hud = hudGo.AddComponent<Project.UI.ItemHudUI>();
            }

            Debug.Log("Scene wired for Items (Inventory, Runner, Synthesis, Picker, HUD). Catalog auto-assigned if found. If HUD slots are empty, run 'Create HUD Slot Prefab'.");
        }

        [MenuItem("Tools/Items/Remove Legacy Skills (Backup)")]
        public static void RemoveLegacySkillsWithBackup()
        {
            string src = "Assets/_Project/Scripts/Runtime/Skills";
            if (!AssetDatabase.IsValidFolder(src))
            {
                Debug.Log("Legacy skills folder not found: " + src);
                return;
            }
            string backupRoot = "Assets/_Backup";
            if (!AssetDatabase.IsValidFolder(backupRoot)) AssetDatabase.CreateFolder("Assets", "_Backup");
            string stamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string baseName = "LegacySkills_" + stamp;
            string dst = backupRoot + "/" + baseName;
            // 충돌 시 _2, _3 자동 증가
            int suffix = 2;
            while (AssetDatabase.IsValidFolder(dst))
            {
                dst = backupRoot + "/" + baseName + "_" + suffix;
                suffix++;
            }
            var parent = backupRoot; var name = System.IO.Path.GetFileName(dst);
            AssetDatabase.CreateFolder(parent, name);
            string err = AssetDatabase.MoveAsset(src, dst);
            if (!string.IsNullOrEmpty(err))
            {
                Debug.LogError("Move failed: " + err);
                return;
            }
            AssetDatabase.Refresh();
            Debug.Log("Legacy skills moved to: " + dst + "\nPlease fix any remaining references.");
        }

        [MenuItem("Tools/Items/Create HUD Container (Top-Left)")]
        public static void CreateHudContainer()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = go.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = go.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
                {
                    new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
                }
            }
            var container = new GameObject("ItemHUD_Container", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            container.transform.SetParent(canvas.transform, false);
            var rt = container.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(20, -20); rt.sizeDelta = new Vector2(600, 80);
            var hlg = container.GetComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.UpperLeft; hlg.spacing = 8; hlg.childForceExpandHeight = false; hlg.childForceExpandWidth = false;

            var hud = Object.FindFirstObjectByType<Project.UI.ItemHudUI>();
            if (hud == null)
            {
                var hudGo = new GameObject("ItemHudUI");
                hudGo.transform.SetParent(canvas.transform, false);
                hud = hudGo.AddComponent<Project.UI.ItemHudUI>();
            }
            hud.GetType().GetField("container", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public)?.SetValue(hud, container.GetComponent<RectTransform>());

            // Try auto-assign slot prefab if exists
            var slotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/ItemHudSlot.prefab");
            if (slotPrefab != null)
            {
                hud.GetType().GetField("slotPrefab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public)?.SetValue(hud, slotPrefab);
            }
            Debug.Log("HUD container created and ItemHudUI wired. Move/resize as needed.");
        }

        [MenuItem("Tools/Items/Localize Names & Descriptions (KR)")]
        public static void LocalizeNamesKR()
		{
			int changed = 0;
            // 모든 ItemDefinition을 통일적으로 처리
            var allGuids = AssetDatabase.FindAssets("t:Project.Items.ItemDefinition");
            foreach (var guid in allGuids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var def = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (def == null) continue;
                string nameKR = def.displayName; string descKR = def.description;
                switch (def.itemId)
                {
                    // Active
                    case "NovaPulse": nameKR = "노바 펄스"; descKR = "주기적으로 주변에 충격파를 방출합니다."; break;
                    case "OrbitalBlade": nameKR = "궤도 블레이드"; descKR = "플레이어 주위를 도는 칼날이 주변 적을 베어냅니다."; break;
                    case "Laser": nameKR = "레이저"; descKR = "강력한 직선 레이저 빔을 발사하여 적을 즉시 공격합니다."; break;
                    case "ArcBarrage": nameKR = "아크 바라지"; descKR = "부채꼴로 탄환을 연사합니다."; break;
                    case "GravityWell": nameKR = "중력장"; descKR = "지면에 중력장을 생성해 범위 내 적에게 지속 피해를 줍니다."; break;
                    case "ChainSeeker": nameKR = "체인 시커"; descKR = "가장 가까운 적에게 번개가 연쇄되어 여러 적을 타격합니다."; break;
                    case "SentinelOrb": nameKR = "센티넬 오브"; descKR = "궤도 드론이 주변을 돌며 사거리 내 적에게 탄환을 발사합니다."; break;
                    case "BounceBox": nameKR = "바운스 박스"; descKR = "플레이어를 중심으로 한 사각형 내부에서 튕기는 탄환을 생성합니다."; break;
                    // Passive
                    case "Gloves": nameKR = "스위프트 글러브"; descKR = "공격 쿨타임을 감소시킵니다."; break;
                    case "DamageUp": nameKR = "샤프 엣지"; descKR = "스킬 피해를 증가시킵니다."; break;
                    // Composite
                    case "ClockLaser": nameKR = "시계 레이저"; descKR = "플레이어 주변을 도는 강력한 지속 레이저"; break;
                }
                // 비어있거나 placeholder일 때만 덮어쓰기
                bool needName = string.IsNullOrWhiteSpace(def.displayName) || def.displayName == def.itemId;
                bool needDesc = string.IsNullOrWhiteSpace(def.description) || def.description == "Converted from SkillDefinition" || def.description == "Auto-migrated from UpgradeDefinition";
                if (needName) { def.displayName = nameKR; changed++; }
                if (needDesc) { def.description = descKR; changed++; }
                EditorUtility.SetDirty(def);
            }
			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			Debug.Log($"KR names/descriptions applied. Changed {changed} assets.");
		}

		[MenuItem("Tools/Items/Localize Names (KR) In Items Folder")] 
		public static void LocalizeNamesInItemsFolderKR()
		{
			string root = "Assets/_Project/ScriptableObjects/Items";
			int changed = 0;
			var guids = AssetDatabase.FindAssets("t:Project.Items.ItemDefinition", new[] { root });
			foreach (var guid in guids)
			{
				var path = AssetDatabase.GUIDToAssetPath(guid);
				var def = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
				if (def == null) continue;
				string nameKR = def.displayName; string descKR = def.description;
				switch (def.itemId)
				{
					case "NovaPulse": nameKR = "노바 펄스"; descKR = "주기적으로 주변에 충격파를 방출합니다."; break;
					case "OrbitalBlade": nameKR = "궤도 블레이드"; descKR = "플레이어 주위를 도는 칼날이 주변 적을 베어냅니다."; break;
                    case "Laser": nameKR = "레이저"; descKR = "강력한 직선 레이저 빔을 발사하여 적을 즉시 공격합니다."; break;
                    case "ArcBarrage": nameKR = "아크 바라지"; descKR = "부채꼴로 탄환을 연사합니다."; break;
					case "GravityWell": nameKR = "중력장"; descKR = "지면에 중력장을 생성해 범위 내 적에게 지속 피해를 줍니다."; break;
					case "ChainSeeker": nameKR = "체인 시커"; descKR = "가장 가까운 적에게 번개가 연쇄되어 여러 적을 타격합니다."; break;
					case "SentinelOrb": nameKR = "센티넬 오브"; descKR = "궤도 드론이 주변을 돌며 사거리 내 적에게 탄환을 발사합니다."; break;
					case "BounceBox": nameKR = "바운스 박스"; descKR = "플레이어를 중심으로 한 사각형 내부에서 튕기는 탄환을 생성합니다."; break;
                    case "Gloves": nameKR = "스위프트 글러브"; descKR = "공격 쿨타임을 감소시킵니다."; break;
                    case "DamageUp": nameKR = "샤프 엣지"; descKR = "스킬 피해를 증가시킵니다."; break;
					case "ClockLaser": nameKR = "시계 레이저"; descKR = "플레이어 주변을 도는 강력한 지속 레이저"; break;
				}
				bool needName = string.IsNullOrWhiteSpace(def.displayName) || def.displayName == def.itemId;
				bool needDesc = string.IsNullOrWhiteSpace(def.description) || def.description == "Converted from SkillDefinition" || def.description == "Auto-migrated from UpgradeDefinition";
				// fallback: 종류별 기본 문구
				if (string.IsNullOrWhiteSpace(nameKR)) nameKR = def.itemId;
				if (string.IsNullOrWhiteSpace(descKR))
				{
					if (def is ActiveItemDefinition) descKR = "전투에 사용되는 액티브 아이템.";
					else if (def is PassiveItemDefinition) descKR = "능력치를 강화하는 패시브 아이템.";
					else descKR = "두 아이템을 합성해 얻는 강력한 아이템.";
				}
				if (needName) { def.displayName = nameKR; changed++; }
				if (needDesc) { def.description = descKR; changed++; }
				EditorUtility.SetDirty(def);
			}
			AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
			Debug.Log($"KR names/descriptions applied in Items folder. Changed {changed} assets.");
		}

		[MenuItem("Tools/Items/Fix Item IDs & Names (Auto)")]
		public static void FixItemIdsAndNames()
		{
			string root = "Assets/_Project/ScriptableObjects/Items";
			int changed = 0;
			var guids = AssetDatabase.FindAssets("t:Project.Items.ItemDefinition", new[] { root });
			foreach (var guid in guids)
			{
				var path = AssetDatabase.GUIDToAssetPath(guid);
				var def = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
				if (def == null) continue;
				bool dirty = false;
				if (string.IsNullOrWhiteSpace(def.itemId))
				{
					string file = System.IO.Path.GetFileNameWithoutExtension(path);
					string id = RemovePrefix(file, new[] { "Active_", "Passive_", "Composite_" });
					id = id.Replace(" ", "").Replace("-", "_");
					def.itemId = id;
					dirty = true; changed++;
				}
				if (string.IsNullOrWhiteSpace(def.displayName) || def.displayName == def.itemId)
				{
					def.displayName = Humanize(def.itemId);
					dirty = true; changed++;
				}
				if (dirty) EditorUtility.SetDirty(def);
			}
			AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
			Debug.Log($"Fixed itemId/displayName for {changed} assets under {root}.");
		}

		private static string RemovePrefix(string src, string[] prefixes)
		{
			if (string.IsNullOrEmpty(src) || prefixes == null) return src;
			foreach (var p in prefixes)
			{
				if (!string.IsNullOrEmpty(p) && src.StartsWith(p)) return src.Substring(p.Length);
			}
			return src;
		}

		private static string Humanize(string id)
		{
			if (string.IsNullOrWhiteSpace(id)) return id;
			id = id.Replace("_", " ");
			var sb = new System.Text.StringBuilder(id.Length + 8);
			for (int i = 0; i < id.Length; i++)
			{
				char c = id[i];
				if (i > 0 && char.IsUpper(c) && id[i - 1] != ' ')
				{
					sb.Append(' ');
				}
				sb.Append(c);
			}
			return sb.ToString().Trim();
		}

		// TMP 한글 폴백 자동 설정
		[MenuItem("Tools/UI/TMP/Add Korean Fallback (OS) To Selected Font")]
		public static void AddKRFallbackToSelectedFont()
		{
			var selected = Selection.activeObject as TMP_FontAsset;
			if (selected == null)
			{
				Debug.LogWarning("Select a TMP Font Asset (e.g., PretendardVariable SDF) in Project view.");
				return;
			}
			var kr = CreateOrLoadKRFallbackFontAsset();
			if (kr == null) return;
			if (selected.fallbackFontAssetTable == null) selected.fallbackFontAssetTable = new List<TMP_FontAsset>();
			if (!selected.fallbackFontAssetTable.Contains(kr))
			{
				selected.fallbackFontAssetTable.Add(kr);
				EditorUtility.SetDirty(selected);
				AssetDatabase.SaveAssets();
				Debug.Log($"Added KR fallback '{kr.name}' to '{selected.name}'.");
			}
			else
			{
				Debug.Log($"'{selected.name}' already has KR fallback '{kr.name}'.");
			}
		}

		[MenuItem("Tools/UI/TMP/Setup Global TMP Fallback (OS)")]
		public static void SetupGlobalTMPFallback()
		{
			var kr = CreateOrLoadKRFallbackFontAsset();
			if (kr == null) return;
			if (TMP_Settings.instance == null)
			{
				Debug.LogWarning("TMP Settings asset not found. Create one via Window > TextMeshPro > Project Files GUID Remapping or Project Settings > TextMesh Pro.");
				return;
			}
			if (TMP_Settings.fallbackFontAssets == null) TMP_Settings.fallbackFontAssets = new List<TMP_FontAsset>();
			if (!TMP_Settings.fallbackFontAssets.Contains(kr))
			{
				TMP_Settings.fallbackFontAssets.Add(kr);
				EditorUtility.SetDirty(TMP_Settings.instance);
				AssetDatabase.SaveAssets();
				Debug.Log($"Global TMP fallback added: '{kr.name}'.");
			}
			else
			{
				Debug.Log("Global TMP fallback already contains KR font.");
			}
		}

		private static TMP_FontAsset CreateOrLoadKRFallbackFontAsset()
		{
			string dir = "Assets/_Project/Fonts";
			EnsureFolder(dir);
			// 1) 기존 TMP 폰트 에셋 있으면 사용
			string path = dir + "/KoreanFallback_SDF.asset";
			var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
			if (existing != null) return existing;
			// 2) 폰트 파일( ttf/otf )이 있으면 그걸로 생성
			var fontGuids = AssetDatabase.FindAssets("t:Font", new[] { dir });
			if (fontGuids != null && fontGuids.Length > 0)
			{
				var fontPath = AssetDatabase.GUIDToAssetPath(fontGuids[0]);
				var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
				if (font != null)
				{
					// Use simple overload to ensure atlas textures are initialized
					var fa = TMP_FontAsset.CreateFontAsset(font);
					fa.name = "KoreanFallback_SDF";
					AssetDatabase.CreateAsset(fa, path);
					// Ensure atlas texture exists to avoid UnassignedReferenceException
					if (fa.atlasTextures == null || fa.atlasTextures.Length == 0 || fa.atlasTextures[0] == null)
					{
						var tex = new Texture2D(1024, 1024, TextureFormat.Alpha8, false);
						tex.name = fa.name + "_Atlas0";
						AssetDatabase.AddObjectToAsset(tex, fa);
						fa.atlasTextures = new Texture2D[] { tex };
						EditorUtility.SetDirty(fa);
					}
					AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
					return fa;
				}
			}
			// 3) 폰트 파일이 없다면 안내 후 null 반환
			Debug.LogWarning("No KR font file found in Assets/_Project/Fonts. Use 'Tools/UI/TMP/Import Korean TTF and Create TMP Font Asset' to import a TTF/OTF.");
			return null;
		}

		[MenuItem("Tools/UI/TMP/Import Korean TTF and Create TMP Font Asset")]
		public static void ImportKR_TTF_And_CreateTMP()
		{
			string src = EditorUtility.OpenFilePanel("Select Korean TTF/OTF", System.Environment.GetFolderPath(System.Environment.SpecialFolder.Fonts), "ttf,otf");
			if (string.IsNullOrEmpty(src)) return;
			string dir = "Assets/_Project/Fonts";
			EnsureFolder(dir);
			string dst = System.IO.Path.Combine(dir, System.IO.Path.GetFileName(src)).Replace("\\", "/");
			FileUtil.CopyFileOrDirectory(src, dst);
			AssetDatabase.ImportAsset(dst);
			var font = AssetDatabase.LoadAssetAtPath<Font>(dst);
			if (font == null)
			{
				Debug.LogError("Failed to import font file.");
				return;
			}
			string faPath = dir + "/KoreanFallback_SDF.asset";
			var fa = TMP_FontAsset.CreateFontAsset(font);
			fa.name = "KoreanFallback_SDF";
			AssetDatabase.CreateAsset(fa, faPath);
			// Ensure atlas texture exists to avoid UnassignedReferenceException
			if (fa.atlasTextures == null || fa.atlasTextures.Length == 0 || fa.atlasTextures[0] == null)
			{
				var tex = new Texture2D(1024, 1024, TextureFormat.Alpha8, false);
				tex.name = fa.name + "_Atlas0";
				AssetDatabase.AddObjectToAsset(tex, fa);
				fa.atlasTextures = new Texture2D[] { tex };
				EditorUtility.SetDirty(fa);
			}
			AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
			Debug.Log("Imported KR font and created TMP SDF asset. You can now add it as fallback.");
		}

		[MenuItem("Tools/Items/Force Localize (KR) In Items Folder (Overwrite)")]
		public static void ForceLocalizeItemsFolderKR()
		{
			string root = "Assets/_Project/ScriptableObjects/Items";
			int changed = 0;
			var guids = AssetDatabase.FindAssets("t:Project.Items.ItemDefinition", new[] { root });
			foreach (var guid in guids)
			{
				var path = AssetDatabase.GUIDToAssetPath(guid);
				var def = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
				if (def == null) continue;
				string nameKR = def.displayName; string descKR = def.description;
				switch (def.itemId)
				{
					case "NovaPulse": nameKR = "노바 펄스"; descKR = "주기적으로 주변에 충격파를 방출합니다."; break;
					case "OrbitalBlade": nameKR = "궤도 블레이드"; descKR = "플레이어 주위를 도는 칼날이 주변 적을 베어냅니다."; break;
                    case "Laser": nameKR = "레이저"; descKR = "강력한 직선 레이저 빔을 발사하여 적을 즉시 공격합니다."; break;
                    case "ArcBarrage": nameKR = "아크 바라지"; descKR = "부채꼴로 탄환을 연사합니다."; break;
					case "GravityWell": nameKR = "중력장"; descKR = "지면에 중력장을 생성해 범위 내 적에게 지속 피해를 줍니다."; break;
					case "ChainSeeker": nameKR = "체인 시커"; descKR = "가장 가까운 적에게 번개가 연쇄되어 여러 적을 타격합니다."; break;
					case "SentinelOrb": nameKR = "센티넬 오브"; descKR = "궤도 드론이 주변을 돌며 사거리 내 적에게 탄환을 발사합니다."; break;
					case "BounceBox": nameKR = "바운스 박스"; descKR = "플레이어를 중심으로 한 사각형 내부에서 튕기는 탄환을 생성합니다."; break;
                    case "Gloves": nameKR = "스위프트 글러브"; descKR = "공격 쿨타임을 감소시킵니다."; break;
                    case "DamageUp": nameKR = "샤프 엣지"; descKR = "스킬 피해를 증가시킵니다."; break;
					case "ClockLaser": nameKR = "시계 레이저"; descKR = "플레이어 주변을 도는 강력한 지속 레이저"; break;
					default:
						// fallback
						if (string.IsNullOrWhiteSpace(nameKR)) nameKR = def.itemId;
						if (string.IsNullOrWhiteSpace(descKR))
						{
							if (def is ActiveItemDefinition) descKR = "전투에 사용되는 액티브 아이템.";
							else if (def is PassiveItemDefinition) descKR = "능력치를 강화하는 패시브 아이템.";
							else descKR = "두 아이템을 합성해 얻는 강력한 아이템.";
						}
						break;
				}
				def.displayName = nameKR;
				def.description = descKR;
				EditorUtility.SetDirty(def);
				changed++;
			}
			AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
			Debug.Log($"Force KR localization applied to {changed} assets under {root}.");
		}

		[MenuItem("Tools/Items/Generate Descriptions (Auto, KR)")]
		public static void GenerateDescriptionsAutoKR()
		{
			int changed = 0;
			var guids = AssetDatabase.FindAssets("t:Project.Items.ItemDefinition");
			foreach (var guid in guids)
			{
				var path = AssetDatabase.GUIDToAssetPath(guid);
				var def = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
				if (def == null) continue;
				string desc = BuildAutoDescriptionKR(def);
				if (!string.IsNullOrWhiteSpace(desc) && def.description != desc)
				{
					def.description = desc;
					EditorUtility.SetDirty(def);
					changed++;
				}
			}
			AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
			Debug.Log($"Auto descriptions generated (KR). Changed {changed} assets.");
		}

		private static string BuildAutoDescriptionKR(ItemDefinition def)
		{
			if (def is ActiveItemDefinition a)
			{
				var sb = new System.Text.StringBuilder(200);
				sb.Append("액티브 아이템. ");
				sb.Append($"기본 피해 {a.baseDamage:0.#}, 반경 {a.baseRange:0.#}m, 쿨다운 {a.baseCooldown:0.##}s.");
				if (!string.IsNullOrEmpty(a.runnerId)) sb.Append($" 런너: {a.runnerId}.");
				bool hasLv = (a.damageMulPerLevel != null && a.damageMulPerLevel.Length > 0) || (a.radiusMulPerLevel != null && a.radiusMulPerLevel.Length > 0) || (a.cooldownMulPerLevel != null && a.cooldownMulPerLevel.Length > 0);
				if (hasLv) sb.Append(" 레벨업 시 피해/범위/쿨다운이 향상됩니다.");
				return sb.ToString();
			}
			if (def is PassiveItemDefinition p)
			{
				var sb = new System.Text.StringBuilder(200);
				sb.Append("패시브 아이템. 레벨당: ");
				var any = false;
				// 첫 레벨 기준으로 안내(템플릿이 레벨별 동일 설계라는 가정)
				if (p.bonuses != null && p.bonuses.Length > 0)
				{
					var b = p.bonuses[0];
					AppendBonus(sb, ref any, b.damageMul, "+피해", true);
					AppendBonus(sb, ref any, b.radiusMul, "+범위", true);
					AppendBonus(sb, ref any, b.cooldownMul, "-쿨다운", true);
					AppendBonus(sb, ref any, b.moveSpeedAdd, "+이동속도", false, "m/s");
					AppendBonus(sb, ref any, b.pickupRangeAdd, "+픽업 범위", false, "m");
					AppendBonus(sb, ref any, b.maxHpMul, "+최대체력", true);
					AppendBonus(sb, ref any, b.armorAdd, "+방어", false);
					AppendBonus(sb, ref any, b.regenAdd, "+초당 회복", false);
					AppendBonus(sb, ref any, b.attackRangeMul, "+공격 범위", true);
					AppendBonus(sb, ref any, b.attackDistanceMul, "+공격 거리", true);
					AppendBonus(sb, ref any, b.projectileSpeedMul, "+투사체 속도", true);
					AppendBonus(sb, ref any, b.durationMul, "+지속 시간", true);
					if (b.projectileCountAdd != 0) { if (any) sb.Append(", "); sb.Append($"투사체 수 +{b.projectileCountAdd}"); any = true; }
					AppendBonus(sb, ref any, b.xpGainMul, "+경험치 획득", true);
				}
				if (!any) sb.Append("효과 없음");
				return sb.ToString();
			}
			if (def is CompositeItemDefinition c)
			{
				var sb = new System.Text.StringBuilder(200);
				sb.Append("합성 아이템. ");
				if (!string.IsNullOrEmpty(c.originActiveId) || !string.IsNullOrEmpty(c.originPassiveId))
					sb.Append($"조합: {c.originActiveId} + {c.originPassiveId}. ");
				sb.Append("강력한 복합 효과를 발휘합니다.");
				return sb.ToString();
			}
			return def.description;
		}

		private static void AppendBonus(System.Text.StringBuilder sb, ref bool any, float v, string label, bool isPercent, string unit = null)
		{
			if (v == 0f) return;
			if (any) sb.Append(", ");
			if (isPercent) sb.Append($"{label} {v * 100f:0.#}%");
			else sb.Append($"{label} {v:0.##}{(string.IsNullOrEmpty(unit) ? "" : unit)}");
			any = true;
		}

		[MenuItem("Tools/Items/Apply Behavior Descriptions (KR) (Overwrite)")]
		public static void ApplyBehaviorDescriptionsKR()
		{
			int changed = 0;
			var guids = AssetDatabase.FindAssets("t:Project.Items.ItemDefinition");
			foreach (var guid in guids)
			{
				var path = AssetDatabase.GUIDToAssetPath(guid);
				var def = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
				if (def == null) continue;
				string desc = BuildBehaviorDescriptionKR(def);
				if (!string.IsNullOrWhiteSpace(desc))
				{
					def.description = desc;
					EditorUtility.SetDirty(def);
					changed++;
				}
			}
			AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
			Debug.Log($"Behavior-style descriptions applied (KR). Changed {changed} assets.");
		}

		private static string BuildBehaviorDescriptionKR(ItemDefinition def)
		{
			if (def is ActiveItemDefinition a)
			{
				switch (a.itemId)
				{
					case "NovaPulse": return "주기적으로 충격파를 방출해 주변 적을 동시에 타격합니다.";
					case "OrbitalBlade": return "플레이어 주위를 도는 칼날이 접촉한 적에게 연속 피해를 줍니다.";
					case "Laser": return "강력한 직선 레이저 빔을 발사하여 적을 즉시 공격합니다.";
					case "ArcBarrage": return "가장 가까운 적 방향으로 부채꼴 탄막을 발사합니다.";
					case "GravityWell": return "지면에 중력장을 생성해 적을 느리게 하며 지속 피해를 줍니다.";
					case "ChainSeeker": return "가장 가까운 적을 번개로 타격하고 주변 적에게 연쇄됩니다.";
					case "SentinelOrb": return "궤도 드론이 사거리 내 적을 발견하면 탄환을 자동으로 발사합니다.";
					case "BounceBox": return "플레이어를 중심으로 한 사각형 영역 안에서 튕기는 탄환을 생성합니다.";
					default: return "전투에 사용되는 액티브 아이템입니다.";
				}
			}
			if (def is PassiveItemDefinition p)
			{
				switch (p.itemId)
				{
					case "MaxHpUp": return "최대 체력이 증가합니다.";
					case "ArmorUp": return "방어력이 증가하여 받는 피해가 감소합니다.";
					case "RegenUp": return "초당 체력 회복량이 증가합니다.";
					case "AttackRangeUp": return "스킬의 공격 범위가 증가합니다.";
					case "AttackDistanceUp": return "스킬의 공격 사정거리가 증가합니다.";
					case "DamageUp": return "스킬의 공격 데미지가 증가합니다.";
					case "ProjectileSpeedUp": return "투사체 속도가 증가합니다.";
					case "DurationUp": return "스킬과 효과의 지속 시간이 증가합니다.";
					case "ProjectileCountUp": return "발사되는 투사체 수가 증가합니다.";
                    case "XpGainUp": return "얻는 경험치가 증가합니다.";
                    case "Gloves": return "스킬 쿨다운이 감소하여 더 자주 발동합니다.";
					default: return "능력치를 강화하는 패시브 아이템입니다.";
				}
			}
			if (def is CompositeItemDefinition c)
			{
				if (c.itemId == "ClockLaser") return "플레이어 주변을 도는 강력한 레이저로 지속적으로 적을 태웁니다.";
				return "두 아이템을 합성해 얻는 강력한 복합 아이템입니다.";
			}
			            return def.description;
		}

        private static GameObject CreateVFXPrefab(string name, PrimitiveType primitiveType, Color color)
        {
            var vfxGO = new GameObject(name);
            vfxGO.transform.localScale = Vector3.one * 0.5f;

            var renderer = vfxGO.AddComponent<MeshRenderer>();
            var meshFilter = vfxGO.AddComponent<MeshFilter>();
            
            // 프리미티브 생성 후 메시 가져오기
            var tempPrimitive = GameObject.CreatePrimitive(primitiveType);
            meshFilter.sharedMesh = tempPrimitive.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(tempPrimitive);

            var material = new Material(Shader.Find("Standard"));
            material.color = color;
            renderer.sharedMaterial = material;

            string path = $"Assets/_Project/Prefabs/VFX/{name}.prefab";
            EnsureFolder("Assets/_Project/Prefabs/VFX");
            var prefab = PrefabUtility.SaveAsPrefabAsset(vfxGO, path);
            Object.DestroyImmediate(vfxGO);

            return prefab;
        }

        private static GameObject CreateXpOrbPrefab()
        {
            var xpOrbGO = new GameObject("XpOrb");
            xpOrbGO.transform.localScale = Vector3.one * 0.3f;

            var renderer = xpOrbGO.AddComponent<MeshRenderer>();
            var meshFilter = xpOrbGO.AddComponent<MeshFilter>();
            
            // 구체 프리미티브 생성 후 메시 가져오기
            var tempSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            meshFilter.sharedMesh = tempSphere.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(tempSphere);

            var material = new Material(Shader.Find("Standard"));
            material.color = new Color(0.2f, 0.8f, 1f, 0.8f); // 하늘색
            renderer.sharedMaterial = material;

            // XP 오브 컴포넌트 추가
            xpOrbGO.AddComponent<Project.Progression.XpOrb>();

            string path = "Assets/_Project/Prefabs/XpOrb.prefab";
            EnsureFolder("Assets/_Project/Prefabs");
            var prefab = PrefabUtility.SaveAsPrefabAsset(xpOrbGO, path);
            Object.DestroyImmediate(xpOrbGO);

            return prefab;
        }

        [MenuItem("Tools/Setup Pooling System")]
        public static void SetupPoolingSystem()
        {
            // PoolManager 찾기 또는 생성
            var poolManager = Object.FindFirstObjectByType<Project.Core.PoolManager>();
            if (poolManager == null)
            {
                var poolManagerGO = new GameObject("PoolManager");
                poolManager = poolManagerGO.AddComponent<Project.Core.PoolManager>();
            }

            // 풀 설정
            var poolItems = new System.Collections.Generic.List<Project.Core.PoolManager.PoolItem>
            {
                // VFX 풀들
                new Project.Core.PoolManager.PoolItem
                {
                    tag = "HitSparkVFX",
                    prefab = CreateVFXPrefab("HitSparkVFX", PrimitiveType.Sphere, Color.yellow),
                    size = 20,
                    expandable = true
                },
                new Project.Core.PoolManager.PoolItem
                {
                    tag = "RadialPulseVFX",
                    prefab = CreateVFXPrefab("RadialPulseVFX", PrimitiveType.Sphere, Color.cyan),
                    size = 10,
                    expandable = true
                },
                new Project.Core.PoolManager.PoolItem
                {
                    tag = "XpOrb",
                    prefab = CreateXpOrbPrefab(),
                    size = 30,
                    expandable = true
                },
                // Boomerang 풀 추가
                new Project.Core.PoolManager.PoolItem
                {
                    tag = "Boomerang",
                    prefab = CreateBoomerangPrefab(),
                    size = 20,
                    expandable = true
                }
            };

            // PoolManager에 설정 적용
            var serializedObject = new SerializedObject(poolManager);
            var poolItemsProperty = serializedObject.FindProperty("poolItems");
            poolItemsProperty.ClearArray();
            poolItemsProperty.arraySize = poolItems.Count;

            for (int i = 0; i < poolItems.Count; i++)
            {
                var element = poolItemsProperty.GetArrayElementAtIndex(i);
                var item = poolItems[i];
                
                element.FindPropertyRelative("tag").stringValue = item.tag;
                element.FindPropertyRelative("prefab").objectReferenceValue = item.prefab;
                element.FindPropertyRelative("size").intValue = item.size;
                element.FindPropertyRelative("expandable").boolValue = item.expandable;
            }

            serializedObject.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            Debug.Log("Pooling system setup complete!");
        }

        private static GameObject CreateBoomerangPrefab()
        {
            var boomerangGO = new GameObject("BoomerangProjectile");
            
            // 기본 컴포넌트 추가
            var sphereCollider = boomerangGO.AddComponent<SphereCollider>();
            sphereCollider.isTrigger = true;
            sphereCollider.radius = 0.25f;
            
            var rigidbody = boomerangGO.AddComponent<Rigidbody>();
            rigidbody.isKinematic = true;
            rigidbody.useGravity = false;
            
            // BoomerangProjectile 컴포넌트 추가
            boomerangGO.AddComponent<Project.Items.ActiveRunners.BoomerangProjectile>();

            string path = "Assets/_Project/Prefabs/BoomerangProjectile.prefab";
            EnsureFolder("Assets/_Project/Prefabs");
            var prefab = PrefabUtility.SaveAsPrefabAsset(boomerangGO, path);
            Object.DestroyImmediate(boomerangGO);

            return prefab;
        }
    }
}


