using Project.Progression;
using Project.Core;
using UnityEngine;

namespace Project.Enemies
{
    [RequireComponent(typeof(Combat.HealthComponent))]
    public sealed class EnemyDeathXpDrop : MonoBehaviour
    {
        [SerializeField] private GameObject xpOrbPrefab;
        [SerializeField] private int amount = 1;
        [Header("Scatter Settings")]
        [SerializeField] private float scatterRadius = 1.2f;
        [SerializeField] private float verticalOffset = 0.1f;
        [SerializeField] private int minOrbs = 1;
        [SerializeField] private int maxOrbs = 3;

        private Combat.HealthComponent _health;

        private void Awake()
        {
            _health = GetComponent<Combat.HealthComponent>();
            _health.OnDied += Drop;
        }

        private void OnDestroy()
        {
            if (_health != null) _health.OnDied -= Drop;
        }

        private void Drop()
        {
            // Decide how many orbs to spawn
            int orbCount = Mathf.Clamp(Random.Range(minOrbs, maxOrbs + 1), 1, Mathf.Max(1, amount));
            int remaining = Mathf.Max(1, amount);
            
            for (int i = 0; i < orbCount; i++)
            {
                GameObject go = SpawnXpOrb();
                if (go == null) continue;

                // Scatter position around death point
                Vector2 rnd = Random.insideUnitCircle * scatterRadius;
                Vector3 pos = transform.position + new Vector3(rnd.x, verticalOffset, rnd.y);
                go.transform.position = pos;

                // Distribute amount across orbs
                int give = Mathf.Max(1, remaining / (orbCount - i));
                remaining -= give;
                go.GetComponent<XpOrb>().SetAmount(give);
            }

            // Fallback despawn if EnemyAutoDespawn is not present
            if (GetComponent<EnemyAutoDespawn>() == null)
            {
                Destroy(gameObject, 0.25f);
            }
        }

        private GameObject SpawnXpOrb()
        {
            // 기존 프리팹이 설정되어 있으면 우선 사용
            if (xpOrbPrefab != null)
            {
                return Instantiate(xpOrbPrefab, transform.position, Quaternion.identity);
            }
            
            // 프리팹이 없으면 새로 생성 (풀링 시스템 사용하지 않음)
            var go = new GameObject("XpOrb");
            go.transform.position = transform.position;
            if (go.GetComponent<XpOrb>() == null) 
                go.AddComponent<XpOrb>();
            
            return go;
        }
    }
}


