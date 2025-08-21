using UnityEngine;
using Project.Combat;

namespace Project.Items.ActiveRunners
{
    public sealed class BarrageRunner : MonoBehaviour
    {
        private Transform _owner;
        private int _bullets;
        private float _spreadDeg;
        private float _cooldown;
        private float _damage;
        private float _cool;

        public void Configure(Transform owner, int bullets, float spreadDeg, float cooldown, float damage)
        {
            _owner = owner; 
            _bullets = bullets + Project.Progression.GlobalStats.ProjectileCountAdd; if (_bullets < 1) _bullets = 1;
            _spreadDeg = spreadDeg; 
            _cooldown = cooldown; 
            _damage = damage; 
            _cool = Random.Range(0f, cooldown);
        }

        private void Update()
        {
            if (_owner == null) return;
            _cool -= Time.deltaTime; if (_cool > 0f) return; _cool = _cooldown;

            // 타겟 찾기 (풀링 없이 직접 찾기)
            Transform target = FindNearestEnemyDirectly();
            
            Vector3 dir;
            if (target != null)
            {
                dir = (target.position - _owner.position).normalized;
            }
            else
            {
                // 타겟이 없으면 플레이어가 바라보는 방향으로 발사
                dir = _owner.forward;
            }
            
            Vector3 pos = _owner.position + dir * 0.8f;
            
            // 발사 VFX (즉시 생성)
            CreateBarrageVFX(pos, dir);
            
            // 투사체 생성 (즉시 생성, 풀링 없음)
            for (int i = 0; i < _bullets; i++)
            {
                float t = (i - (_bullets - 1) * 0.5f) / Mathf.Max(1, _bullets - 1);
                float angle = t * _spreadDeg * 2f;
                Quaternion rot = Quaternion.AngleAxis(angle, Vector3.up) * Quaternion.LookRotation(dir);
                
                // 즉시 생성
                var projGo = new GameObject("BarrageProjectile");
                projGo.transform.SetPositionAndRotation(pos, rot);
                
                // 투사체 VFX 즉시 생성
                CreateProjectileVFX(projGo);
                
                // Projectile 컴포넌트 즉시 생성
                var proj = projGo.AddComponent<Projectile>();
                proj.SetDamage(_damage);
                proj.SetSpeed(16f * Project.Progression.GlobalStats.ProjectileSpeedMul);
                proj.SetSize(Project.Progression.GlobalStats.AttackRangeMul);
                proj.SetLifeTime(2.5f);
                proj.SetOwner(_owner);
                proj.SetMaxPenetration(2);
                
                // 파괴 VFX 컴포넌트 즉시 생성
                var destroyVFX = projGo.AddComponent<BarrageProjectileDestroyVFX>();
                destroyVFX.Initialize();
            }
        }
        
        // 풀링 없이 직접 적 찾기
        private Transform FindNearestEnemyDirectly()
        {
            Transform nearest = null;
            float nearestDistance = float.MaxValue;
            
            // 모든 적 찾기 (풀링 없이)
            var enemies = FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            
            foreach (var enemy in enemies)
            {
                if (enemy == null || enemy.CompareTag("Player")) continue;
                
                // Enemy 또는 Boss 태그 확인
                if (enemy.CompareTag("Enemy") || enemy.CompareTag("Boss"))
                {
                    float distance = Vector3.Distance(_owner.position, enemy.transform.position);
                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        nearest = enemy.transform;
                    }
                }
            }
            
            return nearest;
        }
        
        private void CreateBarrageVFX(Vector3 position, Vector3 direction)
        {
            // 발사점 글로우 (즉시 생성)
            var muzzleGlow = new GameObject("BarrageMuzzleGlow");
            muzzleGlow.transform.position = position;
            muzzleGlow.transform.rotation = Quaternion.LookRotation(direction);
            
            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(glow.GetComponent<Collider>());
            glow.transform.SetParent(muzzleGlow.transform, false);
            glow.transform.localScale = Vector3.one * 0.4f;
            glow.transform.localPosition = direction * 0.3f;
            
            var glowMr = glow.GetComponent<MeshRenderer>();
            var glowMat = new Material(Shader.Find("Sprites/Default"));
            if (glowMat == null) glowMat = new Material(Shader.Find("Standard"));
            glowMat.color = new Color(1f, 0.8f, 0.4f, 1f);
            glowMr.sharedMaterial = glowMat;
            
            // 발사 애니메이션 (즉시 시작)
            StartCoroutine(MuzzleGlowAnimation(muzzleGlow));
        }
        
