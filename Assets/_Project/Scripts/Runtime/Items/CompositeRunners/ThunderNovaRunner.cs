using UnityEngine;
using Project.Combat;
using Project.FX;
using System.Collections;

namespace Project.Items.CompositeRunners
{
    public class ThunderNovaRunner : MonoBehaviour
    {
        [Header("Thunder Nova Settings")]
        [SerializeField] private float radius = 6.0f;
        [SerializeField] private float dps = 50f;
        [SerializeField] private float stunDuration = 1.5f;
        [SerializeField] private int chainCount = 3;
        [SerializeField] private float chainDelay = 0.1f;
        [SerializeField] private Color thunderColor = Color.yellow;
        [SerializeField] private float visualDuration = 0.8f;

        private Transform _owner;
        private float _lastFireTime;
        private float _cooldown = 3.0f;
        private bool _isActive = false;

        public void Configure(Transform owner, CompositeItemDefinition.Stats stats)
        {
            _owner = owner;
            radius = Mathf.Max(4.0f, stats.radius * 1.2f);
            dps = stats.dps;
            stunDuration = stats.stunDuration;
            chainCount = stats.chainCount;
            _cooldown = stats.cooldown;
            _isActive = true;
        }

        private void Update()
        {
            if (!_isActive || _owner == null) return;

            if (Time.time - _lastFireTime >= _cooldown)
            {
                FireThunderNova();
                _lastFireTime = Time.time;
            }
        }

        private void FireThunderNova()
        {
            StartCoroutine(ThunderNovaSequence());
        }

        private IEnumerator ThunderNovaSequence()
        {
            Vector3 center = _owner.position;
            
            // 초기 폭발 VFX
            CreateThunderExplosion(center, radius, thunderColor);
            
            // 체인 번개 효과
            for (int i = 0; i < chainCount; i++)
            {
                yield return new WaitForSeconds(chainDelay);
                
                // 랜덤 위치에 체인 번개
                Vector3 randomPos = center + Random.insideUnitSphere * radius * 0.8f;
                randomPos.y = center.y;
                
                CreateChainLightning(center, randomPos, thunderColor);
                
                // 체인 번개 위치에서 데미지
                DealDamageAtPosition(randomPos, radius * 0.3f);
            }
            
            // 최종 대폭발
            yield return new WaitForSeconds(chainDelay * 2);
            CreateThunderExplosion(center, radius * 1.2f, Color.white);
            DealDamageAtPosition(center, radius);
        }

        private void CreateThunderExplosion(Vector3 position, float explosionRadius, Color color)
        {
            // 폭발 VFX
            RadialPulseVFX.Spawn(position, color, visualDuration, explosionRadius);
            
            // 번개 효과
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f * Mathf.Deg2Rad;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Vector3 endPos = position + direction * explosionRadius;
                
                CreateLightningBolt(position, endPos, color);
            }
        }

        private void CreateChainLightning(Vector3 start, Vector3 end, Color color)
        {
            CreateLightningBolt(start, end, color);
            
            // 체인 번개 VFX
            GameObject chainVFX = new GameObject("ChainLightning");
            chainVFX.transform.position = (start + end) * 0.5f;
            
            LineRenderer line = chainVFX.AddComponent<LineRenderer>();
            line.material = new Material(Shader.Find("Sprites/Default"));
            line.startColor = color;
            line.endColor = color;
            line.startWidth = 0.3f;
            line.endWidth = 0.1f;
            line.positionCount = 2;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            
            Destroy(chainVFX, visualDuration * 0.5f);
        }

        private void CreateLightningBolt(Vector3 start, Vector3 end, Color color)
        {
            GameObject lightning = new GameObject("LightningBolt");
            lightning.transform.position = start;
            
            LineRenderer line = lightning.AddComponent<LineRenderer>();
            line.material = new Material(Shader.Find("Sprites/Default"));
            line.startColor = color;
            line.endColor = color;
            line.startWidth = 0.2f;
            line.endWidth = 0.05f;
            
            // 번개 모양의 지그재그 라인
            int segments = 8;
            line.positionCount = segments;
            
            Vector3 direction = (end - start).normalized;
            float distance = Vector3.Distance(start, end);
            
            for (int i = 0; i < segments; i++)
            {
                float t = i / (float)(segments - 1);
                Vector3 basePos = Vector3.Lerp(start, end, t);
                
                // 지그재그 효과
                Vector3 offset = Vector3.zero;
                if (i > 0 && i < segments - 1)
                {
                    Vector3 perpendicular = Vector3.Cross(direction, Vector3.up);
                    offset = perpendicular * Random.Range(-0.5f, 0.5f) * distance * 0.1f;
                }
                
                line.SetPosition(i, basePos + offset);
            }
            
            Destroy(lightning, visualDuration * 0.3f);
        }

        private void DealDamageAtPosition(Vector3 position, float damageRadius)
        {
            Collider[] hits = Physics.OverlapSphere(position, damageRadius);
            
            foreach (Collider hit in hits)
            {
                if (hit.CompareTag("Player")) continue;
                
                if (hit.TryGetComponent<IHealth>(out var health))
                {
                    float damage = dps * _cooldown / chainCount;
                    health.TakeDamage(damage);
                    
                    // 스턴 효과
                    if (hit.TryGetComponent<HealthComponent>(out var healthComp))
                    {
                        healthComp.ApplyStun(stunDuration);
                    }
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (_owner != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(_owner.position, radius);
            }
        }
    }
}
