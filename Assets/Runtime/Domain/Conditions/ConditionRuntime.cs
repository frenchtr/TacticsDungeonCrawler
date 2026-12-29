using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;

namespace Tactics.Runtime.Domain.Conditions
{
    /// <summary>
    /// Applies, stacks, ticks, and queries runtime Condition entities.
    /// </summary>
    public sealed class ConditionRuntime
    {
        public const int MaxStacks = 3;

        public Condition Apply(
            IDictionary<IConditionTemplate, Condition> conditions,
            IConditionTemplate definition,
            int duration,
            int amount,
            int sourceUid)
        {
            if (conditions == null)
            {
                throw new ArgumentNullException(nameof(conditions));
            }

            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            Condition existing = this.Find(conditions, definition);
            if (existing != null)
            {
                existing.Refresh(duration, amount, sourceUid);
                return existing;
            }

            Condition created = definition.Create(duration, amount, sourceUid);
            conditions[definition] = created;
            return created;
        }

        public Condition Apply(
            IList<Condition> conditions,
            IConditionTemplate definition,
            int duration,
            int amount,
            int sourceUid)
        {
            if (conditions == null)
            {
                throw new ArgumentNullException(nameof(conditions));
            }

            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            Condition existing = this.Find(conditions, definition);
            if (existing != null)
            {
                existing.Refresh(duration, amount, sourceUid);
                return existing;
            }

            Condition created = definition.Create(duration, amount, sourceUid);
            conditions.Add(created);
            return created;
        }

        public void InvokeApplyEffects(
            Condition condition,
            Character source,
            Character target,
            EffectResolver resolver)
        {
            if (condition == null || condition.ApplyEffects.Count == 0)
            {
                return;
            }

            EffectContext context = ConditionEffectDispatch.CreateContext(source, target, condition, EffectTrigger.OnConditionApply);
            ConditionEffectDispatch.Apply(condition.ApplyEffects, context, resolver);
        }

        public void BindTickDamage(Condition condition, EffectResolver resolver)
        {
            if (condition == null || resolver == null || condition.TickDamage <= 0 || condition.TickEffects.Count > 0)
            {
                return;
            }

            IEffectTemplate definition = new CatalogEffectTemplate(
                condition.TemplateId + ":tick",
                EffectKind.Damage,
                condition.TickDamage,
                condition.TickDamage,
                0,
                condition.TickDamage,
                StatKind.None,
                null);
            condition.BindTickEffects(new IEffect[] { resolver.CreateEffect(definition) });
        }

        public void BindTickDamage(IEnumerable<Condition> conditions, EffectResolver resolver)
        {
            if (conditions == null)
            {
                return;
            }

            foreach (Condition condition in conditions)
            {
                this.BindTickDamage(condition, resolver);
            }
        }

        public ConditionTickResult Tick(
            IList<Condition> conditions,
            Character host,
            Character source,
            EffectResolver resolver,
            Action<Condition, int> applyCompatibilityTickDamage)
        {
            if (conditions == null)
            {
                throw new ArgumentNullException(nameof(conditions));
            }

            int tickDamage = 0;
            for (int i = 0; i < conditions.Count; i++)
            {
                Condition condition = conditions[i];
                if (condition == null)
                {
                    continue;
                }

                tickDamage += this.TickOne(condition, host, source, resolver, applyCompatibilityTickDamage);
            }

            ConditionControlFlags flags = this.ReadFlags(conditions);
            var expired = new List<string>();
            for (int i = conditions.Count - 1; i >= 0; i--)
            {
                Condition condition = conditions[i];
                if (condition == null)
                {
                    conditions.RemoveAt(i);
                    continue;
                }

                if (condition.TickDuration())
                {
                    expired.Add(condition.TemplateId);
                    conditions.RemoveAt(i);
                }
            }

            return new ConditionTickResult(tickDamage, flags, expired);
        }

        public ConditionTickResult Tick(
            IDictionary<IConditionTemplate, Condition> conditions,
            Character host,
            Character source,
            EffectResolver resolver,
            Action<Condition, int> applyCompatibilityTickDamage)
        {
            if (conditions == null)
            {
                throw new ArgumentNullException(nameof(conditions));
            }

            var list = new List<Condition>(conditions.Values);
            int tickDamage = 0;
            for (int i = 0; i < list.Count; i++)
            {
                Condition condition = list[i];
                if (condition == null)
                {
                    continue;
                }

                tickDamage += this.TickOne(condition, host, source, resolver, applyCompatibilityTickDamage);
            }

            ConditionControlFlags flags = this.ReadFlags(list);
            var expired = new List<string>();
            var keys = new List<IConditionTemplate>(conditions.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                IConditionTemplate id = keys[i];
                if (!conditions.TryGetValue(id, out Condition condition) || condition == null)
                {
                    conditions.Remove(id);
                    continue;
                }

                if (condition.TickDuration())
                {
                    expired.Add(condition.TemplateId);
                    conditions.Remove(id);
                }
            }

            return new ConditionTickResult(tickDamage, flags, expired);
        }

