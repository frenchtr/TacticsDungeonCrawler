using Tactics.Runtime.Presentation.Combat;
using UnityEditor;
using UnityEngine;

namespace Tactics.Editor.Combat
{
    [CustomEditor(typeof(EncounterSpace))]
    public sealed class EncounterSpaceEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var space = (EncounterSpace)this.target;
            this.serializedObject.Update();

            EditorGUILayout.HelpBox(
                "This playable space owns the Grid volume, bake, and overrides. A Combat Encounter references the space and still supplies Character spawns.",
                MessageType.Info);

            EditorGUILayout.PropertyField(this.serializedObject.FindProperty("volume"));
            EditorGUILayout.PropertyField(this.serializedObject.FindProperty("bakedGrid"));
            EditorGUILayout.PropertyField(this.serializedObject.FindProperty("unstandableOverrides"), true);
            EditorGUILayout.PropertyField(this.serializedObject.FindProperty("standableOverrides"), true);
            this.serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(space.Volume == null))
            {
                if (GUILayout.Button("Bake Ground Grid"))
                {
                    BakedGrid bakedGrid = GridBaker.Bake(space.Volume);
                    Undo.RecordObject(space, "Assign Baked Grid");
                    space.SetBakedGrid(bakedGrid);
                    EditorUtility.SetDirty(space);
                }
            }
        }
    }
}
