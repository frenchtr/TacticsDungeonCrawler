using UnityEngine;

namespace TacticsDungeon.Domain.Catalog
{
    [CreateAssetMenu(fileName = "HeroDef", menuName = "TacticsDungeon/Catalog/Hero Def")]
    public sealed class HeroDef : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string displayName;
        [SerializeField] int maxHitPoints = 20;
        [SerializeField] int maxActionPoints = 3;
        [SerializeField] int initiative = 10;
        [SerializeField] AbilityDef basicAttack;
        [SerializeField] AbilityDef[] startingAbilities = System.Array.Empty<AbilityDef>();

        public string Id => id;
        public string DisplayName => displayName;
        public int MaxHitPoints => maxHitPoints;
        public int MaxActionPoints => maxActionPoints;
        public int Initiative => initiative;
        public AbilityDef BasicAttack => basicAttack;
        public AbilityDef[] StartingAbilities => startingAbilities;

#if UNITY_EDITOR
        public void EditorBind(
            string heroId,
            string name,
            int hp,
            int ap,
            int init,
            AbilityDef basic,
            AbilityDef[] abilities)
        {
            id = heroId;
            displayName = name;
            maxHitPoints = hp;
            maxActionPoints = ap;
            initiative = init;
            basicAttack = basic;
            startingAbilities = abilities ?? System.Array.Empty<AbilityDef>();
        }
#endif
    }
}
