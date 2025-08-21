using UnityEngine;
using Project.Combat;
using Project.FX;
using System.Collections;
using System.Collections.Generic;

namespace Project.Items.CompositeRunners
{
    public class PlasmaOrbRunner : MonoBehaviour
    {
        [Header("Plasma Orb Settings")]
        [SerializeField] private float radius = 5.0f;
        [SerializeField] private float dps = 45f;
        [SerializeField] private float burnDuration = 3.0f;
        [SerializeField] private float burnDps = 8f;
        [SerializeField] private int orbCount = 2;
        [SerializeField] private Color plasmaColor = Color.orange;
        [SerializeField] private float orbitSpeed = 120f;

        private Transform _owner;
        private float _lastFireTime;
        private float _cooldown = 1.2f;
        private bool _isActive = false;
        private List<GameObject> _plasmaOrbs = new List<GameObject>();
        private Dictionary<GameObject, float> _burnedEnemies = new Dictionary<GameObject, float>();

        public void Configure(Transform owner, CompositeItemDefinition.Stats stats)
        {
            _owner = owner;
            radius = Mathf.Max(3.5f, stats.radius * 1.1f);
            dps = stats.dps;
            burnDuration = stats.burnDuration;
            burnDps = stats.burnDps;
            orbCount = stats.orbCount;
            _cooldown = stats.cooldown;
            _isActive = true;
            
            CreatePlasmaOrbs();
        }

        private void CreatePlasmaOrbs()
        {
            for (int i = 0; i < orbCount; i++)
            {
                GameObject orb = CreatePlasmaOrb(i);
                _plasmaOrbs.Add(orb);
            }
        }

        private GameObject CreatePlasmaOrb(int index)
        {
            GameObject orb = new GameObject($"PlasmaOrb_{index}");
            orb.transform.SetParent(transform);
            
            // 플라즈마 오브 시각적 표현
            GameObject orbVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orbVisual.transform.SetParent(orb.transform);
            orbVisual.transform.localScale = Vector3.one * 0.4f;
            
            // 플라즈마 재질
            Renderer renderer = orbVisual.GetComponent<Renderer>();
            Material plasmaMat = new Material(Shader.Find("Standard"));
            plasmaMat.color = plasmaColor;
            plasmaMat.EnableKeyword("_EMISSION");
            plasmaMat.SetColor("_EmissionColor", plasmaColor * 2f);
            renderer.material = plasmaMat;
            
            // 콜라이더 제거
            Destroy(orbVisual.GetComponent<Collider>());
            
            // 궤도 위치 설정
            float angle = (360f / orbCount) * index;
            Vector3 orbitPos = Quaternion.Euler(0, angle, 0) * Vector3.forward * radius;
            orb.transform.localPosition = orbitPos;
            
            return orb;
        }

        private void Update()
        {
            if (!_isActive || _owner == null) return;

            // 플라즈마 오브 궤도 회전
            UpdateOrbOrbits();
            
            // 발사 체크
            if (Time.time - _lastFireTime >= _cooldown)
            {
                FirePlasmaProjectiles();
                _lastFireTime = Time.time;
            }
            
            // 화상 데미지 업데이트
            UpdateBurnDamage();
        }

        private void UpdateOrbOrbits()
        {
            for (int i = 0; i < _plasmaOrbs.Count; i++)
            {
                if (_plasmaOrbs[i] == null) continue;
                
                GameObject orb = _plasmaOrbs[i];
                float angle = (360f / orbCount) * i + orbitSpeed * Time.time;
                Vector3 orbitPos = Quaternion.Euler(0, angle, 0) * Vector3.forward * radius;
                orb.transform.position = _owner.position + orbitPos;
                
                // 플라즈마 오브 자체 회전
                orb.transform.Rotate(Vector3.up, 180f * Time.deltaTime);
            }
        }

        private void FirePlasmaProjectiles()
        {
            foreach (GameObject orb in _plasmaOrbs)
            {
                if (orb == null) continue;
                
                Transform target = FindNearestEnemy(orb.transform.position);
                if (target != null)
                {
                    StartCoroutine(FirePlasmaProjectile(orb.transform.position, target));
                }
            }
        }

        private Transform FindNearestEnemy(Vector3 fromPosition)
        {
            Collider[] hits = Physics.OverlapSphere(fromPosition, radius * 1.5f);
            Transform nearest = null;
            float nearestDistance = float.MaxValue;
            
            foreach (Collider hit in hits)
            {
                if (hit.CompareTag("Player")) continue;
                
                float distance = Vector3.Distance(fromPosition, hit.transform.position);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = hit.transform;
                }
            }
            
            return nearest;
        }

