using UnityEngine;
using Project.Core;

namespace Project.FX
{
    public sealed class RadialPulseVFX : MonoBehaviour, IPoolable
    {
        [Header("Pulse Settings")]
        [SerializeField] private float duration = 0.5f;
        [SerializeField] private float maxRadius = 3f;
        [SerializeField] private Color pulseColor = Color.white;
        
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
            transform.localScale = _originalScale;
            
            if (_material != null)
            {
                _material.color = pulseColor;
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
            
            // 펄스 애니메이션
            float progress = 1f - (_timer / duration);
            float scale = Mathf.Lerp(1f, maxRadius, progress);
            transform.localScale = _originalScale * scale;
            
            if (_material != null)
            {
                Color color = pulseColor;
                color.a = Mathf.Lerp(1f, 0f, progress);
                _material.color = color;
            }
        }

        public static void Spawn(Vector3 position, Color color, float duration = 0.5f, float maxRadius = 3f)
        {
            var poolManager = PoolManager.Instance;
            if (poolManager == null)
            {
                Debug.LogWarning("PoolManager not found - creating VFX without pooling");
                CreateVFXWithoutPool(position, color, duration, maxRadius);
                return;
            }

            var vfx = poolManager.Spawn("RadialPulseVFX", position, Quaternion.identity);
            if (vfx != null && vfx.TryGetComponent<RadialPulseVFX>(out var pulse))
            {
                pulse.pulseColor = color;
                pulse.duration = duration;
                pulse.maxRadius = maxRadius;
            }
        }

        private static void CreateVFXWithoutPool(Vector3 position, Color color, float duration, float maxRadius)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.position = position;
            go.transform.localScale = Vector3.one;
            
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.color = color;
            }
            
            var vfx = go.AddComponent<RadialPulseVFX>();
            vfx.pulseColor = color;
            vfx.duration = duration;
            vfx.maxRadius = maxRadius;
            
            Destroy(go, duration);
        }
    }
}


