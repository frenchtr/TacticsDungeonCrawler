using TacticsDungeonCrawler.Domain.Encounter;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TacticsDungeonCrawler.Presentation.Encounter
{
    /// <summary>
    /// Sandbox entry: builds Domain Encounter, greybox Board/Units, HUD, orthographic camera.
    /// Open Assets/Scenes/EncounterSandbox and press Play.
    /// </summary>
    public sealed class EncounterSandboxBootstrap : MonoBehaviour
    {
        [SerializeField] float cellSize = 1.1f;
        [SerializeField] bool autoStart = true;

        Domain.Encounter.Encounter _encounter;

        void Start()
        {
            if (!autoStart)
                return;
            Boot();
        }

        [ContextMenu("Boot Encounter Sandbox")]
        public void Boot()
        {
            EnsureCamera();
            EnsureEventSystem();

            _encounter = EncounterFactory.CreateSandbox();

            var boardRoot = new GameObject("Board");
            var boardView = boardRoot.AddComponent<BoardView>();
            boardView.Build(_encounter.Board, cellSize);
            var boardInput = boardRoot.AddComponent<BoardInput>();
            boardInput.Bind(boardView);

            var unitsRoot = new GameObject("Units");
            var canvas = BuildCanvas();
            var hud = canvas.gameObject.AddComponent<EncounterHudView>();
            hud.Build(canvas.transform);

            var initiative = canvas.gameObject.AddComponent<InitiativeBarView>();
            initiative.Build(canvas.transform);

            var presenterGo = new GameObject("EncounterPresenter");
            var presenter = presenterGo.AddComponent<EncounterPresenter>();
            presenter.Initialize(_encounter, boardView, hud, initiative);

            foreach (var unit in _encounter.Units)
            {
                var go = new GameObject(unit.DisplayName);
                go.transform.SetParent(unitsRoot.transform, false);
                var view = go.AddComponent<UnitView>();
                view.Bind(unit, boardView);
                presenter.RegisterUnitView(view);
            }

            _encounter.Start();
            hud.AppendLog("Sandbox: 3 Heroes vs 3 Enemies on 8×8 Board. Orbs: Bloodprice (Crush), Widen (Arc Surge).");
        }

        static void EnsureCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                cam = go.AddComponent<Camera>();
                go.tag = "MainCamera";
                go.AddComponent<AudioListener>();
            }

            cam.orthographic = true;
            cam.orthographicSize = 6.2f;
            cam.transform.position = new Vector3(0f, 14f, 0f);
            cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cam.backgroundColor = new Color(0.12f, 0.13f, 0.14f);
            cam.clearFlags = CameraClearFlags.SolidColor;

            if (FindFirstObjectByType<Light>() == null)
            {
                var lightGo = new GameObject("Directional Light");
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.1f;
                lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }
        }

        static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null)
                return;

            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            // Prefer Input System UI module when package is present.
            var moduleType = System.Type.GetType(
                "UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (moduleType != null)
                es.AddComponent(moduleType);
            else
                es.AddComponent<StandaloneInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        static Canvas BuildCanvas()
        {
            var go = new GameObject("EncounterCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            return canvas;
        }
    }
}
