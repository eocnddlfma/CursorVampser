using UnityEngine;
using Project.Combat;

namespace Project.Items.ActiveRunners
{
    public sealed class BounceBoxRunner : MonoBehaviour
    {
        private Transform _owner;
        private float _damage;
        private float _cooldown;
        private float _range;
        private float _cool;
        private GameObject _boxArea;
        private GameObject _bouncingProjectile;

        public void Configure(Transform owner, float damage, float cooldown, float range)
        {
            _owner = owner;
            _damage = damage;
            _cooldown = Mathf.Max(0.1f, cooldown);
            _range = range * Project.Progression.GlobalStats.AttackRangeMul;
            _cool = Random.Range(0f, _cooldown);
            
            // 박스 영역 생성
            CreateBoxArea();
            
            // 튕기는 투사체 생성
            CreateBouncingProjectile();
        }

        private void CreateBoxArea()
        {
            _boxArea = new GameObject("BounceBoxArea");
            _boxArea.transform.SetParent(_owner, false);
            _boxArea.transform.localPosition = Vector3.zero;

            // 박스 영역 시각적 표현
            CreateBoxVisual();
        }

        private void CreateBoxVisual()
        {
            // 박스 프레임 (8개의 라인으로 구성)
            var frameGo = new GameObject("BoxFrame");
            frameGo.transform.SetParent(_boxArea.transform, false);

            // 박스 크기 (X축과 Z축만, Y축은 얇게)
            float boxSize = _range * 2f;
            float boxHeight = 0.5f; // Y축 높이를 얇게 설정
            Vector3[] corners = new Vector3[]
            {
                new Vector3(-boxSize, 0f, -boxSize),
                new Vector3(boxSize, 0f, -boxSize),
                new Vector3(boxSize, 0f, boxSize),
                new Vector3(-boxSize, 0f, boxSize),
                new Vector3(-boxSize, boxHeight, -boxSize),
                new Vector3(boxSize, boxHeight, -boxSize),
                new Vector3(boxSize, boxHeight, boxSize),
                new Vector3(-boxSize, boxHeight, boxSize)
            };

            // 하단 사각형
            CreateLine(corners[0], corners[1], frameGo, Color.cyan);
            CreateLine(corners[1], corners[2], frameGo, Color.cyan);
            CreateLine(corners[2], corners[3], frameGo, Color.cyan);
            CreateLine(corners[3], corners[0], frameGo, Color.cyan);

            // 상단 사각형
            CreateLine(corners[4], corners[5], frameGo, Color.cyan);
            CreateLine(corners[5], corners[6], frameGo, Color.cyan);
            CreateLine(corners[6], corners[7], frameGo, Color.cyan);
            CreateLine(corners[7], corners[4], frameGo, Color.cyan);

            // 수직 연결선
            CreateLine(corners[0], corners[4], frameGo, Color.cyan);
            CreateLine(corners[1], corners[5], frameGo, Color.cyan);
            CreateLine(corners[2], corners[6], frameGo, Color.cyan);
            CreateLine(corners[3], corners[7], frameGo, Color.cyan);

            // 박스 내부 글로우
            CreateBoxGlow();
        }

        private void CreateLine(Vector3 start, Vector3 end, GameObject parent, Color color)
        {
            var lineGo = new GameObject("BoxLine");
            lineGo.transform.SetParent(parent.transform, false);

            var lineRenderer = lineGo.AddComponent<LineRenderer>();
            lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
            lineRenderer.startColor = color;
            lineRenderer.endColor = color;
            lineRenderer.startWidth = 0.02f;
            lineRenderer.endWidth = 0.02f;
            lineRenderer.positionCount = 2;
            lineRenderer.useWorldSpace = false;
            lineRenderer.SetPosition(0, start);
            lineRenderer.SetPosition(1, end);
        }

        private void CreateBoxGlow()
        {
            var glowGo = new GameObject("BoxGlow");
            glowGo.transform.SetParent(_boxArea.transform, false);

            // 박스 내부 글로우 (큰 구체)
            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(glow.GetComponent<Collider>());
            glow.transform.SetParent(glowGo.transform, false);
            glow.transform.localScale = Vector3.one * (_range * 2f);
            
            var glowMr = glow.GetComponent<MeshRenderer>();
            var glowMat = new Material(Shader.Find("Sprites/Default"));
            glowMat.color = new Color(0f, 1f, 1f, 0.1f); // 연한 시안색
            glowMr.sharedMaterial = glowMat;
        }

        private void CreateBouncingProjectile()
        {
            _bouncingProjectile = new GameObject("BouncingProjectile");
            _bouncingProjectile.transform.SetParent(_boxArea.transform, false);
            _bouncingProjectile.transform.localPosition = Vector3.zero;

            // 투사체 시각적 표현
            CreateProjectileVisual();
            
            // 투사체 물리
            var projectile = _bouncingProjectile.AddComponent<BouncingProjectile>();
            projectile.Initialize(_owner, _damage, _range);
        }

