using UnityEngine;

namespace Project.Scenes
{
    // 에디터 없이 런타임에서 최소 오브젝트를 배치하는 헬퍼(임시)
    public sealed class SceneSetupHelper : MonoBehaviour
    {
        [SerializeField] private GameObject playerPrefab;
        [SerializeField] private GameObject enemyPrefab;
        [SerializeField] private int initialEnemies = 10;
        [SerializeField] private Project.Core.Spawner spawner;
        [SerializeField] private Project.Core.GameManager gameManager;

        private void Start()
        {
            if (playerPrefab != null && GameObject.FindGameObjectWithTag("Player") == null)
            {
                var p = Instantiate(playerPrefab, Vector3.zero, Quaternion.identity);
                p.tag = "Player";
            }
            if (enemyPrefab != null)
            {
                for (int i = 0; i < initialEnemies; i++)
                {
                    Vector3 pos = new Vector3(Random.Range(-15f, 15f), 0f, Random.Range(-15f, 15f));
                    var e = Instantiate(enemyPrefab, pos, Quaternion.identity);
                    e.tag = "Enemy";
                }
            }
        }
    }
}


