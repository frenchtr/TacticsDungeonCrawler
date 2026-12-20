using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Builds;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Passives;
using Tactics.Runtime.Domain.Statuses;

namespace Tactics.Runtime.Domain.Actors
{
    /// <summary>
    /// Runtime actor instance. Owns live combat state copied from a template at spawn.
    /// </summary>
    public sealed class Actor
    {
        private readonly List<Ability> abilities = new List<Ability>();
        private readonly List<Item> items = new List<Item>();
        private readonly List<Status> statuses = new List<Status>();
        private readonly List<IAbilityModifierTemplate> perks = new List<IAbilityModifierTemplate>();
        private readonly List<IPassiveTemplate> passives = new List<IPassiveTemplate>();
        private readonly List<string> gearIds = new List<string>();
        private readonly List<FloatCue> pendingFloats = new List<FloatCue>();
        private readonly StatusRuntime statusRuntime = new StatusRuntime();

        public int Uid { get; }
        public string TemplateId { get; }
        public string DisplayName { get; set; }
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
        public int MomentumDamage { get; private set; }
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
        public bool IsDone { get; set; }
        public bool IsStunnedNow { get; private set; }
        public bool IsRootedNow { get; private set; }
        public bool HasUsedSpell { get; set; }
        public bool IsTelegraphPending { get; set; }
        public int MovedThisTurn { get; set; }
        public int TauntSourceUid { get; private set; }
        public CharacterBuild Build { get; private set; }
        public IReadOnlyList<Ability> Abilities => this.abilities;
        public IReadOnlyList<Item> Items => this.items;
        public IReadOnlyList<Status> Statuses => this.statuses;
        public IReadOnlyList<IPassiveTemplate> Passives => this.passives;
        public IReadOnlyList<string> GearIds => this.gearIds;
        public string Tag => $"<color=#{this.Color.ToHtmlRgb()}>{this.DisplayName}</color>";

        private GameCatalog catalog;
        private CombatRules rules;
        private CombatRandom random;
        private IEncounterTemplate encounter;
        private float damageScale = 1f;
        private float armorScale = 1f;
        private bool isFirstTurn = true;

        private Actor(IActorTemplate definition, ActorSpawn spawn)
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
            this.catalog = spawn.Catalog as GameCatalog;
            this.rules = spawn.Rules;
            this.random = spawn.Random;
            this.encounter = spawn.Encounter;
            this.armorScale = spawn.Rules.armorScale;
            this.damageScale = this.IsHero ? spawn.Rules.heroDamageScale : spawn.Rules.enemyStrength;

            int initiative = definition.Initiative;
            if (spawn.Random != null)
            {
                initiative += spawn.Random.Range(1, 5);
            }

            this.Initiative = initiative;
            this.GrantStartingContent(definition, spawn);
            this.MaxHp = this.ResolveMaxHp(definition, spawn.Rules);
            this.Hp = this.MaxHp;
            this.IsAlive = true;
            this.EnsureInnateAbilities();
        }

        public static Actor FromTemplate(IActorTemplate definition, ActorSpawn spawn)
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

        public int CurrentAttackRange()
        {
            if (this.Build != null)
            {
                for (int i = 0; i < this.Build.EquippedItems.Count; i++)
                {
                    IItemTemplate item = this.Build.EquippedItems[i];
                    if (item != null && item.SlotKind == EquipmentSlot.Weapon && item.Range > 0)
                    {
                        return item.Range;
                    }
                }
            }

            for (int i = 0; i < this.gearIds.Count; i++)
            {
                if (this.catalog != null
                    && this.catalog.ItemTemplates.TryGetValue(this.gearIds[i], out IItemTemplate item)
                    && item.SlotKind == EquipmentSlot.Weapon
                    && item.Range > 0)
                {
                    return item.Range;
                }
            }

            return this.AttackRange > 0 ? this.AttackRange : 1;
        }

