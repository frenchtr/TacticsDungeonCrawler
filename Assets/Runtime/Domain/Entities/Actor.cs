using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Snapshots;
using Tactics.Runtime.Domain.Statuses;
using Tactics.Runtime.Domain.Templates;

namespace Tactics.Runtime.Domain.Entities
{
    /// <summary>
    /// Runtime actor instance. Owns live combat state copied from a template at spawn.
    /// </summary>
    public sealed class Actor
    {
        private readonly List<Ability> abilities = new List<Ability>();
        private readonly List<Item> items = new List<Item>();
        private readonly List<Status> statuses = new List<Status>();
        private readonly StatusRuntime statusRuntime = new StatusRuntime();

        public int Uid { get; }
        public string TemplateId { get; }
        public string DisplayName { get; }
        public string Team { get; }
        public string ClassName { get; }
        public string Roles { get; }
        public string Ai { get; }
        public ColorRgba Color { get; }
        public float BodyScale { get; }
        public HexCoord Cell { get; private set; }
        public int Hp { get; private set; }
        public int MaxHp { get; private set; }
        public int Ap { get; private set; }
        public int MaxAp { get; }
        public int Initiative { get; }
        public int MoveRange { get; private set; }
        public int AttackRange { get; private set; }
        public int Armor { get; private set; }
        public int Str { get; private set; }
        public int Dex { get; private set; }
        public int Int { get; private set; }
        public int Con { get; private set; }
        public int Wis { get; private set; }
        public int CritChance { get; private set; }
        public int DamageBonus { get; private set; }
        public int RetaliationDamage { get; private set; }
        public int MomentumBonus { get; private set; }
        public int RenewalHeal { get; private set; }
        public int AfterHealSelf { get; private set; }
        public int AfterHealAp { get; private set; }
        public int DefensiveArmorBonus { get; private set; }
        public float OpportunistMultiplier { get; private set; }
        public float ControlledDamageMultiplier { get; private set; }
        public float ExecutionerMultiplier { get; private set; }
        public float LowHealthDamageMultiplier { get; private set; }
        public float BulwarkThreshold { get; private set; }
        public float BulwarkMultiplier { get; private set; }
        public bool IsAlive { get; private set; }
        public bool IsHero { get; }
        public IReadOnlyList<Ability> Abilities => this.abilities;
        public IReadOnlyList<Item> Items => this.items;
        public IReadOnlyList<Status> Statuses => this.statuses;

        private Actor(ActorDefinition definition, ActorSpawn spawn)
        {
            this.Uid = spawn.Uid;
            this.TemplateId = definition.Id;
            this.DisplayName = definition.DisplayName;
            this.Team = spawn.Team;
            this.ClassName = definition.ClassName;
            this.Roles = definition.Roles;
            this.Ai = definition.Ai;
            this.Color = definition.Color;
            this.BodyScale = definition.BodyScale;
            this.Cell = spawn.Cell;
            this.IsHero = definition.IsHero;
            this.Str = definition.Str;
            this.Dex = definition.Dex;
            this.Int = definition.Int;
            this.Con = definition.Con;
            this.Wis = definition.Wis;
            this.Armor = definition.Armor;
            this.MoveRange = definition.MoveRange;
            this.AttackRange = definition.AttackRange > 0 ? definition.AttackRange : 1;
            this.MaxAp = CombatMath.Max(1, spawn.Rules.maxAp);
            this.Ap = CombatMath.Min(this.MaxAp, spawn.Rules.startAp);
            this.OpportunistMultiplier = 1f;
            this.ControlledDamageMultiplier = 1f;
            this.ExecutionerMultiplier = 1f;
            this.LowHealthDamageMultiplier = 1f;
            this.BulwarkMultiplier = 1f;

            int initiative = definition.Initiative;
            if (spawn.Random != null)
            {
                initiative += spawn.Random.Range(1, 5);
            }

            this.Initiative = initiative;
            this.MaxHp = ResolveMaxHp(definition, spawn.Rules);
            this.Hp = this.MaxHp;
            this.IsAlive = true;
            this.GrantStartingContent(definition, spawn);
        }

        public static Actor FromTemplate(ActorDefinition definition, ActorSpawn spawn)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (spawn == null)
            {
                throw new ArgumentNullException(nameof(spawn));
            }

            return new Actor(definition, spawn);
        }

        public void SetHp(int hp)
        {
            this.Hp = hp < 0 ? 0 : hp;
            this.IsAlive = this.Hp > 0;
        }

        public void SetCell(HexCoord cell)
        {
            this.Cell = cell;
        }

        public void SetActionPoints(int ap)
        {
            this.Ap = ap;
        }

        public int StatOf(StatKind stat)
        {
            if (stat == StatKind.Str)
            {
                return this.Str;
            }

            if (stat == StatKind.Dex)
            {
                return this.Dex;
            }

            if (stat == StatKind.Int)
            {
                return this.Int;
            }

            if (stat == StatKind.Con)
            {
                return this.Con;
            }

            if (stat == StatKind.Wis)
            {
                return this.Wis;
            }

            return 0;
        }

        public int TakeDamage(int amount)
        {
            if (!this.IsAlive)
            {
                return 0;
            }

            int dealt = CombatMath.Max(1, amount - this.Armor);
            this.SetHp(this.Hp - dealt);
            return dealt;
        }

        public void TrueDamage(int amount)
        {
            if (!this.IsAlive || amount <= 0)
            {
                return;
            }

            this.SetHp(this.Hp - amount);
        }

