using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Presentation.Cameras;
using Tactics.Runtime.Presentation.Combat;
using Tactics.Runtime.Presentation.Shell;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tactics.Editor.Combat
{
    public static class CreateCombatPrefabs
    {
        private const string PresentationCombatFolder = "Assets/Runtime/Presentation/Combat";
        private const string ContentCombatFolder = "Assets/Runtime/Content/Combat";
        private const string ContentCameraFolder = "Assets/Runtime/Content/Camera";
        private const string HudFolder = "Assets/Runtime/Content/Hud";

        public static void Run()
        {
            EnsureFolder("Assets/Runtime/Content");
            EnsureFolder(PresentationCombatFolder);
            EnsureFolder(ContentCombatFolder);
            EnsureFolder(ContentCameraFolder);
            EnsureFolder(HudFolder);

            var tileMaterial = MakeMaterial(PresentationCombatFolder + "/Cell.mat", ColorUtil.Hex("6E6A62"));
            var rockMaterial = MakeMaterial(PresentationCombatFolder + "/Rock.mat", ColorUtil.Hex("3F3A34"));
            var unitLitMaterial = MakeMaterial(PresentationCombatFolder + "/CharacterLit.mat", Color.white);
            var unitBaseMaterial = MakeMaterial(PresentationCombatFolder + "/CharacterBase.mat", ColorUtil.Hex("3A3631"));

            var tile = CreateCellPrefab(tileMaterial);
            var rock = CreateRockPrefab(rockMaterial);
            var character = CreateCharacterPrefab(unitLitMaterial, unitBaseMaterial);
            var floating = CreateFloatingTextPrefab();
            var cameraRig = CreateCameraRigPrefab();
            WireScene(tile, rock, character, floating, cameraRig);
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

        private static GameObject CreateCellPrefab(Material material)
        {
            var go = new GameObject("Cell");
            go.AddComponent<MeshFilter>().sharedMesh = BuildSquareMesh();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return SavePrefab(go, ContentCombatFolder + "/Cell.prefab");
        }

        private static GameObject CreateRockPrefab(Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Rock";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = material;
            return SavePrefab(go, ContentCombatFolder + "/Rock.prefab");
        }

        private static GameObject CreateCharacterPrefab(Material litMaterial, Material baseMaterial)
        {
            var root = new GameObject("Character");
            var view = root.AddComponent<CharacterView>();
            var ring = Part(root.transform, PrimitiveType.Cylinder, "Ring", new Vector3(0, 0.02f, 0), new Vector3(0.9f, 0.02f, 0.9f), litMaterial, false);
            Part(root.transform, PrimitiveType.Cylinder, "Base", new Vector3(0, 0.06f, 0), new Vector3(0.7f, 0.04f, 0.7f), baseMaterial, false);
            var body = Part(root.transform, PrimitiveType.Capsule, "Body", new Vector3(0, 0.55f, 0), new Vector3(0.5f, 0.45f, 0.5f), litMaterial, true);
            var head = Part(root.transform, PrimitiveType.Sphere, "Head", new Vector3(0, 1.15f, 0), Vector3.one * 0.38f, litMaterial, false);

            var so = new SerializedObject(view);
            so.FindProperty("ringRenderer").objectReferenceValue = ring;
            so.FindProperty("bodyRenderer").objectReferenceValue = body;
            so.FindProperty("headRenderer").objectReferenceValue = head;
            so.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(root, ContentCombatFolder + "/Character.prefab");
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
            return SavePrefab(go, ContentCombatFolder + "/FloatingText.prefab");
        }

        private static GameObject CreateCameraRigPrefab()
        {
            var go = new GameObject("CameraRig");
            go.AddComponent<TacticsCamera>();
            return SavePrefab(go, ContentCameraFolder + "/CameraRig.prefab");
        }

        private static Renderer Part(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material material, bool keepCollider)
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
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static Material MakeMaterial(string path, Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new System.InvalidOperationException("Universal Render Pipeline/Lit shader is missing.");
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject SavePrefab(GameObject source, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(source, path);
            Object.DestroyImmediate(source);
            return prefab;
        }

        private static void WireScene(GameObject tile, GameObject rock, GameObject character, GameObject floating, GameObject cameraRig)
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
            encounterSo.FindProperty("characterPrefab").objectReferenceValue = character;
            encounterSo.FindProperty("cellPrefab").objectReferenceValue = tile;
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

        private static Mesh BuildSquareMesh()
        {
            const float half = 0.96f;
            const float halfH = 0.125f;
            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();

            void AddFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int start = verts.Count;
                verts.Add(a);
                verts.Add(b);
                verts.Add(c);
                verts.Add(d);
                tris.Add(start);
                tris.Add(start + 1);
                tris.Add(start + 2);
                tris.Add(start);
                tris.Add(start + 2);
                tris.Add(start + 3);
            }

            AddFace(
                new Vector3(-half, halfH, -half),
                new Vector3(-half, halfH, half),
                new Vector3(half, halfH, half),
                new Vector3(half, halfH, -half));
            AddFace(
                new Vector3(-half, -halfH, half),
                new Vector3(-half, -halfH, -half),
                new Vector3(half, -halfH, -half),
                new Vector3(half, -halfH, half));
            AddFace(
                new Vector3(-half, -halfH, -half),
                new Vector3(-half, halfH, -half),
                new Vector3(half, halfH, -half),
                new Vector3(half, -halfH, -half));
            AddFace(
                new Vector3(half, -halfH, -half),
                new Vector3(half, halfH, -half),
                new Vector3(half, halfH, half),
                new Vector3(half, -halfH, half));
            AddFace(
                new Vector3(half, -halfH, half),
                new Vector3(half, halfH, half),
                new Vector3(-half, halfH, half),
                new Vector3(-half, -halfH, half));
            AddFace(
                new Vector3(-half, -halfH, half),
                new Vector3(-half, halfH, half),
                new Vector3(-half, halfH, -half),
                new Vector3(-half, -halfH, -half));

            var mesh = new Mesh { name = "CellMesh" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, PresentationCombatFolder + "/HexTileMesh.asset");
            return AssetDatabase.LoadAssetAtPath<Mesh>(PresentationCombatFolder + "/HexTileMesh.asset");
        }
    }
}
