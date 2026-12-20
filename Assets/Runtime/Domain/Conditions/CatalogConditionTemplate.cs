using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Conditions
{
    /// <summary>
    /// Unity-free condition blueprint used by the C# catalog and tests.
    /// </summary>
    public sealed class CatalogConditionTemplate : IConditionTemplate
    {
        public string Id { get; }
        public string Name { get; }
        public int TickDamage { get; }
        public int ArmorBonus { get; }
        public bool CanStack { get; }
        public float DamageMultiplier { get; }
        public ColorRgba Color { get; }
        public bool PreventsActions { get; }
        public bool PreventsMovement { get; }
        public bool ForcesTarget { get; }
        public bool AbsorbsDamage { get; }
        public bool GrantsStealth { get; }
        public bool ModifiesOutgoingDamage { get; }
        public bool AppliesDefensiveArmorBonus { get; }

        public CatalogConditionTemplate(
            string id,
            string name,
            int tickDamage,
            int armorBonus,
            bool canStack,
            float damageMultiplier,
            ColorRgba color,
            bool preventsActions,
            bool preventsMovement,
            bool forcesTarget,
            bool absorbsDamage,
            bool grantsStealth,
            bool modifiesOutgoingDamage,
            bool appliesDefensiveArmorBonus = false)
        {
            this.Id = id ?? string.Empty;
            this.Name = name ?? string.Empty;
            this.TickDamage = tickDamage;
            this.ArmorBonus = armorBonus;
            this.CanStack = canStack;
            this.DamageMultiplier = damageMultiplier;
            this.Color = color;
            this.PreventsActions = preventsActions;
            this.PreventsMovement = preventsMovement;
            this.ForcesTarget = forcesTarget;
            this.AbsorbsDamage = absorbsDamage;
            this.GrantsStealth = grantsStealth;
            this.ModifiesOutgoingDamage = modifiesOutgoingDamage;
            this.AppliesDefensiveArmorBonus = appliesDefensiveArmorBonus;
        }

        public Condition Create()
        {
            return this.Create(1, 0, 0);
        }

        public Condition Create(int duration, int amount, int sourceUid)
        {
            return Condition.FromTemplate(this, duration, amount, sourceUid);
        }
    }
}
