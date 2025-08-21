using UnityEngine;
using Project.Combat;

namespace Project.Combat
{
    public sealed class ReflectableProjectile : MonoBehaviour
    {
        [Header("Reflection Settings")]
        [SerializeField] private float reflectionDamage = 20f;
        [SerializeField] private float reflectionSpeed = 20f;
        [SerializeField] private bool canBeReflected = true;
        
        private Projectile _projectile;
        private Transform _originalOwner;
        private bool _isReflected = false;
        
        public bool IsReflected => _isReflected;
        public Transform OriginalOwner => _originalOwner;
        
        private void Awake()
        {
            _projectile = GetComponent<Projectile>();
            if (_projectile == null)
            {
                _projectile = gameObject.AddComponent<Projectile>();
            }
        }
        
        public void Initialize(Transform owner, float damage, float speed)
        {
            _originalOwner = owner;
            _projectile.SetDamage(damage);
            _projectile.SetSpeed(speed);
            _isReflected = false;
        }
        
        public bool TryReflect(Transform reflector)
        {
            if (!canBeReflected || _isReflected) return false;
            
            // 투사체를 반사
            _isReflected = true;
            
            // 올바른 반사 방향 계산: 플레이어가 바라보는 방향으로 반사
            Vector3 reflectDirection = reflector.forward;
            transform.rotation = Quaternion.LookRotation(reflectDirection);
            
            // 속도와 피해량 증가
            _projectile.SetSpeed(reflectionSpeed);
            _projectile.SetDamage(reflectionDamage);
            
            // 소유자를 플레이어로 변경
            _projectile.SetOwner(reflector);
            
            // 시각적 피드백
            CreateReflectionEffect();
            
            return true;
        }
        
        private void CreateReflectionEffect()
        {
            // 반사 이펙트 생성
            var effect = new GameObject("ReflectionEffect");
            effect.transform.position = transform.position;
            
            // 색상 변경 (반사된 투사체는 다른 색상)
            var renderer = GetComponentInChildren<MeshRenderer>();
            if (renderer != null)
            {
                renderer.material.color = Color.yellow; // 반사된 투사체는 노란색
            }
            
            // 트레일 효과 추가
            var trail = gameObject.GetComponent<TrailRenderer>();
            if (trail != null)
            {
                trail.startColor = Color.yellow;
                trail.endColor = new Color(1f, 1f, 0f, 0f);
            }
        }
        
        private void OnTriggerEnter(Collider other)
        {
            // 반사된 투사체는 원래 소유자에게도 피해를 줄 수 있음
            if (_isReflected && other.transform == _originalOwner)
            {
                if (other.TryGetComponent<IHealth>(out var health))
                {
                    health.ApplyDamage(_projectile.Damage, DamageType.Ranged, other.transform.position);
                    Destroy(gameObject);
                }
            }
        }
    }
}
