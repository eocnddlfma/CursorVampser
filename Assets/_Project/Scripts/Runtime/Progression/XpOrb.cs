using UnityEngine;
using Project.Core;

namespace Project.Progression
{
    public sealed class XpOrb : MonoBehaviour, IPoolable
    {
        [SerializeField] private int amount = 1;
        [SerializeField] private float pickRadius = 2.5f;
        [SerializeField] private float speed = 6f;

        private Transform _player;
        private Vector3 _originalPosition;
        private bool _isInitialized;

        private void Awake()
        {
            _originalPosition = transform.position;
            _player = GameObject.FindGameObjectWithTag("Player")?.transform;
            
            // Ensure trigger collider to avoid physics push
            var col = GetComponent<Collider>();
            if (col == null)
            {
                col = gameObject.AddComponent<SphereCollider>();
            }
            col.isTrigger = true;
            if (col is SphereCollider sc && sc.radius < 0.2f) sc.radius = 0.2f;
            
            // Disable rigidbody physics influence if any
            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.detectCollisions = false;
                rb.useGravity = false;
            }
            
            _isInitialized = true;
        }

        public void OnPooled()
        {
            // 풀에 들어갈 때 초기화
            transform.position = _originalPosition;
        }

        public void OnSpawned()
        {
            // 풀에서 나올 때 초기화
            _player = GameObject.FindGameObjectWithTag("Player")?.transform;
        }

        public void OnDespawned()
        {
            // 풀에 반환될 때 초기화
            transform.position = _originalPosition;
        }

        private void Update()
        {
            if (!_isInitialized || _player == null) return;
            
            // 업그레이드에 따른 실제 픽업 범위 적용
            float effectiveRadius = Mathf.Max(pickRadius, Project.Progression.GlobalStats.PickupRange);
            float d = Vector3.Distance(transform.position, _player.position);
            
            if (d < effectiveRadius)
            {
                transform.position = Vector3.MoveTowards(transform.position, _player.position, speed * Time.deltaTime);
                if (d < 0.5f)
                {
                    // 시간 기반 경험치 배율 적용
                    int finalAmount = Mathf.RoundToInt(amount * GlobalStats.TimeBasedXpMul);
                    LevelUpSystem.AddXp(finalAmount);
                    
                    // 풀에 반환
                    PoolManager.Instance?.Despawn(gameObject);
                }
            }
        }

        public void SetAmount(int amt)
        {
            amount = Mathf.Max(0, amt);
        }
    }
}


