using Tactics.Input;
using UnityEngine;

namespace Tactics.Presentation
{
    public class TacticsCamera : MonoBehaviour
    {
        public Camera cam;
        [System.NonSerialized] public TacticsInput input;
        public float rotateSpeed = 110f, zoomSpeed = 1.2f, panSpeed = 7f, minZoom = 3.5f, maxZoom = 9.5f, panLimit = 5f;
        public Vector3 center;
        public System.Func<bool> isPointerOverUI;
        float yaw, zoomTarget;

        void Start()
        {
            zoomTarget = cam.orthographicSize;
            yaw = transform.eulerAngles.y;
        }

        void Update()
        {
            if (input == null || cam == null) return;
            float dt = Time.deltaTime;
            yaw += input.Rotate * rotateSpeed * dt;
            transform.rotation = Quaternion.Euler(0, yaw, 0);

            float scroll = input.ZoomDelta;
            if (scroll != 0 && (isPointerOverUI == null || !isPointerOverUI()))
            {
                float step = Mathf.Clamp(scroll * zoomSpeed, -0.25f, 0.25f);
                zoomTarget = Mathf.Clamp(zoomTarget * (1 - step), minZoom, maxZoom);
            }
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, zoomTarget, Mathf.Min(1, dt * 14));

            Vector2 pan = input.Pan;
            if (pan.sqrMagnitude > 0.01f)
            {
                float r = yaw * Mathf.Deg2Rad;
                var fwd = new Vector3(Mathf.Sin(r), 0, Mathf.Cos(r));
                var right = new Vector3(Mathf.Cos(r), 0, -Mathf.Sin(r));
                var p = transform.position + (fwd * pan.y + right * pan.x) * panSpeed * dt;
                p.x = Mathf.Clamp(p.x, center.x - panLimit, center.x + panLimit);
                p.z = Mathf.Clamp(p.z, center.z - panLimit, center.z + panLimit);
                p.y = 0;
                transform.position = p;
            }
        }
    }
}