        private void CreateProjectileVisual()
        {
            // 투사체 메인 바디
            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(_bouncingProjectile.transform, false);
            body.transform.localScale = Vector3.one * 0.15f;
            
            var bodyMr = body.GetComponent<MeshRenderer>();
            var bodyMat = new Material(Shader.Find("Sprites/Default"));
            bodyMat.color = new Color(0f, 1f, 1f, 1f); // 시안색
            bodyMr.sharedMaterial = bodyMat;

            // 투사체 글로우
            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(glow.GetComponent<Collider>());
            glow.transform.SetParent(_bouncingProjectile.transform, false);
            glow.transform.localScale = Vector3.one * 0.2f;
            
            var glowMr = glow.GetComponent<MeshRenderer>();
            var glowMat = new Material(Shader.Find("Sprites/Default"));
            glowMat.color = new Color(0f, 1f, 1f, 0.5f); // 반투명 글로우
            glowMr.sharedMaterial = glowMat;

            // 투사체 궤적
            var trail = _bouncingProjectile.AddComponent<TrailRenderer>();
            trail.time = 0.5f;
            trail.startWidth = 0.08f;
            trail.endWidth = 0f;
            trail.material = new Material(Shader.Find("Sprites/Default"));
            
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { 
                    new GradientColorKey(new Color(0f, 1f, 1f, 1f), 0f), 
                    new GradientColorKey(new Color(0f, 0.8f, 1f, 0.5f), 0.5f),
                    new GradientColorKey(new Color(0f, 1f, 1f, 0f), 1f) 
                },
                new[] { 
                    new GradientAlphaKey(1f, 0f), 
                    new GradientAlphaKey(0.8f, 0.5f),
                    new GradientAlphaKey(0f, 1f) 
                }
            );
            trail.colorGradient = gradient;
        }

