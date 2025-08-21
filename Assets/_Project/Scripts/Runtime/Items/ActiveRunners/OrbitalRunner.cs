using System.Collections.Generic;
using UnityEngine;
using Project.Combat;

namespace Project.Items.ActiveRunners
{
    public sealed class OrbitalRunner : MonoBehaviour
    {
        private Transform _owner;
        private float _radius;
        private float _damage;
        private float _speedDeg;
        private int _count;
        private float _hitRadius;
        private float _angle;
        private readonly List<Transform> _slots = new List<Transform>(8);
        private readonly List<Transform> _visuals = new List<Transform>(8);
        private readonly List<GameObject> _effects = new List<GameObject>(8);

        public void Configure(Transform owner, float radius, float damage, float speedDeg, int count, float hitRadius)
        {
            _owner = owner; 
            _radius = radius * Project.Progression.GlobalStats.AttackDistanceMul; 
            _damage = damage; 
            _speedDeg = speedDeg; 
            _count = count + Project.Progression.GlobalStats.ProjectileCountAdd; 
            if (_count < 1) _count = 1;
            _hitRadius = hitRadius * Project.Progression.GlobalStats.AttackRangeMul;
            Rebuild();
        }

        private void Rebuild()
        {
            foreach (var t in _slots) if (t != null) Destroy(t.gameObject);
            _slots.Clear();
            // cleanup visuals
            for (int i = 0; i < _visuals.Count; i++) if (_visuals[i] != null) Destroy(_visuals[i].gameObject);
            _visuals.Clear();
            // cleanup effects
            for (int i = 0; i < _effects.Count; i++) if (_effects[i] != null) Destroy(_effects[i]);
            _effects.Clear();
            
            for (int i = 0; i < _count; i++)
            {
                var slot = new GameObject("OrbitalSlot").transform; _slots.Add(slot);
                // visual
                var vis = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
                vis.name = "OrbitalBladeVisual";
                Destroy(vis.GetComponent<Collider>());
                vis.localScale = Vector3.one * Mathf.Max(0.15f, _hitRadius * 1.2f);
                var mr = vis.GetComponent<MeshRenderer>();
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                mr.sharedMaterial = new Material(shader) { color = new Color(1f, 0.75f, 0.2f, 1f) };
                var tr = vis.gameObject.AddComponent<TrailRenderer>();
                tr.time = 0.2f; tr.startWidth = 0.06f; tr.endWidth = 0f;
                var tmat = new Material(Shader.Find("Sprites/Default"));
                tr.sharedMaterial = tmat;
                _visuals.Add(vis);
                
                // 궤도 효과 추가
                CreateOrbitalEffect(slot, i);
            }
        }
        
        private void CreateOrbitalEffect(Transform slot, int index)
        {
            var effectGo = new GameObject($"OrbitalEffect_{index}");
            effectGo.transform.SetParent(slot, false);
            
            // 궤도 글로우
            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(glow.GetComponent<Collider>());
            glow.transform.SetParent(effectGo.transform, false);
            glow.transform.localScale = Vector3.one * (_radius * 0.1f);
            
            var glowMr = glow.GetComponent<MeshRenderer>();
            var glowMat = new Material(Shader.Find("Sprites/Default"));
            glowMat.color = new Color(1f, 0.8f, 0.4f, 0.4f); // 반투명 글로우
            glowMr.sharedMaterial = glowMat;
            
            // 궤도 궤적
            var orbitTrail = effectGo.AddComponent<TrailRenderer>();
            orbitTrail.time = 0.5f;
            orbitTrail.startWidth = 0.02f;
            orbitTrail.endWidth = 0f;
            orbitTrail.material = new Material(Shader.Find("Sprites/Default"));
            
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { 
                    new GradientColorKey(new Color(1f, 0.8f, 0.4f, 1f), 0f), 
                    new GradientColorKey(new Color(1f, 0.6f, 0.2f, 0.6f), 0.5f),
                    new GradientColorKey(new Color(1f, 0.4f, 0.1f, 0f), 1f) 
                },
                new[] { 
                    new GradientAlphaKey(1f, 0f), 
                    new GradientAlphaKey(0.6f, 0.5f),
                    new GradientAlphaKey(0f, 1f) 
                }
            );
            orbitTrail.colorGradient = gradient;
            