        private IEnumerator FirePlasmaProjectile(Vector3 startPos, Transform target)
        {
            Vector3 targetPos = target.position;
            targetPos.y = startPos.y; // Y축 고정
            
            // 플라즈마 투사체 생성
            GameObject projectile = CreatePlasmaProjectile(startPos);
            Vector3 direction = (targetPos - startPos).normalized;
            
            float speed = 15f;
            float elapsed = 0f;
            float maxTime = 2f;
            
            while (elapsed < maxTime && projectile != null)
            {
                elapsed += Time.deltaTime;
                projectile.transform.position += direction * speed * Time.deltaTime;
                
                // 플라즈마 궤적 VFX
                CreatePlasmaTrail(projectile.transform.position);
                
                // 충돌 체크
                Collider[] hits = Physics.OverlapSphere(projectile.transform.position, 0.5f);
                foreach (Collider hit in hits)
                {
                    if (hit.CompareTag("Player")) continue;
                    
                    if (hit.TryGetComponent<IHealth>(out var health))
                    {
                        // 직접 데미지
                        health.TakeDamage(dps * _cooldown);
                        
                        // 화상 효과 적용
                        ApplyBurnEffect(hit.gameObject);
                        
                        // 폭발 VFX
                        CreatePlasmaExplosion(projectile.transform.position);
                        
                        Destroy(projectile);
                        yield break;
                    }
                }
                
                yield return null;
            }
            
            if (projectile != null)
            {
                Destroy(projectile);
            }
        }

        private GameObject CreatePlasmaProjectile(Vector3 position)
        {
            GameObject projectile = new GameObject("PlasmaProjectile");
            projectile.transform.position = position;
            
            // 플라즈마 투사체 시각적 표현
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            visual.transform.SetParent(projectile.transform);
            visual.transform.localScale = Vector3.one * 0.3f;
            
            Renderer renderer = visual.GetComponent<Renderer>();
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = plasmaColor;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", plasmaColor * 3f);
            renderer.material = mat;
            
            // 콜라이더 제거
            Destroy(visual.GetComponent<Collider>());
            
            return projectile;
        }

        private void CreatePlasmaTrail(Vector3 position)
        {
            GameObject trail = new GameObject("PlasmaTrail");
            trail.transform.position = position;
            
            // 플라즈마 입자 효과
            GameObject particle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            particle.transform.SetParent(trail.transform);
            particle.transform.localScale = Vector3.one * 0.1f;
            
            Renderer renderer = particle.GetComponent<Renderer>();
            renderer.material.color = plasmaColor;
            
            Destroy(trail, 0.5f);
        }

        private void CreatePlasmaExplosion(Vector3 position)
        {
            // 플라즈마 폭발 VFX
            RadialPulseVFX.Spawn(position, plasmaColor, 0.6f, 2.0f);
            
            // 화상 구름 효과
            GameObject burnCloud = new GameObject("BurnCloud");
            burnCloud.transform.position = position;
            
            GameObject cloud = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cloud.transform.SetParent(burnCloud.transform);
            cloud.transform.localScale = Vector3.one * 3f;
            
            Renderer renderer = cloud.GetComponent<Renderer>();
            Material cloudMat = new Material(Shader.Find("Standard"));
            cloudMat.color = new Color(plasmaColor.r, plasmaColor.g, plasmaColor.b, 0.3f);
            cloudMat.SetFloat("_Mode", 3);
            cloudMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            cloudMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            cloudMat.SetInt("_ZWrite", 0);
            cloudMat.DisableKeyword("_ALPHATEST_ON");
            cloudMat.EnableKeyword("_ALPHABLEND_ON");
            cloudMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            cloudMat.renderQueue = 3000;
            renderer.material = cloudMat;
            
            Destroy(cloud.GetComponent<Collider>());
            Destroy(burnCloud, burnDuration);
        }

        private void ApplyBurnEffect(GameObject enemy)
        {
            _burnedEnemies[enemy] = Time.time + burnDuration;
        }

        private void UpdateBurnDamage()
        {
            List<GameObject> toRemove = new List<GameObject>();
            
            foreach (var kvp in _burnedEnemies)
            {
                GameObject enemy = kvp.Key;
                float endTime = kvp.Value;
                
                if (enemy == null || Time.time >= endTime)
                {
                    toRemove.Add(enemy);
                    continue;
                }
                
                // 화상 데미지 적용
                if (enemy.TryGetComponent<IHealth>(out var health))
                {
                    health.TakeDamage(burnDps * Time.deltaTime);
                }
            }
            
            foreach (GameObject enemy in toRemove)
            {
                _burnedEnemies.Remove(enemy);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (_owner != null)
            {
                Gizmos.color = plasmaColor;
                Gizmos.DrawWireSphere(_owner.position, radius);
                
                // 궤도 표시
                for (int i = 0; i < orbCount; i++)
                {
                    float angle = (360f / orbCount) * i;
                    Vector3 orbitPos = Quaternion.Euler(0, angle, 0) * Vector3.forward * radius;
                    Gizmos.DrawWireSphere(_owner.position + orbitPos, 0.4f);
                }
            }
        }
    }
}
