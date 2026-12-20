using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Statuses;

namespace Tactics.Runtime.Domain.Combat
{
    /// <summary>
    /// Command runner for authored effect lists. Any host can submit effects; strategies own the verbs.
    /// Ability hits convert onto the runtime Ability entity, then resolve through the shared effect path.
    /// </summary>
    public sealed class EffectResolver : IEffectRuntime
    {
        private readonly EncounterDef encounter;
        private readonly GameCatalog catalog;
        private readonly CombatRandom random;
        private readonly PassiveResolver passives;
        private readonly GridBoard board;

        public EncounterDef Encounter => this.encounter;
        public GameCatalog Catalog => this.catalog;
        public CombatRandom Random => this.random;
        public PassiveResolver Passives => this.passives;
        public GridBoard Board => this.board;

        public EffectResolver(EncounterDef encounter, GameCatalog catalog, CombatRandom random)
            : this(encounter, catalog, random, new PassiveResolver(), null)
        {
        }

        public EffectResolver(EncounterDef encounter, GameCatalog catalog, CombatRandom random, PassiveResolver passives)
            : this(encounter, catalog, random, passives, null)
        {
        }

        public EffectResolver(EncounterDef encounter, GameCatalog catalog, CombatRandom random, PassiveResolver passives, GridBoard board)
        {
            this.encounter = encounter ?? throw new ArgumentNullException(nameof(encounter));
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            this.passives = passives ?? throw new ArgumentNullException(nameof(passives));
            this.board = board;
        }

        /// <summary>
        /// Ability hit path used by current play. Source verbs such as Teleport run through ApplyHostEffects.
        /// </summary>
        public void Apply(
            UnitState source,
            AbilityDef ability,
            UnitState target,
            AbilityResult result,
            float damageMultiplier,
            Action<UnitState, UnitState, AbilityResult> onKilled)
        {
            if (source == null || ability == null || target == null || result == null)
            {
                throw new ArgumentNullException("Effect resolution requires a source, ability, target, and result.");
            }

            this.Apply(source, AbilityComposition.Create(ability), target, result, damageMultiplier, onKilled);
        }

        /// <summary>
        /// Ability hit path for a runtime Ability. Source verbs such as Teleport run through ApplyCastEffects.
        /// </summary>
        public void Apply(
            UnitState source,
            Ability ability,
            UnitState target,
            AbilityResult result,
            float damageMultiplier,
            Action<UnitState, UnitState, AbilityResult> onKilled)
        {
            if (source == null || ability == null || target == null || result == null)
            {
                throw new ArgumentNullException("Effect resolution requires a source, ability, target, and result.");
            }

            AbilityDef adapter = ability.ToAbilityDef();
            EffectContext context = EffectContext.ForUnits(
                source,
                target,
                adapter,
                EffectTrigger.OnAbilityHit,
                damageMultiplier,
                result,
                result.target,
                true,
                this.board,
                ability.DurationBonus,
                ability.Name,
                onKilled);

            this.ApplyHitEffects(ability.Effects, context);
        }

        /// <summary>
        /// Runs source verbs such as Teleport and GainAP once for the acting unit.
        /// </summary>
        public void ApplyCastEffects(
            UnitState source,
            AbilityDef ability,
            HexCoord destination,
            AbilityResult result,
            Action<UnitState, UnitState, AbilityResult> onKilled)
        {
            if (source == null || ability == null || result == null)
            {
                throw new ArgumentNullException("Cast effect resolution requires a source, ability, and result.");
            }

            EffectContext context = EffectContext.ForUnits(
                source,
                source,
                ability,
                EffectTrigger.OnAbilityHit,
                ability.damageMult,
                result,
                destination,
                true,
                this.board,
                ability.durationBonus,
                ability.name,
                onKilled);

            this.ApplySourceEffects(ability.effects, context);
        }

        /// <summary>
        /// Runs an effect list from any host: ability, item, status, or passive.
        /// </summary>
        public void ApplyEffects(IReadOnlyList<EffectDef> effects, EffectContext context)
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

                EffectDef effect = effects[i];
                if (effect == null)
                {
                    continue;
                }

