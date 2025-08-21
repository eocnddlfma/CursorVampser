using System.Collections;
using Project.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Project.Enemies
{
    [RequireComponent(typeof(HealthComponent))]
    public sealed class EnemyAutoDespawn : MonoBehaviour
    {
        [SerializeField] private float despawnDelay = 1.0f; // 0.25f -> 1.0f (EnemyDeathTracker가 먼저 실행되도록)
        [SerializeField] private bool disableCollidersOnDeath = true;
        [SerializeField] private bool hideRenderersOnDeath = false;

        private HealthComponent _health;

        private void Awake()
        {
            _health = GetComponent<HealthComponent>();
            _health.OnDied += OnDied;
        }

        private void OnDestroy()
        {
            if (_health != null) _health.OnDied -= OnDied;
        }

        private void OnDied()
        {
            // Stop movement/AI immediately
            var agent = GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.isStopped = true;
                agent.enabled = false;
            }

            if (disableCollidersOnDeath)
            {
                foreach (var col in GetComponentsInChildren<Collider>())
                {
                    col.enabled = false;
                }
            }

            if (hideRenderersOnDeath)
            {
                foreach (var r in GetComponentsInChildren<Renderer>())
                {
                    r.enabled = false;
                }
            }

            StartCoroutine(DespawnRoutine());
        }

        private IEnumerator DespawnRoutine()
        {
            if (despawnDelay > 0f)
                yield return new WaitForSeconds(despawnDelay);

            Destroy(gameObject);
        }
    }
}


