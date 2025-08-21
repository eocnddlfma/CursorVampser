using UnityEngine;
using UnityEngine.AI;

namespace Project.Combat
{
    [DisallowMultipleComponent]
    public sealed class HealthComponent : MonoBehaviour, IHealth
    {
        [SerializeField] private float maxHp = 100f;
        [SerializeField] private bool invulnerable = false;

        [Header("Hit Effect")]
        [SerializeField] private float hitFlashDuration = 0.2f; // 0.15f -> 0.2f
        [SerializeField] private Color hitFlashColor = new Color(1f, 1f, 1f, 0.8f); // 반투명 흰색
        [SerializeField] private float knockbackForce = 5f; // 3f -> 5f
        [SerializeField] private LayerMask enemyLayerMask = 1 << 8; // Enemy 레이어

        private float _hp;
        private float _vulnerableMultiplier = 1f;
        private float _vulnerableTimer;
        private float _stunTimer;
        private bool _dead;

        // 슬로우 효과 관련
        private float _slowMultiplier = 1f;
        private float _slowTimer;
        private bool _isSlowed;

        // 피격 효과 관련
        private Renderer[] _renderers;
        private Color[] _originalColors;
        private float _hitFlashTimer;
        private bool _isFlashing;

        // 넉백 효과 관련 (순간이동으로 처리)
        private CharacterController _characterController;
        private NavMeshAgent _navMeshAgent;

        public System.Action OnDied;

        public float Current => _hp;
        public float Max => maxHp;
        public bool IsInvulnerable => invulnerable;
        public bool IsDead => _dead;

