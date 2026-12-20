using Tactics.Runtime.Infrastructure.Rendering;
using Tactics.Runtime.Presentation.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tactics.Editor.Combat
{
    /// <summary>
    /// Authors the SampleScene Encounter space, Grid volume, Ground layer, and bake.
    /// </summary>
    public static class SetupSampleCombatSpace
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const string FloorMaterialPath = "Assets/Runtime/Presentation/Combat/CombatGround.mat";
        private const string WallMaterialPath = "Assets/Runtime/Presentation/Combat/CombatWall.mat";
        private const string CellMaterialPath = "Assets/Runtime/Presentation/Combat/Cell.mat";
        private const string BakedGridPath = "Assets/Runtime/Presentation/Combat/SampleCombatGrid.asset";
        private const string GroundLayerName = "Ground";

        public static void Run()
        {
            int groundLayer = EnsureGroundLayer();
            EnsureTransparentCellMaterial();
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var encounter = Object.FindAnyObjectByType<CombatEncounter>();
            if (encounter == null)
            {
                throw new System.InvalidOperationException("SampleScene is missing CombatEncounter.");
            }

            GameObject spaceObject = GameObject.Find("CombatSpace");
            if (spaceObject == null)
            {
                spaceObject = new GameObject("CombatSpace");
            }

            EncounterSpace space = spaceObject.GetComponent<EncounterSpace>();
            if (space == null)
            {
                space = spaceObject.AddComponent<EncounterSpace>();
            }

            Material floorMaterial = MakeMaterial(FloorMaterialPath, new Color(0.28f, 0.26f, 0.23f));
            Material wallMaterial = MakeMaterial(WallMaterialPath, new Color(0.18f, 0.16f, 0.14f));
            EnsureFloor(spaceObject.transform, floorMaterial, groundLayer);
            EnsureWalls(spaceObject.transform, wallMaterial);

            GridVolume volume = Object.FindAnyObjectByType<GridVolume>();
            if (volume == null)
            {
                var volumeObject = new GameObject("GridVolume");
                volume = volumeObject.AddComponent<GridVolume>();
            }

            volume.transform.SetParent(spaceObject.transform, true);
            volume.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            volume.SetSize(GridVolume.DefaultLength, GridVolume.DefaultWidth, GridVolume.DefaultHeight);
            volume.SetGroundLayers(1 << groundLayer);

            BakedGrid bakedGrid = AssetDatabase.LoadAssetAtPath<BakedGrid>(BakedGridPath);
            if (bakedGrid == null)
            {
                bakedGrid = ScriptableObject.CreateInstance<BakedGrid>();
                AssetDatabase.CreateAsset(bakedGrid, BakedGridPath);
            }

            volume.SetBakedGrid(bakedGrid);
            space.SetVolume(volume);
            space.SetBakedGrid(bakedGrid);
            bakedGrid = GridBaker.Bake(volume);
            if (!bakedGrid.HasCells)
            {
                throw new System.InvalidOperationException("SampleScene bake produced no standable ground Cells.");
            }

            space.SetBakedGrid(bakedGrid);
            EditorUtility.SetDirty(space);

            var encounterSo = new SerializedObject(encounter);
            encounterSo.FindProperty("encounterSpace").objectReferenceValue = space;
            encounterSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"SampleScene Combat space is ready with {bakedGrid.CopyCells().Length} baked Cells.");
        }

        private static int EnsureGroundLayer()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = 0; i < layers.arraySize; i++)
            {
                if (layers.GetArrayElementAtIndex(i).stringValue == GroundLayerName)
                {
                    return i;
                }
            }

            for (int i = 6; i < layers.arraySize; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(layer.stringValue))
                {
                    layer.stringValue = GroundLayerName;
                    tagManager.ApplyModifiedPropertiesWithoutUndo();
                    return i;
                }
            }

            throw new System.InvalidOperationException("No free Unity layer is available for Ground.");
        }

        private static void EnsureTransparentCellMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(CellMaterialPath);
            if (material == null)
            {
                throw new System.InvalidOperationException("Cell overlay material is missing.");
            }

            UrpMaterials.MakeTransparent(material);
            Color color = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.color;
            color.a = 0.38f;
            UrpMaterials.Tint(material, color);
            EditorUtility.SetDirty(material);
        }

        private static void EnsureFloor(Transform parent, Material material, int groundLayer)
        {
            Transform existing = parent.Find("Ground");
            GameObject floor = existing != null ? existing.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Ground";
            floor.layer = groundLayer;
            floor.transform.SetParent(parent, false);
            floor.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            floor.transform.localRotation = Quaternion.identity;
            floor.transform.localScale = new Vector3(GridVolume.DefaultWidth, 0.1f, GridVolume.DefaultLength);
            floor.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void EnsureWalls(Transform parent, Material material)
        {
            float halfWidth = GridVolume.DefaultWidth * 0.5f;
            float halfLength = GridVolume.DefaultLength * 0.5f;
            EnsureWall(parent, "WallNorth", new Vector3(0f, 1f, halfLength + 0.15f), new Vector3(GridVolume.DefaultWidth + 0.3f, 2f, 0.3f), material);
            EnsureWall(parent, "WallSouth", new Vector3(0f, 1f, -halfLength - 0.15f), new Vector3(GridVolume.DefaultWidth + 0.3f, 2f, 0.3f), material);
            EnsureWall(parent, "WallEast", new Vector3(halfWidth + 0.15f, 1f, 0f), new Vector3(0.3f, 2f, GridVolume.DefaultLength), material);
            EnsureWall(parent, "WallWest", new Vector3(-halfWidth - 0.15f, 1f, 0f), new Vector3(0.3f, 2f, GridVolume.DefaultLength), material);
        }

        private static void EnsureWall(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            Transform existing = parent.Find(name);
            GameObject wall = existing != null ? existing.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.layer = 0;
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = position;
            wall.transform.localRotation = Quaternion.identity;
            wall.transform.localScale = scale;
            wall.GetComponent<Renderer>().sharedMaterial = material;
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

            UrpMaterials.Tint(material, color);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
