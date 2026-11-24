using UnityEngine;

namespace TacticsDungeon.Domain.Catalog
{
    public enum OrbEffectKind
    {
        Widen = 0,
        Chain = 1,
        Bloodprice = 2
    }

    [CreateAssetMenu(fileName = "OrbDef", menuName = "TacticsDungeon/Catalog/Orb Def")]
    public sealed class OrbDef : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string displayName;
        [SerializeField] [TextArea] string description;
        [SerializeField] OrbEffectKind effectKind;
        [SerializeField] int magnitude = 1;

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public OrbEffectKind EffectKind => effectKind;
        public int Magnitude => magnitude;

#if UNITY_EDITOR
        public void EditorBind(string orbId, string name, string desc, OrbEffectKind kind, int mag)
        {
            id = orbId;
            displayName = name;
            description = desc;
            effectKind = kind;
            magnitude = mag;
        }
#endif
    }
}
