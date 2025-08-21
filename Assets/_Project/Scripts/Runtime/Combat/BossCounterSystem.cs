using UnityEngine;
using Project.Combat;

namespace Project.Combat
{
    public sealed class BossCounterSystem : MonoBehaviour
    {
        [Header("Counter Attack")]
        [SerializeField] private float counterDamage = 300f; // 150에서 300으로 증가
        [SerializeField] private float counterStunDuration = 4f; // 2초에서 4초로 증가
        [SerializeField] private float counterVulnerabilityMultiplier = 5f;
        [SerializeField] private float counterVulnerabilityDuration = 3f;
        [SerializeField] private float counterRange = 3f;
        
        [Header("Camera Shake")]
        [SerializeField] private float cameraShakeIntensity = 0.5f;
        [SerializeField] private float cameraShakeFrequency = 25f;
        [SerializeField] private float cameraShakeDuration = 0.8f;
        
        [Header("Visual Feedback")]
        [SerializeField] private GameObject counterVFX;
        [SerializeField] private AudioClip counterSFX;
        
        private IHealth _bossHealth;
        
        public event System.Action OnCounterExecuted;
        
        private void Awake()
        {
            _bossHealth = GetComponent<IHealth>();
        }
        
        public void OnBossParried(ParryResult result)
        {
            if (result == ParryResult.Success)
            {
                Debug.Log($"BossCounterSystem: 패링 성공! 즉시 카운터 공격 실행");
                ExecuteCounterAttack();
            }
        }
        
        private void ExecuteCounterAttack()
        {
            // 보스 체력의 8% 데미지 계산 (3%에서 8%로 증가)
            float damageAmount = _bossHealth != null ? _bossHealth.Max * 0.08f : counterDamage;
            
            Debug.Log($"BossCounterSystem: 카운터 공격 실행 - 데미지: {damageAmount:F0} (보스 체력의 8%), 스턴: {counterStunDuration}s, 취약: {counterVulnerabilityMultiplier}x");
            
            // 보스에게 카운터 피해 적용
            if (_bossHealth != null)
            {
                Debug.Log($"BossCounterSystem: 보스에게 데미지 적용 - 기본 데미지: {damageAmount:F0}");
                
                // 카운터 데미지를 먼저 적용 (취약 배율과 관계없이 고정 10%)
                _bossHealth.ApplyDamage(damageAmount, DamageType.Melee, transform.position);
                
                // 그 다음에 취약 배율 설정 (이후 받는 데미지에만 적용)
                _bossHealth.SetVulnerableMultiplier(counterVulnerabilityMultiplier, counterVulnerabilityDuration);
            }
            
            // 카메라 쉐이크 실행
            StartCameraShake();
            
            // 카운터 이펙트 생성
            CreateCounterEffect();
            
            // 이벤트 발행
            OnCounterExecuted?.Invoke();
        }
        
        private void CreateCounterEffect()
        {
            // 시각적 피드백
            if (counterVFX != null)
            {
                Instantiate(counterVFX, transform.position + Vector3.up * 2f, Quaternion.identity);
            }
            
            // 사운드 피드백
            if (counterSFX != null)
            {
                AudioSource.PlayClipAtPoint(counterSFX, transform.position);
            }
            
            // 카운터 범위 내 적들에게 추가 피해 (보스 체력의 4%)
            float areaDamage = _bossHealth != null ? _bossHealth.Max * 0.04f : 50f;
            var hits = Physics.OverlapSphere(transform.position, counterRange);
            foreach (var hit in hits)
            {
                if (hit.CompareTag("Player")) continue;
                if (hit.CompareTag("Boss")) continue; // 보스 자신은 제외
                if (hit.transform == transform) continue; // 보스 자신의 transform도 제외
                if (hit.transform.IsChildOf(transform)) continue; // 보스의 자식 오브젝트도 제외
                if (hit.TryGetComponent<IHealth>(out var health))
                {
                    health.ApplyDamage(areaDamage, DamageType.Melee, hit.transform.position);
                }
            }
        }
        
        private void StartCameraShake()
        {
            // 카메라 쉐이크 매니저 찾기
            var cameraShake = FindFirstObjectByType<Project.FX.CameraShake>();
            if (cameraShake != null)
            {
                cameraShake.Shake(cameraShakeIntensity, cameraShakeFrequency, cameraShakeDuration);
                Debug.Log($"BossCounterSystem: 카메라 쉐이크 실행 - 강도: {cameraShakeIntensity}, 주파수: {cameraShakeFrequency}, 지속시간: {cameraShakeDuration}s");
            }
            else
            {
                Debug.LogWarning("BossCounterSystem: CameraShake 컴포넌트를 찾을 수 없습니다!");
            }
        }
    }
}