        public void EnsureInnateAbilities()
        {
            if (this.catalog == null
                || !this.catalog.AbilityTemplates.ContainsKey(InnateAbilities.AttackId)
                || !this.catalog.AbilityTemplates.ContainsKey(InnateAbilities.DefendId))
            {
                return;
            }

            this.InsertInnate(InnateAbilities.DefendId, 0, InnateAbilities.CreateDefendAbility(this.catalog));
            this.InsertInnate(InnateAbilities.AttackId, 0, InnateAbilities.CreateAttackAbility(this.catalog, this.CurrentAttackRange()));
            this.RefreshAttackAbility();
        }

        public void ReplaceAbilities(IReadOnlyList<Ability> granted)
        {
            this.abilities.Clear();
            if (granted != null)
            {
                for (int i = 0; i < granted.Count; i++)
                {
                    Ability ability = granted[i];
                    if (ability == null || InnateAbilities.IsInnate(ability.TemplateId))
                    {
                        continue;
                    }

                    this.abilities.Add(ability);
                }
            }

            this.EnsureInnateAbilities();
        }

        public void AppendAbilities(IReadOnlyList<Ability> granted)
        {
            if (granted == null)
            {
                return;
            }

            for (int i = 0; i < granted.Count; i++)
            {
                Ability ability = granted[i];
                if (ability == null || InnateAbilities.IsInnate(ability.TemplateId))
                {
                    continue;
                }

                Ability runtime = ability.Clone();
                AbilityComposition.ApplyMatchingModifiers(runtime, this.perks, "perk");
                this.abilities.Add(runtime);
            }

            this.EnsureInnateAbilities();
        }

        public void ApplyBuild(CharacterBuild evaluated, CombatRules combatRules)
        {
            if (evaluated == null)
            {
                throw new ArgumentNullException(nameof(evaluated));
            }

            this.Build = evaluated;
            this.Str = evaluated.Str;
            this.Dex = evaluated.Dex;
            this.Int = evaluated.Int;
            this.Con = evaluated.Con;
            this.Wis = evaluated.Wis;
            this.Armor = evaluated.Armor;
            this.MoveRange = evaluated.MoveRange;
            this.CritChance = evaluated.CritChance;
            this.DamageBonus = evaluated.DamageBonus;
            this.RetaliationDamage = evaluated.RetaliationDamage;
            this.MomentumBonus = evaluated.MomentumBonus;
            this.RenewalHeal = evaluated.RenewalHeal;
            this.AfterHealSelf = evaluated.AfterHealSelf;
            this.AfterHealAp = evaluated.AfterHealAp;
            this.DefensiveArmorBonus = evaluated.DefensiveArmorBonus;
            this.OpportunistMultiplier = evaluated.OpportunistMult;
            this.ControlledDamageMultiplier = evaluated.ControlledDamageMult;
            this.ExecutionerMultiplier = evaluated.ExecutionerMult;
            this.LowHealthDamageMultiplier = evaluated.LowHealthDamageMult;
            this.BulwarkThreshold = evaluated.BulwarkThreshold;
            this.BulwarkMultiplier = evaluated.BulwarkMult;
            this.passives.Clear();
            this.passives.AddRange(evaluated.Passives);
            this.perks.Clear();
            this.perks.AddRange(evaluated.AbilityPerks);
            this.gearIds.Clear();
            this.gearIds.AddRange(evaluated.EquipmentIds);
            this.AttackRange = evaluated.AttackRange > 0 ? evaluated.AttackRange : this.AttackRange;
            this.RefreshAttackAbility();
            float healthScale = combatRules != null ? combatRules.heroHealthScale : 1f;
            this.MaxHp = CombatMath.Max(1, CombatRules.RoundHalfUp(evaluated.MaxHp * healthScale));
            this.Hp = this.MaxHp;
        }

        public int PassiveValue(Func<IPassiveTemplate, int> selector)
        {
            for (int i = 0; i < this.passives.Count; i++)
            {
                int value = selector(this.passives[i]);
                if (value != 0)
                {
                    return value;
                }
            }

            return 0;
        }

