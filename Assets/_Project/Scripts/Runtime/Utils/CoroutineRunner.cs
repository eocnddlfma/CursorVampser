using System.Collections;
using UnityEngine;

namespace Project.Utils
{
    public sealed class CoroutineRunner : MonoBehaviour
    {
        private static CoroutineRunner s_instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (s_instance != null) return;
            var go = new GameObject("~CoroutineRunner");
            Object.DontDestroyOnLoad(go);
            
            // AudioListener가 있다면 제거 (중복 방지)
            var audioListener = go.GetComponent<AudioListener>();
            if (audioListener != null)
            {
                Object.DestroyImmediate(audioListener);
            }
            
            s_instance = go.AddComponent<CoroutineRunner>();
        }

        public static void Run(IEnumerator routine)
        {
            if (s_instance == null)
            {
                Init();
            }
            s_instance.StartCoroutine(routine);
        }
    }
}


