using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Poseable bake volume for a Combat Grid. Transform position is the
    /// ground-layer origin at the volume plan center. Local +Y is up from that origin.
    /// </summary>
    public sealed class GridVolume : MonoBehaviour
    {
        public const float DefaultLength = 22f;
        public const float DefaultWidth = 24f;
        public const float DefaultHeight = 4f;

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

        [Header("Bake")]
        [SerializeField] private LayerMask groundLayers;
        [SerializeField]
        [Tooltip("Colliders on these layers occupy Cell spaces as Obstacles. Decorative meshes without colliders are ignored.")]
        private LayerMask obstacleLayers;
        [SerializeField] private BakedGrid bakedGrid;

        public float Length => this.length;
        public float Width => this.width;
        public float Height => this.height;
        public LayerMask GroundLayers => this.groundLayers;
        public LayerMask ObstacleLayers => this.obstacleLayers;
        public BakedGrid BakedGrid => this.bakedGrid;
        public Vector3 Origin => this.transform.position;
        public float Yaw => this.transform.eulerAngles.y;

        public void SetSize(float volumeLength, float volumeWidth, float volumeHeight)
        {
            this.length = Mathf.Max(0.1f, volumeLength);
            this.width = Mathf.Max(0.1f, volumeWidth);
            this.height = Mathf.Max(0.1f, volumeHeight);
        }

        public void SetGroundLayers(LayerMask layers)
        {
            this.groundLayers = layers;
        }

        public void SetObstacleLayers(LayerMask layers)
        {
            this.obstacleLayers = layers;
        }

        public void SetBakedGrid(BakedGrid grid)
        {
            this.bakedGrid = grid;
        }

        public bool ContainsLocalPoint(Vector3 localPoint)
        {
            float halfWidth = this.width * 0.5f;
            float halfLength = this.length * 0.5f;
            return localPoint.x >= -halfWidth && localPoint.x <= halfWidth
                && localPoint.z >= -halfLength && localPoint.z <= halfLength
                && localPoint.y >= 0f && localPoint.y <= this.height;
        }

        public bool ContainsCellBounds(Vector3 localCellCenter)
        {
            float half = GridWorld.CellBoundSize * 0.5f;
            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = 0; y <= 1; y++)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        var corner = new Vector3(
                            localCellCenter.x + x * half,
                            localCellCenter.y + y * GridWorld.LayerHeight,
                            localCellCenter.z + z * half);
                        if (!this.ContainsLocalPoint(corner))
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        public bool IntersectsCellBounds(Vector3 localCellCenter)
        {
            float half = GridWorld.CellBoundSize * 0.5f;
            float halfWidth = this.width * 0.5f;
            float halfLength = this.length * 0.5f;
            float cellMinX = localCellCenter.x - half;
            float cellMaxX = localCellCenter.x + half;
            float cellMinZ = localCellCenter.z - half;
            float cellMaxZ = localCellCenter.z + half;
            float cellMinY = localCellCenter.y;
            float cellMaxY = localCellCenter.y + GridWorld.LayerHeight;
            return cellMaxX >= -halfWidth && cellMinX <= halfWidth
                && cellMaxZ >= -halfLength && cellMinZ <= halfLength
                && cellMaxY >= 0f && cellMinY <= this.height;
        }

        private void OnDrawGizmos()
        {
            Matrix4x4 previous = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(this.transform.position, Quaternion.Euler(0f, this.Yaw, 0f), Vector3.one);
            Gizmos.color = new Color(0.35f, 0.75f, 0.95f, 0.9f);
            Vector3 center = new Vector3(0f, this.height * 0.5f, 0f);
            Gizmos.DrawWireCube(center, new Vector3(this.width, this.height, this.length));
            Gizmos.color = new Color(0.95f, 0.82f, 0.35f, 0.95f);
            Gizmos.DrawSphere(Vector3.zero, 0.12f);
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
