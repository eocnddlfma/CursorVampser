using Project.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace Project.UI
{
    public sealed class HUD : MonoBehaviour
    {
        [SerializeField] private HealthComponent playerHealth;
        [SerializeField] private Slider hpBar;

        private void Awake()
        {
            if (playerHealth == null)
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) playerHealth = player.GetComponent<HealthComponent>();
            }
        }

        private void Update()
        {
            if (playerHealth == null || hpBar == null) return;
            hpBar.maxValue = playerHealth.Max;
            hpBar.value = playerHealth.Current;
        }
    }
}


