using System.Collections;
using Project.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Project.Enemies
{
    public sealed class BossController : EnemyBase
    {
        [Header("Boss Pattern Timings")]
        [SerializeField] private float slamTelegraph = 0.9f;
        [SerializeField] private float slamRadius = 9f; // AoE 공격 범위 (6f * 1.5)
        [SerializeField] private float slamAttackRange = 4.5f; // 공격 시도 사거리 (3f * 1.5)

        [SerializeField] private float dashTelegraph = 0.5f;
        [SerializeField] private float dashHitDelay = 0.15f;

        [SerializeField] private float volleyTelegraph = 0.7f;

        [Header("Boss Damage")]
        [SerializeField] private float slamDamagePercent = 0.1f; // 플레이어 체력의 10% (20%에서 감소)
        [SerializeField] private float slamDamageBase = 50f; // 기본 50 데미지 (100에서 감소)
        // [SerializeField] private float dashDamagePercent = 0.2f; // 현재 사용하지 않음
        // [SerializeField] private float dashDamageBase = 100f; // 현재 사용하지 않음
        [SerializeField] private float volleyDamagePercent = 0.2f;
        [SerializeField] private float volleyDamageBase = 100f;

        [SerializeField] private AttackTelegraph telegraph;
        
        [Header("Counter System")]
        [SerializeField] private BossCounterSystem counterSystem;
        
        [Header("Counter Visual")]
        [SerializeField] private Renderer bossRenderer;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color counterColor = Color.yellow;
        [SerializeField] private float counterFlashDuration = 0.3f;
        
        [Header("Animation")]
        [SerializeField] private Animator bossAnimator;

        private int _patternIndex;
        
        // 실행 중인 코루틴들을 추적하기 위한 변수들
        private Coroutine _currentSlamCoroutine;
        private Coroutine _counterFlashCoroutine;
        private Coroutine _counterSuccessCoroutine;
        private Coroutine _dizzyEndCoroutine;
        private Coroutine _delayedVictoryCoroutine;
        
        // 애니메이션 이벤트용 변수들
        // private bool _isAnimationEventReady = false; // 현재 사용하지 않음
        private System.Action _pendingAnimationEvent;
        


        protected override void Awake()
        {
            base.Awake();
            
            // 보스 쿨타임을 더 짧게 설정
            baseCooldown = 0.8f; // 1.6f에서 0.8f로 감소
            
            // 보스 태그 설정
            if (gameObject.tag != "Boss")
            {
                gameObject.tag = "Boss";
            }
            
            // 카운터 시스템 자동 찾기
            if (counterSystem == null)
                counterSystem = GetComponent<BossCounterSystem>();
            
            // AttackTelegraph 자동 찾기/생성
            if (telegraph == null)
            {
                // 자식에서 찾기
                telegraph = GetComponentInChildren<AttackTelegraph>();
                if (telegraph == null)
                {
                    // 없으면 생성
                    var telegraphObj = new GameObject("AttackTelegraph");
                    telegraphObj.transform.SetParent(transform, false);
                    telegraph = telegraphObj.AddComponent<AttackTelegraph>();
                }
                
            }
            
            // 보스 렌더러 자동 찾기
            if (bossRenderer == null)
            {
                bossRenderer = GetComponent<Renderer>();
                if (bossRenderer == null)
                {
                    bossRenderer = GetComponentInChildren<Renderer>();
                }
            }
            
            // 보스 애니메이터 자동 찾기
            if (bossAnimator == null)
            {
                bossAnimator = GetComponent<Animator>();
                if (bossAnimator == null)
                {
                    bossAnimator = GetComponentInChildren<Animator>();
                }
            }
            
            // 자식 애니메이터에 BossAnimationEventHandler 자동 추가
            if (bossAnimator != null)
            {
                var animatorGameObject = bossAnimator.gameObject;
                if (animatorGameObject.GetComponent<BossAnimationEventHandler>() == null)
                {
                    animatorGameObject.AddComponent<BossAnimationEventHandler>();
                }
            }
            
            // EnemyDeathTracker 자동 추가 (보스도 적 처치 카운트에 포함)
            if (GetComponent<EnemyDeathTracker>() == null)
            {
                gameObject.AddComponent<EnemyDeathTracker>();
            }
                
            // 보스 사망 시 게임 승리 처리
            health.OnDied += OnBossDeath;
            

        }
        

        

        
        private void OnDestroy()
        {
            // 이벤트 구독 해제
            if (health != null)
            {
                health.OnDied -= OnBossDeath;
            }
            
            // 실행 중인 모든 코루틴 정리
            StopAllCoroutines();
            
            // 개별 코루틴 정리
            if (_currentSlamCoroutine != null)
            {
                StopCoroutine(_currentSlamCoroutine);
                _currentSlamCoroutine = null;
            }
            if (_counterFlashCoroutine != null)
            {
                StopCoroutine(_counterFlashCoroutine);
                _counterFlashCoroutine = null;
            }
            if (_counterSuccessCoroutine != null)
            {
                StopCoroutine(_counterSuccessCoroutine);
                _counterSuccessCoroutine = null;
            }
            if (_dizzyEndCoroutine != null)
            {
                StopCoroutine(_dizzyEndCoroutine);
                _dizzyEndCoroutine = null;
            }
            
            // AttackTelegraph 이벤트 해제
            if (telegraph != null)
            {
                telegraph.OnParried -= OnParriedSlam;
                telegraph.OnParried -= OnParriedDash;
                telegraph.OnParried -= OnParriedVolley;
            }
            

        }

        private float CalculateBossDamage(float damagePercent, float damageBase)
        {
            if (player == null) return damageBase;
            
            // 플레이어 체력 가져오기
            var playerHealth = player.GetComponent<IHealth>();
            if (playerHealth == null) return damageBase;
            
            // 플레이어 체력의 20% + 기본 데미지
            float playerHpPercent = playerHealth.Max * damagePercent;
            float totalDamage = playerHpPercent + damageBase;
            
            // 시간에 따른 데미지 배수 적용
            return totalDamage * Project.Combat.EnemyScaling.CurrentDamageMul;
        }

        protected override void UpdateAnimation(bool moving)
        {
            if (bossAnimator == null) return;
            
            // Moving 파라미터 설정 (이동/Idle 구분)
            bossAnimator.SetBool("Moving", moving);
        }
        
        private void SetAttackTrigger()
        {
            if (bossAnimator == null) return;
            
            // Attack 트리거 설정 (Idle -> Taunting, Taunting -> Attack2)
            bossAnimator.SetTrigger("Attack");
        }
        
        private void SetCounterTrigger()
        {
            if (bossAnimator == null) return;
            
            // Counter 트리거 설정 (Taunting -> Dizzy)
            bossAnimator.SetTrigger("Counter");
        }
        
        private void SetDizzyEndTrigger()
        {
            if (bossAnimator == null) return;
            
            // DizzyEnd 트리거 설정 (Dizzy -> Idle)
            bossAnimator.SetTrigger("DizzyEnd");
        }
        
        private IEnumerator DizzyEndAfterStun(float stunDuration)
        {
            yield return new WaitForSeconds(stunDuration);
            
            // 스턴이 끝나면 Dizzy -> Idle (DizzyEnd 트리거)
            SetDizzyEndTrigger();
        }

        protected override void Update()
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
            if (health.IsStunned()) { 
                agent.isStopped = true; 
                UpdateAnimation(false);
                return; 
            }
            
            // 스턴이 끝났으면 공격 상태 리셋
            if (!health.IsStunned() && isAttacking)
            {
                isAttacking = false;
                agent.isStopped = false;
                Debug.Log("BossController: 스턴 종료 - 공격 상태 리셋");
            }
            
            if (player == null) return;
            if (isAttacking) return;
            
            // 보스는 플레이어를 향해 이동 (Slam 공격 시도 사거리 사용)
            float dist = Vector3.Distance(transform.position, player.position);
            if (dist > slamAttackRange)
            {
                agent.isStopped = false;
                agent.SetDestination(player.position);
                UpdateAnimation(true);
            }
            else
            {
                agent.isStopped = true;
                UpdateAnimation(false);
                StartCoroutine(PatternLoop());
            }
        }
        
        // 기본 공격 시스템 완전 차단
        protected override System.Collections.IEnumerator AttackRoutine()
        {
            // 보스는 기본 공격을 사용하지 않음
            yield break;
        }
        


        private IEnumerator PatternLoop()
        {
            isAttacking = true;
            agent.isStopped = true;
            
            // Slam 패턴만 사용 (코루틴 추적)
            _currentSlamCoroutine = StartCoroutine(Slam());
            yield return _currentSlamCoroutine;
            _currentSlamCoroutine = null;
            
            // 스턴 상태가 아니면에만 다음 공격 준비
            if (!health.IsStunned())
            {
                agent.isStopped = false;
                isAttacking = false;
                cooldown = baseCooldown;
            }
        }

        private IEnumerator Slam()
        {
            if (telegraph == null) yield break;
            
            // 1. Idle -> Taunting (Attack 트리거) - 즉시
            SetAttackTrigger();
            
            // 2. 애니메이션 이벤트 대기 (시간 대기 제거)
            // OnAttackStart 이벤트에서 카운터 설정됨
            // OnAttackHit 이벤트에서 실제 공격 실행됨
            
            // 3. 공격 애니메이션 완료까지 대기 (애니메이션 이벤트로 처리됨)
            yield return new WaitForSeconds(1.0f); // 애니메이션 완료 대기
            
            // 4. 회복 시간
            yield return new WaitForSeconds(recoveryTime);
        }

        private bool _hasProcessedSlamParry = false;
        
        private void OnParriedSlam(ParryResult result)
        {
            if (_hasProcessedSlamParry) return;
            
            _hasProcessedSlamParry = true;
            
            if (result == ParryResult.Success)
            {
                SetCounterTrigger();
                health.ApplyStun(4f);
                health.SetVulnerableMultiplier(3f, 4f);
                OnCounterSuccess();
                _dizzyEndCoroutine = StartCoroutine(DizzyEndAfterStun(4f));
            }
            
            counterSystem?.OnBossParried(result);
        }

        private IEnumerator DashSlash()
        {
            if (telegraph == null) yield break;
            
            // Idle -> Taunting (Attack 트리거)
            SetAttackTrigger();
            
            telegraph.Configure(0.20f, dashTelegraph + dashHitDelay, attackRange + 1.5f);
            telegraph.SetAllowParry(true);
            telegraph.Begin();
            
            // 카운터 가능 신호 시작
            StartCoroutine(CounterFlashAnimation());
            
            // Dash 준비 VFX
            CreateDashChargeVFX();
            
            yield return new WaitForSeconds(dashTelegraph);
            
            // Taunting -> Attack2는 애니메이션 이벤트에서 자동으로 처리됨
            
            yield return new WaitForSeconds(dashHitDelay);
            
            // Dash 궤적과 베기 VFX
            CreateDashSlashVFX();
            
            DoDamage();
            yield return new WaitForSeconds(recoveryTime);
        }

        private void OnParriedDash(ParryResult result)
        {
            // 기존 카운터 효과
            if (result == ParryResult.Success)
            {
                // Taunting -> Dizzy (Counter 트리거)
                SetCounterTrigger();
                
                // 카운터 대미지
                health.ApplyStun(0.6f);
                health.SetVulnerableMultiplier(3f, 0.6f);
                
                // 카운터 성공 시각적 효과
                OnCounterSuccess();
                
                // 스턴이 끝나면 Dizzy -> Idle (DizzyEnd 트리거)
                StartCoroutine(DizzyEndAfterStun(0.6f));
            }
            
            // 카운터 시스템에 패링 결과 전달
            counterSystem?.OnBossParried(result);
        }

        protected override void DoDamage()
        {
            // 보스는 기본 공격 데미지를 사용하지 않음 (Slam 패턴만 사용)
            // DashSlash 패턴은 별도로 구현되어 있음
        }
        
        // ===== 애니메이션 이벤트용 Public 메서드들 =====
        
        /// <summary>
        /// <summary>
        /// 애니메이션 이벤트: 공격 시작 시점
        /// </summary>
        public void OnAttackStart()
        {
            Debug.Log($"BossController: 공격 시작 - 패링 가능 설정 (창: 0.20s, 범위: {slamRadius}m)");
            
            // 중복 처리 플래그 리셋
            _hasProcessedSlamParry = false;
            
            // 공격 시작과 동시에 카운터 가능하게 설정
            if (telegraph != null)
            {
                // 패링 창을 애니메이션 이벤트 기반으로 설정 (시간 무시)
                telegraph.Configure(999f, 999f, slamRadius); // hitAt을 999초로 설정하여 자동 종료 방지
                telegraph.SetAllowParry(true);
                telegraph.SetShowRange(true); // 카운터 가능한 공격이므로 범위 표시
                
                // 이벤트 구독을 Begin() 전에 설정 (중복 구독 방지)
                telegraph.OnParried -= OnParriedSlam; // 기존 구독 해제
                telegraph.OnParried += OnParriedSlam; // 새로 구독
                
                telegraph.Begin();
                
                // 카운터 가능 신호 시작
                if (_counterFlashCoroutine != null)
                {
                    StopCoroutine(_counterFlashCoroutine);
                }
                _counterFlashCoroutine = StartCoroutine(CounterFlashAnimation());
            }
            
            if (_pendingAnimationEvent != null)
            {
                _pendingAnimationEvent.Invoke();
                _pendingAnimationEvent = null;
            }
        }
        

        
        /// <summary>
        /// 애니메이션 이벤트: 공격 히트 시점
        /// </summary>
        public void OnAttackHit()
        {
            Debug.Log($"BossController: 공격 히트 - 패링 종료, 실제 공격 실행");
            
            // 카운터 종료 및 이벤트 구독 해제
            if (telegraph != null)
            {
                telegraph.SetAllowParry(false);
                telegraph.SetShowRange(false);
                telegraph.OnParried -= OnParriedSlam; // 이벤트 구독 해제
            }
            
            // 실제 공격 실행
            ExecuteSlamAttack();
        }
        
        /// <summary>
        /// 애니메이션 이벤트: 공격 종료 시점
        /// </summary>
        public void OnAttackEnd()
        {
        }
        
        public void OnReady()
        {
        }
        
        public void OnCounterStart()
        {
            if (_counterFlashCoroutine != null)
            {
                StopCoroutine(_counterFlashCoroutine);
            }
            _counterFlashCoroutine = StartCoroutine(CounterFlashAnimation());
        }
        
        public void OnCounterEnd()
        {
        }
        
        // ===== 실제 공격 실행 메서드 =====
        
        private void ExecuteSlamAttack()
        {
            // Slam 충격파 VFX
            CreateSlamImpactVFX();
            
            // AoE 피해 (보스 자신 제외)
            float slamDamage = CalculateBossDamage(slamDamagePercent, slamDamageBase);
            var cols = Physics.OverlapSphere(transform.position, slamRadius);
            foreach (var c in cols)
            {
                if (c != null && c.TryGetComponent<IHealth>(out var h))
                {
                    // 보스 자신은 제외
                    if (c.gameObject != gameObject)
                    {
                        h.ApplyDamage(slamDamage, DamageType.Boss, c.transform.position);
                    }
                }
            }
        }

        private IEnumerator Volley()
        {
            if (telegraph == null) yield break;
            
            // Idle -> Taunting (Attack 트리거)
            SetAttackTrigger();
            
            telegraph.Configure(0.20f, volleyTelegraph + 0.1f, attackRange + 8f);
            telegraph.SetAllowParry(true);
            telegraph.Begin();
            telegraph.OnParried += OnParriedVolley;
            
            // 카운터 가능 신호 시작
            StartCoroutine(CounterFlashAnimation());
            
            // Volley 준비 VFX
            CreateVolleyChargeVFX();
            
            yield return new WaitForSeconds(volleyTelegraph);
            
            // Taunting -> Attack2 (Attack 트리거)
            SetAttackTrigger();
            
            // 발사 VFX
            CreateVolleyFireVFX();
            
            // 단순 투사체 12발 원형 발사
            float volleyDamage = CalculateBossDamage(volleyDamagePercent, volleyDamageBase);
            for (int i = 0; i < 12; i++)
            {
                float ang = i * (360f / 12f);
                var dir = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
                var go = new GameObject("BossBullet");
                go.transform.position = transform.position + dir * 1.2f;
                go.transform.rotation = Quaternion.LookRotation(dir);
                
                var projectile = go.AddComponent<Projectile>();
                projectile.SetDamage(volleyDamage);
                projectile.SetSpeed(12f);
                projectile.SetMaxPenetration(0);
                
                // 투사체 궤적 VFX (안전한 방식)
                CreateSafeProjectileTrailVFX(go);
            }
            yield return new WaitForSeconds(recoveryTime);
            telegraph.OnParried -= OnParriedVolley;
        }
        
        private void OnParriedVolley(ParryResult result)
        {
            // 기존 카운터 효과
            if (result == ParryResult.Success)
            {
                // Taunting -> Dizzy (Counter 트리거)
                SetCounterTrigger();
                
                // 카운터 대미지
                health.ApplyStun(0.8f);
                health.SetVulnerableMultiplier(3f, 0.8f);
                
                // 카운터 성공 시각적 효과
                OnCounterSuccess();
                
                // 스턴이 끝나면 Dizzy -> Idle (DizzyEnd 트리거)
                StartCoroutine(DizzyEndAfterStun(0.8f));
            }
            
            // 카운터 시스템에 패링 결과 전달
            counterSystem?.OnBossParried(result);
        }
        
        private void OnBossDeath()
        {
            if (bossAnimator != null)
            {
                bossAnimator.ResetTrigger("Attack");
                bossAnimator.ResetTrigger("Counter");
                bossAnimator.ResetTrigger("DizzyEnd");
                bossAnimator.SetBool("Moving", false);
                
                if (bossAnimator.HasState(0, Animator.StringToHash("Die")))
                {
                    bossAnimator.SetTrigger("Dead");
                }
            }
            
            CleanupVFXObjects();
            
            if (telegraph != null)
            {
                telegraph.OnParried -= OnParriedSlam;
                telegraph.OnParried -= OnParriedDash;
                telegraph.OnParried -= OnParriedVolley;
            }
            
            _delayedVictoryCoroutine = StartCoroutine(DelayedVictory());
        }
        
        private IEnumerator DelayedVictory()
        {
            var gameOverManager = FindFirstObjectByType<Project.Core.GameOverManager>();
            if (gameOverManager == null)
            {
                var allGameOverManagers = FindObjectsByType<Project.Core.GameOverManager>(FindObjectsSortMode.None);
                
                if (allGameOverManagers.Length == 0)
                {
                    for (int i = 0; i < SceneManager.sceneCount; i++)
                    {
                        var scene = SceneManager.GetSceneAt(i);
                        if (scene.isLoaded)
                        {
                            var rootObjects = scene.GetRootGameObjects();
                            foreach (var rootObject in rootObjects)
                            {
                                var inactiveManagers = rootObject.GetComponentsInChildren<Project.Core.GameOverManager>(true);
                                if (inactiveManagers.Length > 0)
                                {
                                    allGameOverManagers = inactiveManagers;
                                    break;
                                }
                            }
                            if (allGameOverManagers.Length > 0) break;
                        }
                    }
                }
                
                if (allGameOverManagers.Length > 0)
                {
                    gameOverManager = allGameOverManagers[0];
                }
                else
                {
                    gameOverManager = Project.Core.GameOverManager.Instance;
                }
            }
            
            if (gameOverManager != null)
            {
                gameOverManager.OnBossDefeated();
            }
            else
            {
                var gameOverManagerGO = new GameObject("GameOverManager");
                gameOverManager = gameOverManagerGO.AddComponent<Project.Core.GameOverManager>();
                
                if (gameOverManager != null)
                {
                    yield return null;
                    gameOverManager.OnBossDefeated();
                }
            }
            
            StopAllCoroutines();
            yield break;
        }
        
        private void CleanupVFXObjects()
        {
            // 보스 자식에서 VFX 오브젝트들 정리 (태그 없이 이름으로 찾기)
            var children = GetComponentsInChildren<Transform>();
            foreach (var child in children)
            {
                if (child != null && child.name.Contains("VFX"))
                {
                    Destroy(child.gameObject);
                }
            }
            
            // 씬에서 보스 VFX 오브젝트들 정리 (이름으로 찾기)
            var allObjects = FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            foreach (var obj in allObjects)
            {
                if (obj != null && obj.name.Contains("VFX") && 
                    (obj.name.Contains("Slam") || obj.name.Contains("Boss")))
                {
                    Destroy(obj);
                }
            }
        }
        
        // ===== 카운터 시각적 효과 =====
        
        private IEnumerator CounterFlashAnimation()
        {
            if (bossRenderer == null) yield break;
            
            // 원본 머티리얼 저장
            Material originalMaterial = null;
            Color originalColor = normalColor;
            
            try
            {
                if (bossRenderer.material != null)
                {
                    originalMaterial = bossRenderer.material;
                    originalColor = originalMaterial.color;
                }
            }
            catch
            {
                Debug.LogWarning("BossController: 원본 머티리얼 접근 실패");
            }
            
            float elapsed = 0f;
            float duration = counterFlashDuration;
            
            while (elapsed < duration && bossRenderer != null)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                // 펄스 효과 (노란색으로 깜빡임)
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 4f); // 2번 깜빡임
                Color flashColor = Color.Lerp(normalColor, counterColor, pulse);
                
                try
                {
                    if (bossRenderer != null && bossRenderer.material != null)
                    {
                        bossRenderer.material.color = flashColor;
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"BossController: 카운터 플래시 색상 변경 실패: {e.Message}");
                    break;
                }
                
                yield return null;
            }
            
            // 원본 색상으로 복원
            try
            {
                if (bossRenderer != null && bossRenderer.material != null)
                {
                    bossRenderer.material.color = originalColor;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"BossController: 원본 색상 복원 실패: {e.Message}");
            }
        }
        
        private void OnCounterSuccess()
        {
            // 카운터 성공 시 특별한 효과
            _counterSuccessCoroutine = StartCoroutine(CounterSuccessAnimation());
        }
        
        private IEnumerator CounterSuccessAnimation()
        {
            if (bossRenderer == null) yield break;
            
            float elapsed = 0f;
            float duration = 0.5f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                // 빨간색으로 깜빡임 (카운터 성공 신호)
                float pulse = 0.3f + 0.7f * Mathf.Sin(t * Mathf.PI * 6f); // 3번 깜빡임
                Color successColor = Color.Lerp(normalColor, Color.red, pulse);
                
                try
                {
                    if (bossRenderer != null && bossRenderer.material != null)
                    {
                        bossRenderer.material.color = successColor;
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"BossController: 카운터 성공 애니메이션 실패: {e.Message}");
                    break;
                }
                
                yield return null;
            }
            
            // 원본 색상으로 복원
            try
            {
                if (bossRenderer != null && bossRenderer.material != null)
                {
                    bossRenderer.material.color = normalColor;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"BossController: 카운터 성공 후 색상 복원 실패: {e.Message}");
            }
        }
        
        // ===== VFX 메서드들 =====
        
        private void CreateSlamChargeVFX()
        {
            try
            {
                var chargeVFX = new GameObject("SlamChargeVFX");
                chargeVFX.transform.position = transform.position + Vector3.up * 0.5f; // 약간 위로 올림
                
                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.transform.SetParent(chargeVFX.transform, false);
                sphere.transform.localScale = Vector3.one * 0.5f; // 초기 크기 설정
                
                // 콜라이더 제거 (시각적 효과만)
                var collider = sphere.GetComponent<Collider>();
                if (collider != null)
                {
                    DestroyImmediate(collider);
                }
                
                var renderer = sphere.GetComponent<Renderer>();
                if (renderer != null)
                {
                    var material = CreateUltraSafeMaterial();
                    if (material != null)
                    {
                        material.color = new Color(1f, 0.3f, 0.3f, 1f); // 완전 불투명하게
                        renderer.material = material;

                    }
                }
                
                StartCoroutine(SlamChargeAnimation(chargeVFX));

            }
            catch (System.Exception e)
            {
                Debug.LogError($"BossController: SlamChargeVFX 생성 실패: {e.Message}");
            }
        }
        
        private IEnumerator SlamChargeAnimation(GameObject vfx)
        {
            if (vfx == null) yield break;
            
            var sphere = vfx.transform.GetChild(0);
            if (sphere == null) yield break;
            
            float duration = slamTelegraph;
            float elapsed = 0f;
            

            
            while (elapsed < duration && vfx != null && sphere != null)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float scale = Mathf.Lerp(0.5f, slamRadius * 1.5f, t); // 최소 크기 0.5f로 설정
                sphere.localScale = Vector3.one * scale;
                
                var renderer = sphere.GetComponent<Renderer>();
                if (renderer != null && renderer.material != null)
                {
                    var color = renderer.material.color;
                    color.a = Mathf.Lerp(1f, 0.3f, t); // 투명도 범위 조정
                    renderer.material.color = color;
                }
                
                yield return null;
            }
            

            if (vfx != null)
            {
                Destroy(vfx);
            }
        }
        
        private void CreateSlamImpactVFX()
        {
            try
            {
                var impactVFX = new GameObject("SlamImpactVFX");
                impactVFX.transform.position = transform.position + Vector3.up * 0.1f;
                

                
                // 충격파 링
                for (int i = 0; i < 3; i++)
                {
                    var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    ring.transform.SetParent(impactVFX.transform, false);
                    ring.transform.localScale = new Vector3(slamRadius, 0.1f, slamRadius);
                    ring.transform.position = transform.position + Vector3.up * 0.1f;
                    
                    // 콜라이더 제거
                    var collider = ring.GetComponent<Collider>();
                    if (collider != null)
                    {
                        Destroy(collider);
                    }
                    
                    var renderer = ring.GetComponent<Renderer>();
                    if (renderer != null)
                    {
                        var material = CreateUltraSafeMaterial();
                        if (material != null)
                        {
                            material.color = new Color(1f, 0.5f, 0.2f, 1f); // 완전 불투명하게
                            renderer.material = material;
                        }
                    }
                    
                    StartCoroutine(SlamImpactRingAnimation(ring, i * 0.1f));
                }
                
                // 지면 균열 효과
                var crack = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                crack.transform.SetParent(impactVFX.transform, false);
                crack.transform.localScale = new Vector3(slamRadius * 0.6f, 0.05f, slamRadius * 0.6f);
                crack.transform.position = transform.position + Vector3.up * 0.05f;
                
                // 콜라이더 제거
                var crackCollider = crack.GetComponent<Collider>();
                if (crackCollider != null)
                {
                    Destroy(crackCollider);
                }
                
                var crackRenderer = crack.GetComponent<Renderer>();
                if (crackRenderer != null)
                {
                    var crackMaterial = CreateUltraSafeMaterial();
                    if (crackMaterial != null)
                    {
                        crackMaterial.color = new Color(0.8f, 0.4f, 0.1f, 1f); // 완전 불투명하게
                        crackRenderer.material = crackMaterial;
                    }
                }
                
                StartCoroutine(SlamCrackAnimation(crack));

            }
            catch (System.Exception e)
            {
                Debug.LogError($"BossController: SlamImpactVFX 생성 실패: {e.Message}");
            }
        }
        
        private IEnumerator SlamImpactRingAnimation(GameObject ring, float delay)
        {
            if (ring == null) yield break;
            
            yield return new WaitForSeconds(delay);
            
            float duration = 0.8f;
            float elapsed = 0f;
            Vector3 startScale = ring.transform.localScale;
            
            while (elapsed < duration && ring != null)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                float scale = Mathf.Lerp(startScale.x, slamRadius * 2f, t);
                ring.transform.localScale = new Vector3(scale, 0.1f, scale);
                
                var renderer = ring.GetComponent<Renderer>();
                if (renderer != null && renderer.material != null)
                {
                    var color = renderer.material.color;
                    color.a = Mathf.Lerp(0.6f, 0f, t);
                    renderer.material.color = color;
                }
                
                yield return null;
            }
            
            if (ring != null)
            {
                Destroy(ring);
            }
        }
        
        private IEnumerator SlamCrackAnimation(GameObject crack)
        {
            if (crack == null) yield break;
            
            float duration = 1.2f;
            float elapsed = 0f;
            
            while (elapsed < duration && crack != null)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                var renderer = crack.GetComponent<Renderer>();
                if (renderer != null && renderer.material != null)
                {
                    var color = renderer.material.color;
                    color.a = Mathf.Lerp(0.8f, 0f, t);
                    renderer.material.color = color;
                }
                
                yield return null;
            }
            
            if (crack != null)
            {
                Destroy(crack);
            }
        }
        
        private void CreateDashChargeVFX()
        {
            try
            {
                var chargeVFX = new GameObject("DashChargeVFX");
                chargeVFX.transform.position = transform.position;
                
                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.transform.SetParent(chargeVFX.transform, false);
                sphere.transform.localScale = Vector3.one * 2f;
                
                var renderer = sphere.GetComponent<Renderer>();
                if (renderer != null)
                {
                    var material = CreateUltraSafeMaterial();
                    if (material != null)
                    {
                        material.color = new Color(0.3f, 0.7f, 1f, 0.6f);
                        renderer.material = material;
                    }
                }
                
                StartCoroutine(DashChargeAnimation(chargeVFX));
            }
            catch (System.Exception e)
            {
                Debug.LogError($"BossController: DashChargeVFX 생성 실패: {e.Message}");
            }
        }
        
        private IEnumerator DashChargeAnimation(GameObject vfx)
        {
            var sphere = vfx.transform.GetChild(0);
            float duration = dashTelegraph;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                // 펄스 효과
                float pulse = 1f + Mathf.Sin(t * 20f) * 0.3f;
                sphere.localScale = Vector3.one * 2f * pulse;
                
                var renderer = sphere.GetComponent<Renderer>();
                if (renderer != null && renderer.material != null)
                {
                    var color = renderer.material.color;
                    color.a = Mathf.Lerp(0.6f, 0.2f, t);
                    renderer.material.color = color;
                }
                
                yield return null;
            }
            
            Destroy(vfx);
        }
        
        private void CreateDashSlashVFX()
        {
            try
            {
                var slashVFX = new GameObject("DashSlashVFX");
                slashVFX.transform.position = transform.position;
                
                // 대시 궤적
                var trail = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trail.transform.SetParent(slashVFX.transform, false);
                trail.transform.localScale = new Vector3(0.5f, attackRange + 1.5f, 0.5f);
                trail.transform.position = transform.position + transform.forward * (attackRange + 1.5f) * 0.5f;
                
                var trailRenderer = trail.GetComponent<Renderer>();
                if (trailRenderer != null)
                {
                    var trailMaterial = CreateUltraSafeMaterial();
                    if (trailMaterial != null)
                    {
                        trailMaterial.color = new Color(0.2f, 0.6f, 1f, 0.7f);
                        trailRenderer.material = trailMaterial;
                    }
                }
                
                // 베기 효과
                var slash = GameObject.CreatePrimitive(PrimitiveType.Cube);
                slash.transform.SetParent(slashVFX.transform, false);
                slash.transform.localScale = new Vector3(3f, 0.1f, 2f);
                slash.transform.position = transform.position + transform.forward * 2f;
                slash.transform.rotation = transform.rotation;
                
                var slashRenderer = slash.GetComponent<Renderer>();
                if (slashRenderer != null)
                {
                    var slashMaterial = CreateUltraSafeMaterial();
                    if (slashMaterial != null)
                    {
                        slashMaterial.color = new Color(1f, 0.8f, 0.2f, 0.9f);
                        slashRenderer.material = slashMaterial;
                    }
                }
                
                StartCoroutine(DashSlashAnimation(slashVFX));
            }
            catch (System.Exception e)
            {
                Debug.LogError($"BossController: DashSlashVFX 생성 실패: {e.Message}");
            }
        }
        
        private IEnumerator DashSlashAnimation(GameObject vfx)
        {
            float duration = 0.5f;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                // 베기 효과 페이드 아웃
                var slash = vfx.transform.GetChild(1);
                if (slash != null)
                {
                    var renderer = slash.GetComponent<Renderer>();
                    if (renderer != null && renderer.material != null)
                    {
                        var color = renderer.material.color;
                        color.a = Mathf.Lerp(0.9f, 0f, t);
                        renderer.material.color = color;
                    }
                }
                
                // 궤적 효과 페이드 아웃
                var trail = vfx.transform.GetChild(0);
                if (trail != null)
                {
                    var renderer = trail.GetComponent<Renderer>();
                    if (renderer != null && renderer.material != null)
                    {
                        var color = renderer.material.color;
                        color.a = Mathf.Lerp(0.7f, 0f, t);
                        renderer.material.color = color;
                    }
                }
                
                yield return null;
            }
            
            Destroy(vfx);
        }
        
        private void CreateVolleyChargeVFX()
        {
            try
            {
                var chargeVFX = new GameObject("VolleyChargeVFX");
                chargeVFX.transform.position = transform.position;
                
                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.transform.SetParent(chargeVFX.transform, false);
                sphere.transform.localScale = Vector3.one * 3f;
                
                var renderer = sphere.GetComponent<Renderer>();
                if (renderer != null)
                {
                    var material = CreateUltraSafeMaterial();
                    if (material != null)
                    {
                        material.color = new Color(1f, 0.2f, 0.8f, 0.5f);
                        renderer.material = material;
                    }
                }
                
                StartCoroutine(VolleyChargeAnimation(chargeVFX));
            }
            catch (System.Exception e)
            {
                Debug.LogError($"BossController: VolleyChargeVFX 생성 실패: {e.Message}");
            }
        }
        
        private IEnumerator VolleyChargeAnimation(GameObject vfx)
        {
            var sphere = vfx.transform.GetChild(0);
            float duration = volleyTelegraph;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                // 회전 효과
                sphere.Rotate(0f, 180f * Time.deltaTime, 0f);
                
                // 크기 변화
                float scale = Mathf.Lerp(3f, 4f, t);
                sphere.localScale = Vector3.one * scale;
                
                var renderer = sphere.GetComponent<Renderer>();
                if (renderer != null && renderer.material != null)
                {
                    var color = renderer.material.color;
                    color.a = Mathf.Lerp(0.5f, 0.2f, t);
                    renderer.material.color = color;
                }
                
                yield return null;
            }
            
            Destroy(vfx);
        }
        
        private void CreateVolleyFireVFX()
        {
            try
            {
                var fireVFX = new GameObject("VolleyFireVFX");
                fireVFX.transform.position = transform.position;
                
                // 발사 플래시
                var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                flash.transform.SetParent(fireVFX.transform, false);
                flash.transform.localScale = Vector3.one * 2f;
                
                var flashRenderer = flash.GetComponent<Renderer>();
                if (flashRenderer != null)
                {
                    var flashMaterial = CreateUltraSafeMaterial();
                    if (flashMaterial != null)
                    {
                        flashMaterial.color = new Color(1f, 0.5f, 0.2f, 1f);
                        flashRenderer.material = flashMaterial;
                    }
                }
                
                StartCoroutine(VolleyFireAnimation(fireVFX));
            }
            catch (System.Exception e)
            {
                Debug.LogError($"BossController: VolleyFireVFX 생성 실패: {e.Message}");
            }
        }
        
        private IEnumerator VolleyFireAnimation(GameObject vfx)
        {
            var flash = vfx.transform.GetChild(0);
            float duration = 0.3f;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                float scale = Mathf.Lerp(2f, 0f, t);
                flash.localScale = Vector3.one * scale;
                
                var renderer = flash.GetComponent<Renderer>();
                if (renderer != null && renderer.material != null)
                {
                    var color = renderer.material.color;
                    color.a = Mathf.Lerp(1f, 0f, t);
                    renderer.material.color = color;
                }
                
                yield return null;
            }
            
            Destroy(vfx);
        }
        
        private void CreateSafeProjectileTrailVFX(GameObject projectile)
        {
            try
            {
                // 투사체에 VFX 정리 컴포넌트 추가
                var trailManager = projectile.AddComponent<BossProjectileTrailManager>();
                var material = CreateUltraSafeMaterial();
                if (material != null)
                {
                    trailManager.Initialize(material);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"BossController: ProjectileTrailVFX 생성 실패: {e.Message}");
            }
        }
        
        // BossProjectileTrailManager 컴포넌트 (투사체에 직접 추가)
        private class BossProjectileTrailManager : MonoBehaviour
        {
            private GameObject trailVFX;
            private Material trailMaterial;
            private Coroutine trailCoroutine;
            
            public void Initialize(Material material)
            {
                trailMaterial = material;
                CreateTrailVFX();
                StartTrailAnimation();
            }
            
            private void CreateTrailVFX()
            {
                trailVFX = new GameObject("ProjectileTrailVFX");
                trailVFX.transform.SetParent(transform, false);
                trailVFX.transform.localPosition = Vector3.zero;
                
                var trail = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                trail.transform.SetParent(trailVFX.transform, false);
                trail.transform.localScale = Vector3.one * 0.3f;
                
                var renderer = trail.GetComponent<Renderer>();
                trailMaterial.color = new Color(1f, 0.3f, 0.7f, 0.8f);
                renderer.material = trailMaterial;
            }
            
            private void StartTrailAnimation()
            {
                trailCoroutine = StartCoroutine(TrailAnimation());
            }
            
            private IEnumerator TrailAnimation()
            {
                float duration = 2f;
                float elapsed = 0f;
                
                while (elapsed < duration && trailVFX != null)
                {
                    elapsed += Time.deltaTime;
                    float t = elapsed / duration;
                    
                    if (trailVFX != null)
                    {
                        var trail = trailVFX.transform.GetChild(0);
                        if (trail != null)
                        {
                            var renderer = trail.GetComponent<Renderer>();
                            if (renderer != null && renderer.material != null)
                            {
                                var color = renderer.material.color;
                                color.a = Mathf.Lerp(0.8f, 0f, t);
                                renderer.material.color = color;
                            }
                        }
                    }
                    
                    yield return null;
                }
                
                Cleanup();
            }
            
            private void Cleanup()
            {
                if (trailVFX != null)
                {
                    Destroy(trailVFX);
                }
                
                if (trailCoroutine != null)
                {
                    StopCoroutine(trailCoroutine);
                }
            }
            
            private void OnDestroy()
            {
                Cleanup();
            }
        }
        
        private Material CreateUltraSafeMaterial()
        {
            Material material = null;
            
            // 1. URP Lit 셰이더 시도
            var urpLitShader = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLitShader != null)
            {
                material = new Material(urpLitShader);
                try
                {
                    // URP Lit 셰이더 설정
                    material.SetFloat("_Surface", 1); // Transparent
                    material.SetFloat("_Blend", 0); // Alpha
                    material.SetFloat("_AlphaClip", 0);
                    material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    material.SetFloat("_ZWrite", 0);
                    material.SetFloat("_Metallic", 0f);
                    material.SetFloat("_Smoothness", 0.5f);
                    material.renderQueue = 3000;
                    material.enableInstancing = true;
                    
                    
                    return material;
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"BossController: URP Lit 셰이더 설정 실패: {e.Message}");
                    DestroyImmediate(material);
                }
            }
            
            // 2. Standard 셰이더 시도
            var standardShader = Shader.Find("Standard");
            if (standardShader != null)
            {
                material = new Material(standardShader);
                try
                {
                    // Standard 셰이더 설정
                    material.SetFloat("_Mode", 3); // Transparent mode
                    material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    material.SetInt("_ZWrite", 0);
                    material.DisableKeyword("_ALPHATEST_ON");
                    material.EnableKeyword("_ALPHABLEND_ON");
                    material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    material.renderQueue = 3000;
                    
                    Debug.Log("BossController: Standard 셰이더로 머티리얼 생성 성공");
                    return material;
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"BossController: Standard 셰이더 설정 실패: {e.Message}");
                    DestroyImmediate(material);
                }
            }
            
            // 3. URP Unlit 셰이더 시도
            var urpUnlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (urpUnlitShader != null)
            {
                material = new Material(urpUnlitShader);
                try
                {
                    // URP Unlit 셰이더 설정
                    material.SetFloat("_Surface", 1); // Transparent
                    material.SetFloat("_Blend", 0); // Alpha
                    material.SetFloat("_AlphaClip", 0);
                    material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    material.SetFloat("_ZWrite", 0);
                    material.renderQueue = 3000;
                    
                    Debug.Log("BossController: URP Unlit 셰이더로 머티리얼 생성 성공");
                    return material;
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"BossController: URP Unlit 셰이더 설정 실패: {e.Message}");
                    DestroyImmediate(material);
                }
            }
            
            // 4. 최후의 폴백: 기본 셰이더
            var fallbackShader = Shader.Find("Hidden/InternalErrorShader");
            if (fallbackShader != null)
            {
                material = new Material(fallbackShader);
                Debug.LogWarning("BossController: 폴백 셰이더로 머티리얼 생성");
                return material;
            }
            
            // 5. 완전한 폴백: 빌트인 셰이더
            var builtinShader = Shader.Find("Sprites/Default");
            if (builtinShader != null)
            {
                material = new Material(builtinShader);
                Debug.LogWarning("BossController: 빌트인 셰이더로 머티리얼 생성");
                return material;
            }
            
            // 6. 최종 폴백: 빈 머티리얼
            Debug.LogError("BossController: 사용 가능한 셰이더를 찾을 수 없습니다!");
            return new Material(Shader.Find("Hidden/InternalErrorShader"));
        }
    }
}


