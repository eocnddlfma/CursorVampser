using UnityEngine;
using Project.Combat;

namespace Project.Items.ActiveRunners
{
    public sealed class ArcBarrageRunner : MonoBehaviour
    {
        private Transform _owner;
        private float _damage;
        private float _cooldown;
        private float _range;
        private float _spreadAngle;
        private int _projectileCount;
        private float _cool;

        public void Configure(Transform owner, float damage, float cooldown, float range, float spreadAngle = 60f, int projectileCount = 5)
        {
            _owner = owner;
            _damage = damage;
            _cooldown = Mathf.Max(0.1f, cooldown);
            _range = range * Project.Progression.GlobalStats.AttackDistanceMul;
            _spreadAngle = Mathf.Clamp(spreadAngle, 10f, 120f);
            _projectileCount = Mathf.Max(3, projectileCount + Project.Progression.GlobalStats.ProjectileCountAdd);
            _cool = Random.Range(0f, _cooldown);
        }

        private void Update()
        {
            if (_owner == null) return;
            _cool -= Time.deltaTime;
            if (_cool > 0f) return;
            _cool = _cooldown;
            FireArcBarrage();
        }

        private void FireArcBarrage()
        {
            // 가장 가까운 적을 향해 발사
            var target = Project.Utils.EnemyLocator.FindNearestEnemy();
            Vector3 baseDirection = target != null ? (target.position - _owner.position).normalized : _owner.forward;
            baseDirection.y = 0f;
            baseDirection.Normalize();

            // 부채꼴 발사 VFX
            CreateArcBarrageVFX(baseDirection);

            // 각도 계산
            float angleStep = _spreadAngle / (_projectileCount - 1);
            float startAngle = -_spreadAngle * 0.5f;

            for (int i = 0; i < _projectileCount; i++)
            {
                float currentAngle = startAngle + (angleStep * i);
                Vector3 direction = Quaternion.Euler(0f, currentAngle, 0f) * baseDirection;
                
                // 투사체 생성
                CreateProjectile(direction, i);
            }
        }

        private void CreateArcBarrageVFX(Vector3 baseDirection)
        {
            var vfxGo = new GameObject("ArcBarrageVFX");
            vfxGo.transform.position = _owner.position + baseDirection * 0.5f;
            vfxGo.transform.rotation = Quaternion.LookRotation(baseDirection);

            // 부채꼴 발사 효과
            CreateFanEffect(vfxGo, baseDirection);
            
            // 발사점 글로우
            CreateMuzzleGlow(vfxGo);
            
            // 자동 파괴
            Destroy(vfxGo, 0.3f);
        }

        private void CreateFanEffect(GameObject vfxGo, Vector3 baseDirection)
        {
            // 부채꼴 모양의 라인 렌더러
            var fanLine = vfxGo.AddComponent<LineRenderer>();
            fanLine.material = new Material(Shader.Find("Sprites/Default"));
            fanLine.startColor = new Color(1f, 0.8f, 0.2f, 0.8f); // 노란색
            fanLine.endColor = new Color(1f, 0.4f, 0.1f, 0.4f); // 주황색
            fanLine.startWidth = 0.1f;
            fanLine.endWidth = 0.05f;
            fanLine.positionCount = _projectileCount;
            fanLine.useWorldSpace = true;

            // 부채꼴 포인트 설정
            float angleStep = _spreadAngle / (_projectileCount - 1);
            float startAngle = -_spreadAngle * 0.5f;

            for (int i = 0; i < _projectileCount; i++)
            {
                float currentAngle = startAngle + (angleStep * i);
                Vector3 direction = Quaternion.Euler(0f, currentAngle, 0f) * baseDirection;
                Vector3 endPoint = vfxGo.transform.position + direction * 2f;
                fanLine.SetPosition(i, endPoint);
            }

            // 부채꼴 애니메이션
            StartCoroutine(FanAnimation(fanLine));
        }

