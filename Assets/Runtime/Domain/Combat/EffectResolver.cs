using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Conditions;
using Tactics.Runtime.Domain.Grid;
using Grid = Tactics.Runtime.Domain.Grid.Grid;

namespace Tactics.Runtime.Domain.Combat
{
    /// <summary>
    /// Command runner for authored effect lists. Any host can submit effects; strategies own the verbs.
    /// </summary>
    public sealed class EffectResolver : IEffectRuntime
    {
        private readonly IEncounterTemplate encounter;
        private readonly GameCatalog catalog;
        private readonly CombatRandom random;
        private readonly GrantedConditionResolver grantedConditions;
        private readonly Tactics.Runtime.Domain.Grid.Grid grid;

        public IEncounterTemplate Encounter => this.encounter;
        public GameCatalog Catalog => this.catalog;
        public CombatRandom Random => this.random;
        public GrantedConditionResolver GrantedConditions => this.grantedConditions;
        public Tactics.Runtime.Domain.Grid.Grid Grid => this.grid;

        public EffectResolver(IEncounterTemplate encounter, GameCatalog catalog, CombatRandom random)
            : this(encounter, catalog, random, new GrantedConditionResolver(), null)
        {
        }

        public EffectResolver(IEncounterTemplate encounter, GameCatalog catalog, CombatRandom random, GrantedConditionResolver grantedConditions)
            : this(encounter, catalog, random, grantedConditions, null)
        {
        }

        public EffectResolver(IEncounterTemplate encounter, GameCatalog catalog, CombatRandom random, GrantedConditionResolver grantedConditions, Tactics.Runtime.Domain.Grid.Grid grid)
        {
            this.encounter = encounter;
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            this.grantedConditions = grantedConditions ?? throw new ArgumentNullException(nameof(grantedConditions));
            this.grid = grid;
        }

        public void Apply(
            Character source,
            Ability ability,
            Character target,
            AbilityResult result,
            float damageMultiplier,
            Action<Character, Character, AbilityResult> onKilled)
        {
            if (source == null || ability == null || target == null || result == null)
            {
                throw new ArgumentNullException("Effect resolution requires a source, ability, target, and result.");
            }

            EffectContext context = EffectContext.ForCharacter(
                source,
                target,
                ability,
                EffectTrigger.OnAbilityHit,
                damageMultiplier,
                result,
                result.target,
                true,
                this.grid,
                ability.DurationBonus,
                ability.Name,
                onKilled);

            this.ApplyHitEffects(ability.Effects, context);
        }

        public void ApplyCastEffects(
            Character source,
            Ability ability,
            CellCoord destination,
            AbilityResult result,
            Action<Character, Character, AbilityResult> onKilled)
        {
            if (source == null || ability == null || result == null)
            {
                throw new ArgumentNullException("Cast effect resolution requires a source, ability, and result.");
            }

            EffectContext context = EffectContext.ForCharacter(
                source,
                source,
                ability,
                EffectTrigger.OnAbilityHit,
                ability.DamageMultiplier,
                result,
                destination,
                true,
                this.grid,
                ability.DurationBonus,
                ability.Name,
                onKilled);

            this.ApplySourceEffects(ability.Effects, context);
        }

        public void ApplyEffects(IReadOnlyList<IEffectTemplate> effects, EffectContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (effects == null)
            {
                return;
            }

            for (int i = 0; i < effects.Count; i++)
            {
                if (this.ShouldStop(context))
                {
                    break;
                }

                IEffectTemplate effect = effects[i];
                if (effect == null)
                {
                    continue;
                }

                this.ApplyEffect(effect, context);
            }
        }

        public void ApplyEffects(IReadOnlyList<IEffect> effects, EffectContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (effects == null)
            {
                return;
            }

            for (int i = 0; i < effects.Count; i++)
            {
                if (this.ShouldStop(context))
                {
                    break;
                }

                IEffect effect = effects[i];
                if (effect == null)
                {
                    continue;
                }

                effect.Apply(context);
            }
        }

        public IEffect CreateEffect(IEffectTemplate definition)
        {
            return EffectFactory.Create(definition, this);
        }

        public void ApplyDamage(IEffectTemplate definition, EffectContext context)
        {
            if (definition == null || context == null)
            {
                throw new ArgumentNullException("Damage resolution requires a definition and context.");
            }

            if (context.Trigger == EffectTrigger.OnConditionTick)
            {
                this.ApplyConditionTickDamage(definition, context);
                return;
            }

            if (context.Trigger == EffectTrigger.OnDamageReceived)
            {
                this.ApplyRetaliationDamage(definition, context);
                return;
            }

            this.ApplyDamageToCharacter(definition, context);
        }

