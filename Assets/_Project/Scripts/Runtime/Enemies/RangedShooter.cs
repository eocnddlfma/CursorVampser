using Project.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Project.Enemies
{
	[RequireComponent(typeof(NavMeshAgent))]
	[RequireComponent(typeof(HealthComponent))]
	public sealed class RangedShooter : EnemyBase
	{
		[SerializeField] private float keepDistance = 40f; // 15f -> 20f (사거리 증가)
		[SerializeField] private float shootInterval = 1.8f;
		[SerializeField] private float projectileSpeed = 12f; // 16f -> 12f (투사체 속도 감소)
		[SerializeField] private float projectileDamage = 10f; // 10으로 설정
		[SerializeField] private GameObject projectilePrefab;

		protected override float GetBaseSpeed()
		{
			return 2.5f; // 3.5f -> 2.5f (이동속도 감소)
		}

		protected override void Awake()
		{
			base.Awake();
			attackRange = keepDistance - 0.2f; // 19.8f (20f - 0.2f)
			baseCooldown = shootInterval;
			damage = Mathf.RoundToInt(projectileDamage);
			telegraphTime = 0.2f; hitDelay = 0.05f; recoveryTime = 0.2f;
			if (agent != null)
			{
				agent.speed = 2.5f; // 3.5f -> 2.5f (이동속도 감소)
				agent.acceleration = 12f; // 16f -> 12f (가속도 감소)
				agent.angularSpeed = 540f;
			}
		}

        protected override System.Collections.IEnumerator AttackRoutine()
		{
			isAttacking = true;
			agent.isStopped = true;
            
            // 원거리 공격 패링: 실제 투사체 발사 시점에 맞춰 전조 생성
            yield return new WaitForSeconds(telegraphTime);
            
            // 투사체 발사 직전에 패링 창 생성 (짧은 시간)
            var tgObj = new GameObject("AttackTelegraph");
            tgObj.transform.SetParent(transform, false);
            tgObj.transform.forward = (player.position - transform.position).normalized;
            var tele = tgObj.AddComponent<AttackTelegraph>();
            tele.Configure(0.15f, 0.1f, 8f); // 패링 시간 0.15초, 히트 시간 0.1초, 범위 8m
            tele.SetAllowParry(true);
            tele.Begin();
            
            yield return new WaitForSeconds(hitDelay);
			ShootProjectile();
            
            // 투사체 발사 후 전조 제거
            yield return new WaitForSeconds(0.1f);
            Object.Destroy(tgObj);
            
			yield return new WaitForSeconds(recoveryTime);
			cooldown = baseCooldown;
			isAttacking = false;
			agent.isStopped = false;
		}

		private void ShootProjectile()
		{
			if (player == null) return;
			// 생성
			GameObject proj;
			if (projectilePrefab != null)
			{
				proj = Instantiate(projectilePrefab, transform.position + transform.forward * 0.6f + Vector3.up * 0.6f, Quaternion.LookRotation((player.position - transform.position).normalized, Vector3.up));
			}
			else
			{
				proj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
				proj.name = "Projectile_Enemy";
				// 투사체 크기 줄이기
				proj.transform.localScale = Vector3.one * 0.3f; // 기본 크기의 30%로 축소
				// SphereCollider 제거하지 않음 (Projectile 스크립트가 필요로 함)
				proj.transform.position = transform.position + transform.forward * 0.6f + Vector3.up * 0.6f;
				proj.transform.rotation = Quaternion.LookRotation((player.position - transform.position).normalized, Vector3.up);
				proj.AddComponent<Projectile>();
			}
			
			// 시간에 따른 데미지 배수 적용
			float finalDamage = projectileDamage * Project.Combat.EnemyScaling.CurrentDamageMul;
			
			// ReflectableProjectile 컴포넌트 추가
			var reflectable = proj.GetComponent<ReflectableProjectile>();
			if (reflectable == null)
			{
				reflectable = proj.AddComponent<ReflectableProjectile>();
			}
			reflectable.Initialize(transform, finalDamage, projectileSpeed);
			
			var p = proj.GetComponent<Projectile>();
			if (p != null)
			{
				p.SetDamage(finalDamage);
				p.SetSpeed(projectileSpeed);
				p.SetMaxPenetration(0);
				p.SetOwner(transform); // 소유자 설정 (적)
			}
		}
	}
}


