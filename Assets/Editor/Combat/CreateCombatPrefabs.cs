using Tactics.Runtime.Infrastructure.Rendering;
using Tactics.Runtime.Presentation.Cameras;
using Tactics.Runtime.Presentation.Combat;
using Tactics.Runtime.Presentation.Hud;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tactics.Editor.Combat
{
    public static class CreateCombatPrefabs
    {
        private const string CombatFolder = "Assets/Runtime/Presentation/Combat";
        private const string CameraFolder = "Assets/Runtime/Presentation/Camera";
        private const string HudFolder = "Assets/Runtime/Presentation/CombatHud";

        public static void Run()
        {
            EnsureFolder(CombatFolder);
            EnsureFolder(CameraFolder);

            var tile = CreateHexTilePrefab();
            var rock = CreateRockPrefab();
            var unit = CreateUnitPrefab();
            var floating = CreateFloatingTextPrefab();
            var cameraRig = CreateCameraRigPrefab();
            WireScene(tile, rock, unit, floating, cameraRig);
            AssetDatabase.SaveAssets();
            Debug.Log("Created combat prefabs and wired SampleScene.");
        }

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                var parent = System.IO.Path.GetDirectoryName(path)?.Replace("\\", "/");
                var name = System.IO.Path.GetFileName(path);
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static GameObject CreateHexTilePrefab()
        {
            var go = new GameObject("HexTile");
            go.AddComponent<MeshFilter>().sharedMesh = BuildHexMesh();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = UrpMaterials.Make(new Color(0.431f, 0.416f, 0.384f, 1f));
            return SavePrefab(go, CombatFolder + "/HexTile.prefab");
        }

        private static GameObject CreateRockPrefab()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Rock";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = UrpMaterials.Make(new Color(0.247f, 0.227f, 0.204f, 1f));
            return SavePrefab(go, CombatFolder + "/Rock.prefab");
        }

        private static GameObject CreateUnitPrefab()
        {
            var root = new GameObject("Unit");
            var view = root.AddComponent<UnitView>();
            var ring = Part(root.transform, PrimitiveType.Cylinder, "Ring", new Vector3(0, 0.02f, 0), new Vector3(0.9f, 0.02f, 0.9f), Color.white, false);
            Part(root.transform, PrimitiveType.Cylinder, "Base", new Vector3(0, 0.06f, 0), new Vector3(0.7f, 0.04f, 0.7f), new Color(0.227f, 0.212f, 0.192f, 1f), false);
            var body = Part(root.transform, PrimitiveType.Capsule, "Body", new Vector3(0, 0.55f, 0), new Vector3(0.5f, 0.45f, 0.5f), Color.white, true);
            var head = Part(root.transform, PrimitiveType.Sphere, "Head", new Vector3(0, 1.15f, 0), Vector3.one * 0.38f, Color.white, false);

            var so = new SerializedObject(view);
            so.FindProperty("ringRenderer").objectReferenceValue = ring;
            so.FindProperty("bodyRenderer").objectReferenceValue = body;
            so.FindProperty("headRenderer").objectReferenceValue = head;
            so.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(root, CombatFolder + "/Unit.prefab");
        }

        private static GameObject CreateFloatingTextPrefab()
        {
            var go = new GameObject("FloatingText");
            var tm = go.AddComponent<TextMesh>();
            tm.fontSize = 64;
            tm.characterSize = 0.04f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            var floating = go.AddComponent<FloatingText>();
            var so = new SerializedObject(floating);
            so.FindProperty("textMesh").objectReferenceValue = tm;
            so.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(go, CombatFolder + "/FloatingText.prefab");
        }

        private static GameObject CreateCameraRigPrefab()
        {
            var go = new GameObject("CameraRig");
            go.AddComponent<TacticsCamera>();
            return SavePrefab(go, CameraFolder + "/CameraRig.prefab");
        }

        private static Renderer Part(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color color, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (!keepCollider)
            {
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }

            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = UrpMaterials.Make(color);
            return renderer;
        }

        private static GameObject SavePrefab(GameObject source, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(source, path);
            Object.DestroyImmediate(source);
            return prefab;
        }

        private static void WireScene(GameObject tile, GameObject rock, GameObject unit, GameObject floating, GameObject cameraRig)
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            var encounter = Object.FindAnyObjectByType<CombatEncounter>();
            var hud = Object.FindAnyObjectByType<CombatHud>();
            var camera = Object.FindAnyObjectByType<UnityEngine.Camera>();
            var sun = Object.FindAnyObjectByType<Light>();
            if (encounter == null || hud == null)
            {
                throw new System.InvalidOperationException("SampleScene is missing CombatEncounter or CombatHud.");
            }

            var encounterSo = new SerializedObject(encounter);
            encounterSo.FindProperty("hud").objectReferenceValue = hud;
            encounterSo.FindProperty("unitPrefab").objectReferenceValue = unit;
            encounterSo.FindProperty("tilePrefab").objectReferenceValue = tile;
            encounterSo.FindProperty("rockPrefab").objectReferenceValue = rock;
            encounterSo.FindProperty("cameraRigPrefab").objectReferenceValue = cameraRig;
            encounterSo.FindProperty("floatingTextPrefab").objectReferenceValue = floating;
            encounterSo.FindProperty("cam").objectReferenceValue = camera;
            encounterSo.FindProperty("sun").objectReferenceValue = sun;
            encounterSo.ApplyModifiedPropertiesWithoutUndo();

            var hudSo = new SerializedObject(hud);
            hudSo.FindProperty("art").objectReferenceValue = AssetDatabase.LoadAssetAtPath<HudArtCatalog>(HudFolder + "/HudArtCatalog.asset");
            hudSo.FindProperty("cam").objectReferenceValue = camera;
            hudSo.FindProperty("panelRenderer").objectReferenceValue = hud.GetComponent<PanelRenderer>();
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Mesh BuildHexMesh()
        {
            const float inset = 0.96f;
            float size = 1f * inset;
            const float halfH = 0.125f;
            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();

            Vector3 Corner(int i, float y)
            {
                float angle = Mathf.Deg2Rad * (60f * i - 30f);
                return new Vector3(size * Mathf.Cos(angle), y, size * Mathf.Sin(angle));
            }

            int topCenter = verts.Count;
            verts.Add(new Vector3(0f, halfH, 0f));
            int topStart = verts.Count;
            for (int i = 0; i < 6; i++)
            {
                verts.Add(Corner(i, halfH));
            }

            for (int i = 0; i < 6; i++)
            {
                tris.Add(topCenter);
                tris.Add(topStart + (i + 1) % 6);
                tris.Add(topStart + i);
            }

            int botCenter = verts.Count;
            verts.Add(new Vector3(0f, -halfH, 0f));
            int botStart = verts.Count;
            for (int i = 0; i < 6; i++)
            {
                verts.Add(Corner(i, -halfH));
            }

            for (int i = 0; i < 6; i++)
            {
                tris.Add(botCenter);
                tris.Add(botStart + i);
                tris.Add(botStart + (i + 1) % 6);
            }

            for (int i = 0; i < 6; i++)
            {
                int next = (i + 1) % 6;
                int v = verts.Count;
                verts.Add(Corner(i, halfH));
                verts.Add(Corner(next, halfH));
                verts.Add(Corner(next, -halfH));
                verts.Add(Corner(i, -halfH));
                tris.Add(v);
                tris.Add(v + 1);
                tris.Add(v + 2);
                tris.Add(v);
                tris.Add(v + 2);
                tris.Add(v + 3);
            }

            var mesh = new Mesh { name = "HexTile" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, CombatFolder + "/HexTileMesh.asset");
            return AssetDatabase.LoadAssetAtPath<Mesh>(CombatFolder + "/HexTileMesh.asset");
        }
    }
}
