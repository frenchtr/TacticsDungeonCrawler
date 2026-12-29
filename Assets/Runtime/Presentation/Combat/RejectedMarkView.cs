using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Infrastructure.Rendering;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Draws the rejected Cell border and camera-facing octagon. Does not replace Cell fill.
    /// </summary>
    public sealed class RejectedMarkView
    {
        public const string RootName = "RejectedMark";
        public const string BorderName = "RejectedCellBorder";
        public const string OctagonName = "RejectedCellOctagon";

        private readonly Transform parent;
        private readonly CombatFeedbackVisuals visuals;
        private GameObject root;
        private Transform octagon;
        private CellCoord markedCell = CellCoord.None;

        public RejectedMarkView(Transform parent, CombatFeedbackVisuals visuals)
        {
            this.parent = parent;
            this.visuals = visuals != null ? visuals : CombatFeedbackVisuals.CreateDefault();
        }

        public bool IsVisible => this.root != null && this.root.activeSelf;

        public CellCoord MarkedCell => this.markedCell;

        public int DrawnMarkCount => this.IsVisible ? 1 : 0;

        public void Refresh(CombatRejectedMark mark, Camera camera)
        {
            if (mark == null || mark.Kind != CombatRejectedMarkKind.Cell)
            {
                this.Hide();
                return;
            }

            this.EnsureRoot();
            if (this.markedCell != mark.Cell || this.root.transform.childCount == 0)
            {
                this.Rebuild(mark.Cell);
            }

            this.root.SetActive(true);
            this.FaceCamera(camera);
        }

        public void Hide()
        {
            this.markedCell = CellCoord.None;
            if (this.root != null)
            {
                this.root.SetActive(false);
            }
        }

        public void Destroy()
        {
            if (this.root != null)
            {
                Object.Destroy(this.root);
                this.root = null;
            }

            this.octagon = null;
            this.markedCell = CellCoord.None;
        }

        private void EnsureRoot()
        {
            if (this.root != null)
            {
                return;
            }

            this.root = new GameObject(RootName);
            if (this.parent != null)
            {
                this.root.transform.SetParent(this.parent, false);
            }
        }

        private void Rebuild(CellCoord cell)
        {
            this.ClearChildren();
            this.markedCell = cell;
            Vector3 center = GridWorld.ToWorld(cell, 0.02f);
            this.root.transform.position = center;
            this.BuildBorder();
            this.BuildOctagon();
        }

        private void BuildBorder()
        {
            var border = new GameObject(BorderName);
            border.transform.SetParent(this.root.transform, false);
            float half = Square.CellSize * 0.5f;
            this.BuildDashedSquare(border.transform, half - this.visuals.OuterBorderInset, 0.03f);
            this.BuildDashedSquare(border.transform, half - this.visuals.InnerBorderInset, 0.035f);
        }

        private void BuildDashedSquare(Transform parent, float halfExtent, float y)
        {
            this.BuildDashedEdge(parent, new Vector3(-halfExtent, y, -halfExtent), new Vector3(halfExtent, y, -halfExtent));
            this.BuildDashedEdge(parent, new Vector3(halfExtent, y, -halfExtent), new Vector3(halfExtent, y, halfExtent));
            this.BuildDashedEdge(parent, new Vector3(halfExtent, y, halfExtent), new Vector3(-halfExtent, y, halfExtent));
            this.BuildDashedEdge(parent, new Vector3(-halfExtent, y, halfExtent), new Vector3(-halfExtent, y, -halfExtent));
        }

        private void BuildDashedEdge(Transform parent, Vector3 start, Vector3 end)
        {
            Vector3 delta = end - start;
            float length = delta.magnitude;
            if (length <= 0.001f)
            {
                return;
            }

            Vector3 direction = delta / length;
            float dash = Mathf.Max(0.04f, this.visuals.DashLength);
            float gap = Mathf.Max(0.02f, this.visuals.DashGap);
            float cursor = 0f;
            int index = 0;
            while (cursor < length - 0.001f)
            {
                float segment = Mathf.Min(dash, length - cursor);
                Vector3 mid = start + direction * (cursor + segment * 0.5f);
                this.CreateBar(parent, "dash-" + index, mid, direction, segment, this.visuals.BorderThickness + 0.02f, this.visuals.BackingColor, true);
                this.CreateBar(parent, "dash-mark-" + index, mid + Vector3.up * 0.005f, direction, segment, this.visuals.BorderThickness, this.visuals.MarkColor, false);
                cursor += dash + gap;
                index++;
            }
        }

        private void BuildOctagon()
        {
            var octagonObject = new GameObject(OctagonName);
            octagonObject.transform.SetParent(this.root.transform, false);
            octagonObject.transform.localPosition = new Vector3(0f, 0.55f, -Square.CellSize * 0.5f + 0.18f);
            this.octagon = octagonObject.transform;

            this.CreateOctagonMesh(octagonObject.transform, "backing", 1.18f, this.visuals.BackingColor, true);
            this.CreateOctagonMesh(octagonObject.transform, "mark", 1f, this.visuals.MarkColor, false);

            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = "bar";
            bar.transform.SetParent(octagonObject.transform, false);
            bar.transform.localPosition = Vector3.zero;
            bar.transform.localScale = new Vector3(0.62f, this.visuals.OctagonBarThickness, 0.08f);
            Object.Destroy(bar.GetComponent<Collider>());
            this.Tint(bar.GetComponent<Renderer>(), this.visuals.BackingColor, true);
        }

        private void CreateOctagonMesh(Transform parent, string name, float scale, Color color, bool backing)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            MeshFilter filter = go.AddComponent<MeshFilter>();
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            filter.sharedMesh = BuildOctagonMesh();
            this.Tint(renderer, color, backing);
        }

        private static Mesh BuildOctagonMesh()
        {
            var mesh = new Mesh { name = "RejectedOctagon" };
            const int sides = 8;
            var vertices = new Vector3[sides + 1];
            var triangles = new int[sides * 3];
            vertices[0] = Vector3.zero;
            for (int i = 0; i < sides; i++)
            {
                float angle = (i + 0.5f) * Mathf.PI * 2f / sides;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle) * 0.5f, Mathf.Sin(angle) * 0.5f, 0f);
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i == sides - 1 ? 1 : i + 2;
            }

            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void CreateBar(Transform parent, string name, Vector3 position, Vector3 direction, float length, float thickness, Color color, bool backing)
        {
            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = name;
            bar.transform.SetParent(parent, false);
            bar.transform.position = this.root.transform.TransformPoint(position);
            bar.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            bar.transform.localScale = new Vector3(thickness, 0.02f, length);
            Object.Destroy(bar.GetComponent<Collider>());
            this.Tint(bar.GetComponent<Renderer>(), color, backing);
        }

        private void Tint(Renderer renderer, Color color, bool backing)
        {
            if (renderer == null)
            {
                return;
            }

            Material source = backing ? this.visuals.BackingMaterial : this.visuals.CellMaterial;
            if (source != null)
            {
                renderer.sharedMaterial = source;
                UrpMaterials.Tint(renderer, color);
                return;
            }

            renderer.sharedMaterial = UrpMaterials.Make(color);
        }

        private void FaceCamera(Camera camera)
        {
            if (this.octagon == null || camera == null)
            {
                return;
            }

            this.octagon.rotation = camera.transform.rotation;
            float worldSize = this.OctagonWorldSize(camera);
            this.octagon.localScale = new Vector3(worldSize, worldSize, worldSize);

            Vector3 cell = GridWorld.ToWorld(this.markedCell, 0.02f);
            Vector3 toCamera = camera.transform.position - cell;
            toCamera.y = 0f;
            if (toCamera.sqrMagnitude < 0.0001f)
            {
                toCamera = Vector3.back;
            }

            toCamera.Normalize();
            Vector3 front = cell + toCamera * (Square.CellSize * 0.5f - 0.18f) + Vector3.up * 0.55f;
            this.octagon.position = front;
        }

        private float OctagonWorldSize(Camera camera)
        {
            float pixels = Mathf.Max(8f, this.visuals.OctagonPixels);
            float screenHeight = Screen.height > 0 ? Screen.height : 1080f;
            if (camera.orthographic)
            {
                return pixels * (camera.orthographicSize * 2f) / screenHeight;
            }

            return 0.35f;
        }

        private void ClearChildren()
        {
            if (this.root == null)
            {
                return;
            }

            for (int i = this.root.transform.childCount - 1; i >= 0; i--)
            {
                Object.Destroy(this.root.transform.GetChild(i).gameObject);
            }

            this.octagon = null;
        }
    }
}
