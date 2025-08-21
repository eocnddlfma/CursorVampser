using UnityEngine;

namespace Project.Utils
{
    public static class VFXCleanupUtility
    {
        /// <summary>
        /// 씬의 모든 DamageIndicator를 정리합니다.
        /// </summary>
        public static void CleanupAllDamageIndicators()
        {
            var damageIndicators = GameObject.FindGameObjectsWithTag("DamageIndicator");
            foreach (var indicator in damageIndicators)
            {
                if (indicator != null)
                {
                    Object.DestroyImmediate(indicator);
                }
            }
            
            // 태그가 없는 경우 이름으로 찾기
            var allObjects = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            foreach (var obj in allObjects)
            {
                if (obj != null && obj.name.Contains("DamageIndicator"))
                {
                    Object.DestroyImmediate(obj);
                }
            }
        }
        
        /// <summary>
        /// 씬의 모든 VFX 오브젝트를 정리합니다.
        /// </summary>
        public static void CleanupAllVFX()
        {
            var allObjects = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            foreach (var obj in allObjects)
            {
                if (obj != null && (obj.name.Contains("VFX") || 
                                   obj.name.Contains("Effect") || 
                                   obj.name.Contains("Particle") ||
                                   obj.name.Contains("Indicator")))
                {
                    Object.DestroyImmediate(obj);
                }
            }
        }
    }
}
