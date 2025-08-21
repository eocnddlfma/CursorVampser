using Project.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace Project.UI
{
    public sealed class ParryRingUI : MonoBehaviour
    {
        [SerializeField] private ParryController parry;
        [SerializeField] private Image ringImage;
        [SerializeField] private Color perfectColor = new Color(1f, 0.84f, 0f);
        [SerializeField] private Color guardColor = Color.cyan;
        [SerializeField] private Color cooldownColor = Color.gray;

        private void Awake()
        {
            if (parry == null) parry = UnityEngine.Object.FindFirstObjectByType<ParryController>();
        }

        public void OnPerfect() { if (ringImage) ringImage.color = perfectColor; }
        public void OnGuard()   { if (ringImage) ringImage.color = guardColor; }
        public void OnCooldown(){ if (ringImage) ringImage.color = cooldownColor; }
    }
}


