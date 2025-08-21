using UnityEngine;

namespace Project.FX
{
    public sealed class CameraShake : MonoBehaviour
    {
        [SerializeField] private float amplitude = 0.2f;
        [SerializeField] private float frequency = 25f;
        [SerializeField] private float duration = 0.1f;

        private float _timer;
        private Vector3 _origin;

        public void Shake(float amp, float freq, float dur)
        {
            amplitude = amp; frequency = freq; duration = dur; _timer = dur; _origin = transform.localPosition;
        }

        private void Update()
        {
            if (_timer <= 0f) return;
            _timer -= Time.deltaTime;
            float t = _timer / duration;
            Vector3 off = new Vector3(Mathf.PerlinNoise(0f, Time.time * frequency) - 0.5f,
                                      Mathf.PerlinNoise(1f, Time.time * frequency) - 0.5f,
                                      0f) * (amplitude * t);
            transform.localPosition = _origin + off;
            if (_timer <= 0f) transform.localPosition = _origin;
        }
    }
}


