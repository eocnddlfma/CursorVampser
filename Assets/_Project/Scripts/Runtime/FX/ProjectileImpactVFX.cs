using UnityEngine;

namespace Project.FX
{
    // Attach to projectile to spawn a quick impact VFX on first trigger
    [RequireComponent(typeof(Collider))]
    public sealed class ProjectileImpactVFX : MonoBehaviour
    {
        [SerializeField] private Color color = new Color(1f, 0.9f, 0.6f, 0.9f);
        [SerializeField] private float radius = 0.35f;
        [SerializeField] private float duration = 0.12f;
        [SerializeField] private bool destroyOnImpact = false;

        private bool _fired;

        public void Configure(Color c, float r, float d, bool destroy)
        {
            color = c; radius = r; duration = d; destroyOnImpact = destroy;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_fired) return;
            // Ignore player to avoid self VFX spam
            if (other != null && other.CompareTag("Player")) return;
            _fired = true;
            RadialPulseVFX.Spawn(transform.position, color, duration, radius);
            if (destroyOnImpact)
            {
                Destroy(gameObject);
            }
        }
    }
}



