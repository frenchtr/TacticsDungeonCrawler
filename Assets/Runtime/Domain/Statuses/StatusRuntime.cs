using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Entities;
using Tactics.Runtime.Domain.Templates;

namespace Tactics.Runtime.Domain.Statuses
{
    /// <summary>
    /// Applies, stacks, ticks, and queries runtime Status entities.
    /// </summary>
    public sealed class StatusRuntime
    {
        public const int MaxStacks = 3;

        public Status Apply(
            IDictionary<string, Status> statuses,
            StatusDefinition definition,
            int duration,
            int amount,
            int sourceUid)
        {
            if (statuses == null)
            {
                throw new ArgumentNullException(nameof(statuses));
            }

            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (statuses.TryGetValue(definition.Id, out Status existing))
            {
                existing.Refresh(duration, amount, sourceUid);
                return existing;
            }

            Status created = definition.Create(duration, amount, sourceUid);
            statuses[definition.Id] = created;
            return created;
        }

        public Status Apply(
            IList<Status> statuses,
            StatusDefinition definition,
            int duration,
            int amount,
            int sourceUid)
        {
            if (statuses == null)
            {
                throw new ArgumentNullException(nameof(statuses));
            }

            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            Status existing = this.Find(statuses, definition.Id);
            if (existing != null)
            {
                existing.Refresh(duration, amount, sourceUid);
                return existing;
            }

            Status created = definition.Create(duration, amount, sourceUid);
            statuses.Add(created);
            return created;
        }

        public void InvokeApplyEffects(
            Status status,
            Actor source,
            Actor target,
            EffectResolver resolver)
        {
            if (status == null || status.ApplyEffects.Count == 0)
            {
                return;
            }

            EffectContext context = StatusEffectDispatch.CreateContext(source, target, status, EffectTrigger.OnStatusApply);
            StatusEffectDispatch.Apply(status.ApplyEffects, context, resolver);
        }

        public void BindTickDamage(Status status, EffectResolver resolver)
        {
            if (status == null || resolver == null || status.TickDamage <= 0 || status.TickEffects.Count > 0)
            {
                return;
            }

            EffectDefinition definition = new EffectDefinition(
                status.TemplateId + ":tick",
                EffectKind.Damage,
                status.TickDamage,
                status.TickDamage,
                0,
                status.TickDamage,
                StatKind.None,
                string.Empty);
            status.BindTickEffects(new IEffect[] { resolver.CreateEffect(definition) });
        }

        public void BindTickDamage(IEnumerable<Status> statuses, EffectResolver resolver)
        {
            if (statuses == null)
            {
                return;
            }

            foreach (Status status in statuses)
            {
                this.BindTickDamage(status, resolver);
            }
        }

        public StatusTickResult Tick(
            IList<Status> statuses,
            Actor host,
            Actor source,
            EffectResolver resolver,
            Action<Status, int> applyCompatibilityTickDamage)
        {
            return this.Tick(statuses, host, source, null, null, resolver, applyCompatibilityTickDamage);
        }

        public StatusTickResult Tick(
            IList<Status> statuses,
            Actor host,
            Actor source,
            UnitState unitHost,
            UnitState unitSource,
            EffectResolver resolver,
            Action<Status, int> applyCompatibilityTickDamage)
        {
            if (statuses == null)
            {
                throw new ArgumentNullException(nameof(statuses));
            }

            int tickDamage = 0;
            for (int i = 0; i < statuses.Count; i++)
            {
                Status status = statuses[i];
                if (status == null)
                {
                    continue;
                }

                tickDamage += this.TickOne(status, host, source, unitHost, unitSource, resolver, applyCompatibilityTickDamage);
            }

            StatusControlFlags flags = this.ReadFlags(statuses);
            var expired = new List<string>();
            for (int i = statuses.Count - 1; i >= 0; i--)
            {
                Status status = statuses[i];
                if (status == null)
                {
                    statuses.RemoveAt(i);
                    continue;
                }

                if (status.TickDuration())
                {
                    expired.Add(status.TemplateId);
                    statuses.RemoveAt(i);
                }
            }

            return new StatusTickResult(tickDamage, flags, expired);
        }

        public StatusTickResult Tick(
            IDictionary<string, Status> statuses,
            Actor host,
            Actor source,
            EffectResolver resolver,
            Action<Status, int> applyCompatibilityTickDamage)
        {
            if (statuses == null)
            {
                throw new ArgumentNullException(nameof(statuses));
            }

            return this.Tick(statuses, host, source, null, null, resolver, applyCompatibilityTickDamage);
        }

        public StatusTickResult Tick(
            IDictionary<string, Status> statuses,
            UnitState unitHost,
            EffectResolver resolver,
            Action<Status, int> applyCompatibilityTickDamage)
        {
            return this.Tick(statuses, null, null, unitHost, unitHost, resolver, applyCompatibilityTickDamage);
        }

