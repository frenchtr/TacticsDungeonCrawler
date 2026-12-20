using System;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Snapshots;
using Tactics.Runtime.Domain.Templates;

namespace Tactics.Runtime.Domain.Entities
{
    /// <summary>
    /// Runtime status instance. Owns duration, stacks, absorb amount, and source.
    /// </summary>
    public sealed class Status
    {
        public string TemplateId { get; }
        public string Name { get; }
        public int Duration { get; private set; }
        public int Stacks { get; private set; }
        public int Amount { get; private set; }
        public int SourceUid { get; private set; }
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

        private Status(StatusDefinition definition, int duration, int amount, int sourceUid)
        {
            this.TemplateId = definition.Id;
            this.Name = definition.Name;
            this.Duration = duration;
            this.Stacks = 1;
            this.Amount = amount;
            this.SourceUid = sourceUid;
            this.TickDamage = definition.TickDamage;
            this.ArmorBonus = definition.ArmorBonus;
            this.CanStack = definition.CanStack;
            this.DamageMultiplier = definition.DamageMultiplier;
            this.Color = definition.Color;
            this.PreventsActions = definition.PreventsActions;
            this.PreventsMovement = definition.PreventsMovement;
            this.ForcesTarget = definition.ForcesTarget;
            this.AbsorbsDamage = definition.AbsorbsDamage;
            this.GrantsStealth = definition.GrantsStealth;
        }

        public static Status FromTemplate(StatusDefinition definition, int duration, int amount, int sourceUid)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            return new Status(definition, duration, amount, sourceUid);
        }

        public void SetDuration(int duration)
        {
            this.Duration = duration;
        }

        public void SetStacks(int stacks)
        {
            this.Stacks = stacks < 1 ? 1 : stacks;
        }

        public void SetAmount(int amount)
        {
            this.Amount = amount < 0 ? 0 : amount;
        }

        public StatusSnapshot CreateSnapshot()
        {
            return new StatusSnapshot(
                this.TemplateId,
                this.Name,
                this.Duration,
                this.Stacks,
                this.Amount,
                this.SourceUid,
                this.PreventsActions,
                this.PreventsMovement,
                this.ForcesTarget,
                this.AbsorbsDamage,
                this.GrantsStealth,
                this.Color);
        }
    }
}