        private void CreateProjectileVFX(GameObject projectile)
        {
            // 투사체 메인 바디 (즉시 생성)
            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(projectile.transform, false);
            body.transform.localScale = Vector3.one * 0.2f;
            
            var bodyMr = body.GetComponent<MeshRenderer>();
            var bodyMat = new Material(Shader.Find("Sprites/Default"));
            if (bodyMat == null) bodyMat = new Material(Shader.Find("Standard"));
            bodyMat.color = new Color(1f, 0.7f, 0.3f, 1f);
            bodyMr.sharedMaterial = bodyMat;
            
            // 투사체 글로우 (즉시 생성)
            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(glow.GetComponent<Collider>());
            glow.transform.SetParent(projectile.transform, false);
            glow.transform.localScale = Vector3.one * 0.3f;
            
            var glowMr = glow.GetComponent<MeshRenderer>();
            var glowMat = new Material(Shader.Find("Sprites/Default"));
            if (glowMat == null) glowMat = new Material(Shader.Find("Standard"));
            glowMat.color = new Color(1f, 0.8f, 0.4f, 0.6f);
            glowMr.sharedMaterial = glowMat;
            
            // 투사체 궤적 (즉시 생성)
            var trail = projectile.AddComponent<TrailRenderer>();
            trail.time = 0.3f;
            trail.startWidth = 0.1f;
            trail.endWidth = 0f;
            
            var trailMat = new Material(Shader.Find("Sprites/Default"));
            if (trailMat == null) trailMat = new Material(Shader.Find("Standard"));
            trail.material = trailMat;
            
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { 
                    new GradientColorKey(new Color(1f, 0.7f, 0.3f, 1f), 0f), 
                    new GradientColorKey(new Color(1f, 0.5f, 0.2f, 0.8f), 0.5f),
                    new GradientColorKey(new Color(1f, 0.3f, 0.1f, 0f), 1f) 
                },
                new[] { 
                    new GradientAlphaKey(1f, 0f), 
                    new GradientAlphaKey(0.8f, 0.5f),
                    new GradientAlphaKey(0f, 1f) 
                }
            );
            trail.colorGradient = gradient;
        }
        
        private System.Collections.IEnumerator MuzzleGlowAnimation(GameObject muzzleGlow)
        {
            float duration = 0.15f;
            float elapsed = 0f;
            
            if (muzzleGlow.transform.childCount == 0) yield break;
            var glow = muzzleGlow.transform.GetChild(0);
            if (glow == null) yield break;
            
            Vector3 startScale = Vector3.one * 0.4f;
            Vector3 endScale = Vector3.one * 0.8f;
            
            while (elapsed < duration && muzzleGlow != null && glow != null)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                glow.localScale = Vector3.Lerp(startScale, endScale, t);
                
                var mr = glow.GetComponent<MeshRenderer>();
                if (mr != null && mr.sharedMaterial != null)
                {
                    var color = mr.sharedMaterial.color;
                    color.a = Mathf.Lerp(1f, 0f, t);
                    mr.sharedMaterial.color = color;
                }
                
                yield return null;
            }
            
            if (muzzleGlow != null)
            {
                Destroy(muzzleGlow);
            }
        }
    }

    // Barrage 투사체 파괴 시 VFX (즉시 생성)
    public sealed class BarrageProjectileDestroyVFX : MonoBehaviour
    {
        private bool _initialized = false;
        private bool _isDestroying = false;

        public void Initialize()
        {
            _initialized = true;
        }

        private void OnDestroy()
        {
            if (!_initialized || _isDestroying) return;
            CreateDestroyVFXImmediate();
        }

        private void CreateDestroyVFXImmediate()
        {
            if (_isDestroying) return;
            _isDestroying = true;
            
            var destroyGo = new GameObject("BarrageDestroyVFX");
            destroyGo.transform.position = transform.position;

            // 파괴 글로우 (즉시 생성)
            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(glow.GetComponent<Collider>());
            glow.transform.SetParent(destroyGo.transform, false);
            glow.transform.localScale = Vector3.one * 0.6f;
            
            var glowMr = glow.GetComponent<MeshRenderer>();
            var glowMat = new Material(Shader.Find("Sprites/Default"));
            if (glowMat == null) glowMat = new Material(Shader.Find("Standard"));
            glowMat.color = new Color(1f, 0.6f, 0.2f, 1f);
            glowMr.sharedMaterial = glowMat;

            // 파괴 스파크 (즉시 생성)
            for (int i = 0; i < 6; i++)
            {
                var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(spark.GetComponent<Collider>());
                spark.transform.SetParent(destroyGo.transform, false);
                spark.transform.localScale = Vector3.one * Random.Range(0.05f, 0.15f);
                
                Vector3 randomDir = Random.onUnitSphere;
                spark.transform.localPosition = randomDir * Random.Range(0.3f, 0.8f);
                
                var sparkMr = spark.GetComponent<MeshRenderer>();
                var sparkMat = new Material(Shader.Find("Sprites/Default"));
                if (sparkMat == null) sparkMat = new Material(Shader.Find("Standard"));
                sparkMat.color = new Color(1f, Random.Range(0.7f, 1f), Random.Range(0.3f, 0.6f), 1f);
                sparkMr.sharedMaterial = sparkMat;
            }

            // 즉시 파괴
            Destroy(destroyGo, 0.2f);
        }
    }
}



