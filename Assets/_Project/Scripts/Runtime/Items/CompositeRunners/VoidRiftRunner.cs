using UnityEngine;
using Project.Combat;
using Project.FX;
using System.Collections;
using System.Collections.Generic;

namespace Project.Items.CompositeRunners
{
    public class VoidRiftRunner : MonoBehaviour
    {
        [Header("Void Rift Settings")]
        [SerializeField] private float radius = 7.0f;
        [SerializeField] private float dps = 35f;
        [SerializeField] private float pullForce = 15.0f;
        [SerializeField] private float duration = 2.5f;
        [SerializeField] private float explosionDamage = 50f;
        [SerializeField] private Color voidColor = new Color(0.2f, 0f, 0.5f, 0.8f);
        [SerializeField] private float riftHeight = 2f;

        private Transform _owner;
        private float _lastFireTime;
        private float _cooldown = 4.0f;
        private bool _isActive = false;
        private GameObject _activeRift;
        private List<Rigidbody> _affectedEnemies = new List<Rigidbody>();

        public void Configure(Transform owner, CompositeItemDefinition.Stats stats)
        {
            _owner = owner;
            radius = Mathf.Max(5.0f, stats.radius * 1.1f);
            dps = stats.dps;
            pullForce = stats.pullForce;
            duration = stats.duration;
            explosionDamage = stats.explosionDamage;
            _cooldown = stats.cooldown;
            _isActive = true;
        }

        private void Update()
        {
            if (!_isActive || _owner == null) return;

            if (Time.time - _lastFireTime >= _cooldown)
            {
                CreateVoidRift();
                _lastFireTime = Time.time;
            }
            
            // 활성 리프트가 있으면 적들을 끌어당김
            if (_activeRift != null)
            {
                UpdateVoidPull();
            }
        }

        private void CreateVoidRift()
        {
            StartCoroutine(VoidRiftSequence());
        }

        private IEnumerator VoidRiftSequence()
        {
            Vector3 riftPosition = _owner.position;
            
            // 리프트 생성 VFX
            CreateRiftVFX(riftPosition);
            
            // 리프트 지속 시간
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                
                // 리프트 중앙에서 지속 데미지
                DealVoidDamage(riftPosition);
                
                yield return null;
            }
            
            // 리프트 폭발
            CreateVoidExplosion(riftPosition);
            
            // 리프트 정리
            if (_activeRift != null)
            {
                Destroy(_activeRift);
                _activeRift = null;
            }
            
            _affectedEnemies.Clear();
        }

        private void CreateRiftVFX(Vector3 position)
        {
            _activeRift = new GameObject("VoidRift");
            _activeRift.transform.position = position;
            
            // 보이드 리프트 시각적 표현
            CreateRiftVisual(position);
            
            // 보이드 입자 효과
            StartCoroutine(CreateVoidParticles(position));
        }

        private void CreateRiftVisual(Vector3 position)
        {
            // 보이드 구멍 효과
            GameObject riftHole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            riftHole.transform.SetParent(_activeRift.transform);
            riftHole.transform.localPosition = Vector3.zero;
            riftHole.transform.localScale = new Vector3(radius * 2f, 0.1f, radius * 2f);
            
            // 보이드 재질
            Renderer renderer = riftHole.GetComponent<Renderer>();
            Material voidMat = new Material(Shader.Find("Standard"));
            voidMat.color = voidColor;
            voidMat.EnableKeyword("_EMISSION");
            voidMat.SetColor("_EmissionColor", voidColor * 2f);
            renderer.material = voidMat;
            
            // 콜라이더 제거
            Destroy(riftHole.GetComponent<Collider>());
            
            // 보이드 테두리 효과
            CreateRiftBorder(position);
        }

        private void CreateRiftBorder(Vector3 position)
        {
            // 보이드 테두리 링 (Cylinder를 얇게 만들어 링처럼 보이게 함)
            GameObject border = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            border.transform.SetParent(_activeRift.transform);
            border.transform.localPosition = Vector3.zero;
            border.transform.localScale = new Vector3(radius, 0.1f, radius); // 얇은 원통
            
            // 테두리 재질
            Renderer renderer = border.GetComponent<Renderer>();
            Material borderMat = new Material(Shader.Find("Standard"));
            borderMat.color = new Color(voidColor.r, voidColor.g, voidColor.b, 0.6f);
            borderMat.EnableKeyword("_EMISSION");
            borderMat.SetColor("_EmissionColor", voidColor);
            renderer.material = borderMat;
            
            // 콜라이더 제거
            Destroy(border.GetComponent<Collider>());
        }

