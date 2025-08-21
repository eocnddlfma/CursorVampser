using UnityEngine;
using Project.Core;

namespace Project.FX
{
    public sealed class CounterReadyVFX : MonoBehaviour
    {
        [Header("Counter Ready Settings")]
        [SerializeField] private float pulseSpeed = 3f;
        [SerializeField] private float pulseIntensity = 0.5f;
        [SerializeField] private Color baseColor = new Color(1f, 1f, 0f, 0.8f);
        [SerializeField] private Color pulseColor = new Color(1f, 0.5f, 0f, 1f);
        [SerializeField] private float rotationSpeed = 90f;
        
        private Renderer _renderer;
        private Material _material;
        private Vector3 _originalScale;
        private float _pulseTimer;
        
        private void Start()
        {
            _renderer = GetComponent<Renderer>();
            if (_renderer != null)
            {
                _material = _renderer.material;
                _material.color = baseColor;
            }
            
            _originalScale = transform.localScale;
            _pulseTimer = 0f;
        }
        
        private void Update()
        {
            _pulseTimer += Time.deltaTime * pulseSpeed;
            
            // 펄스 효과
            float pulse = Mathf.Sin(_pulseTimer) * pulseIntensity + 1f;
            transform.localScale = _originalScale * pulse;
            
            // 색상 펄스
            if (_material != null)
            {
                float colorPulse = Mathf.Sin(_pulseTimer * 2f) * 0.5f + 0.5f;
                _material.color = Color.Lerp(baseColor, pulseColor, colorPulse);
            }
            
            // 회전 효과
            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);
        }
        
        public void StopEffect()
        {
            // VFX 제거
            if (PoolManager.Instance != null)
            {
                PoolManager.Instance.Despawn(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
