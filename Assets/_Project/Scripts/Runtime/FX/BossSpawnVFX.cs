using UnityEngine;
using Project.Core;

namespace Project.FX
{
    public sealed class BossSpawnVFX : MonoBehaviour
    {
        [Header("Spawn Settings")]
        [SerializeField] private float spawnDuration = 2f;
        [SerializeField] private float maxScale = 5f;
        [SerializeField] private Color spawnColor = new Color(1f, 0.2f, 0.2f, 0.8f);
        [SerializeField] private Color endColor = new Color(1f, 0.2f, 0.2f, 0f);
        
        private Renderer _renderer;
        private Material _material;
        private float _spawnTimer;
        private Vector3 _originalScale;
        
        private void Start()
        {
            _renderer = GetComponent<Renderer>();
            if (_renderer != null)
            {
                _material = _renderer.material;
                _material.color = spawnColor;
            }
            
            _originalScale = transform.localScale;
            transform.localScale = Vector3.zero;
            _spawnTimer = 0f;
            
            // 스폰 효과 시작
            StartCoroutine(SpawnEffect());
        }
        
        private System.Collections.IEnumerator SpawnEffect()
        {
            while (_spawnTimer < spawnDuration)
            {
                _spawnTimer += Time.deltaTime;
                float progress = _spawnTimer / spawnDuration;
                
                // 크기 애니메이션
                float scaleProgress = Mathf.Sin(progress * Mathf.PI * 0.5f);
                transform.localScale = Vector3.Lerp(Vector3.zero, _originalScale * maxScale, scaleProgress);
                
                // 색상 애니메이션
                if (_material != null)
                {
                    _material.color = Color.Lerp(spawnColor, endColor, progress);
                }
                
                yield return null;
            }
            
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