            _effects.Add(effectGo);
        }

        private void Update()
        {
            if (_owner == null) return;
            _angle += _speedDeg * Time.deltaTime;
            Vector3 center = _owner.position;
            for (int i = 0; i < _slots.Count; i++)
            {
                float ang = _angle + (360f / _slots.Count) * i;
                Vector3 pos = center + new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), 0f, Mathf.Sin(ang * Mathf.Deg2Rad)) * _radius;
                _slots[i].position = pos;
                if (i < _visuals.Count && _visuals[i] != null) _visuals[i].position = pos;
                
                // 블레이드 회전 효과
                if (i < _visuals.Count && _visuals[i] != null)
                {
                    _visuals[i].Rotate(0f, 360f * Time.deltaTime, 0f); // 자체 회전
                }
                
                // 실제 판정 범위도 AttackRangeMul 적용
                float actualHitRadius = _hitRadius * Project.Progression.GlobalStats.AttackRangeMul;
                var cols = Physics.OverlapSphere(pos, actualHitRadius);
                for (int c = 0; c < cols.Length; c++)
                {
                    var col = cols[c]; if (col == null) continue;
                    if (col.CompareTag("Player")) continue;
                    if (col.TryGetComponent<IHealth>(out var h)) 
                    {
                        h.ApplyDamage(_damage * Time.deltaTime * 5f, DamageType.Melee, col.transform.position);
                        
                        // 히트 효과
                        CreateHitEffect(pos, col.transform.position);
                    }
                }
            }
        }
        
        private void CreateHitEffect(Vector3 bladePos, Vector3 hitPos)
        {
            var hitEffect = new GameObject("OrbitalHitEffect");
            hitEffect.transform.position = hitPos;
            
            // 히트 스파크
            var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(spark.GetComponent<Collider>());
            spark.transform.SetParent(hitEffect.transform, false);
            spark.transform.localScale = Vector3.one * 0.3f;
            
            var sparkMr = spark.GetComponent<MeshRenderer>();
            var sparkMat = new Material(Shader.Find("Sprites/Default"));
            sparkMat.color = new Color(1f, 0.9f, 0.6f, 1f); // 밝은 노란색
            sparkMr.sharedMaterial = sparkMat;
            
            // 히트 궤적
            var hitTrail = hitEffect.AddComponent<TrailRenderer>();
            hitTrail.time = 0.2f;
            hitTrail.startWidth = 0.1f;
            hitTrail.endWidth = 0f;
            hitTrail.material = new Material(Shader.Find("Sprites/Default"));
            hitTrail.startColor = new Color(1f, 0.8f, 0.4f, 1f);
            hitTrail.endColor = new Color(1f, 0.6f, 0.2f, 0f);
            
            // 애니메이션
            StartCoroutine(HitEffectAnimation(hitEffect));
        }
        
        private System.Collections.IEnumerator HitEffectAnimation(GameObject hitEffect)
        {
            float duration = 0.2f;
            float elapsed = 0f;
            
            if (hitEffect.transform.childCount == 0) yield break;
            var spark = hitEffect.transform.GetChild(0);
            
            Vector3 startScale = Vector3.one * 0.3f;
            Vector3 endScale = Vector3.one * 0.8f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                // 크기 확장
                spark.localScale = Vector3.Lerp(startScale, endScale, t);
                
                // 투명도 감소
                var mr = spark.GetComponent<MeshRenderer>();
                if (mr != null && mr.sharedMaterial != null)
                {
                    var color = mr.sharedMaterial.color;
                    color.a = Mathf.Lerp(1f, 0f, t);
                    mr.sharedMaterial.color = color;
                }
                
                yield return null;
            }
            
            Destroy(hitEffect);
        }
    }
}



