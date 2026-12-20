using System;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Entities;

namespace Tactics.Runtime.Domain.Templates
{
    /// <summary>
    /// Immutable status blueprint, including the behavior currently hardcoded by status id.
    /// </summary>
    public sealed class StatusDefinition : IStatusTemplate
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

        public StatusDefinition Definition => this;

        public StatusDefinition(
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

        public static StatusDefinition FromDef(string id, StatusDef source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            string resolvedId = string.IsNullOrEmpty(source.id) ? id : source.id;
            return new StatusDefinition(
                resolvedId,
                source.name,
                source.dot,
                source.armor,
                source.stacks,
                source.mult,
                source.color,
                source.preventsActions,
                source.preventsMovement,
                source.forcesTarget,
                source.absorbsDamage,
                source.grantsStealth,
                source.modifiesOutgoingDamage,
                source.appliesDefensiveArmorBonus);
        }

        public Status Create()
        {
            return this.Create(1, 0, 0);
        }

        public Status Create(int duration, int amount, int sourceUid)
        {
            return Status.FromTemplate(this, duration, amount, sourceUid);
        }
    }
}
