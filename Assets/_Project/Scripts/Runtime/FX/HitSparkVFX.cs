using UnityEngine;
using Project.Core;

namespace Project.FX
{
    public sealed class HitSparkVFX : MonoBehaviour, IPoolable
    {
        [Header("VFX Settings")]
        [SerializeField] private float duration = 0.3f;
        [SerializeField] private float scaleMultiplier = 1f;
        [SerializeField] private Color sparkColor = Color.white;
        
        private float _timer;
        private Vector3 _originalScale;
        private Material _material;
        private bool _isInitialized;

        private void Awake()
        {
            _originalScale = transform.localScale;
            var renderer = GetComponent<Renderer>();
            if (renderer != null)
            {
                _material = renderer.material;
            }
            _isInitialized = true;
        }

        public void OnSpawned()
        {
            _timer = duration;
            transform.localScale = _originalScale * scaleMultiplier;
            
            if (_material != null)
            {
                _material.color = sparkColor;
            }
        }

        public void OnPooled()
        {
            // 풀에 들어갈 때 초기화
            _timer = 0f;
            transform.localScale = _originalScale;
        }

        public void OnDespawned()
        {
            // 풀에 반환될 때 초기화
            _timer = 0f;
            transform.localScale = _originalScale;
        }

        private void Update()
        {
            if (!_isInitialized) return;
            
            _timer -= Time.deltaTime;
            
            if (_timer <= 0f)
            {
                // 풀에 반환
                PoolManager.Instance?.Despawn(gameObject);
                return;
            }
            
            // 애니메이션
            float progress = 1f - (_timer / duration);
            float scale = Mathf.Lerp(scaleMultiplier, 0f, progress);
            transform.localScale = _originalScale * scale;
            
            if (_material != null)
            {
                Color color = sparkColor;
                color.a = Mathf.Lerp(1f, 0f, progress);
                _material.color = color;
            }
        }

        public static void Spawn(Vector3 position, Color color, float duration = 0.3f, float scale = 1f)
        {
            var poolManager = PoolManager.Instance;
            if (poolManager == null)
            {
                Debug.LogWarning("PoolManager not found - creating VFX without pooling");
                CreateVFXWithoutPool(position, color, duration, scale);
                return;
            }

            var vfx = poolManager.Spawn("HitSparkVFX", position, Quaternion.identity);
            if (vfx != null && vfx.TryGetComponent<HitSparkVFX>(out var hitSpark))
            {
                hitSpark.sparkColor = color;
                hitSpark.duration = duration;
                hitSpark.scaleMultiplier = scale;
            }
        }

        private static void CreateVFXWithoutPool(Vector3 position, Color color, float duration, float scale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * scale;
            
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.color = color;
            }
            
            var vfx = go.AddComponent<HitSparkVFX>();
            vfx.sparkColor = color;
            vfx.duration = duration;
            vfx.scaleMultiplier = scale;
            
            Destroy(go, duration);
        }
    }
}