        public string PassiveName(Func<IPassiveTemplate, int> selector)
        {
            for (int i = 0; i < this.passives.Count; i++)
            {
                if (selector(this.passives[i]) != 0)
                {
                    return this.passives[i].Name;
                }
            }

            return string.Empty;
        }

        public float PassiveBonusVs(Actor target)
        {
            if (target == null)
            {
                return 1f;
            }

            for (int i = 0; i < this.passives.Count; i++)
            {
                IPassiveTemplate passive = this.passives[i];
                if (passive.BonusVsStatusIds == null)
                {
                    continue;
                }

                for (int j = 0; j < passive.BonusVsStatusIds.Length; j++)
                {
                    if (target.HasStatus(passive.BonusVsStatusIds[j]))
                    {
                        return passive.BonusMultiplier;
                    }
                }
            }

            return 1f;
        }

        public bool BeginTurn(bool useStatuses)
        {
            if (!this.IsAlive)
            {
                return false;
            }

            if (this.isFirstTurn)
            {
                this.isFirstTurn = false;
                this.Ap = CombatMath.Min(this.MaxAp, this.rules.startAp);
            }
            else
            {
                this.Ap = CombatMath.Min(this.MaxAp, this.Ap + this.rules.apPerRound);
            }

            this.MovedThisTurn = 0;
            this.HasUsedSpell = false;
            this.IsDone = false;
            this.MomentumDamage = 0;
            for (int i = 0; i < this.abilities.Count; i++)
            {
                this.abilities[i].TickCooldown();
            }

            int regen = this.PassiveValue(passive => passive.TurnStartHeal);
            if (regen > 0 && this.Hp < this.MaxHp)
            {
                this.ApplyHostHeal(regen, EffectTrigger.OnTurnStart, this.PassiveName(passive => passive.TurnStartHeal));
            }

            this.IsStunnedNow = false;
            this.IsRootedNow = false;
            this.TauntSourceUid = 0;
            if (useStatuses)
            {
                EffectResolver resolver = this.CreateStatusEffectResolver();
                this.statusRuntime.BindTickDamage(this.statuses, resolver);
                StatusTickResult tick = this.statusRuntime.Tick(
                    this.statuses,
                    this,
                    this,
                    resolver,
                    (status, damage) =>
                    {
                        if (this.IsAlive)
                        {
                            this.TrueDamage(damage);
                        }
                    });

                if (!this.IsAlive)
                {
                    return false;
                }

                this.IsStunnedNow = tick.Flags.PreventsActions;
                this.IsRootedNow = tick.Flags.PreventsMovement;
                this.TauntSourceUid = tick.Flags.ForcedTargetSourceUid;
            }

            return true;
        }

        public bool SpendAP(int amount)
        {
            if (amount > this.Ap)
            {
                return false;
            }

            this.Ap -= amount;
            return true;
        }

        public void GainAP(int amount)
        {
            this.Ap += amount;
            this.Float($"+{amount} AP", GameCatalog.Hex("FFD54A"));
        }

        public int ArmorValue()
        {
            int armor = CombatRules.RoundHalfUp(this.Armor * this.armorScale);
            armor += this.statusRuntime.ArmorBonus(this.statuses);
            if (this.statusRuntime.AppliesDefensiveArmorBonus(this.statuses))
            {
                armor += this.DefensiveArmorBonus;
            }

            return armor;
        }

        public float DamageMultiplier()
        {
            float multiplier = this.damageScale;
            multiplier *= this.statusRuntime.OutgoingDamageMultiplier(this.statuses);
            return multiplier;
        }

        public int TakeDamage(int amount)
        {
            return this.TakeDamage(amount, false);
        }

