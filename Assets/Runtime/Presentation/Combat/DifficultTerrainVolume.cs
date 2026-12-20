using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Poseable volume that marks standable Cells as Difficult Terrain during a Grid bake.
    /// Transform position is the volume plan center on the ground layer.
    /// </summary>
    public sealed class DifficultTerrainVolume : MonoBehaviour
    {
        public const float DefaultLength = 6f;
        public const float DefaultWidth = 6f;
        public const float DefaultHeight = 2f;

        [Header("Volume")]
        [SerializeField]
        [Min(0.1f)]
        private float length = DefaultLength;
        [SerializeField]
        [Min(0.1f)]
        private float width = DefaultWidth;
        [SerializeField]
        [Min(0.1f)]
        private float height = DefaultHeight;

        public float Length => this.length;
        public float Width => this.width;
        public float Height => this.height;
        public Vector3 Origin => this.transform.position;
        public float Yaw => this.transform.eulerAngles.y;

        public void SetSize(float volumeLength, float volumeWidth, float volumeHeight)
        {
            this.length = Mathf.Max(0.1f, volumeLength);
            this.width = Mathf.Max(0.1f, volumeWidth);
            this.height = Mathf.Max(0.1f, volumeHeight);
        }

        public bool ContainsWorldPoint(Vector3 worldPoint)
        {
            Vector3 local = Quaternion.Euler(0f, -this.Yaw, 0f) * (worldPoint - this.Origin);
            float halfWidth = this.width * 0.5f;
            float halfLength = this.length * 0.5f;
            return local.x >= -halfWidth && local.x <= halfWidth
                && local.z >= -halfLength && local.z <= halfLength
                && local.y >= 0f && local.y <= this.height;
        }

        private void OnDrawGizmos()
        {
            Matrix4x4 previous = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(this.transform.position, Quaternion.Euler(0f, this.Yaw, 0f), Vector3.one);
            Gizmos.color = new Color(0.72f, 0.52f, 0.22f, 0.95f);
            Vector3 center = new Vector3(0f, this.height * 0.5f, 0f);
            Gizmos.DrawWireCube(center, new Vector3(this.width, this.height, this.length));
            Gizmos.matrix = previous;
        }

        private void OnValidate()
        {
            this.length = Mathf.Max(0.1f, this.length);
            this.width = Mathf.Max(0.1f, this.width);
            this.height = Mathf.Max(0.1f, this.height);
        }
    }
}
