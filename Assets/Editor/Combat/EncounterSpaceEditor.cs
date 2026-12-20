using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Presentation.Combat;
using UnityEditor;
using UnityEngine;

namespace Tactics.Editor.Combat
{
    [CustomEditor(typeof(EncounterSpace))]
    public sealed class EncounterSpaceEditor : UnityEditor.Editor
    {
        private enum PaintMode
        {
            None,
            Unstandable,
            Standable,
            DifficultTerrain,
            Clear
        }

        private static readonly Color StandableColor = new Color(0.35f, 0.75f, 0.95f, 0.35f);
        private static readonly Color UnstandableColor = new Color(0.85f, 0.25f, 0.22f, 0.7f);
        private static readonly Color StandableOverrideColor = new Color(0.28f, 0.78f, 0.42f, 0.7f);
        private static readonly Color DifficultTerrainColor = new Color(0.72f, 0.52f, 0.22f, 0.7f);
        private static readonly Color HoverColor = new Color(1f, 1f, 1f, 0.85f);

        private PaintMode paintMode = PaintMode.None;

        public override void OnInspectorGUI()
        {
            var space = (EncounterSpace)this.target;
            this.serializedObject.Update();

            EditorGUILayout.HelpBox(
                "This playable space owns the Grid volume, bake, and overrides. Overrides apply after bake. Paint a baked Cell unstandable to remove it, paint a sampled space standable only if it sits fully inside the volume, or paint Difficult Terrain on a standable Cell.",
                MessageType.Info);

            EditorGUILayout.PropertyField(this.serializedObject.FindProperty("volume"));
            EditorGUILayout.PropertyField(this.serializedObject.FindProperty("bakedGrid"));
            EditorGUILayout.PropertyField(this.serializedObject.FindProperty("unstandableOverrides"), true);
            EditorGUILayout.PropertyField(this.serializedObject.FindProperty("standableOverrides"), true);
            EditorGUILayout.PropertyField(this.serializedObject.FindProperty("difficultTerrainOverrides"), true);
            this.serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Paint overrides", EditorStyles.boldLabel);
            this.paintMode = (PaintMode)GUILayout.Toolbar(
                (int)this.paintMode,
                new[] { "Off", "Unstandable", "Standable", "Difficult Terrain", "Clear" });

            if (this.paintMode != PaintMode.None)
            {
                EditorGUILayout.HelpBox(
                    "Click a Cell in the Scene view to paint this override. Clear restores the bake for that Cell.",
                    MessageType.None);
            }

            using (new EditorGUI.DisabledScope(!space.HasOverrides))
            {
                if (GUILayout.Button("Clear all overrides"))
                {
                    Undo.RecordObject(space, "Clear Grid Overrides");
                    space.ClearOverrides();
                    EditorUtility.SetDirty(space);
                }
            }

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(space.Volume == null))
            {
                if (GUILayout.Button("Bake Grid"))
                {
                    BakedGrid bakedGrid = GridBaker.Bake(space.Volume);
                    if (bakedGrid != null)
                    {
                        Undo.RecordObject(space, "Assign Baked Grid");
                        space.SetBakedGrid(bakedGrid);
                        EditorUtility.SetDirty(space);
                    }
                }
            }
        }

        private void OnSceneGUI()
        {
            var space = (EncounterSpace)this.target;
            if (!space.HasBake || space.Volume == null)
            {
                return;
            }

            space.ConfigureWorld();
            this.DrawLoadedGrid(space);
            if (this.paintMode == PaintMode.None)
            {
                return;
            }

            this.HandlePaint(space);
        }

        private void DrawLoadedGrid(EncounterSpace space)
        {
            CellCoord[] cells = space.LoadCells();
            Handles.color = StandableColor;
            for (int i = 0; i < cells.Length; i++)
            {
                this.DrawCell(cells[i], StandableColor);
            }

            CellCoord[] difficultTerrain = space.LoadDifficultTerrainCells();
            for (int i = 0; i < difficultTerrain.Length; i++)
            {
                this.DrawCell(difficultTerrain[i], DifficultTerrainColor);
            }

            this.DrawOverrideCells(this.serializedObject.FindProperty("unstandableOverrides"), UnstandableColor);
            this.DrawOverrideCells(this.serializedObject.FindProperty("standableOverrides"), StandableOverrideColor);
        }

        private void DrawOverrideCells(SerializedProperty overrides, Color color)
        {
            if (overrides == null)
            {
                return;
            }

            for (int i = 0; i < overrides.arraySize; i++)
            {
                SerializedProperty entry = overrides.GetArrayElementAtIndex(i);
                if (entry == null)
                {
                    continue;
                }

                SerializedProperty layerProperty = entry.FindPropertyRelative("layer");
                int layer = layerProperty != null ? layerProperty.intValue : 0;
                var cell = new CellCoord(entry.FindPropertyRelative("q").intValue, entry.FindPropertyRelative("r").intValue, layer);
                this.DrawCell(cell, color);
            }
        }

        private void DrawCell(CellCoord cell, Color color)
        {
            Vector3 center = GridWorld.ToWorld(cell, 0.05f);
            Handles.color = color;
            Handles.DrawSolidDisc(center, Vector3.up, Hex.Size * 0.55f);
        }

        private void HandlePaint(EncounterSpace space)
        {
            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            HandleUtility.AddDefaultControl(controlId);

            Event current = Event.current;
            Ray ray = HandleUtility.GUIPointToWorldRay(current.mousePosition);
            var ground = new Plane(Vector3.up, GridWorld.Origin);
            if (!ground.Raycast(ray, out float distance))
            {
                return;
            }

            CellCoord hover = GridWorld.FromWorld(ray.GetPoint(distance));
            this.DrawCell(hover, HoverColor);
            Handles.Label(GridWorld.ToWorld(hover, 0.4f), hover.ToString());

            if (current.type != EventType.MouseDown || current.button != 0 || current.alt)
            {
                SceneView.RepaintAll();
                return;
            }

            this.ApplyPaint(space, hover);
            current.Use();
        }

        private void ApplyPaint(EncounterSpace space, CellCoord cell)
        {
            Undo.RecordObject(space, "Paint Grid Override");
            switch (this.paintMode)
            {
                case PaintMode.Unstandable:
                    space.PaintUnstandable(cell);
                    break;
                case PaintMode.Standable:
                    if (!space.PaintStandable(cell))
                    {
                        EditorUtility.DisplayDialog(
                            "Standable override rejected",
                            $"Cell {cell} does not sit fully inside the Grid volume, so it was not added.",
                            "OK");
                    }

                    break;
                case PaintMode.DifficultTerrain:
                    if (!space.PaintDifficultTerrain(cell))
                    {
                        EditorUtility.DisplayDialog(
                            "Difficult Terrain override rejected",
                            $"Cell {cell} is not a standable Cell, so Difficult Terrain was not painted.",
                            "OK");
                    }

                    break;
                case PaintMode.Clear:
                    space.ClearOverride(cell);
                    break;
            }

            EditorUtility.SetDirty(space);
            this.serializedObject.Update();
        }
    }
}
