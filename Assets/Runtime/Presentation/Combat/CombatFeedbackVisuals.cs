using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Inspector knobs for rejected Combat marks. Spec defaults are used when no asset is assigned.
    /// </summary>
    [CreateAssetMenu(menuName = "Tactics/Combat Feedback Visuals")]
    public sealed class CombatFeedbackVisuals : ScriptableObject
    {
        [Header("Dependencies")]
        [SerializeField] private Material cellMaterial;
        [SerializeField] private Material backingMaterial;

        [Header("Colors")]
        [SerializeField] private Color markColor = new Color(1f, 0.95686275f, 0.8392157f, 1f);
        [SerializeField] private Color backingColor = new Color(0.0627451f, 0.05098039f, 0.04313726f, 1f);

        [Header("Cell Border")]
        [SerializeField] private float outerBorderInset = 0.10f;
        [SerializeField] private float innerBorderInset = 0.20f;
        [SerializeField] private float borderThickness = 0.04f;
        [SerializeField] private float dashLength = 0.18f;
        [SerializeField] private float dashGap = 0.12f;

        [Header("Octagon")]
        [SerializeField] private float octagonPixels = 24f;
        [SerializeField] private float octagonBarThickness = 0.18f;

        public Material CellMaterial => this.cellMaterial;
        public Material BackingMaterial => this.backingMaterial;
        public Color MarkColor => this.markColor;
        public Color BackingColor => this.backingColor;
        public float OuterBorderInset => this.outerBorderInset;
        public float InnerBorderInset => this.innerBorderInset;
        public float BorderThickness => this.borderThickness;
        public float DashLength => this.dashLength;
        public float DashGap => this.dashGap;
        public float OctagonPixels => this.octagonPixels;
        public float OctagonBarThickness => this.octagonBarThickness;

        public static CombatFeedbackVisuals CreateDefault()
        {
            return CreateInstance<CombatFeedbackVisuals>();
        }
    }
}
