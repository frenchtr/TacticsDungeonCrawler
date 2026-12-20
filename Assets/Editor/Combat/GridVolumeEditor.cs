using Tactics.Runtime.Presentation.Combat;
using UnityEditor;
using UnityEngine;

namespace Tactics.Editor.Combat
{
    [CustomEditor(typeof(GridVolume))]
    public sealed class GridVolumeEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var volume = (GridVolume)this.target;
            this.serializedObject.Update();

            EditorGUILayout.HelpBox(
                "Position and yaw come from this Transform. (0, 0, 0) is the ground-layer origin at the volume plan center. Bake samples Ground colliders for standable Cells on every layer that fits in the volume, and Obstacle colliders for occupancy.",
                MessageType.Info);

            EditorGUI.BeginChangeCheck();
            Vector3 position = EditorGUILayout.Vector3Field("Position", volume.transform.position);
            float yaw = EditorGUILayout.FloatField("Yaw", volume.Yaw);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(volume.transform, "Pose Grid Volume");
                volume.transform.position = position;
                Vector3 euler = volume.transform.eulerAngles;
                euler.y = yaw;
                volume.transform.eulerAngles = euler;
                EditorUtility.SetDirty(volume.transform);
            }

            EditorGUILayout.PropertyField(this.serializedObject.FindProperty("length"));
            EditorGUILayout.PropertyField(this.serializedObject.FindProperty("width"));
            EditorGUILayout.PropertyField(this.serializedObject.FindProperty("height"));
            EditorGUILayout.PropertyField(this.serializedObject.FindProperty("groundLayers"));
            EditorGUILayout.PropertyField(this.serializedObject.FindProperty("obstacleLayers"));
            EditorGUILayout.PropertyField(this.serializedObject.FindProperty("bakedGrid"));
            this.serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();
            if (GUILayout.Button("Bake Grid"))
            {
                GridBaker.Bake(volume);
            }

            EncounterSpace space = volume.GetComponentInParent<EncounterSpace>();
            if (space != null && space.HasOverrides)
            {
                EditorGUILayout.HelpBox(
                    "This Encounter space has Grid overrides. Rebaking warns before wiping those overrides.",
                    MessageType.Warning);
            }
        }
    }
}
