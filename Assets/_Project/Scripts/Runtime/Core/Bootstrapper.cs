using UnityEngine;

namespace Project.Core
{
    public sealed class Bootstrapper : MonoBehaviour
    {
        [SerializeField] private bool loadGameSceneAdditively = false;
        [SerializeField] private string gameSceneName = "Game_Arena";

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            Infrastructure.ServiceLocator.InitializeIfNeeded();
            Infrastructure.ServiceLocator.LocateOrCreate<PoolManager>();
            LocateOrCreateTickBus();

            if (loadGameSceneAdditively && !string.IsNullOrEmpty(gameSceneName))
            {
                UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(gameSceneName, UnityEngine.SceneManagement.LoadSceneMode.Additive);
            }
        }

        private void LocateOrCreateTickBus()
        {
            if (UnityEngine.Object.FindFirstObjectByType<TickBus>() == null)
            {
                var go = new GameObject("TickBus");
                DontDestroyOnLoad(go);
                go.AddComponent<TickBus>();
            }
        }
    }
}



