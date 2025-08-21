using System.Collections.Generic;
using Project.Combat;
using UnityEngine;

namespace Project.Items.CompositeRunners
{
    public sealed class ClockLaserRunner : MonoBehaviour
    {
        [SerializeField] private Transform owner;
        [SerializeField] private float radius = 3.0f;
        [SerializeField] private float damagePerSecond = 60f;
        [SerializeField] private float rotationSpeedDeg = 180f;
        [SerializeField] private int segments = 6; // 레이저 분할 개수
        [SerializeField] private float segmentHitRadius = 0.25f;

        private float _angle;
        private readonly List<Transform> _slots = new List<Transform>(16);
        private readonly List<GameObject> _laserVisuals = new List<GameObject>(16);
        private readonly List<GameObject> _glowEffects = new List<GameObject>(16);

        public void Configure(Transform owner, float radius, float dps, float rotSpeedDeg, int segments, float hitRadius)
        {
            this.owner = owner;
            this.radius = radius;
            this.damagePerSecond = dps;
            this.rotationSpeedDeg = rotSpeedDeg;
            this.segments = Mathf.Max(1, segments);
            this.segmentHitRadius = Mathf.Max(0.05f, hitRadius);
            RebuildSlots();
            CreateLaserVisuals();
        }

        private void OnEnable()
        {
            if (owner == null)
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) owner = player.transform;
            }
            RebuildSlots();
            CreateLaserVisuals();
        }

        private void OnDisable()
        {
            ClearLaserVisuals();
        }

        private void RebuildSlots()
        {
            foreach (var t in _slots) if (t != null) Destroy(t.gameObject);
            _slots.Clear();
            for (int i = 0; i < segments; i++)
            {
                var slot = new GameObject("ClockLaserSlot").transform;
                _slots.Add(slot);
            }
        }

        private void CreateLaserVisuals()
        {
            ClearLaserVisuals();
            
            for (int i = 0; i < segments; i++)
            {
                // 레이저 코어
                var laserCore = new GameObject($"LaserCore_{i}");
                var coreSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(coreSphere.GetComponent<Collider>());
                coreSphere.transform.SetParent(laserCore.transform, false);
                coreSphere.transform.localScale = Vector3.one * 0.15f;
                
                var coreMr = coreSphere.GetComponent<MeshRenderer>();
                var coreMat = CreateUltraSafeMaterial();
                coreMat.color = new Color(0.2f, 0.8f, 1f, 0.9f); // 시안 색상
                coreMr.material = coreMat;
                
                _laserVisuals.Add(laserCore);
                
                // 글로우 효과
                var glow = new GameObject($"LaserGlow_{i}");
                var glowSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(glowSphere.GetComponent<Collider>());
                glowSphere.transform.SetParent(glow.transform, false);
                glowSphere.transform.localScale = Vector3.one * 0.3f;
                
                var glowMr = glowSphere.GetComponent<MeshRenderer>();
                var glowMat = CreateUltraSafeMaterial();
                glowMat.color = new Color(0.2f, 0.8f, 1f, 0.4f); // 반투명 글로우
                glowMr.material = glowMat;
                
                _glowEffects.Add(glow);
            }
        }

        private void ClearLaserVisuals()
        {
            foreach (var visual in _laserVisuals)
            {
                if (visual != null) Destroy(visual);
            }
            _laserVisuals.Clear();
            
            foreach (var glow in _glowEffects)
            {
                if (glow != null) Destroy(glow);
            }
            _glowEffects.Clear();
        }

        private void Update()
        {
            if (owner == null) return;
            _angle += rotationSpeedDeg * Time.deltaTime;
            PositionSlots();
            UpdateVisuals();
            DoDamage();
        }

        private void PositionSlots()
        {
            Vector3 center = owner.position;
            for (int i = 0; i < _slots.Count; i++)
            {
                float ang = _angle + (360f / _slots.Count) * i;
                Vector3 offset = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), 0f, Mathf.Sin(ang * Mathf.Deg2Rad)) * radius;
                _slots[i].position = center + offset;
            }
        }

        private void UpdateVisuals()
        {
            for (int i = 0; i < _slots.Count && i < _laserVisuals.Count; i++)
            {
                if (_laserVisuals[i] != null)
                {
                    _laserVisuals[i].transform.position = _slots[i].position + Vector3.up * 0.1f;
                    
                    // 레이저 코어 회전
                    _laserVisuals[i].transform.Rotate(0f, 180f * Time.deltaTime, 0f);
                    
                    // 펄스 효과
                    var core = _laserVisuals[i].transform.GetChild(0);
                    if (core != null)
                    {
                        float pulse = 1f + Mathf.Sin(Time.time * 8f + i) * 0.2f;
                        core.localScale = Vector3.one * 0.15f * pulse;
                    }
                }
                
                if (_glowEffects[i] != null)
                {
                    _glowEffects[i].transform.position = _slots[i].position + Vector3.up * 0.1f;
                    
                    // 글로우 펄스
                    var glowCore = _glowEffects[i].transform.GetChild(0);
                    if (glowCore != null)
                    {
                        float glowPulse = 1f + Mathf.Sin(Time.time * 6f + i * 0.5f) * 0.3f;
                        glowCore.localScale = Vector3.one * 0.3f * glowPulse;
                    }
                }
            }
        }

        private void DoDamage()
        {
            float dmgThisFrame = damagePerSecond * Time.deltaTime;
            for (int i = 0; i < _slots.Count; i++)
            {
                var pos = _slots[i].position;
                var cols = Physics.OverlapSphere(pos, segmentHitRadius);
                for (int c = 0; c < cols.Length; c++)
                {
                    var col = cols[c];
                    if (col == null) continue;
                    if (col.CompareTag("Player")) continue;
                    if (col.TryGetComponent<IHealth>(out var h))
                    {
                        h.ApplyDamage(dmgThisFrame, DamageType.Ranged, col.transform.position);
                        // 히트 VFX
                        CreateHitVFX(pos);
                    }
                }
            }
        }

        private void CreateHitVFX(Vector3 position)
        {
            // 간단한 히트 스파크
            var hitSpark = new GameObject("LaserHitSpark");
            hitSpark.transform.position = position;
            
            var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(spark.GetComponent<Collider>());
            spark.transform.SetParent(hitSpark.transform, false);
            spark.transform.localScale = Vector3.one * 0.05f;
            
            var sparkMr = spark.GetComponent<MeshRenderer>();
            var sparkMat = CreateUltraSafeMaterial();
            sparkMat.color = new Color(1f, 0.8f, 0.2f, 1f); // 골드 색상
            sparkMr.material = sparkMat;
            
            StartCoroutine(HitSparkAnimation(hitSpark));
        }

        private System.Collections.IEnumerator HitSparkAnimation(GameObject hitSpark)
        {
            float duration = 0.3f;
            float elapsed = 0f;
            var spark = hitSpark.transform.GetChild(0);
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                // 확장 및 페이드아웃
                float scale = Mathf.Lerp(0.05f, 0.2f, t);
                spark.localScale = Vector3.one * scale;
                
                var mr = spark.GetComponent<MeshRenderer>();
                if (mr != null && mr.material != null)
                {
                    var color = mr.material.color;
                    color.a = Mathf.Lerp(1f, 0f, t);
                    mr.material.color = color;
                }
                
                yield return null;
            }
            
            Destroy(hitSpark);
        }

        private Material CreateUltraSafeMaterial()
        {
            Material mat = null;
            
            // 6단계 폴백 시스템
            string[] shaderNames = {
                "Universal Render Pipeline/Lit",
                "Standard",
                "Sprites/Default",
                "Unlit/Color",
                "Hidden/InternalErrorShader",
                "Standard"
            };
            
            foreach (string shaderName in shaderNames)
            {
                try
                {
                    Shader shader = Shader.Find(shaderName);
                    if (shader != null)
                    {
                        mat = new Material(shader);
                        break;
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"Failed to create material with shader {shaderName}: {e.Message}");
                    continue;
                }
            }
            
            if (mat == null)
            {
                Debug.LogError("Failed to create any material - using fallback");
                mat = new Material(Shader.Find("Standard"));
            }
            
            return mat;
        }
    }
}