        public int TakeDamage(int amount, bool skipRetaliationGuard)
        {
            if (!this.IsAlive)
            {
                return 0;
            }

            int incoming = amount;
            if (!skipRetaliationGuard && this.BulwarkMultiplier < 1f && this.MaxHp > 0 && (float)this.Hp / this.MaxHp >= this.BulwarkThreshold)
            {
                incoming = CombatMath.Max(1, CombatRules.RoundHalfUp(incoming * this.BulwarkMultiplier));
            }

            int damage = CombatMath.Max(1, incoming - this.ArmorValue());
            int absorbed = 0;
            Status absorbing = this.statusRuntime.FindAbsorbingStatus(this.statuses);
            if (absorbing != null)
            {
                absorbed = this.statusRuntime.AbsorbDamage(absorbing, damage);
                damage -= absorbed;
                if (absorbing.Amount <= 0)
                {
                    this.statuses.Remove(absorbing);
                }
            }

            this.Hp -= damage;
            this.Float((damage > 0 ? "-" + damage : "Blocked") + (absorbed > 0 ? $" ({absorbed} absorbed)" : string.Empty),
                this.IsHero ? GameCatalog.Hex("FF5A5A") : ColorRgba.White);
            if (this.Hp <= 0)
            {
                this.Die();
            }

            return damage;
        }

        public void TrueDamage(int amount)
        {
            this.Hp -= amount;
            this.Float("-" + amount, GameCatalog.Hex("FF8A3D"));
            if (this.Hp <= 0)
            {
                this.Die();
            }
        }