        public int HealBy(int amount)
        {
            int before = this.Hp;
            int restored = this.Hp + amount;
            if (restored > this.MaxHp)
            {
                restored = this.MaxHp;
            }

            this.SetHp(restored);
            return this.Hp - before;
        }

        public void GainAP(int amount)
        {
            this.SetActionPoints(this.Ap + amount);
        }

        public void AddAbility(Ability ability)
        {
            if (ability == null)
            {
                throw new ArgumentNullException(nameof(ability));
            }

            this.abilities.Add(ability);
        }

        public void AddItem(Item item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            this.items.Add(item);
        }

        public void AddStatus(Status status)
        {
            if (status == null)
            {
                throw new ArgumentNullException(nameof(status));
            }

            Status existing = this.statusRuntime.Find(this.statuses, status.TemplateId);
            if (existing != null)
            {
                existing.Refresh(status.Duration, status.Amount, status.SourceUid);
                return;
            }

            this.statuses.Add(status);
        }

        public Status ApplyStatus(StatusDefinition definition, int duration, int amount, int sourceUid)
        {
            return this.ApplyStatus(definition, duration, amount, sourceUid, null, null);
        }

        public Status ApplyStatus(
            StatusDefinition definition,
            int duration,
            int amount,
            int sourceUid,
            Actor source,
            EffectResolver resolver)
        {
            Status applied = this.statusRuntime.Apply(this.statuses, definition, duration, amount, sourceUid);
            this.statusRuntime.InvokeApplyEffects(applied, source, this, resolver);
            return applied;
        }

        public bool HasStatus(string templateId)
        {
            return this.statusRuntime.Find(this.statuses, templateId) != null;
        }

        public StatusControlFlags ReadStatusFlags()
        {
            return this.statusRuntime.ReadFlags(this.statuses);
        }

        public StatusTickResult TickStatuses(
            Actor source,
            EffectResolver resolver,
            System.Action<Status, int> applyCompatibilityTickDamage)
        {
            this.statusRuntime.BindTickDamage(this.statuses, resolver);
            return this.statusRuntime.Tick(this.statuses, this, source, resolver, applyCompatibilityTickDamage);
        }

        public void RemoveStatuses(System.Func<Status, bool> predicate)
        {
            this.statusRuntime.RemoveWhere(this.statuses, predicate);
        }

        public ActorSnapshot CreateSnapshot()
        {
            var abilitySnapshots = new AbilitySnapshot[this.abilities.Count];
            for (int i = 0; i < this.abilities.Count; i++)
            {
                abilitySnapshots[i] = this.abilities[i].CreateSnapshot();
            }

            var itemSnapshots = new ItemSnapshot[this.items.Count];
            for (int i = 0; i < this.items.Count; i++)
            {
                itemSnapshots[i] = this.items[i].CreateSnapshot();
            }

            var statusSnapshots = new StatusSnapshot[this.statuses.Count];
            for (int i = 0; i < this.statuses.Count; i++)
            {
                statusSnapshots[i] = this.statuses[i].CreateSnapshot();
            }

            return new ActorSnapshot(
                this.Uid,
                this.TemplateId,
                this.DisplayName,
                this.Team,
                this.ClassName,
                this.Roles,
                this.Color,
                this.Cell,
                this.Hp,
                this.MaxHp,
                this.Ap,
                this.MaxAp,
                this.Initiative,
                this.MoveRange,
                this.AttackRange,
                this.Armor,
                this.Str,
                this.Dex,
                this.Int,
                this.Con,
                this.Wis,
                this.CritChance,
                this.DamageBonus,
                this.RetaliationDamage,
                this.MomentumBonus,
                this.RenewalHeal,
                this.AfterHealSelf,
                this.AfterHealAp,
                this.DefensiveArmorBonus,
                this.OpportunistMultiplier,
                this.ControlledDamageMultiplier,
                this.ExecutionerMultiplier,
                this.LowHealthDamageMultiplier,
                this.BulwarkThreshold,
                this.BulwarkMultiplier,
                this.IsAlive,
                this.IsHero,
                abilitySnapshots,
                itemSnapshots,
                statusSnapshots);
        }

        private static int ResolveMaxHp(ActorDefinition definition, CombatRules rules)
        {
            if (definition.IsHero)
            {
                return CombatMath.Max(1, CombatRules.RoundHalfUp((12 + definition.Con * 4) * rules.heroHealthScale));
            }

            return CombatMath.Max(1, CombatRules.RoundHalfUp(definition.BaseHp * rules.enemyStrength));
        }

        private void GrantStartingContent(ActorDefinition definition, ActorSpawn spawn)
        {
            if (spawn.Catalog == null)
            {
                return;
            }

            for (int i = 0; i < definition.Abilities.Length; i++)
            {
                AbilityLoadoutDefinition loadout = definition.Abilities[i];
                if (loadout == null || string.IsNullOrEmpty(loadout.AbilityId))
                {
                    continue;
                }

                if (spawn.Catalog.AbilityTemplates.TryGetValue(loadout.AbilityId, out var abilityTemplate))
                {
                    this.abilities.Add(abilityTemplate.Create());
                }
            }

            bool grantEquipment = spawn.Encounter == null || spawn.Encounter.Equipment;
            if (!grantEquipment)
            {
                return;
            }

            for (int i = 0; i < definition.EquipmentIds.Length; i++)
            {
                string itemId = definition.EquipmentIds[i];
                if (spawn.Catalog.ItemTemplates.TryGetValue(itemId, out var itemTemplate))
                {
                    this.items.Add(itemTemplate.Create());
                }
            }
        }
    }
}
