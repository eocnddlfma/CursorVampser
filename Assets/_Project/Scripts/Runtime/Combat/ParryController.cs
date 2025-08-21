using System;
using Project.Core;
using UnityEngine;

namespace Project.Combat
{
    [DisallowMultipleComponent]
    public sealed class ParryController : MonoBehaviour, ITickable
    {
        [Header("Parry Settings")]
        [SerializeField] private float cooldown = 0.70f;
        [SerializeField] private float fovDeg = 100f;
        [SerializeField] private float maxDistance = 10f;

        public event Action<ParryResult> OnParryResult;
        public event Action OnParryWindow;
        public event Action OnCooldownStart;

        private float _cooldownTimer;
        private bool _isParryWindowActive = false;
        private bool _hasProcessedThisWindow = false; // 중복 처리 방지
        private TickBus _tick;
        private IHealth _health;

        // Debug exposure
        public float DebugFovDeg => fovDeg;
        public float DebugMaxDistance => maxDistance;

        private void Awake()
        {
            _tick = UnityEngine.Object.FindFirstObjectByType<TickBus>();
            _tick?.Register(this);
            _health = GetComponent<IHealth>();
        }

        private void OnDestroy()
        {
            _tick?.Unregister(this);
        }

        public void RequestParry()
        {
            Debug.Log($"ParryController: RequestParry() 호출됨 - 쿨다운: {_cooldownTimer:F2}s, 창활성: {_isParryWindowActive}");
            
            if (_cooldownTimer > 0f)
            {
                Debug.Log($"ParryController: 패링 요청 실패 - 쿨다운 중: {_cooldownTimer:F2}s");
                return;
            }

            _isParryWindowActive = true;
            _hasProcessedThisWindow = false; // 중복 처리 플래그 리셋
            Debug.Log($"ParryController: 패링 창 활성화 (한 번만)");
            OnParryWindow?.Invoke();
        }

        public void Tick(float dt)
        {
            // 쿨다운 타이머 업데이트
            if (_cooldownTimer > 0f)
            {
                _cooldownTimer -= dt;
                if (_cooldownTimer <= 0f)
                {
                    Debug.Log("ParryController: 쿨다운 종료");
                }
            }
        }

        public bool IsInParryWindow()
        {
            return _isParryWindowActive && _cooldownTimer <= 0f;
        }

        public bool TryResolveAgainst(IParryableAttack attack)
        {
            // 패링 창이 활성화되어 있지 않으면 실패
            if (!_isParryWindowActive)
            {
                return false;
            }

            // 쿨다운 중이면 실패
            if (_cooldownTimer > 0f)
            {
                return false;
            }

            // 중복 처리 방지
            if (_hasProcessedThisWindow)
            {
                Debug.LogWarning($"ParryController: 중복 패링 처리 방지");
                return false;
            }

            // 필터: 보스/원거리만 패링 허용
            if (attack is AttackTelegraph tele && !tele.AllowParry)
            {
                Debug.Log($"ParryController: 패링 해결 실패 - 패링 불가능한 공격");
                return false;
            }

            // 보스 공격 범위 기준으로 체크 (플레이어가 보스 공격 범위 안에 있는지)
            if (attack is AttackTelegraph telegraph)
            {
                // 보스의 공격 범위 안에 플레이어가 있는지 확인
                float distanceToPlayer = Vector3.Distance(telegraph.transform.position, transform.position);
                Debug.Log($"ParryController: 패링 시도 - 거리: {distanceToPlayer:F1}m, 범위: {telegraph.AttackRange:F1}m");

                // 범위 체크를 더 관대하게 (1.5배 여유)
                float checkRange = telegraph.AttackRange * 1.5f;
                if (distanceToPlayer > checkRange)
                {
                    Debug.Log($"ParryController: 패링 해결 실패 - 보스 공격 범위 밖 (거리: {distanceToPlayer:F1}m, 체크범위: {checkRange:F1}m)");
                    return false;
                }

                // 플레이어가 보스 앞쪽에 있는지 확인 (FOV 체크) - 더 관대하게
                Vector3 toPlayer = (transform.position - telegraph.transform.position).normalized;
                float angle = Vector3.Angle(telegraph.transform.forward, toPlayer);
                if (angle > 135f) // 보스 뒤쪽이면 패링 불가 (90° → 135°로 확장)
                {
                    Debug.Log($"ParryController: 패링 해결 실패 - 보스 뒤쪽 (각도: {angle:F1}°)");
                    return false;
                }
            }

            // 패링 성공!
            var result = ParryResult.Success;
            Debug.Log($"ParryController: 패링 성공! - 결과: {result}");
            
            // 중복 처리 플래그 설정
            _hasProcessedThisWindow = true;
            
            // 패링 창 즉시 비활성화
            _isParryWindowActive = false;
            
            // 쿨다운 시작
            _cooldownTimer = cooldown;
            
            // 이벤트 호출
            OnParryResult?.Invoke(result);
            OnCooldownStart?.Invoke();
            
            // 공격 해결
            attack.ResolveParry(result);
            
            return true;
        }

        public bool TryReflectProjectile(ReflectableProjectile projectile)
        {
            // 패링 창이 활성화되어 있지 않으면 실패
            if (!_isParryWindowActive)
            {
                return false;
            }

            // 쿨다운 중이면 실패
            if (_cooldownTimer > 0f)
            {
                return false;
            }

            // 중복 처리 방지
            if (_hasProcessedThisWindow)
            {
                return false;
            }

            if (!IsProjectileInFront(projectile.transform, fovDeg, maxDistance))
            {
                return false;
            }

            // 투사체 패링 성공!
            var result = ParryResult.Success;

            // 중복 처리 플래그 설정
            _hasProcessedThisWindow = true;

            // 패링 창 즉시 비활성화
            _isParryWindowActive = false;

            // 쿨다운 시작
            _cooldownTimer = cooldown;

            // 이벤트 호출
            OnParryResult?.Invoke(result);
            OnCooldownStart?.Invoke();

            // 패링 성공 시 투사체 반사 (플레이어가 바라보는 방향으로)
            projectile.TryReflect(transform);

            return true;
        }

        private bool IsProjectileInFront(Transform projectile, float fovDeg, float maxDist)
        {
            var to = (projectile.position - transform.position);
            to.y = 0f;
            var forward = transform.forward;
            forward.y = 0f;
            float angle = Vector3.Angle(forward, to);
            if (angle > fovDeg * 0.5f) return false;
            if (to.magnitude > maxDist) return false;
            return true;
        }
    }
}



