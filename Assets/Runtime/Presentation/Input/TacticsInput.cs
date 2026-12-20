using UnityEngine;
using UnityEngine.InputSystem;

namespace Tactics.Runtime.Presentation.Input
{
    public sealed class TacticsInput
    {
        private readonly InputActionAsset asset;
        private readonly InputActionMap combat;
        private readonly InputActionMap camera;
        private readonly InputAction point;
        private readonly InputAction click;
        private readonly InputAction cancel;
        private readonly InputAction endTurn;
        private readonly InputAction nextPartyMember;
        private readonly InputAction pan;
        private readonly InputAction rotate;
        private readonly InputAction zoom;
        private readonly InputAction[] abilities = new InputAction[6];

        public TacticsInput(InputActionAsset source)
        {
            if (source == null)
            {
                throw new System.ArgumentNullException(nameof(source), "TacticsInput requires an InputActionAsset.");
            }

            this.asset = Object.Instantiate(source);
            this.combat = this.asset.FindActionMap("Combat", true);
            this.camera = this.asset.FindActionMap("Camera", true);
            this.point = this.combat.FindAction("Point", true);
            this.click = this.combat.FindAction("Click", true);
            this.cancel = this.combat.FindAction("Cancel", true);
            this.endTurn = this.combat.FindAction("EndTurn", true);
            this.nextPartyMember = this.combat.FindAction("NextPartyMember", true);
            for (int i = 0; i < 6; i++)
            {
                this.abilities[i] = this.combat.FindAction("Ability" + (i + 1), true);
            }

            this.pan = this.camera.FindAction("Pan", true);
            this.rotate = this.camera.FindAction("Rotate", true);
            this.zoom = this.camera.FindAction("Zoom", true);
        }

        public void Enable()
        {
            this.combat.Enable();
            this.camera.Enable();
        }

        public void Disable()
        {
            this.combat.Disable();
            this.camera.Disable();
        }

        public Vector2 Pointer => this.point.ReadValue<Vector2>();
        public bool WasClickPressed => this.click.WasPressedThisFrame();
        public bool WasCancelPressed => this.cancel.WasPressedThisFrame();
        public bool WasEndTurnPressed => this.endTurn.WasPressedThisFrame();
        public bool WasNextPartyMemberPressed => this.nextPartyMember.WasPressedThisFrame();
        public Vector2 Pan => this.pan.ReadValue<Vector2>();
        public float Rotate => this.rotate.ReadValue<float>();

        public float ZoomDelta
        {
            get
            {
                float raw = this.zoom.ReadValue<float>();
                return Mathf.Abs(raw) > 10f ? raw / 120f : raw;
            }
        }

        public bool WasAbilityPressed(int index)
        {
            return index >= 0 && index < this.abilities.Length && this.abilities[index].WasPressedThisFrame();
        }

    }
}
