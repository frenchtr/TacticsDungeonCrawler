using UnityEngine;

namespace TacticsDungeonCrawler.Presentation
{
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EnsureSession()
        {
            if (Object.FindAnyObjectByType<GameSession>() != null)
                return;
            var go = new GameObject("TDC_GameSession");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<GameSession>();
            Debug.Log("[TDC] GameSession bootstrapped. Press Enter to Start Run.");
        }
    }
}
