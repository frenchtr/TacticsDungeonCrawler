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

        public void Configure(Camera camera, TacticsInput tacticsInput, Vector3 lookCenter, float min, float max, float pan, System.Func<bool> pointerOverUI)
        {
            this.cam = camera;
            this.input = tacticsInput;
            this.center = lookCenter;
            this.minZoom = min;
            this.maxZoom = max;
            this.panLimit = pan;
            this.isPointerOverUI = pointerOverUI;
        }

        private void Start()
        {
            this.zoomTarget = this.cam.orthographicSize;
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
            this.transform.rotation = Quaternion.Euler(0, this.yaw, 0);

            float scroll = this.input.ZoomDelta;
            if (scroll != 0 && (this.isPointerOverUI == null || !this.isPointerOverUI()))
            {
                float step = Mathf.Clamp(scroll * this.zoomSpeed, -0.25f, 0.25f);
                this.zoomTarget = Mathf.Clamp(this.zoomTarget * (1 - step), this.minZoom, this.maxZoom);
            }

            this.cam.orthographicSize = Mathf.Lerp(this.cam.orthographicSize, this.zoomTarget, Mathf.Min(1, dt * 14));

            Vector2 pan = this.input.Pan;
            if (pan.sqrMagnitude > 0.01f)
            {
                float r = this.yaw * Mathf.Deg2Rad;
                var fwd = new Vector3(Mathf.Sin(r), 0, Mathf.Cos(r));
                var right = new Vector3(Mathf.Cos(r), 0, -Mathf.Sin(r));
                var p = this.transform.position + (fwd * pan.y + right * pan.x) * this.panSpeed * dt;
                p.x = Mathf.Clamp(p.x, this.center.x - this.panLimit, this.center.x + this.panLimit);
                p.z = Mathf.Clamp(p.z, this.center.z - this.panLimit, this.center.z + this.panLimit);
                p.y = 0;
                this.transform.position = p;
            }
        }
    }
}