                this.ApplyEffect(EffectDefinition.FromDef("host:" + i, effect), context);
            }
        }

        /// <summary>
        /// Runs authored effect definitions from any host.
        /// </summary>
        public void ApplyEffects(IReadOnlyList<EffectDefinition> effects, EffectContext context)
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

                EffectDefinition effect = effects[i];
                if (effect == null)
                {
                    continue;
                }

                this.ApplyEffect(effect, context);
            }
        }

        /// <summary>
        /// Runs already-built effect strategies from any host.
        /// </summary>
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

        public IEffect CreateEffect(EffectDefinition definition)
        {
            return EffectFactory.Create(definition, this);
        }

        public IEffect CreateEffect(EffectDef definition, string id)
        {
            return EffectFactory.Create(definition, id, this);
        }

        public void ApplyDamage(EffectDefinition definition, EffectContext context)
        {
            if (definition == null || context == null)
            {
                throw new ArgumentNullException("Damage resolution requires a definition and context.");
            }

            if (context.Trigger == EffectTrigger.OnStatusTick)
            {
                this.ApplyStatusTickDamage(definition, context);
                return;
            }

            if (context.Trigger == EffectTrigger.OnDamageReceived)
            {
                this.ApplyRetaliationDamage(definition, context);
                return;
            }

            if (context.TargetUnit != null)
            {
                this.ApplyDamageToUnit(definition, context);
                return;
            }

            this.ApplyDamageToActor(definition, context);
        }

        public void ApplyHeal(EffectDefinition definition, EffectContext context)
        {
            if (definition == null || context == null)
            {
                throw new ArgumentNullException("Heal resolution requires a definition and context.");
            }

            if (context.TargetUnit != null)
            {
                this.ApplyHealToUnit(definition, context);
                return;
            }

            this.ApplyHealToActor(definition, context);
        }

        public void ApplyStatus(EffectDefinition definition, EffectContext context)
        {
            if (definition == null || context == null)
            {
                throw new ArgumentNullException("Status resolution requires a definition and context.");
            }

            if (!this.encounter.statuses)
            {
                return;
            }

            if (context.TargetUnit != null)
            {
                this.ApplyStatusToUnit(definition, context);
                return;
            }

            this.ApplyStatusToActor(definition, context);
        }

        public void ApplyTeleport(EffectDefinition definition, EffectContext context)
        {
            if (definition == null || context == null)
            {
                throw new ArgumentNullException("Teleport resolution requires a definition and context.");
            }

            if (!context.HasDestination)
            {
                return;
            }

            if (context.SourceUnit != null)
            {
                GridBoard teleportBoard = context.Board ?? this.board;
                if (teleportBoard != null)
                {
                    teleportBoard.Teleport(context.SourceUnit.uid, context.Destination);
                }
                else
                {
                    context.SourceUnit.cell = context.Destination;
                }

                if (context.Result != null)
                {
                    context.Result.hasTeleported = true;
                    string hostName = this.ResolveHostName(context);
                    context.Result.logs.Add($"{context.SourceUnit.Tag} uses {hostName}.");
                }

                return;
            }

            if (context.Source != null)
            {
                context.Source.SetCell(context.Destination);
                if (context.Result != null)
                {
                    context.Result.hasTeleported = true;
                }
            }
        }

        public void ApplyGainAP(EffectDefinition definition, EffectContext context)
        {
            if (definition == null || context == null)
            {
                throw new ArgumentNullException("GainAP resolution requires a definition and context.");
            }

            int amount = definition.Amount;
            if (amount == 0)
            {
                return;
            }

            if (context.SourceUnit != null)
            {
                context.SourceUnit.GainAP(amount);
                if (context.Result != null)
                {
                    context.Result.logs.Add($"{context.SourceUnit.Tag} gains {amount} AP.");
                }

                return;
            }

            if (context.Source != null)
            {
                context.Source.GainAP(amount);
            }
        }

        private void ApplyHitEffects(IReadOnlyList<EffectDef> effects, EffectContext context)
        {
            if (effects == null)
            {
                return;
            }

            for (int i = 0; i < effects.Count; i++)
            {
                if (context.TargetUnit != null && !context.TargetUnit.isAlive)
                {
                    break;
                }

                EffectDef effect = effects[i];
                if (effect == null || EffectFactory.IsSourceEffect(effect.type))
                {
                    continue;
                }

                this.ApplyEffect(EffectDefinition.FromDef("ability:" + i, effect), context);
            }
        }

        private void ApplyHitEffects(IReadOnlyList<EffectDefinition> effects, EffectContext context)
        {
            if (effects == null)
            {
                return;
            }

            for (int i = 0; i < effects.Count; i++)
            {
                if (context.TargetUnit != null && !context.TargetUnit.isAlive)
                {
                    break;
                }

                EffectDefinition effect = effects[i];
                if (effect == null || EffectFactory.IsSourceEffect(effect.Kind))
                {
                    continue;
                }

                this.ApplyEffect(effect, context);
            }
        }

        private void ApplySourceEffects(IReadOnlyList<EffectDef> effects, EffectContext context)
        {
            if (effects == null)
            {
                return;
            }

            for (int i = 0; i < effects.Count; i++)
            {
                EffectDef effect = effects[i];
                if (effect == null || !EffectFactory.IsSourceEffect(effect.type))
                {
                    continue;
                }

                this.ApplyEffect(EffectDefinition.FromDef("ability:" + i, effect), context);
            }
        }

        private void ApplyEffect(EffectDefinition definition, EffectContext context)
        {
            IEffect effect = EffectFactory.Create(definition, this);
            effect.Apply(context);
        }

        private void ApplyStatusTickDamage(EffectDefinition definition, EffectContext context)
        {
            int amount = definition.Min;
            Status status = context.Host as Status;
            if (status != null && status.Stacks > 1)
            {
                amount *= status.Stacks;
            }

            if (amount <= 0)
            {
                return;
            }

            if (context.TargetUnit != null)
            {
                if (!context.TargetUnit.isAlive)
                {
                    return;
                }

                context.TargetUnit.TrueDamage(amount);
                if (context.Result != null)
                {
                    UnitState source = context.SourceUnit ?? context.TargetUnit;
                    context.Result.logs.Add($"{source.Tag} {this.ResolveHostName(context)} hits {context.TargetUnit.Tag} for {amount}.");
                }

                return;
            }

            if (context.Target != null && context.Target.IsAlive)
            {
                context.Target.TrueDamage(amount);
                if (context.Result != null)
                {
                    Actor source = context.Source ?? context.Target;
                    context.Result.logs.Add($"{source.DisplayName} {this.ResolveHostName(context)} hits {context.Target.DisplayName} for {amount}.");
                }
            }
        }

        private void ApplyRetaliationDamage(EffectDefinition definition, EffectContext context)
        {
            int amount = definition.Amount > 0 ? definition.Amount : definition.Min;
            if (amount <= 0)
            {
                return;
            }

            if (context.TargetUnit != null)
            {
                if (!context.TargetUnit.isAlive)
                {
                    return;
                }

                int dealt = context.TargetUnit.TakeDamage(amount, true);
                if (context.Result != null)
                {
                    UnitState source = context.SourceUnit ?? context.TargetUnit;
                    context.Result.logs.Add($"{source.Tag} Retaliation hits {context.TargetUnit.Tag} for {dealt}.");
                }

                if (!context.TargetUnit.isAlive)
                {
                    context.OnKilled?.Invoke(context.TargetUnit, context.SourceUnit, context.Result);
                }

                return;
            }

            if (context.Target != null && context.Target.IsAlive)
            {
                context.Target.TakeDamage(amount);
            }
        }

        private void ApplyDamageToUnit(EffectDefinition definition, EffectContext context)
        {
            UnitState source = context.SourceUnit;
            UnitState target = context.TargetUnit;
            if (source == null || target == null || !target.isAlive)
            {
                return;
            }

            int raw = this.random.Range(definition.Min, definition.Max + 1) + source.StatOf(definition.Stat) / 2 + source.damageBonus;
            float multiplier = context.Multiplier * this.ResolveOutgoingMultiplier(source, target, context);
            bool critical = this.passives.RollCritical(source, this.random);
            if (critical)
            {
                multiplier *= 1.5f;
            }

            int dealt = target.TakeDamage(CombatRules.RoundHalfUp(raw * multiplier));
            if (context.Result != null)
            {
                string hostName = this.ResolveHostName(context);
                context.Result.logs.Add($"{source.Tag} {hostName} hits {target.Tag} for {dealt}{(critical ? " (critical)" : "")}.");
            }

            this.passives.AfterDamage(target, source, dealt, context.Result, context.OnKilled, this);
            if (!target.isAlive)
            {
                context.OnKilled?.Invoke(target, source, context.Result);
            }
        }

        private void ApplyHealToUnit(EffectDefinition definition, EffectContext context)
        {
            UnitState source = context.SourceUnit;
            UnitState target = context.TargetUnit;
            if (source == null || target == null)
            {
                return;
            }

            int raw = this.random.Range(definition.Min, definition.Max + 1) + source.StatOf(definition.Stat) / 2;
            float multiplier = this.ResolveHealMultiplier(context);
            int restored = target.HealBy(CombatRules.RoundHalfUp(raw * multiplier));
            if (context.Result != null)
            {
                string hostName = this.ResolveHostName(context);
                context.Result.logs.Add($"{source.Tag} {hostName} heals {target.Tag} for {restored}.");
            }

            AbilityDef ability = this.ResolveAbilityAdapter(context);
            if (ability != null)
            {
                this.passives.AfterAbility(source, ability, context.Result, this);
            }
        }

        private void ApplyStatusToUnit(EffectDefinition definition, EffectContext context)
        {
            UnitState source = context.SourceUnit;
            UnitState target = context.TargetUnit;
            if (source == null || target == null)
            {
                return;
            }

            int duration = definition.Duration + context.DurationBonus;
            target.AddStatus(definition.StatusId, duration, definition.Amount, source.uid);
            if (context.Result != null && this.catalog.Statuses.TryGetValue(definition.StatusId, out var status))
            {
                string hostName = this.ResolveHostName(context);
                context.Result.logs.Add($"{source.Tag} {hostName} applies {status.name} to {target.Tag}.");
            }
        }

        private void ApplyDamageToActor(EffectDefinition definition, EffectContext context)
        {
            Actor source = context.Source;
            Actor target = context.Target;
            if (source == null || target == null || !target.IsAlive)
            {
                return;
            }

            int raw = this.random.Range(definition.Min, definition.Max + 1) + source.StatOf(definition.Stat) / 2 + source.DamageBonus;
            int dealt = target.TakeDamage(CombatRules.RoundHalfUp(raw * context.Multiplier));
            if (context.Result != null)
            {
                context.Result.logs.Add($"{source.DisplayName} {this.ResolveHostName(context)} hits {target.DisplayName} for {dealt}.");
            }
        }

        private void ApplyHealToActor(EffectDefinition definition, EffectContext context)
        {
            Actor source = context.Source;
            Actor target = context.Target;
            if (source == null || target == null)
            {
                return;
            }

            int raw = this.random.Range(definition.Min, definition.Max + 1) + source.StatOf(definition.Stat) / 2;
            target.HealBy(CombatRules.RoundHalfUp(raw * context.Multiplier));
        }

        private void ApplyStatusToActor(EffectDefinition definition, EffectContext context)
        {
            Actor source = context.Source;
            Actor target = context.Target;
            if (source == null || target == null)
            {
                return;
            }

            if (!this.catalog.StatusTemplates.TryGetValue(definition.StatusId, out var template))
            {
                return;
            }

            int duration = definition.Duration + context.DurationBonus;
            target.AddStatus(template.Create(duration, definition.Amount, source.Uid));
        }

        private float ResolveOutgoingMultiplier(UnitState source, UnitState target, EffectContext context)
        {
            AbilityDef ability = this.ResolveAbilityAdapter(context);
            if (ability == null)
            {
                return 1f;
            }

            return this.passives.OutgoingDamageMultiplier(source, target, ability);
        }

        private float ResolveHealMultiplier(EffectContext context)
        {
            AbilityDef ability = this.ResolveAbilityAdapter(context);
            if (ability != null)
            {
                return ability.damageMult;
            }

            return context.Multiplier;
        }

        private string ResolveHostName(EffectContext context)
        {
            if (!string.IsNullOrEmpty(context.HostName))
            {
                return context.HostName;
            }

            AbilityDef ability = this.ResolveAbilityAdapter(context);
            if (ability != null && !string.IsNullOrEmpty(ability.name))
            {
                return ability.name;
            }

            return "effect";
        }

        private AbilityDef ResolveAbilityAdapter(EffectContext context)
        {
            AbilityDef ability = context.Host as AbilityDef;
            if (ability != null)
            {
                return ability;
            }

            Ability runtime = context.Host as Ability;
            if (runtime != null)
            {
                return runtime.ToAbilityDef();
            }

            return null;
        }

        private bool ShouldStop(EffectContext context)
        {
            if (context.TargetUnit != null)
            {
                return !context.TargetUnit.isAlive;
            }

            if (context.Target != null)
            {
                return !context.Target.IsAlive;
            }

            return false;
        }
    }
}
