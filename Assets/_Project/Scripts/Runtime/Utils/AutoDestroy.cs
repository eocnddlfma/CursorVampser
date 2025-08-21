using UnityEngine;

namespace Project.Utils
{
    public class AutoDestroy : MonoBehaviour
    {
        [SerializeField] public float destroyDelay = 1f;
        
        private void Start()
        {
            Destroy(gameObject, destroyDelay);
        }
    }
}
