using Project.Combat;
using UnityEngine;

namespace Project.FX
{
    public sealed class ParryFeedbackBinder : MonoBehaviour
    {
        [SerializeField] private ParryController parry;
        [SerializeField] private TimeSlowTrigger timeSlow;
        [SerializeField] private CameraShake cameraShake;

        private void Awake()
        {
            if (parry == null) parry = UnityEngine.Object.FindFirstObjectByType<ParryController>();
            if (timeSlow == null) timeSlow = UnityEngine.Object.FindFirstObjectByType<TimeSlowTrigger>();
            if (cameraShake == null) cameraShake = UnityEngine.Object.FindFirstObjectByType<CameraShake>();

            if (parry != null)
            {
                parry.OnParryResult += OnParryResult;
            }
        }

        private void OnDestroy()
        {
            if (parry != null) parry.OnParryResult -= OnParryResult;
        }

        private void OnParryResult(ParryResult result)
        {
            if (result == ParryResult.Success)
            {
                timeSlow?.Trigger();
                cameraShake?.Shake(0.3f, 30f, 0.12f);
            }
        }
    }
}