        public ConditionControlFlags ReadFlags(IEnumerable<Condition> conditions)
        {
            if (conditions == null)
            {
                return ConditionControlFlags.None;
            }

            bool preventsActions = false;
            bool preventsMovement = false;
            bool forcesTarget = false;
            int forcedTargetSourceUid = 0;
            bool grantsHide = false;
            foreach (Condition condition in conditions)
            {
                if (condition == null)
                {
                    continue;
                }

                if (condition.PreventsActions)
                {
                    preventsActions = true;
                }

                if (condition.PreventsMovement)
                {
                    preventsMovement = true;
                }

                if (condition.ForcesTarget)
                {
                    forcesTarget = true;
                    if (forcedTargetSourceUid == 0 && condition.SourceUid > 0)
                    {
                        forcedTargetSourceUid = condition.SourceUid;
                    }
                }

                if (condition.GrantsHide)
                {
                    grantsHide = true;
                }
            }

            return new ConditionControlFlags(
                preventsActions,
                preventsMovement,
                forcesTarget,
                forcedTargetSourceUid,
                grantsHide);
        }

        public int ArmorBonus(IEnumerable<Condition> conditions)
        {
            int armor = 0;
            if (conditions == null)
            {
                return armor;
            }

            foreach (Condition condition in conditions)
            {
                if (condition != null && condition.ArmorBonus > 0)
                {
                    armor += condition.ArmorBonus;
                }
            }

            return armor;
        }

        public bool AppliesDefensiveArmorBonus(IEnumerable<Condition> conditions)
        {
            if (conditions == null)
            {
                return false;
            }

            foreach (Condition condition in conditions)
            {
                if (condition != null && condition.AppliesDefensiveArmorBonus)
                {
                    return true;
                }
            }

            return false;
        }

        public float OutgoingDamageMultiplier(IEnumerable<Condition> conditions)
        {
            float multiplier = 1f;
            if (conditions == null)
            {
                return multiplier;
            }

            foreach (Condition condition in conditions)
            {
                if (condition != null && condition.ModifiesOutgoingDamage)
                {
                    multiplier *= condition.DamageMultiplier;
                }
            }

            return multiplier;
        }

        public Condition FindAbsorbingCondition(IEnumerable<Condition> conditions)
        {
            if (conditions == null)
            {
                return null;
            }

            foreach (Condition condition in conditions)
            {
                if (condition != null && condition.AbsorbsDamage && condition.Amount > 0)
                {
                    return condition;
                }
            }

            return null;
        }

        public int AbsorbDamage(Condition condition, int damage)
        {
            if (condition == null || !condition.AbsorbsDamage || damage <= 0)
            {
                return 0;
            }

            return condition.Absorb(damage);
        }

        public void RemoveWhere(IList<Condition> conditions, Func<Condition, bool> predicate)
        {
            if (conditions == null || predicate == null)
            {
                return;
            }

            for (int i = conditions.Count - 1; i >= 0; i--)
            {
                Condition condition = conditions[i];
                if (condition != null && predicate(condition))
                {
                    conditions.RemoveAt(i);
                }
            }
        }

        public void RemoveWhere(IDictionary<IConditionTemplate, Condition> conditions, Func<Condition, bool> predicate)
        {
            if (conditions == null || predicate == null)
            {
                return;
            }

            var keys = new List<IConditionTemplate>(conditions.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                IConditionTemplate id = keys[i];
                if (conditions.TryGetValue(id, out Condition condition) && condition != null && predicate(condition))
                {
                    conditions.Remove(id);
                }
            }
        }

        public Condition Find(IList<Condition> conditions, IConditionTemplate template)
        {
            if (conditions == null || template == null)
            {
                return null;
            }

            for (int i = 0; i < conditions.Count; i++)
            {
                Condition condition = conditions[i];
                if (condition != null && SameTemplate(condition.Template, template))
                {
                    return condition;
                }
            }

            return null;
        }

        public Condition Find(IDictionary<IConditionTemplate, Condition> conditions, IConditionTemplate template)
        {
            if (conditions == null || template == null)
            {
                return null;
            }

            foreach (Condition condition in conditions.Values)
            {
                if (condition != null && SameTemplate(condition.Template, template))
                {
                    return condition;
                }
            }

            return null;
        }

        private static bool SameTemplate(IConditionTemplate left, IConditionTemplate right)
        {
            return TemplateIdentity<IConditionTemplate>.Same(left, right);
        }

        private int TickOne(
            Condition condition,
            Character host,
            Character source,
            EffectResolver resolver,
            Action<Condition, int> applyCompatibilityTickDamage)
        {
            if (condition.TickEffects.Count > 0 && resolver != null && host != null)
            {
                EffectContext context = ConditionEffectDispatch.CreateContext(
                    source,
                    host,
                    condition,
                    EffectTrigger.OnConditionTick,
                    resolver.Grid);
                ConditionEffectDispatch.Apply(condition.TickEffects, context, resolver);
                return 0;
            }

            int damage = condition.CompatibilityTickDamage();
            if (damage > 0 && applyCompatibilityTickDamage != null)
            {
                applyCompatibilityTickDamage(condition, damage);
            }

            return damage;
        }
    }
}
