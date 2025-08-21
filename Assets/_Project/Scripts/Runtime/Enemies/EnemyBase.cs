using Project.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Project.Enemies
{
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(HealthComponent))]
    public class EnemyBase : MonoBehaviour
    {
        [SerializeField] protected float attackRange = 1.8f;
        [SerializeField] protected float baseCooldown = 1.6f;
        [SerializeField] protected float telegraphTime = 0.4f;
        [SerializeField] protected float hitDelay = 0.1f;
        [SerializeField] protected float recoveryTime = 0.4f;
        [SerializeField] protected int damage = 10;

        [Header("Animation")]
        [SerializeField] protected Animator animator;
        [SerializeField] protected string movingParameterName = "Moving";

        protected NavMeshAgent agent;
        protected Transform player;
        protected HealthComponent health;

        protected bool isAttacking;
        protected float cooldown;
        protected bool _isMoving;

        protected virtual void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<HealthComponent>();
            var playerObj = GameObject.FindGameObjectWithTag("Player");
            player = playerObj != null ? playerObj.transform : null;
            
            // EnemyDeathTracker 자동 추가
            if (GetComponent<EnemyDeathTracker>() == null)
            {
                gameObject.AddComponent<EnemyDeathTracker>();
            }
            
            // NavMeshAgent 설정 - Y축 이동 제한
            if (agent != null)
            {
                // Y축 이동 제한
                agent.height = 2f;
                agent.baseOffset = 0f;
                agent.radius = 0.5f;
                
                // 최소 이동속도 보장 + 시간에 따른 배율 적용
                float baseSpeed = Mathf.Max(4.0f, GetBaseSpeed());
                float timeSpeedMultiplier = Project.Combat.EnemyScaling.CurrentSpeedMul;
                agent.speed = baseSpeed * timeSpeedMultiplier;
                
                // Y축 이동 제한을 위한 추가 설정
                agent.updateRotation = true;
                agent.updateUpAxis = false; // Y축 업데이트 비활성화
            }
            
            // Animator 자동 찾기
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
        }

        protected virtual void Update()
        {
            // Y값 고정 (지면에 붙어있도록) - 사망 상태에서도 적용
            Vector3 currentPos = transform.position;
            if (currentPos.y != 0f)
            {
                currentPos.y = 0f;
                transform.position = currentPos;
            }
            
            if (health.IsDead) { 
                agent.isStopped = true; 
                UpdateAnimation(false);
                return; 
            }
            if (player == null) return;

            // 슬로우 효과 적용
            ApplySlowEffect();
            
            // 데미지 배수 적용
            ApplyDamageMultiplier();

            if (cooldown > 0f) cooldown -= Time.deltaTime;
            if (isAttacking) return;

            // 넉백은 순간이동으로 처리되므로 이동 제한 제거

            float dist = Vector3.Distance(transform.position, player.position);
            if (dist > attackRange || cooldown > 0f)
            {
                agent.isStopped = false;
                agent.SetDestination(player.position);
                UpdateAnimation(true);
                return;
            }
            UpdateAnimation(false);
            StartCoroutine(AttackRoutine());
        }

        protected virtual void UpdateAnimation(bool moving)
        {
            if (animator == null) return;
            
            // 이동 상태 업데이트
            if (_isMoving != moving)
            {
                _isMoving = moving;
                animator.SetBool(movingParameterName, moving);
            }
        }

        protected virtual System.Collections.IEnumerator AttackRoutine()
        {
            isAttacking = true;
            agent.isStopped = true;
            
            yield return new WaitForSeconds(telegraphTime);
            yield return new WaitForSeconds(hitDelay);
            DoDamage();
            yield return new WaitForSeconds(recoveryTime);
            
            cooldown = baseCooldown;
            isAttacking = false;
            agent.isStopped = false;
        }

        protected virtual void DoDamage()
        {
            if (player == null) return;
            if (Vector3.Distance(transform.position, player.position) <= attackRange + 0.2f)
            {
                if (player.TryGetComponent<IHealth>(out var h))
                {
                    // 시간에 따른 데미지 배수 적용
                    float finalDamage = damage * Project.Combat.EnemyScaling.CurrentDamageMul;
                    h.ApplyDamage(finalDamage, DamageType.Melee, player.position);
                }
            }
        }

        protected virtual void OnEnable()
        {
            // 레벨 비례 체력 증가 제거 - 시간 비례만 사용
            // HealthComponent.Awake()에서 시간 기반 체력 배율이 자동으로 적용됨
        }

        protected virtual void ApplySlowEffect()
        {
            float baseSpeed = GetBaseSpeed();
            
            // 시간에 따른 이동속도 배율 적용
            float timeSpeedMultiplier = Project.Combat.EnemyScaling.CurrentSpeedMul;
            baseSpeed *= timeSpeedMultiplier;
            
            if (health.IsSlowed())
            {
                float slowMultiplier = health.GetSlowMultiplier();
                agent.speed = baseSpeed * slowMultiplier;
            }
            else
            {
                agent.speed = baseSpeed;
            }
        }

        protected virtual void ApplyDamageMultiplier()
        {
            // 시간에 따른 데미지 배수 적용
            float damageMultiplier = Project.Combat.EnemyScaling.CurrentDamageMul;
            // 실제 데미지 계산은 DoDamage에서 처리
        }

        protected virtual float GetBaseSpeed()
        {
            // 각 적 타입에서 오버라이드하여 기본 속도 반환
            return Mathf.Max(4.0f, 4.5f); // 최소 4.0f 보장
        }
    }
}