        public int HealBy(int amount)
        {
            int before = this.Hp;
            this.Hp = CombatMath.Min(this.MaxHp, this.Hp + amount);
            this.Float("+" + (this.Hp - before), GameCatalog.Hex("7CFF9A"));
            return this.Hp - before;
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

        public void AddStatus(string id, int duration, int amount, int sourceUid)
        {
            if (this.catalog == null || !this.catalog.StatusTemplates.TryGetValue(id, out IStatusTemplate template))
            {
                return;
            }

            Status applied = this.statusRuntime.Apply(this.statuses, template, duration, amount, sourceUid);
            this.Float(template.Name, template.Color);
        }

        public Status ApplyStatus(IStatusTemplate definition, int duration, int amount, int sourceUid)
        {
            return this.ApplyStatus(definition, duration, amount, sourceUid, null, null);
        }

        public Status ApplyStatus(
            IStatusTemplate definition,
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

        public bool HasStealth()
        {
            return this.statusRuntime.ReadFlags(this.statuses).GrantsStealth;
        }

        public bool HasMovementPrevention()
        {
            return this.statusRuntime.ReadFlags(this.statuses).PreventsMovement;
        }

        public bool HasForcedTarget()
        {
            return this.statusRuntime.ReadFlags(this.statuses).ForcesTarget;
        }

        public bool IsControlled()
        {
            return this.statusRuntime.ReadFlags(this.statuses).IsControlled;
        }

        public void RemoveStealth()
        {
            this.statusRuntime.RemoveWhere(this.statuses, status => status.GrantsStealth);
        }

        public void RemoveStatus(string id)
        {
            this.statusRuntime.RemoveWhere(this.statuses, status => status.TemplateId == id);
        }

        public StatusControlFlags ReadStatusFlags()
        {
            return this.statusRuntime.ReadFlags(this.statuses);
        }

        public StatusTickResult TickStatuses(
            Actor source,
            EffectResolver resolver,
            Action<Status, int> applyCompatibilityTickDamage)
        {
            this.statusRuntime.BindTickDamage(this.statuses, resolver);
            return this.statusRuntime.Tick(this.statuses, this, source, resolver, applyCompatibilityTickDamage);
        }

        public void RemoveStatuses(Func<Status, bool> predicate)
        {
            this.statusRuntime.RemoveWhere(this.statuses, predicate);
        }

        public void AddMomentum(int amount)
        {
            this.MomentumDamage += amount;
        }

        public string StatusLine()
        {
            var parts = new List<string>();
            for (int i = 0; i < this.statuses.Count; i++)
            {
                Status runtime = this.statuses[i];
                string text = runtime.Name;
                if (runtime.AbsorbsDamage)
                {
                    text += " " + runtime.Amount;
                }

                if (runtime.CanStack && runtime.Stacks > 1)
                {
                    text += " x" + runtime.Stacks;
                }

                parts.Add($"<color=#{runtime.Color.ToHtmlRgb()}>{text}</color>");
            }

            if (this.IsTelegraphPending)
            {
                parts.Add("<color=#FF4040>Winding up!</color>");
            }

            return string.Join(" ", parts);
        }

        public string Describe()
        {
            string text = $"<b>{this.Tag}</b>  <color=#B8B0A0>{this.ClassName}</color>\n" +
                    $"HP {this.Hp}/{this.MaxHp}   AP {this.Ap}/{this.MaxAp}   Armor {this.ArmorValue()}\n" +
                    $"STR {this.Str}  DEX {this.Dex}  INT {this.Int}  CON {this.Con}  WIS {this.Wis}   Init {this.Initiative}";
            string statusLine = this.StatusLine();
            if (statusLine != string.Empty)
            {
                text += "\n" + statusLine;
            }

            if (this.gearIds.Count > 0 && this.catalog != null)
            {
                var names = new List<string>();
                for (int i = 0; i < this.gearIds.Count; i++)
                {
                    if (this.catalog.ItemTemplates.TryGetValue(this.gearIds[i], out IItemTemplate item))
                    {
                        names.Add(item.Name);
                    }
                }

                text += "\n<color=#B8B0A0>Gear: " + string.Join(", ", names) + "</color>";
            }

            for (int i = 0; i < this.passives.Count; i++)
            {
                IPassiveTemplate passive = this.passives[i];
                text += $"\n<color=#FFD54A>{passive.Name}</color>: {passive.Description}";
            }

            return text;
        }

        public List<FloatCue> DrainFloats()
        {
            var copy = new List<FloatCue>(this.pendingFloats);
            this.pendingFloats.Clear();
            return copy;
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

            var passiveNames = new string[this.passives.Count];
            for (int i = 0; i < this.passives.Count; i++)
            {
                passiveNames[i] = this.passives[i].Name;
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
                this.ArmorValue(),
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
                this.IsDone,
                this.StatusLine(),
                passiveNames,
                abilitySnapshots,
                itemSnapshots,
                statusSnapshots);
        }

        private int ResolveMaxHp(IActorTemplate definition, CombatRules rules)
        {
            if (definition.IsHero)
            {
                return CombatMath.Max(1, CombatRules.RoundHalfUp((12 + this.Con * 4) * rules.heroHealthScale));
            }

            return CombatMath.Max(1, CombatRules.RoundHalfUp(definition.BaseHp * rules.enemyStrength));
        }

        private void GrantStartingContent(IActorTemplate definition, ActorSpawn spawn)
        {
            if (spawn.Catalog == null)
            {
                return;
            }

            bool applySupports = spawn.Encounter != null && spawn.Encounter.Supports;
            bool grantEquipment = spawn.Encounter == null || spawn.Encounter.Equipment;
            bool grantPassives = spawn.Encounter != null && spawn.Encounter.Passives && (spawn.Encounter == null || !spawn.Encounter.Builds);

            for (int i = 0; i < definition.Abilities.Length; i++)
            {
                IAbilityLoadout loadout = definition.Abilities[i];
                if (loadout == null || string.IsNullOrEmpty(loadout.AbilityId))
                {
                    continue;
                }

                if (!spawn.Catalog.AbilityTemplates.TryGetValue(loadout.AbilityId, out IAbilityTemplate abilityTemplate))
                {
                    continue;
                }

                Ability ability = abilityTemplate.Create();
                if (applySupports && loadout.SupportIds != null)
                {
                    var linked = new List<IAbilityModifierTemplate>();
                    for (int s = 0; s < loadout.SupportIds.Length; s++)
                    {
                        if (spawn.Catalog.ModifierTemplates.TryGetValue(loadout.SupportIds[s], out IAbilityModifierTemplate modifier))
                        {
                            linked.Add(modifier);
                        }
                    }

                    AbilityComposition.ApplyMatchingModifiers(ability, linked, "support");
                }

                this.abilities.Add(ability);
            }

            if (grantEquipment)
            {
                for (int i = 0; i < definition.EquipmentIds.Length; i++)
                {
                    string itemId = definition.EquipmentIds[i];
                    if (!spawn.Catalog.ItemTemplates.TryGetValue(itemId, out IItemTemplate itemTemplate))
                    {
                        continue;
                    }

                    Item item = itemTemplate.Create();
                    this.items.Add(item);
                    this.gearIds.Add(itemId);
                    this.Str += item.Str;
                    this.Dex += item.Dex;
                    this.Int += item.Int;
                    this.Con += item.Con;
                    this.Wis += item.Wis;
                    this.Armor += item.Armor;
                    if (item.Perk != null && item.Perk.HasPerk && item.PerkKind == EquipmentPerkKind.AbilityMod)
                    {
                        this.perks.Add(ToModifier(item));
                    }
                }
            }

            if (grantPassives)
            {
                for (int i = 0; i < definition.PassiveIds.Length; i++)
                {
                    if (spawn.Catalog.PassiveTemplates.TryGetValue(definition.PassiveIds[i], out IPassiveTemplate passive))
                    {
                        this.passives.Add(passive);
                    }
                }
            }
        }

        private static IAbilityModifierTemplate ToModifier(Item item)
        {
            IEffectTemplate added = item.Perk.Effects.Count > 0 ? item.Perk.Effects[0] : null;
            return new CatalogAbilityModifierTemplate(
                item.TemplateId,
                item.Perk.Name,
                item.Perk.Description,
                item.Perk.Requires,
                item.Perk.AbilityActionPoints,
                item.Perk.Range,
                item.Perk.AreaRadius,
                item.Perk.Projectiles,
                item.Perk.Duration,
                item.Perk.DamageMultiplier,
                added);
        }

        private void InsertInnate(string abilityId, int index, Ability ability)
        {
            for (int i = 0; i < this.abilities.Count; i++)
            {
                if (this.abilities[i].TemplateId == abilityId)
                {
                    return;
                }
            }

            int insertAt = index < this.abilities.Count ? index : this.abilities.Count;
            this.abilities.Insert(insertAt, ability);
        }

        private void RefreshAttackAbility()
        {
            for (int i = 0; i < this.abilities.Count; i++)
            {
                if (this.abilities[i].TemplateId != InnateAbilities.AttackId)
                {
                    continue;
                }

                this.abilities[i] = InnateAbilities.CreateAttackAbility(this.catalog, this.CurrentAttackRange());
                return;
            }
        }

        private void Die()
        {
            this.IsAlive = false;
            this.Hp = 0;
        }

        private EffectResolver CreateStatusEffectResolver()
        {
            if (this.catalog == null || this.encounter == null || this.random == null)
            {
                return null;
            }

            return new EffectResolver(this.encounter, this.catalog, this.random);
        }

        private void ApplyHostHeal(int amount, EffectTrigger trigger, string hostName)
        {
            EffectResolver resolver = this.CreateStatusEffectResolver();
            if (resolver == null)
            {
                this.HealBy(amount);
                return;
            }

            var heal = new CatalogEffectTemplate(hostName + ":heal", EffectKind.Heal, amount, amount, 0, 0, StatKind.None, string.Empty);
            EffectContext context = EffectContext.ForActor(
                this,
                this,
                hostName,
                trigger,
                1f,
                null,
                HexCoord.None,
                false,
                null,
                0,
                hostName,
                null);
            resolver.ApplyEffects(new IEffectTemplate[] { heal }, context);
        }

        private void Float(string text, ColorRgba color)
        {
            this.pendingFloats.Add(new FloatCue { uid = this.Uid, text = text, color = color });
        }
    }
}