        public void ApplyHeal(IEffectTemplate definition, EffectContext context)
        {
            if (definition == null || context == null)
            {
                throw new ArgumentNullException("Heal resolution requires a definition and context.");
            }

            this.ApplyHealToCharacter(definition, context);
        }

        public void ApplyRestoreMana(IEffectTemplate definition, EffectContext context)
        {
            if (definition == null || context == null)
            {
                throw new ArgumentNullException("Mana restore resolution requires a definition and context.");
            }

            this.ApplyRestoreManaToCharacter(definition, context);
        }

        public void ApplyCondition(IEffectTemplate definition, EffectContext context)
        {
            if (definition == null || context == null)
            {
                throw new ArgumentNullException("Condition resolution requires a definition and context.");
            }

            this.ApplyConditionToCharacter(definition, context);
        }

        public void ApplyTeleport(IEffectTemplate definition, EffectContext context)
        {
            if (definition == null || context == null)
            {
                throw new ArgumentNullException("Teleport resolution requires a definition and context.");
            }

            if (!context.HasDestination || context.Source == null)
            {
                return;
            }

            Tactics.Runtime.Domain.Grid.Grid teleportBoard = context.Grid ?? this.grid;
            if (teleportBoard != null)
            {
                teleportBoard.Teleport(context.Source.Uid, context.Destination);
            }
            else
            {
                context.Source.SetCell(context.Destination);
            }

            if (context.Result != null)
            {
                context.Result.hasTeleported = true;
                context.Result.logs.Add($"{context.Source.Tag} uses {this.ResolveHostName(context)}.");
            }
        }

        public void ApplyGainAP(IEffectTemplate definition, EffectContext context)
        {
            if (definition == null || context == null)
            {
                throw new ArgumentNullException("GainAP resolution requires a definition and context.");
            }

            int amount = definition.Amount;
            if (amount == 0 || context.Source == null)
            {
                return;
            }

            context.Source.GainAP(amount);
            if (context.Result != null)
            {
                context.Result.logs.Add($"{context.Source.Tag} gains {amount} AP.");
            }
        }

        private void ApplyHitEffects(IReadOnlyList<IEffectTemplate> effects, EffectContext context)
        {
            if (effects == null)
            {
                return;
            }

            for (int i = 0; i < effects.Count; i++)
            {
                if (context.Target != null && !context.Target.IsAlive)
                {
                    break;
                }

                IEffectTemplate effect = effects[i];
                if (effect == null || EffectFactory.IsSourceEffect(effect.Kind))
                {
                    continue;
                }

                this.ApplyEffect(effect, context);
            }
        }

        private void ApplySourceEffects(IReadOnlyList<IEffectTemplate> effects, EffectContext context)
        {
            if (effects == null)
            {
                return;
            }

            for (int i = 0; i < effects.Count; i++)
            {
                IEffectTemplate effect = effects[i];
                if (effect == null || !EffectFactory.IsSourceEffect(effect.Kind))
                {
                    continue;
                }

                this.ApplyEffect(effect, context);
            }
        }

        private void ApplyEffect(IEffectTemplate definition, EffectContext context)
        {
            IEffect effect = EffectFactory.Create(definition, this);
            effect.Apply(context);
        }

        private void ApplyConditionTickDamage(IEffectTemplate definition, EffectContext context)
        {
            int amount = definition.Min;
            Condition condition = context.Host as Condition;
            if (condition != null && condition.Stacks > 1)
            {
                amount *= condition.Stacks;
            }

            if (amount <= 0 || context.Target == null || !context.Target.IsAlive)
            {
                return;
            }

            context.Target.TrueDamage(amount);
            if (context.Result != null)
            {
                Character source = context.Source ?? context.Target;
                context.Result.logs.Add($"{source.Tag} {this.ResolveHostName(context)} hits {context.Target.Tag} for {amount}.");
            }
        }

