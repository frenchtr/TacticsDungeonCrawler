using UnityEngine;
using UnityEngine.InputSystem;

namespace Tactics.Input
{
    public sealed class TacticsInput
    {
        readonly InputActionAsset asset;
        readonly InputActionMap combat;
        readonly InputActionMap camera;
        readonly InputAction point, click, cancel, endTurn, nextHero, pan, rotate, zoom;
        readonly InputAction[] abilities = new InputAction[6];

        public TacticsInput(InputActionAsset source)
        {
            asset = source != null ? Object.Instantiate(source) : BuildDefault();
            combat = asset.FindActionMap("Combat", true);
            camera = asset.FindActionMap("Camera", true);
            point = combat.FindAction("Point", true);
            click = combat.FindAction("Click", true);
            cancel = combat.FindAction("Cancel", true);
            endTurn = combat.FindAction("EndTurn", true);
            nextHero = combat.FindAction("NextHero", true);
            for (int i = 0; i < 6; i++) abilities[i] = combat.FindAction("Ability" + (i + 1), true);
            pan = camera.FindAction("Pan", true);
            rotate = camera.FindAction("Rotate", true);
            zoom = camera.FindAction("Zoom", true);
        }

        public void Enable()
        {
            combat.Enable();
            camera.Enable();
        }

        public void Disable()
        {
            combat.Disable();
            camera.Disable();
        }

        public Vector2 Pointer => point.ReadValue<Vector2>();
        public bool ClickPressed => click.WasPressedThisFrame();
        public bool CancelPressed => cancel.WasPressedThisFrame();
        public bool EndTurnPressed => endTurn.WasPressedThisFrame();
        public bool NextHeroPressed => nextHero.WasPressedThisFrame();
        public Vector2 Pan => pan.ReadValue<Vector2>();
        public float Rotate => rotate.ReadValue<float>();

        public float ZoomDelta
        {
            get
            {
                float raw = zoom.ReadValue<float>();
                return Mathf.Abs(raw) > 10f ? raw / 120f : raw;
            }
        }

        public bool AbilityPressed(int index) =>
            index >= 0 && index < abilities.Length && abilities[index].WasPressedThisFrame();

        static InputActionAsset BuildDefault()
        {
            var created = ScriptableObject.CreateInstance<InputActionAsset>();
            var combatMap = created.AddActionMap("Combat");
            combatMap.AddAction("Point", InputActionType.Value, "<Pointer>/position");
            combatMap.AddAction("Click", InputActionType.Button, "<Mouse>/leftButton");
            var cancelAction = combatMap.AddAction("Cancel", InputActionType.Button);
            cancelAction.AddBinding("<Mouse>/rightButton");
            cancelAction.AddBinding("<Keyboard>/escape");
            for (int i = 1; i <= 6; i++)
                combatMap.AddAction("Ability" + i, InputActionType.Button, "<Keyboard>/" + i);
            combatMap.AddAction("EndTurn", InputActionType.Button, "<Keyboard>/space");
            combatMap.AddAction("NextHero", InputActionType.Button, "<Keyboard>/tab");

            var cameraMap = created.AddActionMap("Camera");
            var panAction = cameraMap.AddAction("Pan", InputActionType.Value);
            panAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/s").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/a").With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/d").With("Right", "<Keyboard>/rightArrow");
            var rotateAction = cameraMap.AddAction("Rotate", InputActionType.Value);
            rotateAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/e")
                .With("Positive", "<Keyboard>/q");
            cameraMap.AddAction("Zoom", InputActionType.Value, "<Mouse>/scroll/y");
            return created;
        }
    }
}
