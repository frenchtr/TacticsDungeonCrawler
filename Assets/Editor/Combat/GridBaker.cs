using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Presentation.Combat;
using UnityEditor;
using UnityEngine;

namespace Tactics.Editor.Combat
{
    public static class GridBaker
    {
        private const string DefaultBakePath = "Assets/Runtime/Presentation/Combat/SampleCombatGrid.asset";

        [MenuItem("Tactics/Bake Ground Grid")]
        public static void BakeSelected()
        {
            GridVolume volume = Object.FindAnyObjectByType<GridVolume>();
            if (volume == null)
            {
                throw new System.InvalidOperationException("No GridVolume is present in the open scene.");
            }

            Bake(volume);
        }

        public static BakedGrid Bake(GridVolume volume)
        {
            if (volume == null)
            {
                throw new System.ArgumentNullException(nameof(volume));
            }

            BakedGrid bakedGrid = volume.BakedGrid;
            if (bakedGrid == null)
            {
                bakedGrid = AssetDatabase.LoadAssetAtPath<BakedGrid>(DefaultBakePath);
            }

            if (bakedGrid == null)
            {
                bakedGrid = ScriptableObject.CreateInstance<BakedGrid>();
                AssetDatabase.CreateAsset(bakedGrid, DefaultBakePath);
            }

            Physics.SyncTransforms();
            CellCoord[] cells = GridBakeSampler.Bake(volume);
            Undo.RecordObject(bakedGrid, "Bake Ground Grid");
            bakedGrid.SetBake(volume.Origin, volume.Yaw, cells);
            EditorUtility.SetDirty(bakedGrid);

            if (volume.BakedGrid != bakedGrid)
            {
                Undo.RecordObject(volume, "Assign Baked Grid");
                volume.SetBakedGrid(bakedGrid);
                EditorUtility.SetDirty(volume);
            }

            EncounterSpace space = volume.GetComponentInParent<EncounterSpace>();
            if (space != null)
            {
                Undo.RecordObject(space, "Assign Baked Grid");
                space.SetBakedGrid(bakedGrid);
                EditorUtility.SetDirty(space);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Baked {cells.Length} ground Cells into {AssetDatabase.GetAssetPath(bakedGrid)}.");
            return bakedGrid;
        }
    }
}