        private void ApplyRetaliationDamage(IEffectTemplate definition, EffectContext context)
        {
            int amount = definition.Amount > 0 ? definition.Amount : definition.Min;
            if (amount <= 0 || context.Target == null || !context.Target.IsAlive)
            {
                return;
            }

            int dealt = context.Target.TakeDamage(amount, true);
            if (context.Result != null)
            {
                Character source = context.Source ?? context.Target;
                context.Result.logs.Add($"{source.Tag} Retaliation hits {context.Target.Tag} for {dealt}.");
            }

            if (!context.Target.IsAlive)
            {
                context.OnKilled?.Invoke(context.Target, context.Source, context.Result);
            }
        }

        private void ApplyDamageToCharacter(IEffectTemplate definition, EffectContext context)
        {
            Character source = context.Source;
            Character target = context.Target;
            if (source == null || target == null || !target.IsAlive)
            {
                return;
            }

            int raw = this.random.Range(definition.Min, definition.Max + 1) + source.StatOf(definition.Stat) / 2 + source.DamageBonus;
            float multiplier = context.Multiplier * this.ResolveOutgoingMultiplier(source, target, context);
            bool critical = this.grantedConditions.RollCritical(source, this.random);
            if (critical)
            {
                multiplier *= 1.5f;
            }

            int dealt = target.TakeDamage(CombatRules.RoundHalfUp(raw * multiplier));
            if (context.Result != null)
            {
                context.Result.logs.Add($"{source.Tag} {this.ResolveHostName(context)} hits {target.Tag} for {dealt}{(critical ? " (critical)" : string.Empty)}.");
            }

            this.grantedConditions.AfterDamage(target, source, dealt, context.Result, context.OnKilled, this);
            if (!target.IsAlive)
            {
                context.OnKilled?.Invoke(target, source, context.Result);
            }
        }

        private void ApplyHealToCharacter(IEffectTemplate definition, EffectContext context)
        {
            Character source = context.Source;
            Character target = context.Target;
            if (source == null || target == null)
            {
                return;
            }

            Character healed = target;
            Ability drainAbility = context.Host as Ability;
            if (drainAbility != null && drainAbility.HasTag("drain"))
            {
                healed = source;
            }

            int raw = this.random.Range(definition.Min, definition.Max + 1) + source.StatOf(definition.Stat) / 2;
            float multiplier = this.ResolveHealMultiplier(context);
            int restored = healed.HealBy(CombatRules.RoundHalfUp(raw * multiplier));
            if (context.Result != null)
            {
                context.Result.logs.Add($"{source.Tag} {this.ResolveHostName(context)} heals {healed.Tag} for {restored}.");
            }

            Ability ability = context.Host as Ability;
            if (ability != null)
            {
                this.grantedConditions.AfterAbility(source, ability, context.Result, this);
            }
        }

        private void ApplyRestoreManaToCharacter(IEffectTemplate definition, EffectContext context)
        {
            Character source = context.Source;
            Character target = context.Target;
            if (source == null || target == null)
            {
                return;
            }

            int raw = this.random.Range(definition.Min, definition.Max + 1);
            target.RestoreManaBy(raw);
        }

        private void ApplyConditionToCharacter(IEffectTemplate definition, EffectContext context)
        {
            Character source = context.Source;
            Character target = context.Target;
            if (source == null || target == null)
            {
                return;
            }

            int duration = definition.Duration + context.DurationBonus;
            IConditionTemplate condition = definition.Condition;
            if (condition == null)
            {
                return;
            }

            target.ApplyCondition(condition, duration, definition.Amount, source.Uid);
            if (context.Result != null)
            {
                context.Result.logs.Add($"{source.Tag} {this.ResolveHostName(context)} applies {condition.Name} to {target.Tag}.");
            }
        }

        private float ResolveOutgoingMultiplier(Character source, Character target, EffectContext context)
        {
            Ability ability = context.Host as Ability;
            if (ability == null)
            {
                return 1f;
            }

            return this.grantedConditions.OutgoingDamageMultiplier(source, target, ability);
        }

        private float ResolveHealMultiplier(EffectContext context)
        {
            Ability ability = context.Host as Ability;
            if (ability != null)
            {
                return ability.DamageMultiplier;
            }

            return context.Multiplier;
        }

        private string ResolveHostName(EffectContext context)
        {
            if (!string.IsNullOrEmpty(context.HostName))
            {
                return context.HostName;
            }

            Ability ability = context.Host as Ability;
            if (ability != null && !string.IsNullOrEmpty(ability.Name))
            {
                return ability.Name;
            }

            return "effect";
        }

        private bool ShouldStop(EffectContext context)
        {
            return context.Target != null && !context.Target.IsAlive;
        }
    }
}
