using UnityEngine;
using TacticsDungeonCrawler.Domain.Run;

namespace TacticsDungeonCrawler.Presentation.Run
{
    /// <summary>
    /// Boots the Run / Path / Rest / Shop MVP shell in Play Mode without scene wiring.
    /// Attach to any GameObject, or it auto-creates via RuntimeInitializeOnLoadMethod.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class RunFlowBootstrap : MonoBehaviour
    {
        static bool _spawned;

        RunSession _session;
        RunFlowPresenter _presenter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (_spawned) return;
            if (FindFirstObjectByType<RunFlowBootstrap>() != null)
            {
                _spawned = true;
                return;
            }

            var go = new GameObject("RunFlowBootstrap");
            DontDestroyOnLoad(go);
            go.AddComponent<RunFlowBootstrap>();
            _spawned = true;
        }

        void Awake()
        {
            _session = new RunSession(new StubEncounterLauncher());
            _presenter = new RunFlowPresenter(_session);
        }

        void OnGUI()
        {
            _presenter?.Draw();
        }
    }
}