        public StatusTickResult Tick(
            IDictionary<string, Status> statuses,
            Actor host,
            Actor source,
            UnitState unitHost,
            UnitState unitSource,
            EffectResolver resolver,
            Action<Status, int> applyCompatibilityTickDamage)
        {
            if (statuses == null)
            {
                throw new ArgumentNullException(nameof(statuses));
            }

            var list = new List<Status>(statuses.Values);
            int tickDamage = 0;
            for (int i = 0; i < list.Count; i++)
            {
                Status status = list[i];
                if (status == null)
                {
                    continue;
                }

                tickDamage += this.TickOne(status, host, source, unitHost, unitSource, resolver, applyCompatibilityTickDamage);
            }

            StatusControlFlags flags = this.ReadFlags(list);
            var expired = new List<string>();
            var keys = new List<string>(statuses.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                string id = keys[i];
                if (!statuses.TryGetValue(id, out Status status) || status == null)
                {
                    statuses.Remove(id);
                    continue;
                }

                if (status.TickDuration())
                {
                    expired.Add(status.TemplateId);
                    statuses.Remove(id);
                }
            }

            return new StatusTickResult(tickDamage, flags, expired);
        }

        public StatusControlFlags ReadFlags(IEnumerable<Status> statuses)
        {
            if (statuses == null)
            {
                return StatusControlFlags.None;
            }

            bool preventsActions = false;
            bool preventsMovement = false;
            bool forcesTarget = false;
            int forcedTargetSourceUid = 0;
            bool grantsStealth = false;
            foreach (Status status in statuses)
            {
                if (status == null)
                {
                    continue;
                }

                if (status.PreventsActions)
                {
                    preventsActions = true;
                }

                if (status.PreventsMovement)
                {
                    preventsMovement = true;
                }

                if (status.ForcesTarget)
                {
                    forcesTarget = true;
                    if (forcedTargetSourceUid == 0 && status.SourceUid > 0)
                    {
                        forcedTargetSourceUid = status.SourceUid;
                    }
                }

                if (status.GrantsStealth)
                {
                    grantsStealth = true;
                }
            }

            return new StatusControlFlags(
                preventsActions,
                preventsMovement,
                forcesTarget,
                forcedTargetSourceUid,
                grantsStealth);
        }

        public int ArmorBonus(IEnumerable<Status> statuses)
        {
            int armor = 0;
            if (statuses == null)
            {
                return armor;
            }

            foreach (Status status in statuses)
            {
                if (status != null && status.ArmorBonus > 0)
                {
                    armor += status.ArmorBonus;
                }
            }

            return armor;
        }

        public bool AppliesDefensiveArmorBonus(IEnumerable<Status> statuses)
        {
            if (statuses == null)
            {
                return false;
            }

            foreach (Status status in statuses)
            {
                if (status != null && status.AppliesDefensiveArmorBonus)
                {
                    return true;
                }
            }

            return false;
        }

        public float OutgoingDamageMultiplier(IEnumerable<Status> statuses)
        {
            float multiplier = 1f;
            if (statuses == null)
            {
                return multiplier;
            }

            foreach (Status status in statuses)
            {
                if (status != null && status.ModifiesOutgoingDamage)
                {
                    multiplier *= status.DamageMultiplier;
                }
            }

            return multiplier;
        }

        public Status FindAbsorbingStatus(IEnumerable<Status> statuses)
        {
            if (statuses == null)
            {
                return null;
            }

            foreach (Status status in statuses)
            {
                if (status != null && status.AbsorbsDamage && status.Amount > 0)
                {
                    return status;
                }
            }

            return null;
        }

        public int AbsorbDamage(Status status, int damage)
        {
            if (status == null || !status.AbsorbsDamage || damage <= 0)
            {
                return 0;
            }

            return status.Absorb(damage);
        }

        public void RemoveWhere(IList<Status> statuses, Func<Status, bool> predicate)
        {
            if (statuses == null || predicate == null)
            {
                return;
            }

            for (int i = statuses.Count - 1; i >= 0; i--)
            {
                Status status = statuses[i];
                if (status != null && predicate(status))
                {
                    statuses.RemoveAt(i);
                }
            }
        }

        public void RemoveWhere(IDictionary<string, Status> statuses, Func<Status, bool> predicate)
        {
            if (statuses == null || predicate == null)
            {
                return;
            }

            var keys = new List<string>(statuses.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                string id = keys[i];
                if (statuses.TryGetValue(id, out Status status) && status != null && predicate(status))
                {
                    statuses.Remove(id);
                }
            }
        }

        public Status Find(IList<Status> statuses, string templateId)
        {
            if (statuses == null || string.IsNullOrEmpty(templateId))
            {
                return null;
            }

            for (int i = 0; i < statuses.Count; i++)
            {
                Status status = statuses[i];
                if (status != null && status.TemplateId == templateId)
                {
                    return status;
                }
            }

            return null;
        }

        private int TickOne(
            Status status,
            Actor host,
            Actor source,
            UnitState unitHost,
            UnitState unitSource,
            EffectResolver resolver,
            Action<Status, int> applyCompatibilityTickDamage)
        {
            if (status.TickEffects.Count > 0 && resolver != null && (host != null || unitHost != null))
            {
                EffectContext context = unitHost != null
                    ? StatusEffectDispatch.CreateUnitContext(unitSource, unitHost, status, EffectTrigger.OnStatusTick)
                    : StatusEffectDispatch.CreateContext(source, host, status, EffectTrigger.OnStatusTick);
                StatusEffectDispatch.Apply(status.TickEffects, context, resolver);
                return 0;
            }

            int damage = status.CompatibilityTickDamage();
            if (damage > 0 && applyCompatibilityTickDamage != null)
            {
                applyCompatibilityTickDamage(status, damage);
            }

            return damage;
        }
    }
}
