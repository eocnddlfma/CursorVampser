using UnityEngine;

namespace Project.Utils
{
    public static class ProjectileFactory
    {
        public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return null;
            return Object.Instantiate(prefab, position, rotation);
        }
    }
}


