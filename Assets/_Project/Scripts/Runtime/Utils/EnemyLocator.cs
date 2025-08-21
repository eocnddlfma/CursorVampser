using UnityEngine;

namespace Project.Utils
{
    public static class EnemyLocator
    {
        public static Transform FindNearestEnemy()
        {
            // 간단 구현: Enemy 태그 탐색(최적화 전)
            var enemies = GameObject.FindGameObjectsWithTag("Enemy");
            Transform best = null; float bestDist = float.MaxValue;
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return null;
            var p = player.transform.position;
            for (int i = 0; i < enemies.Length; i++)
            {
                var e = enemies[i]; if (e == null) continue;
                float d = Vector3.SqrMagnitude(e.transform.position - p);
                if (d < bestDist) { bestDist = d; best = e.transform; }
            }
            return best;
        }
    }
}


