using Tactics.Runtime.Presentation.Input;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Cameras
{
    public class TacticsCamera : MonoBehaviour
    {
        [SerializeField] private Camera cam;
        [SerializeField] private float rotateSpeed = 110f;
        [SerializeField] private float zoomSpeed = 1.2f;
        [SerializeField] private float panSpeed = 7f;
        [SerializeField] private float minZoom = 3.5f;
        [SerializeField] private float maxZoom = 9.5f;
        [SerializeField] private float panLimit = 5f;
        private TacticsInput input;
        private Vector3 center;
        private System.Func<bool> isPointerOverUI;
        private float yaw;
        private float zoomTarget;

        public Camera Cam => this.cam;

        public Vector3 LookCenter => this.center;

        public float MinZoom => this.minZoom;

        public float MaxZoom => this.maxZoom;

        public float PanLimit => this.panLimit;

        public float ZoomTarget => this.zoomTarget;

        public void Configure(Camera camera, TacticsInput tacticsInput, Vector3 lookCenter, float min, float max, float pan, System.Func<bool> pointerOverUI)
        {
            this.cam = camera;
            this.input = tacticsInput;
            this.center = lookCenter;
            this.minZoom = min;
            this.maxZoom = max;
            this.panLimit = pan;
            this.isPointerOverUI = pointerOverUI;
            this.zoomTarget = this.cam != null ? this.cam.orthographicSize : this.maxZoom;
            this.yaw = this.transform.eulerAngles.y;
        }

        public Vector3 ClampLookPosition(Vector3 desired)
        {
            desired.x = Mathf.Clamp(desired.x, this.center.x - this.panLimit, this.center.x + this.panLimit);
            desired.z = Mathf.Clamp(desired.z, this.center.z - this.panLimit, this.center.z + this.panLimit);
            desired.y = 0f;
            return desired;
        }

        public void LookAtClamped(Vector3 desired)
        {
            this.transform.position = this.ClampLookPosition(desired);
        }

        public void SetOrthographicSize(float size)
        {
            this.zoomTarget = Mathf.Clamp(size, this.minZoom, this.maxZoom);
            if (this.cam != null)
            {
                this.cam.orthographicSize = this.zoomTarget;
            }
        }

        public void SetYaw(float yawDegrees)
        {
            this.yaw = yawDegrees;
            this.transform.rotation = Quaternion.Euler(0f, this.yaw, 0f);
        }

        private void Start()
        {
            if (this.cam != null)
            {
                this.zoomTarget = this.cam.orthographicSize;
            }

            this.yaw = this.transform.eulerAngles.y;
        }

        private void Update()
        {
            if (this.input == null || this.cam == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            this.yaw += this.input.Rotate * this.rotateSpeed * dt;
            this.transform.rotation = Quaternion.Euler(0f, this.yaw, 0f);

            float scroll = this.input.ZoomDelta;
            if (scroll != 0f && (this.isPointerOverUI == null || !this.isPointerOverUI()))
            {
                float step = Mathf.Clamp(scroll * this.zoomSpeed, -0.25f, 0.25f);
                this.zoomTarget = Mathf.Clamp(this.zoomTarget * (1f - step), this.minZoom, this.maxZoom);
            }

            this.cam.orthographicSize = Mathf.Lerp(this.cam.orthographicSize, this.zoomTarget, Mathf.Min(1f, dt * 14f));

            Vector2 pan = this.input.Pan;
            if (pan.sqrMagnitude > 0.01f)
            {
                float r = this.yaw * Mathf.Deg2Rad;
                var fwd = new Vector3(Mathf.Sin(r), 0f, Mathf.Cos(r));
                var right = new Vector3(Mathf.Cos(r), 0f, -Mathf.Sin(r));
                var p = this.transform.position + (fwd * pan.y + right * pan.x) * this.panSpeed * dt;
                this.transform.position = this.ClampLookPosition(p);
            }
        }
    }
}
