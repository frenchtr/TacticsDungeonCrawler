using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Infrastructure.Rendering;
using Tactics.Runtime.Presentation.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tactics.Editor.Combat
{
    /// <summary>
    /// Authors the SampleScene Encounter space, Grid volume, Ground and Obstacle layers, Difficult Terrain, and bake.
    /// </summary>
    public static class SetupSampleCombatSpace
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const string FloorMaterialPath = "Assets/Runtime/Presentation/Combat/CombatGround.mat";
        private const string WallMaterialPath = "Assets/Runtime/Presentation/Combat/CombatWall.mat";
        private const string CellMaterialPath = "Assets/Runtime/Presentation/Combat/Cell.mat";
        private const string DifficultTerrainMaterialPath = "Assets/Runtime/Presentation/Combat/DifficultTerrain.mat";
        private const string BakedGridPath = "Assets/Runtime/Presentation/Combat/SampleCombatGrid.asset";
        private const string GroundLayerName = "Ground";
        private const string ObstacleLayerName = "Obstacle";

        public static void Run()
        {
            int groundLayer = EnsureLayer(GroundLayerName);
            int obstacleLayer = EnsureLayer(ObstacleLayerName);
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
            Material difficultTerrainMaterial = MakeMaterial(DifficultTerrainMaterialPath, new Color(0.42f, 0.32f, 0.16f));
            EnsureFloor(spaceObject.transform, floorMaterial, groundLayer);
            EnsureWalls(spaceObject.transform, wallMaterial, obstacleLayer);
            EnsureObstacles(spaceObject.transform, wallMaterial, obstacleLayer);
            EnsureDecorativePillar(spaceObject.transform, wallMaterial);
            EnsureDifficultTerrain(spaceObject.transform, difficultTerrainMaterial);
            EnsureStackedSurfaces(spaceObject.transform, floorMaterial, groundLayer);

            GridVolume volume = Object.FindAnyObjectByType<GridVolume>();
            if (volume == null)
            {
                var volumeObject = new GameObject("GridVolume");
                volume = volumeObject.AddComponent<GridVolume>();
            }

            volume.transform.SetParent(spaceObject.transform, true);
            volume.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            volume.SetSize(GridVolume.DefaultLength, GridVolume.DefaultWidth, 6f);
            volume.SetGroundLayers(1 << groundLayer);
            volume.SetObstacleLayers(1 << obstacleLayer);

            BakedGrid bakedGrid = AssetDatabase.LoadAssetAtPath<BakedGrid>(BakedGridPath);
            if (bakedGrid == null)
            {
                bakedGrid = ScriptableObject.CreateInstance<BakedGrid>();
                AssetDatabase.CreateAsset(bakedGrid, BakedGridPath);
            }

            volume.SetBakedGrid(bakedGrid);
            space.SetVolume(volume);
            space.SetBakedGrid(bakedGrid);
            space.ClearOverrides();
            bakedGrid = GridBaker.Bake(volume);
            if (!bakedGrid.HasCells)
            {
                throw new System.InvalidOperationException("SampleScene bake produced no standable Cells.");
            }

            if (bakedGrid.CopyDifficultTerrainCells().Length == 0)
            {
                throw new System.InvalidOperationException("SampleScene bake produced no Difficult Terrain Cells.");
            }

            if (bakedGrid.CopyObstacles().Length == 0)
            {
                throw new System.InvalidOperationException("SampleScene bake produced no Obstacle spaces.");
            }

            bool hasRaisedCell = false;
            foreach (CellCoord cell in bakedGrid.CopyCells())
            {
                if (cell.layer > 0)
                {
                    hasRaisedCell = true;
                    break;
                }
            }

            if (!hasRaisedCell)
            {
                throw new System.InvalidOperationException("SampleScene bake produced no stacked Cells on a higher layer.");
            }

            space.SetBakedGrid(bakedGrid);
            EditorUtility.SetDirty(space);

            var encounterSo = new SerializedObject(encounter);
            encounterSo.FindProperty("encounterSpace").objectReferenceValue = space;
            encounterSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"SampleScene Combat space is ready with {bakedGrid.CopyCells().Length} baked Cells and {bakedGrid.CopyObstacles().Length} Obstacle spaces.");
        }

        private static int EnsureLayer(string layerName)
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = 0; i < layers.arraySize; i++)
            {
                if (layers.GetArrayElementAtIndex(i).stringValue == layerName)
                {
                    return i;
                }
            }

            for (int i = 6; i < layers.arraySize; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(layer.stringValue))
                {
                    layer.stringValue = layerName;
                    tagManager.ApplyModifiedPropertiesWithoutUndo();
                    return i;
                }
            }

            throw new System.InvalidOperationException($"No free Unity layer is available for {layerName}.");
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

        private static void EnsureStackedSurfaces(Transform parent, Material material, int groundLayer)
        {
            EnsureGroundPad(parent, "StairTread", HexWorld(-6, 1), 2f, material, groundLayer);
            EnsureGroundPad(parent, "RaisedPlatformWest", HexWorld(-5, 2), 2f, material, groundLayer);
            EnsureGroundPad(parent, "RaisedPlatformNorth", HexWorld(-6, 2), 2f, material, groundLayer);
            EnsureGroundPad(parent, "RaisedPlatformFar", HexWorld(-5, 1), 2f, material, groundLayer);
            EnsureGroundPad(parent, "UpperLanding", HexWorld(-6, 0), 4f, material, groundLayer);
        }

        private static void EnsureGroundPad(Transform parent, string name, Vector3 cellWorld, float surfaceY, Material material, int groundLayer)
        {
            Transform existing = parent.Find(name);
            GameObject pad = existing != null ? existing.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            pad.name = name;
            pad.layer = groundLayer;
            pad.transform.SetParent(parent, false);
            pad.transform.localPosition = new Vector3(cellWorld.x, surfaceY - 0.05f, cellWorld.z);
            pad.transform.localRotation = Quaternion.identity;
            pad.transform.localScale = new Vector3(1.2f, 0.1f, 1.2f);
            pad.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void EnsureDifficultTerrain(Transform parent, Material material)
        {
            Transform existingPatch = parent.Find("DifficultTerrain");
            GameObject patch = existingPatch != null ? existingPatch.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            patch.name = "DifficultTerrain";
            patch.tag = GridBakeSampler.DifficultTerrainTag;
            patch.layer = 0;
            patch.transform.SetParent(parent, false);
            patch.transform.localPosition = new Vector3(4.3f, 0.02f, 2.2f);
            patch.transform.localRotation = Quaternion.identity;
            patch.transform.localScale = new Vector3(4.2f, 0.04f, 4.2f);
            patch.GetComponent<Renderer>().sharedMaterial = material;
            Collider patchCollider = patch.GetComponent<Collider>();
            patchCollider.isTrigger = true;

            Transform existingVolume = parent.Find("DifficultTerrainVolume");
            GameObject volumeObject = existingVolume != null ? existingVolume.gameObject : new GameObject("DifficultTerrainVolume");
            volumeObject.transform.SetParent(parent, false);
            volumeObject.transform.localPosition = new Vector3(4.3f, 0f, 2.2f);
            volumeObject.transform.localRotation = Quaternion.identity;
            DifficultTerrainVolume volume = volumeObject.GetComponent<DifficultTerrainVolume>();
            if (volume == null)
            {
                volume = volumeObject.AddComponent<DifficultTerrainVolume>();
            }

            volume.SetSize(4.2f, 4.2f, 2f);
        }

        private static void EnsureWalls(Transform parent, Material material, int obstacleLayer)
        {
            float halfWidth = GridVolume.DefaultWidth * 0.5f;
            float halfLength = GridVolume.DefaultLength * 0.5f;
            EnsureWall(parent, "WallNorth", new Vector3(0f, 1f, halfLength + 0.15f), new Vector3(GridVolume.DefaultWidth + 0.3f, 2f, 0.3f), material, obstacleLayer);
            EnsureWall(parent, "WallSouth", new Vector3(0f, 1f, -halfLength - 0.15f), new Vector3(GridVolume.DefaultWidth + 0.3f, 2f, 0.3f), material, obstacleLayer);
            EnsureWall(parent, "WallEast", new Vector3(halfWidth + 0.15f, 1f, 0f), new Vector3(0.3f, 2f, GridVolume.DefaultLength), material, obstacleLayer);
            EnsureWall(parent, "WallWest", new Vector3(-halfWidth - 0.15f, 1f, 0f), new Vector3(0.3f, 2f, GridVolume.DefaultLength), material, obstacleLayer);
        }

        private static void EnsureObstacles(Transform parent, Material material, int obstacleLayer)
        {
            EnsureObstacle(parent, "ObstacleCenter", HexWorld(0, 0), new Vector3(1.1f, 2f, 1.1f), material, obstacleLayer);
            EnsureObstacle(parent, "ObstacleNorth", HexWorld(0, 1), new Vector3(1.1f, 2f, 1.1f), material, obstacleLayer);
            EnsureObstacle(parent, "ObstacleSouth", HexWorld(0, -1), new Vector3(1.1f, 2f, 1.1f), material, obstacleLayer);
            EnsureObstacle(parent, "ObstacleWest", HexWorld(-1, 0), new Vector3(1.1f, 2f, 1.1f), material, obstacleLayer);
            EnsureObstacle(parent, "ObstacleEast", HexWorld(1, 0), new Vector3(1.1f, 2f, 1.1f), material, obstacleLayer);
        }

        private static void EnsureDecorativePillar(Transform parent, Material material)
        {
            Transform existing = parent.Find("DecorativePillar");
            GameObject pillar = existing != null ? existing.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            pillar.name = "DecorativePillar";
            pillar.layer = 0;
            pillar.transform.SetParent(parent, false);
            Vector3 world = HexWorld(-2, 2);
            pillar.transform.localPosition = new Vector3(world.x, 1f, world.z);
            pillar.transform.localRotation = Quaternion.identity;
            pillar.transform.localScale = new Vector3(0.7f, 2f, 0.7f);
            pillar.GetComponent<Renderer>().sharedMaterial = material;
            Collider collider = pillar.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }
        }

        private static void EnsureObstacle(Transform parent, string name, Vector3 cellWorld, Vector3 scale, Material material, int obstacleLayer)
        {
            EnsureWall(parent, name, new Vector3(cellWorld.x, scale.y * 0.5f, cellWorld.z), scale, material, obstacleLayer);
        }

        private static Vector3 HexWorld(int q, int r)
        {
            float x = Hex.Size * Hex.Sqrt3 * (q + r * 0.5f);
            float z = Hex.Size * 1.5f * r;
            return new Vector3(x, 0f, z);
        }

        private static void EnsureWall(Transform parent, string name, Vector3 position, Vector3 scale, Material material, int obstacleLayer)
        {
            Transform existing = parent.Find(name);
            GameObject wall = existing != null ? existing.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.layer = obstacleLayer;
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