        private void Update()
        {
            if (_owner == null) return;
            
            // 박스 영역을 플레이어와 함께 이동
            _boxArea.transform.position = _owner.position;
            
            // 박스 프레임 회전 애니메이션
            var frame = _boxArea.transform.Find("BoxFrame");
            if (frame != null)
            {
                frame.Rotate(0f, 30f * Time.deltaTime, 0f);
            }
        }
    }

    public sealed class BouncingProjectile : MonoBehaviour
    {
        private Transform _owner;
        private float _damage;
        private float _range;
        private Vector3 _direction;
        private float _speed = 8f;
        private float _bounceCount = 0;
        private int _maxBounces = 10;

        public void Initialize(Transform owner, float damage, float range)
        {
            _owner = owner;
            _damage = damage;
            _range = range;
            // X축과 Z축만으로 랜덤 방향 설정
            _direction = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)).normalized;
        }

        private void Update()
        {
            if (_owner == null) return;

            // 투사체 이동 (X축과 Z축만)
            Vector3 movement = _direction * _speed * Time.deltaTime;
            movement.y = 0f; // Y축 이동 제한
            transform.position += movement;

            // 박스 경계 체크
            CheckBoxBoundary();
            
            // 적과 충돌 체크
            CheckEnemyCollision();
        }

        private void CheckBoxBoundary()
        {
            Vector3 localPos = transform.position - _owner.position;
            
            // X축 경계
            if (Mathf.Abs(localPos.x) > _range)
            {
                _direction.x = -_direction.x;
                CreateBounceVFX();
                _bounceCount++;
            }
            
            // Z축 경계
            if (Mathf.Abs(localPos.z) > _range)
            {
                _direction.z = -_direction.z;
                CreateBounceVFX();
                _bounceCount++;
            }
            
            // Y축 경계 제거 (X축과 Z축만 이동하므로)

            // 최대 튕김 횟수 체크
            if (_bounceCount >= _maxBounces)
            {
                CreateDissolveVFX();
                Destroy(gameObject);
            }
        }

        private void CheckEnemyCollision()
        {
            var enemies = Physics.OverlapSphere(transform.position, 0.2f);
            
            foreach (var enemy in enemies)
            {
                if (enemy == null || enemy.CompareTag("Player")) continue;
                
                if (enemy.TryGetComponent<IHealth>(out var health))
                {
                    health.ApplyDamage(_damage, DamageType.Ranged, enemy.transform.position);
                    
                    // 충돌 VFX
                    CreateImpactVFX();
                    
                    // 튕김 방향 변경 (X축과 Z축만)
                    Vector3 bounceDir = (transform.position - enemy.transform.position).normalized;
                    _direction = Quaternion.Euler(0f, Random.Range(-30f, 30f), 0f) * bounceDir;
                    _direction.y = 0f; // Y축 성분 제거
                    _direction.Normalize();
                    
                    CreateBounceVFX();
                    _bounceCount++;
                }
            }
        }

        private void CreateBounceVFX()
        {
            var bounceGo = new GameObject("BounceVFX");
            bounceGo.transform.position = transform.position;

            // 튕김 스파크
            for (int i = 0; i < 4; i++)
            {
                var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(spark.GetComponent<Collider>());
                spark.transform.SetParent(bounceGo.transform, false);
                spark.transform.localScale = Vector3.one * 0.03f;
                
                Vector3 randomDir = Random.onUnitSphere;
                spark.transform.localPosition = randomDir * 0.15f;
                
                var sparkMr = spark.GetComponent<MeshRenderer>();
                var sparkMat = new Material(Shader.Find("Sprites/Default"));
                sparkMat.color = new Color(0f, 1f, 1f, 0.8f);
                sparkMr.sharedMaterial = sparkMat;
            }

            // 튕김 애니메이션
            StartCoroutine(BounceAnimation(bounceGo));
        }

        private void CreateImpactVFX()
        {
            var impactGo = new GameObject("BounceBoxImpact");
            impactGo.transform.position = transform.position;

            // 충돌 링
            Project.FX.RadialPulseVFX.Spawn(transform.position, new Color(0f, 1f, 1f, 0.8f), 0.15f, 0.5f);

            // 충돌 스파크
            for (int i = 0; i < 6; i++)
            {
                var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(spark.GetComponent<Collider>());
                spark.transform.SetParent(impactGo.transform, false);
                spark.transform.localScale = Vector3.one * 0.04f;
                
                Vector3 randomDir = Random.onUnitSphere;
                spark.transform.localPosition = randomDir * 0.2f;
                
                var sparkMr = spark.GetComponent<MeshRenderer>();
                var sparkMat = new Material(Shader.Find("Sprites/Default"));
                sparkMat.color = new Color(0f, 1f, 1f, 0.8f);
                sparkMr.sharedMaterial = sparkMat;
            }

            // 충돌 애니메이션
            StartCoroutine(ImpactAnimation(impactGo));
        }

        private void CreateDissolveVFX()
        {
            var dissolveGo = new GameObject("BounceBoxDissolve");
            dissolveGo.transform.position = transform.position;

            // 소멸 글로우
            var dissolve = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(dissolve.GetComponent<Collider>());
            dissolve.transform.SetParent(dissolveGo.transform, false);
            dissolve.transform.localScale = Vector3.one * 0.4f;
            
            var dissolveMr = dissolve.GetComponent<MeshRenderer>();
            var dissolveMat = new Material(Shader.Find("Sprites/Default"));
            dissolveMat.color = new Color(0f, 1f, 1f, 0.6f);
            dissolveMr.sharedMaterial = dissolveMat;

            // 소멸 애니메이션
            StartCoroutine(DissolveAnimation(dissolveGo));
        }

        private System.Collections.IEnumerator BounceAnimation(GameObject bounceGo)
        {
            float duration = 0.2f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;

                // 스파크들을 바깥쪽으로 확장
                for (int i = 0; i < bounceGo.transform.childCount; i++)
                {
                    var spark = bounceGo.transform.GetChild(i);
                    Vector3 startPos = Vector3.zero;
                    Vector3 endPos = spark.localPosition.normalized * 0.4f;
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

            Destroy(bounceGo);
        }

        private System.Collections.IEnumerator ImpactAnimation(GameObject impactGo)
        {
            float duration = 0.3f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;

                // 스파크들을 바깥쪽으로 확장
                for (int i = 0; i < impactGo.transform.childCount; i++)
                {
                    var spark = impactGo.transform.GetChild(i);
                    Vector3 startPos = Vector3.zero;
                    Vector3 endPos = spark.localPosition.normalized * 0.6f;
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

            Destroy(impactGo);
        }

        private System.Collections.IEnumerator DissolveAnimation(GameObject dissolveGo)
        {
            float duration = 0.3f;
            float elapsed = 0f;
            var dissolve = dissolveGo.transform.GetChild(0);
            Vector3 startScale = Vector3.one * 0.4f;
            Vector3 endScale = Vector3.one * 1.5f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                dissolve.localScale = Vector3.Lerp(startScale, endScale, t);
                
                var mr = dissolve.GetComponent<MeshRenderer>();
                if (mr != null && mr.sharedMaterial != null)
                {
                    var color = mr.sharedMaterial.color;
                    color.a = Mathf.Lerp(0.6f, 0f, t);
                    mr.sharedMaterial.color = color;
                }

                yield return null;
            }

            Destroy(dissolveGo);
        }
    }
}