        private IEnumerator CreateVoidParticles(Vector3 position)
        {
            float elapsed = 0f;
            
            while (elapsed < duration && _activeRift != null)
            {
                elapsed += Time.deltaTime;
                
                // 보이드 입자 생성
                for (int i = 0; i < 3; i++)
                {
                    Vector3 randomPos = position + Random.insideUnitSphere * radius * 0.8f;
                    randomPos.y = position.y + Random.Range(0f, riftHeight);
                    
                    CreateVoidParticle(randomPos);
                }
                
                yield return new WaitForSeconds(0.1f);
            }
        }

        private void CreateVoidParticle(Vector3 position)
        {
            GameObject particle = new GameObject("VoidParticle");
            particle.transform.position = position;
            
            // 보이드 입자 시각적 표현
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            visual.transform.SetParent(particle.transform);
            visual.transform.localScale = Vector3.one * Random.Range(0.1f, 0.3f);
            
            Renderer renderer = visual.GetComponent<Renderer>();
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(voidColor.r, voidColor.g, voidColor.b, 0.7f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", voidColor);
            renderer.material = mat;
            
            // 콜라이더 제거
            Destroy(visual.GetComponent<Collider>());
            
            // 입자 움직임
            StartCoroutine(AnimateVoidParticle(particle));
        }

        private IEnumerator AnimateVoidParticle(GameObject particle)
        {
            Vector3 startPos = particle.transform.position;
            Vector3 endPos = startPos + Vector3.up * riftHeight * 0.5f;
            
            float elapsed = 0f;
            float particleDuration = 1.5f;
            
            while (elapsed < particleDuration && particle != null)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / particleDuration;
                
                // 부드러운 움직임
                particle.transform.position = Vector3.Lerp(startPos, endPos, Mathf.SmoothStep(0f, 1f, t));
                
                // 크기 변화
                float scale = Mathf.Lerp(0.2f, 0.05f, t);
                particle.transform.localScale = Vector3.one * scale;
                
                yield return null;
            }
            
            if (particle != null)
            {
                Destroy(particle);
            }
        }

        private void UpdateVoidPull()
        {
            if (_activeRift == null) return;
            
            Vector3 riftCenter = _activeRift.transform.position;
            Collider[] hits = Physics.OverlapSphere(riftCenter, radius);
            
            foreach (Collider hit in hits)
            {
                if (hit.CompareTag("Player")) continue;
                
                Rigidbody rb = hit.GetComponent<Rigidbody>();
                if (rb != null && !_affectedEnemies.Contains(rb))
                {
                    _affectedEnemies.Add(rb);
                }
                
                if (rb != null)
                {
                    Vector3 direction = (riftCenter - hit.transform.position).normalized;
                    float distance = Vector3.Distance(riftCenter, hit.transform.position);
                    float forceMultiplier = 1f - (distance / radius);
                    
                    // 보이드로 끌어당김
                    rb.AddForce(direction * pullForce * forceMultiplier, ForceMode.Force);
                }
            }
        }

        private void DealVoidDamage(Vector3 position)
        {
            Collider[] hits = Physics.OverlapSphere(position, radius * 0.5f);
            
            foreach (Collider hit in hits)
            {
                if (hit.CompareTag("Player")) continue;
                
                if (hit.TryGetComponent<IHealth>(out var health))
                {
                    float damage = dps * Time.deltaTime;
                    health.TakeDamage(damage);
                }
            }
        }

        private void CreateVoidExplosion(Vector3 position)
        {
            // 보이드 폭발 VFX
            RadialPulseVFX.Spawn(position, voidColor, 1.0f, radius * 1.5f);
            
            // 폭발 데미지
            Collider[] hits = Physics.OverlapSphere(position, radius);
            
            foreach (Collider hit in hits)
            {
                if (hit.CompareTag("Player")) continue;
                
                if (hit.TryGetComponent<IHealth>(out var health))
                {
                    health.TakeDamage(explosionDamage);
                    
                    // 폭발로 밀어내기
                    Rigidbody rb = hit.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        Vector3 direction = (hit.transform.position - position).normalized;
                        rb.AddForce(direction * 20f, ForceMode.Impulse);
                    }
                }
            }
            
            // 보이드 폭발 파티클
            StartCoroutine(CreateExplosionParticles(position));
        }

        private IEnumerator CreateExplosionParticles(Vector3 position)
        {
            for (int i = 0; i < 20; i++)
            {
                Vector3 randomPos = position + Random.insideUnitSphere * radius;
                CreateVoidParticle(randomPos);
                
                yield return new WaitForSeconds(0.05f);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (_owner != null)
            {
                Gizmos.color = voidColor;
                Gizmos.DrawWireSphere(_owner.position, radius);
                
                // 보이드 리프트 범위 표시
                Gizmos.color = new Color(voidColor.r, voidColor.g, voidColor.b, 0.3f);
                Gizmos.DrawSphere(_owner.position, radius * 0.5f);
            }
        }
    }
}