        private void Awake()
        {
            float hpMul = 1f;
            
            // 플레이어만 플레이어 버프를 받음
            if (CompareTag("Player"))
            {
                hpMul = Project.Progression.GlobalStats.MaxHpMul;
            }
            // 적과 보스는 시간 배율만 받음
            else if (CompareTag("Enemy") || CompareTag("Boss"))
            {
                hpMul = Project.Combat.EnemyScaling.CurrentHpMul;
            }
            
            maxHp *= hpMul; // maxHp 자체를 수정
            _hp = maxHp;

            // 렌더러들 찾기 (자식 포함)
            _renderers = GetComponentsInChildren<Renderer>();
            _originalColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i].material != null)
                {
                    _originalColors[i] = _renderers[i].material.color;
                }
            }

            // 컴포넌트들 찾기
            _characterController = GetComponent<CharacterController>();
            _navMeshAgent = GetComponent<NavMeshAgent>();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_vulnerableTimer > 0f)
            {
                _vulnerableTimer -= dt;
                if (_vulnerableTimer <= 0f) _vulnerableMultiplier = 1f;
            }
            if (_stunTimer > 0f) _stunTimer -= dt;

            // 슬로우 효과 업데이트
            if (_isSlowed)
            {
                _slowTimer -= dt;
                if (_slowTimer <= 0f)
                {
                    _slowMultiplier = 1f;
                    _isSlowed = false;
                }
            }

            // 피격 효과 업데이트
            if (_isFlashing)
            {
                _hitFlashTimer -= dt;
                if (_hitFlashTimer <= 0f)
                {
                    RestoreOriginalColors();
                }
            }

            // 넉백 효과는 순간이동으로 처리되므로 Update에서 제거

            // 초당 회복 적용 (플레이어만)
            if (!_dead && CompareTag("Player"))
            {
                float regen = Project.Progression.GlobalStats.RegenPerSec * dt;
                if (regen > 0f)
                {
                    float max = maxHp * Project.Progression.GlobalStats.MaxHpMul;
                    _hp = Mathf.Min(max, _hp + regen);
                }
            }
        }

        public void ApplyDamage(float amount, DamageType type, Vector3 hitPoint)
        {
            if (_dead || invulnerable) return;
            

            
            // 방어력 반영: 간단히 선형 경감(clamped)
            float armor = Project.Progression.GlobalStats.ArmorAdd;
            float reduction = Mathf.Clamp01(armor * 0.02f); // 방어 1당 2% 경감 예시
            float final = Mathf.Max(0f, amount * (1f - reduction) * _vulnerableMultiplier);
            
            // 초당 회복 적용
            _hp -= final;
            
            // 피격 효과 시작
            StartHitFlash();
            
            // 넉백 효과 시작 (Ranged 데미지는 넉백 제외)
            if (type != DamageType.Ranged)
            {
                StartKnockback(hitPoint);
            }
            
            // Y값 강제 고정 (데미지를 받은 후)
            Vector3 currentPos = transform.position;
            if (currentPos.y != 0f)
            {
                currentPos.y = 0f;
                transform.position = currentPos;
            }
            

            
            if (_hp <= 0f)
            {
                _hp = 0f;
                _dead = true;
                
                // 사망 시 Y값 강제 고정
                Vector3 deathPos = transform.position;
                deathPos.y = 0f;
                transform.position = deathPos;
                
                OnDied?.Invoke();
            }
        }
        
        // TakeDamage 메서드 추가 (IHealth 인터페이스 호환성을 위해)
        public void TakeDamage(float amount)
        {
            ApplyDamage(amount, DamageType.Melee, transform.position);
        }

        private void StartKnockback(Vector3 hitPoint)
        {
            // 플레이어는 넉백을 받지 않음
            if (CompareTag("Player"))
            {
                return;
            }
            
            Vector3 knockbackDirection = (transform.position - hitPoint).normalized;
            knockbackDirection.y = 0f; // Y축 이동 제한
            
            // 뒤에 다른 적이 있는지 확인
            float knockbackMultiplier = CheckKnockbackObstacle(knockbackDirection);
            
            // 순간이동으로 넉백 처리
            Vector3 knockbackDistance = knockbackDirection * knockbackForce * knockbackMultiplier;
            Vector3 newPosition = transform.position + knockbackDistance;
            
            // NavMesh 위에 있는지 확인하고 위치 설정
            UnityEngine.AI.NavMeshHit hit;
            if (UnityEngine.AI.NavMesh.SamplePosition(newPosition, out hit, 3f, UnityEngine.AI.NavMesh.AllAreas))
            {
                Vector3 finalPosition = hit.position;
                finalPosition.y = 0f; // Y값 강제 고정
                transform.position = finalPosition;
            }
            else
            {
                Vector3 finalPosition = newPosition;
                finalPosition.y = 0f; // Y값 강제 고정
                transform.position = finalPosition;
            }
            
            // 넉백 효과는 즉시 종료 (순간이동이므로)
            // 넉백 관련 필드들은 제거되었으므로 참조하지 않음
        }

        private float CheckKnockbackObstacle(Vector3 direction)
        {
            // 뒤쪽에 다른 적이 있는지 레이캐스트로 확인
            float checkDistance = 1.5f;
            RaycastHit hit;
            
            if (Physics.Raycast(transform.position + Vector3.up * 0.5f, direction, out hit, checkDistance, enemyLayerMask))
            {
                // 뒤에 적이 있으면 넉백 강도 감소
                float distanceRatio = hit.distance / checkDistance;
                return Mathf.Lerp(0.3f, 1f, distanceRatio); // 최소 30%까지 감소
            }
            
            return 1f; // 장애물 없으면 100% 넉백
        }

        // 넉백은 순간이동으로 처리되므로 ApplyKnockback과 EndKnockback 제거

        private void StartHitFlash()
        {
            if (_renderers == null || _renderers.Length == 0) return;
            
            _hitFlashTimer = hitFlashDuration;
            _isFlashing = true;
            
            // 모든 렌더러를 밝은 빨간색으로 변경 (더 눈에 띄게)
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null && _renderers[i].material != null)
                {
                    // 밝은 빨간색으로 설정 (피해를 더 명확하게 표시)
                    Color flashColor = new Color(1f, 0.3f, 0.3f, 1f); // 밝은 빨간색
                    _renderers[i].material.color = flashColor;
                    
                    // Emission 효과도 추가 (있는 경우)
                    if (_renderers[i].material.HasProperty("_EmissionColor"))
                    {
                        _renderers[i].material.EnableKeyword("_EMISSION");
                        _renderers[i].material.SetColor("_EmissionColor", flashColor * 3f);
                    }
                }
            }
        }

        private void RestoreOriginalColors()
        {
            if (_renderers == null || _renderers.Length == 0) return;
            
            _isFlashing = false;
            
            // 원래 색상으로 복원
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null && _renderers[i].material != null && i < _originalColors.Length)
                {
                    _renderers[i].material.color = _originalColors[i];
                    
                    // Emission 효과 제거 (있는 경우)
                    if (_renderers[i].material.HasProperty("_EmissionColor"))
                    {
                        _renderers[i].material.DisableKeyword("_EMISSION");
                    }
                }
            }
        }

        public void ApplyStun(float duration)
        {
            _stunTimer = Mathf.Max(_stunTimer, duration);
        }

        public void SetVulnerableMultiplier(float multiplier, float duration)
        {
            _vulnerableMultiplier = multiplier;
            _vulnerableTimer = Mathf.Max(_vulnerableTimer, duration);
        }

        public void ApplySlow(float slowMultiplier, float duration)
        {
            _slowMultiplier = Mathf.Clamp01(slowMultiplier); // 0~1 사이로 제한 (0 = 완전 정지, 1 = 정상 속도)
            _slowTimer = Mathf.Max(_slowTimer, duration);
            _isSlowed = true;
        }

        public bool IsStunned() => _stunTimer > 0f;
        public bool IsSlowed() => _isSlowed;
        public float GetSlowMultiplier() => _slowMultiplier;
        public float GetVulnerableMultiplier() => _vulnerableMultiplier;

        public void ApplyHeal(float amount)
        {
            if (_dead) return;
            
            float oldHp = _hp;
            _hp = Mathf.Min(maxHp, _hp + amount);
            float actualHeal = _hp - oldHp;
            
            Debug.Log($"HealthComponent: 체력 회복 - {actualHeal:F1} HP 회복됨 (현재: {_hp:F1}/{maxHp:F1})");
        }

        public void SetTestHealth(float testHealth)
        {
            // 테스트용 체력 설정 (Awake에서 설정된 값들을 덮어씀)
            maxHp = testHealth;
            _hp = testHealth;
            
            Debug.Log($"HealthComponent: 테스트 체력 설정 - {testHealth:F1} HP");
        }
    }
}



