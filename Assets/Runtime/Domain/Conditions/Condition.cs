using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;

namespace Tactics.Runtime.Domain.Conditions
{
    /// <summary>
    /// Runtime condition instance. Owns duration, stacks, absorb amount, source, and bound effects.
    /// </summary>
    public sealed class Condition
    {
        private readonly List<IEffect> applyEffects = new List<IEffect>();
        private readonly List<IEffect> tickEffects = new List<IEffect>();

        public IConditionTemplate Template { get; }
        public string TemplateId => this.Template != null ? this.Template.Id : string.Empty;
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
        public bool ModifiesOutgoingDamage { get; }
        public bool AppliesDefensiveArmorBonus { get; }
        public IReadOnlyList<IEffect> ApplyEffects => this.applyEffects;
        public IReadOnlyList<IEffect> TickEffects => this.tickEffects;

        private Condition(IConditionTemplate definition, int duration, int amount, int sourceUid)
        {
            this.Template = definition;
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
            this.ModifiesOutgoingDamage = definition.ModifiesOutgoingDamage;
            this.AppliesDefensiveArmorBonus = definition.AppliesDefensiveArmorBonus;
        }

        public static Condition FromTemplate(IConditionTemplate definition, int duration, int amount, int sourceUid)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            return new Condition(definition, duration, amount, sourceUid);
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

        public void SetSourceUid(int sourceUid)
        {
            this.SourceUid = sourceUid;
        }

        public void BindApplyEffects(IEnumerable<IEffect> effects)
        {
            this.ReplaceEffects(this.applyEffects, effects);
        }

        public void BindTickEffects(IEnumerable<IEffect> effects)
        {
            this.ReplaceEffects(this.tickEffects, effects);
        }

        public void Refresh(int duration, int amount, int sourceUid)
        {
            this.Duration = this.Duration > duration ? this.Duration : duration;
            if (this.CanStack)
            {
                int nextStacks = this.Stacks + 1;
                this.Stacks = nextStacks > ConditionRuntime.MaxStacks ? ConditionRuntime.MaxStacks : nextStacks;
            }

            if (amount > 0)
            {
                this.Amount = this.Amount > amount ? this.Amount : amount;
            }

            if (sourceUid > 0)
            {
                this.SourceUid = sourceUid;
            }
        }

        public int CompatibilityTickDamage()
        {
            if (this.TickDamage <= 0)
            {
                return 0;
            }

            return this.TickDamage * this.Stacks;
        }

        public int Absorb(int damage)
        {
            if (damage <= 0 || this.Amount <= 0)
            {
                return 0;
            }

            int absorbed = this.Amount < damage ? this.Amount : damage;
            this.Amount -= absorbed;
            return absorbed;
        }

        /// <summary>
        /// Decrements remaining duration. Returns true when the condition has expired.
        /// </summary>
        public bool TickDuration()
        {
            this.Duration--;
            return this.Duration <= 0;
        }

        public ConditionSnapshot CreateSnapshot()
        {
            return new ConditionSnapshot(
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

        private void ReplaceEffects(List<IEffect> destination, IEnumerable<IEffect> effects)
        {
            destination.Clear();
            if (effects == null)
            {
                return;
            }

            foreach (IEffect effect in effects)
            {
                if (effect != null)
                {
                    destination.Add(effect);
                }
            }
        }
    }
}