        private System.Collections.IEnumerator FanAnimation(LineRenderer fanLine)
        {
            float duration = 0.2f;
            float elapsed = 0f;
            Vector3[] originalPositions = new Vector3[fanLine.positionCount];
            
            // 원래 위치 저장
            for (int i = 0; i < fanLine.positionCount; i++)
            {
                originalPositions[i] = fanLine.GetPosition(i);
            }

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                // 부채꼴이 확장되는 애니메이션
                for (int i = 0; i < fanLine.positionCount; i++)
                {
                    Vector3 startPos = fanLine.transform.position;
                    Vector3 endPos = originalPositions[i];
                    Vector3 currentPos = Vector3.Lerp(startPos, endPos, t);
                    fanLine.SetPosition(i, currentPos);
                }

                // 알파 페이드 아웃
                var startColor = fanLine.startColor;
                var endColor = fanLine.endColor;
                startColor.a = Mathf.Lerp(0.8f, 0f, t);
                endColor.a = Mathf.Lerp(0.4f, 0f, t);
                fanLine.startColor = startColor;
                fanLine.endColor = endColor;

                yield return null;
            }
        }

        private void CreateMuzzleGlow(GameObject vfxGo)
        {
            // 발사점 글로우 효과
            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(glow.GetComponent<Collider>());
            glow.transform.SetParent(vfxGo.transform, false);
            glow.transform.localScale = Vector3.one * 0.5f;
            
            var glowMr = glow.GetComponent<MeshRenderer>();
            var glowMat = new Material(Shader.Find("Sprites/Default"));
            glowMat.color = new Color(1f, 0.8f, 0.2f, 0.6f); // 노란색 글로우
            glowMr.sharedMaterial = glowMat;

            // 글로우 애니메이션
            StartCoroutine(GlowAnimation(glow));
        }

