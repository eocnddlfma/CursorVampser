using UnityEngine;

namespace Project.Combat
{
    [RequireComponent(typeof(SphereCollider))]
    public sealed class Projectile : MonoBehaviour
    {
        [SerializeField] private float speed = 16f;
        [SerializeField] private float lifeTime = 2.5f;
        [SerializeField] private float damage = 12f;
        [SerializeField] private int maxPenetration = 1;
        [SerializeField] private Color visualColor = new Color(0f, 1f, 0.78f, 1f);

        private int _penetrated;
        private float _life;
        private Transform _owner; // 투사체 소유자

        public float Damage => damage;

        private void Awake()
        {
            // Ensure Trigger collider exists
            var col = GetComponent<SphereCollider>();
            if (col == null) col = gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true;
            if (col.radius < 0.1f) col.radius = 0.1f;

            // Ensure a Rigidbody exists for trigger events
            var rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;           // we move via transform
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            // Ensure a visible mesh child
            var existingMr = GetComponentInChildren<MeshRenderer>();
            if (existingMr == null)
            {
                var vis = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                vis.name = "Visual";
                Destroy(vis.GetComponent<Collider>());
                vis.transform.SetParent(transform, false);
                vis.transform.localScale = Vector3.one * 0.18f;
                var mr = vis.GetComponent<MeshRenderer>();
                var shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                var mat = new Material(shader);
                if (mr != null)
                {
                    mr.sharedMaterial = mat;
                    mr.sharedMaterial.color = visualColor;
                }
            }

            // Trail for visibility
            var tr = GetComponent<TrailRenderer>();
            if (tr == null)
            {
                tr = gameObject.AddComponent<TrailRenderer>();
                tr.time = 0.2f; tr.startWidth = 0.08f; tr.endWidth = 0f;
                var shader = Shader.Find("Sprites/Default");
                var mat = new Material(shader);
                tr.sharedMaterial = mat;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(visualColor, 0f), new GradientColorKey(new Color(visualColor.r, visualColor.g, visualColor.b, 0.4f), 1f) },
                          new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
                tr.colorGradient = g;
            }
            // Impact VFX helper - 제거됨 (VFX 스팸 방지)
            // var impact = GetComponent<Project.FX.ProjectileImpactVFX>();
            // if (impact == null)
            // {
            //     impact = gameObject.AddComponent<Project.FX.ProjectileImpactVFX>();
            //     impact.Configure(visualColor, 0.25f, 0.1f, false);
            // }
        }

        private void Update()
        {
            _life += Time.deltaTime;
            if (_life >= lifeTime) { Destroy(gameObject); return; }
            transform.position += transform.forward * (speed * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null) return;
            
            // 플레이어와 충돌 시
            if (other.CompareTag("Player")) 
            {
                // 자신의 투사체는 무시
                if (_owner != null && other.transform == _owner)
                {
                    return;
                }
                
                // 플레이어와 충돌 시 패링 시도 (적 투사체만)
                var parryController = other.GetComponent<ParryController>();
                var reflectable = GetComponent<ReflectableProjectile>();
                
                if (parryController != null && reflectable != null)
                {
                    if (parryController.TryReflectProjectile(reflectable))
                    {
                        // 패링 성공 - 투사체는 반사됨
                        return;
                    }
                }
                
                // 패링 실패 시 일반 피해 처리 (적 투사체만)
                if (other.TryGetComponent<IHealth>(out var h))
                {
                    h.ApplyDamage(damage, DamageType.Ranged, other.transform.position);
                }
                _penetrated++;
                if (_penetrated > maxPenetration)
                {
                    Destroy(gameObject);
                }
                return;
            }
            
            // 적과 충돌 시
            if (other.CompareTag("Enemy") || other.CompareTag("Boss"))
            {
                // 자신의 투사체는 무시
                if (_owner != null && other.transform == _owner)
                {
                    return;
                }
                
                if (other.TryGetComponent<IHealth>(out var health))
                {
                    health.ApplyDamage(damage, DamageType.Ranged, other.transform.position);
                    _penetrated++;
                    if (_penetrated > maxPenetration)
                    {
                        Destroy(gameObject);
                    }
                }
            }
        }

        public void SetDamage(float value)
        {
            damage = Mathf.Max(0f, value);
        }

        public void SetSpeed(float value)
        {
            speed = Mathf.Max(0.1f, value);
        }

        public void SetMaxPenetration(int value)
        {
            maxPenetration = Mathf.Max(0, value);
        }

        public void SetLifeTime(float value)
        {
            lifeTime = Mathf.Max(0.1f, value * Project.Progression.GlobalStats.EffectDurationMul);
        }

        public void SetOwner(Transform owner)
        {
            _owner = owner;
        }

        public void SetSize(float sizeMultiplier)
        {
            sizeMultiplier = Mathf.Max(0.5f, sizeMultiplier);
            
            // 시각적 크기 조정
            var visual = transform.GetChild(0);
            if (visual != null)
            {
                visual.localScale = Vector3.one * 0.18f * sizeMultiplier;
            }
            
            // 콜라이더 크기 조정
            var col = GetComponent<SphereCollider>();
            if (col != null)
            {
                col.radius = Mathf.Max(0.1f, col.radius * sizeMultiplier);
            }
            
            // 트레일 크기 조정
            var tr = GetComponent<TrailRenderer>();
            if (tr != null)
            {
                tr.startWidth = 0.08f * sizeMultiplier;
            }
        }
    }
}


