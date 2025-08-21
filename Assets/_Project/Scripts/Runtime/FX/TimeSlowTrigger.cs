using UnityEngine;

namespace Project.FX
{
    public sealed class TimeSlowTrigger : MonoBehaviour
    {
        [SerializeField] private float scale = 0.2f;
        [SerializeField] private float duration = 0.1f;
        private float _timer;

        public void Trigger()
        {
            Time.timeScale = scale;
            _timer = duration;
        }

        private void Update()
        {
            if (_timer > 0f)
            {
                _timer -= Time.unscaledDeltaTime;
                if (_timer <= 0f) Time.timeScale = 1f;
            }
        }
    }
}


