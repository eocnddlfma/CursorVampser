using Project.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Project.Enemies
{
	[RequireComponent(typeof(NavMeshAgent))]
	[RequireComponent(typeof(HealthComponent))]
	public sealed class FastRunner : EnemyBase
	{
		[SerializeField] private float runSpeed = 6.0f; // 속도 증가
		[SerializeField] private float runnerAttackRange = 1.6f;
		[SerializeField] private int runnerDamage = 10; // 8에서 10으로 변경

		protected override float GetBaseSpeed()
		{
			return Mathf.Max(4.0f, runSpeed); // 최소 4.0f 보장
		}

		protected override void Awake()
		{
			base.Awake();
			if (agent != null)
			{
				agent.speed = Mathf.Max(4.0f, runSpeed); // 최소 4.0f 보장
				agent.acceleration = 28f; // 가속도도 증가
				agent.angularSpeed = 720f;
			}
			attackRange = runnerAttackRange;
			damage = runnerDamage;
			baseCooldown = 1.2f;
			telegraphTime = 0.25f;
			hitDelay = 0.05f;
			recoveryTime = 0.2f;
		}
	}
}




