using UnityEngine;

namespace TacticsDungeon.Domain.Catalog
{
    public enum AbilityTargetKind
    {
        Self = 0,
        SingleEnemy = 1,
        SingleAlly = 2,
        Cell = 3
    }

    [CreateAssetMenu(fileName = "AbilityDef", menuName = "TacticsDungeon/Catalog/Ability Def")]
    public sealed class AbilityDef : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string displayName;
        [SerializeField] [TextArea] string description;
        [SerializeField] int actionPointCost = 1;
        [SerializeField] int power = 1;
        [SerializeField] int range = 1;
        [SerializeField] AbilityTargetKind targetKind = AbilityTargetKind.SingleEnemy;
        [SerializeField] bool isBasicAttack;

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public int ActionPointCost => actionPointCost;
        public int Power => power;
        public int Range => range;
        public AbilityTargetKind TargetKind => targetKind;
        public bool IsBasicAttack => isBasicAttack;

#if UNITY_EDITOR
        public void EditorBind(
            string abilityId,
            string name,
            string desc,
            int apCost,
            int abilityPower,
            int abilityRange,
            AbilityTargetKind kind,
            bool basicAttack = false)
        {
            id = abilityId;
            displayName = name;
            description = desc;
            actionPointCost = apCost;
            power = abilityPower;
            range = abilityRange;
            targetKind = kind;
            isBasicAttack = basicAttack;
        }
#endif
    }
}