        private System.Collections.IEnumerator GlowAnimation(GameObject glow)
        {
            float duration = 0.3f;
            float elapsed = 0f;
            Vector3 startScale = Vector3.one * 0.5f;
            Vector3 endScale = Vector3.one * 1.5f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                glow.transform.localScale = Vector3.Lerp(startScale, endScale, t);
                
                var mr = glow.GetComponent<MeshRenderer>();
                if (mr != null && mr.sharedMaterial != null)
                {
                    var color = mr.sharedMaterial.color;
                    color.a = Mathf.Lerp(0.6f, 0f, t);
                    mr.sharedMaterial.color = color;
                }

                yield return null;
            }
        }

        private void CreateProjectile(Vector3 direction, int index)
        {
            var projGo = new GameObject($"ArcBarrageProjectile_{index}");
            projGo.transform.position = _owner.position + direction * 0.5f;
            projGo.transform.rotation = Quaternion.LookRotation(direction);

            // 투사체 시각적 표현
            CreateProjectileVisual(projGo, index);
            
            // 투사체 물리
            var projectile = projGo.AddComponent<ArcBarrageProjectile>();
            projectile.Initialize(_owner, _damage, direction, _range, index);
        }

        private void CreateProjectileVisual(GameObject projGo, int index)
        {
            // 투사체 메인 바디
            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(projGo.transform, false);
            body.transform.localScale = Vector3.one * 0.15f;
            
            // 투사체 재질 (인덱스에 따라 색상 변화)
            var bodyMr = body.GetComponent<MeshRenderer>();
            var bodyMat = new Material(Shader.Find("Sprites/Default"));
            
            // 그라데이션 색상
            float colorT = (float)index / (_projectileCount - 1);
            Color projectileColor = Color.Lerp(new Color(1f, 0.8f, 0.2f), new Color(1f, 0.4f, 0.1f), colorT);
            bodyMat.color = projectileColor;
            bodyMr.sharedMaterial = bodyMat;

            // 투사체 궤적
            var trail = projGo.AddComponent<TrailRenderer>();
            trail.time = 0.2f;
            trail.startWidth = 0.08f;
            trail.endWidth = 0f;
            trail.material = new Material(Shader.Find("Sprites/Default"));
            
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { 
                    new GradientColorKey(projectileColor, 0f), 
                    new GradientColorKey(new Color(projectileColor.r, projectileColor.g, projectileColor.b, 0.5f), 0.5f),
                    new GradientColorKey(projectileColor, 0f) 
                },
                new[] { 
                    new GradientAlphaKey(1f, 0f), 
                    new GradientAlphaKey(0.8f, 0.5f),
                    new GradientAlphaKey(0f, 1f) 
                }
            );
            trail.colorGradient = gradient;
        }
    }

    public sealed class ArcBarrageProjectile : MonoBehaviour
    {
        private Transform _owner;
        private float _damage;
        private Vector3 _direction;
        private float _range;
        private float _speed = 20f;
        private float _traveled;
        private int _index;

        public void Initialize(Transform owner, float damage, Vector3 direction, float range, int index)
        {
            _owner = owner;
            _damage = damage;
            _direction = direction;
            _range = range;
            _index = index;
        }

        private void Update()
        {
            float step = _speed * Time.deltaTime;
            transform.position += _direction * step;
            _traveled += step;

            if (_traveled >= _range)
            {
                // 사거리 도달 시 폭발 VFX
                CreateExplosionVFX();
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null || other.CompareTag("Player")) return;
            
            if (other.TryGetComponent<IHealth>(out var health))
            {
                health.ApplyDamage(_damage, DamageType.Ranged, other.transform.position);
                
                // 충돌 VFX
                Project.FX.HitSparkVFX.Spawn(transform.position, new Color(1f, 0.8f, 0.2f, 1f), 0.3f, 0.15f);
            }
        }

        private void CreateExplosionVFX()
        {
            var explosionGo = new GameObject("ArcBarrageExplosion");
            explosionGo.transform.position = transform.position;

            // 폭발 링
            Project.FX.RadialPulseVFX.Spawn(transform.position, new Color(1f, 0.6f, 0.2f, 0.8f), 0.2f, 1f);

            // 스파크 효과
            for (int i = 0; i < 6; i++)
            {
                var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(spark.GetComponent<Collider>());
                spark.transform.SetParent(explosionGo.transform, false);
                spark.transform.localScale = Vector3.one * 0.05f;
                
                Vector3 randomDir = Random.onUnitSphere;
                spark.transform.localPosition = randomDir * 0.3f;
                
                var sparkMr = spark.GetComponent<MeshRenderer>();
                var sparkMat = new Material(Shader.Find("Sprites/Default"));
                sparkMat.color = new Color(1f, 0.8f, 0.2f, 0.8f);
                sparkMr.sharedMaterial = sparkMat;
            }

            // 폭발 애니메이션
            StartCoroutine(ExplosionAnimation(explosionGo));
        }

        private System.Collections.IEnumerator ExplosionAnimation(GameObject explosionGo)
        {
            float duration = 0.3f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;

                // 스파크들을 바깥쪽으로 확장
                for (int i = 0; i < explosionGo.transform.childCount; i++)
                {
                    var spark = explosionGo.transform.GetChild(i);
                    Vector3 startPos = Vector3.zero;
                    Vector3 endPos = spark.localPosition.normalized * 1f;
                    spark.localPosition = Vector3.Lerp(startPos, endPos, t);

                    var mr = spark.GetComponent<MeshRenderer>();
                    if (mr != null && mr.sharedMaterial != null)
                    {
                        var color = mr.sharedMaterial.color;
                        color.a = Mathf.Lerp(0.8f, 0f, t);
                        mr.sharedMaterial.color = color;
                    }
                }

                yield return null;
            }

            Destroy(explosionGo);
        }
    }
}
