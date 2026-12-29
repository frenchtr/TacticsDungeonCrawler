using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Conditions;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Domain.Characters
{
    /// <summary>
    /// Runtime character instance. Owns live combat state copied from a template at spawn.
    /// </summary>
    public sealed class Character : IGridOccupant
    {
        private readonly List<Ability> abilities = new List<Ability>();
        private readonly List<Item> items = new List<Item>();
        private readonly List<Condition> conditions = new List<Condition>();
        private readonly List<IAbilityModifierTemplate> perks = new List<IAbilityModifierTemplate>();
        private readonly List<IConditionTemplate> grantedConditions = new List<IConditionTemplate>();
        private readonly List<IItemTemplate> equipment = new List<IItemTemplate>();
        private readonly List<FloatCue> pendingFloats = new List<FloatCue>();
        private readonly ConditionRuntime conditionRuntime = new ConditionRuntime();

        public int Uid { get; }
        public ICharacterTemplate Template { get; }
        public string TemplateId => this.Template != null ? this.Template.Id : string.Empty;
        public string DisplayName { get; set; }
        public string Side { get; }
        public string PresetName { get; }
        public string Roles { get; }
        public string Ai { get; }
        public ColorRgba Color { get; }
        public float BodyScale { get; }
        public CellCoord Cell { get; private set; }
        public int Health { get; private set; }
        public int MaxHealth { get; private set; }
        public int Mana { get; private set; }
        public int MaxMana { get; private set; }
        public int Ap { get; private set; }
        public int MaxAp { get; private set; }
        public int Initiative { get; }
        public int MoveRange { get; private set; }
        public int AttackRange { get; private set; }
        public int Armor { get; private set; }
        public int MaxArmor { get; private set; }
        public int Power { get; private set; }
        public int Toughness { get; private set; }
        public int Speed { get; private set; }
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
        public bool IsKilled => !this.IsAlive;
        public bool IsDone { get; set; }
        public bool IsStunnedNow { get; private set; }
        public bool IsRootedNow { get; private set; }
        public bool HasUsedAbility { get; set; }
        public bool IsTelegraphPending { get; set; }
        public int MovedThisTurn { get; set; }
        public int TauntSourceUid { get; private set; }
        public EvaluatedLoadout Loadout { get; private set; }
        public IReadOnlyList<Ability> Abilities => this.abilities;
        public IReadOnlyList<Item> Items => this.items;
        public IReadOnlyList<Condition> Conditions => this.conditions;
        public IReadOnlyList<IConditionTemplate> GrantedConditions => this.grantedConditions;
        public IReadOnlyList<IItemTemplate> Equipment => this.equipment;
        public string Tag => $"<color=#{this.Color.ToHtmlRgb()}>{this.DisplayName}</color>";

        private GameCatalog catalog;
        private CombatRules rules;
        private CombatRandom random;
        private IEncounterTemplate encounter;
        private EffectResolver encounterEffects;
        private float damageScale = 1f;
        private float armorScale = 1f;
        private bool isFirstTurn = true;

        private Character(ICharacterTemplate definition, CharacterSpawn spawn)
        {
            this.Uid = spawn.Uid;
            this.Template = definition;
            this.DisplayName = definition.DisplayName;
            this.Side = spawn.Side;
            this.PresetName = definition.PresetName;
            this.Roles = definition.Roles;
            this.Ai = definition.Ai;
            this.Color = definition.Color;
            this.BodyScale = definition.BodyScale;
            this.Cell = spawn.Cell;
            this.Power = definition.Power;
            this.Toughness = definition.Toughness;
            this.Speed = definition.Speed;
            this.MaxArmor = CombatRules.RoundHalfUp(definition.Armor * spawn.Rules.armorScale);
            this.Armor = this.MaxArmor;
            this.MoveRange = definition.MoveRange;
            this.AttackRange = definition.AttackRange > 0 ? definition.AttackRange : 1;
            this.ApplySpeedActionPoints(spawn.Rules);
            this.Ap = CombatMath.Min(this.MaxAp, spawn.Rules.startAp + this.Speed);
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
            this.damageScale = this.Side == "party" ? spawn.Rules.partyMemberDamageScale : spawn.Rules.enemyStrength;

            int initiative = definition.Initiative + this.Speed;
            if (spawn.Random != null)
            {
                initiative += spawn.Random.Range(1, 5);
            }

            this.Initiative = initiative;
            this.GrantStartingContent(definition, spawn);
            this.ApplySpeedActionPoints(spawn.Rules);
            this.Ap = CombatMath.Min(this.MaxAp, spawn.Rules.startAp + this.Speed);
            this.MaxHealth = this.ResolveMaxHealth(definition, spawn.Rules);
            this.Health = this.MaxHealth;
            this.MaxMana = definition.MaxMana < 0 ? 0 : definition.MaxMana;
            this.Mana = this.MaxMana;
            this.IsAlive = true;
            this.EnsureInnateAbilities();
        }

        public static Character FromTemplate(ICharacterTemplate definition, CharacterSpawn spawn)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (spawn == null)
            {
                throw new ArgumentNullException(nameof(spawn));
            }

            return new Character(definition, spawn);
        }

        /// <summary>
        /// Binds the Combat Encounter Effect runner used for turn-start heals and Condition ticks.
        /// Bind this runner before <see cref="BeginTurn"/> when those Effects apply.
        /// </summary>
        public void BindEncounterEffects(EffectResolver effects)
        {
            this.encounterEffects = effects ?? throw new ArgumentNullException(nameof(effects));
        }

        public void SetHealth(int hp)
        {
            this.Health = hp < 0 ? 0 : hp;
            this.IsAlive = this.Health > 0;
        }

        public void SetMana(int mana)
        {
            if (mana < 0)
            {
                this.Mana = 0;
                return;
            }

            this.Mana = mana > this.MaxMana ? this.MaxMana : mana;
        }

        public void SetCell(CellCoord cell)
        {
            this.Cell = cell;
        }

        public void SetActionPoints(int ap)
        {
            this.Ap = ap;
        }

        public int StatOf(StatKind stat)
        {
            if (stat == StatKind.Power)
            {
                return this.Power;
            }

            if (stat == StatKind.Toughness)
            {
                return this.Toughness;
            }

            if (stat == StatKind.Speed)
            {
                return this.Speed;
            }

            return 0;
        }

        public int CurrentAttackRange()
        {
            if (this.Loadout != null)
            {
                for (int i = 0; i < this.Loadout.EquippedItems.Count; i++)
                {
                    IItemTemplate item = this.Loadout.EquippedItems[i];
                    if (item != null && item.SlotKind == EquipmentSlot.Weapon && item.Range > 0)
                    {
                        return item.Range;
                    }
                }
            }

            for (int i = 0; i < this.equipment.Count; i++)
            {
                IItemTemplate item = this.equipment[i];
                if (item != null && item.SlotKind == EquipmentSlot.Weapon && item.Range > 0)
                {
                    return item.Range;
                }
            }

            return this.AttackRange > 0 ? this.AttackRange : 1;
        }

        public void EnsureInnateAbilities()
        {
            if (this.catalog == null
                || this.catalog.AttackAbility == null
                || this.catalog.DefendAbility == null)
            {
                return;
            }

            this.InsertInnate(this.catalog.DefendAbility, 0, InnateAbilities.CreateDefendAbility(this.catalog));
            this.InsertInnate(this.catalog.AttackAbility, 0, InnateAbilities.CreateAttackAbility(this.catalog, this.CurrentAttackRange()));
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
                    if (ability == null || InnateAbilities.IsInnate(ability))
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
                if (ability == null || InnateAbilities.IsInnate(ability))
                {
                    continue;
                }

                Ability runtime = ability.Clone();
                AbilityComposition.ApplyMatchingModifiers(runtime, this.perks, "perk");
                this.abilities.Add(runtime);
            }

            this.EnsureInnateAbilities();
        }

        public void ApplyLoadout(EvaluatedLoadout evaluated, CombatRules combatRules)
        {
            if (evaluated == null)
            {
                throw new ArgumentNullException(nameof(evaluated));
            }

            this.Loadout = evaluated;
            this.Power = evaluated.Power;
            this.Toughness = evaluated.Toughness;
            this.Speed = evaluated.Speed;
            this.MaxArmor = CombatRules.RoundHalfUp(evaluated.Armor * this.armorScale);
            this.Armor = this.MaxArmor;
            this.MoveRange = evaluated.MoveRange;
            this.ApplySpeedActionPoints(combatRules ?? this.rules);
            this.Ap = this.MaxAp;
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
            this.grantedConditions.Clear();
            this.grantedConditions.AddRange(evaluated.GrantedConditions);
            this.perks.Clear();
            this.perks.AddRange(evaluated.AbilityPerks);
            this.equipment.Clear();
            this.equipment.AddRange(evaluated.EquippedItems);
            this.AttackRange = evaluated.AttackRange > 0 ? evaluated.AttackRange : this.AttackRange;
            this.RefreshAttackAbility();
            float healthScale = combatRules != null ? combatRules.partyMemberHealthScale : 1f;
            this.MaxHealth = CombatMath.Max(1, CombatRules.RoundHalfUp(evaluated.MaxHealth * healthScale));
            this.Health = this.MaxHealth;
            this.MaxMana = evaluated.MaxMana < 0 ? 0 : evaluated.MaxMana;
            if (this.Mana > this.MaxMana)
            {
                this.Mana = this.MaxMana;
            }

            this.RefillArmor();
        }

        public int GrantedConditionValue(Func<IConditionTemplate, int> selector)
        {
            for (int i = 0; i < this.grantedConditions.Count; i++)
            {
                int value = selector(this.grantedConditions[i]);
                if (value != 0)
                {
                    return value;
                }
            }

            return 0;
        }

        public string GrantedConditionName(Func<IConditionTemplate, int> selector)
        {
            for (int i = 0; i < this.grantedConditions.Count; i++)
            {
                if (selector(this.grantedConditions[i]) != 0)
                {
                    return this.grantedConditions[i].Name;
                }
            }

            return string.Empty;
        }

        public float GrantedConditionBonusVs(Character target)
        {
            if (target == null)
            {
                return 1f;
            }

            for (int i = 0; i < this.grantedConditions.Count; i++)
            {
                IConditionTemplate granted = this.grantedConditions[i];
                if (granted.BonusVsConditions == null)
                {
                    continue;
                }

                for (int j = 0; j < granted.BonusVsConditions.Length; j++)
                {
                    if (target.HasCondition(granted.BonusVsConditions[j]))
                    {
                        return granted.BonusMultiplier;
                    }
                }
            }

            return 1f;
        }

        public bool BeginTurn(bool useConditions)
        {
            if (!this.IsAlive)
            {
                return false;
            }

            if (this.isFirstTurn)
            {
                this.isFirstTurn = false;
                this.Ap = CombatMath.Min(this.MaxAp, this.rules.startAp + this.Speed);
            }
            else
            {
                this.Ap = CombatMath.Min(this.MaxAp, this.Ap + this.rules.apPerRound + this.Speed);
            }

            this.MovedThisTurn = 0;
            this.HasUsedAbility = false;
            this.IsDone = false;
            this.MomentumDamage = 0;
            for (int i = 0; i < this.abilities.Count; i++)
            {
                this.abilities[i].TickCooldown();
            }

            int regen = this.GrantedConditionValue(condition => condition.TurnStartHeal);
            if (regen > 0 && this.Health < this.MaxHealth)
            {
                this.ApplyHostHeal(regen, EffectTrigger.OnTurnStart, this.GrantedConditionName(condition => condition.TurnStartHeal));
            }

            this.RestoreTurnMana();

            this.IsStunnedNow = false;
            this.IsRootedNow = false;
            this.TauntSourceUid = 0;
            if (useConditions)
            {
                EffectResolver resolver = this.RequireEncounterEffects();
                this.conditionRuntime.BindTickDamage(this.conditions, resolver);
                ConditionTickResult tick = this.conditionRuntime.Tick(
                    this.conditions,
                    this,
                    this,
                    resolver,
                    (condition, damage) =>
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

        public bool SpendMana(int amount)
        {
            if (amount <= 0)
            {
                return true;
            }

            if (amount > this.Mana)
            {
                return false;
            }

            this.Mana -= amount;
            this.Float("-" + amount + " Mana", GameCatalog.Hex("6EB6FF"));
            return true;
        }

        public void GainAP(int amount)
        {
            this.Ap += amount;
            this.Float($"+{amount} AP", GameCatalog.Hex("FFD54A"));
        }

        public int ArmorValue()
        {
            int armor = this.Armor;
            armor += this.conditionRuntime.ArmorBonus(this.conditions);
            if (this.conditionRuntime.AppliesDefensiveArmorBonus(this.conditions))
            {
                armor += this.DefensiveArmorBonus;
            }

            return armor;
        }

        public void RefillArmor()
        {
            this.Armor = this.MaxArmor;
        }

        public float DamageMultiplier()
        {
            float multiplier = this.damageScale;
            multiplier *= this.conditionRuntime.OutgoingDamageMultiplier(this.conditions);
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
            if (!skipRetaliationGuard && this.BulwarkMultiplier < 1f && this.MaxHealth > 0 && (float)this.Health / this.MaxHealth >= this.BulwarkThreshold)
            {
                incoming = CombatMath.Max(1, CombatRules.RoundHalfUp(incoming * this.BulwarkMultiplier));
            }

            int armorAbsorbed = CombatMath.Min(this.Armor, incoming);
            this.Armor -= armorAbsorbed;
            int remaining = incoming - armorAbsorbed;
            int conditionMitigation = this.ArmorValue() - this.Armor;
            remaining = CombatMath.Max(0, remaining - conditionMitigation);
            int damage = remaining;
            int absorbed = 0;
            Condition absorbing = this.conditionRuntime.FindAbsorbingCondition(this.conditions);
            if (absorbing != null)
            {
                absorbed = this.conditionRuntime.AbsorbDamage(absorbing, damage);
                damage -= absorbed;
                if (absorbing.Amount <= 0)
                {
                    this.conditions.Remove(absorbing);
                }
            }

            this.Health -= damage;
            this.Float((damage > 0 ? "-" + damage : "Blocked") + (absorbed > 0 ? $" ({absorbed} absorbed)" : string.Empty),
                this.Side == "party" ? GameCatalog.Hex("FF5A5A") : ColorRgba.White);
            if (this.Health <= 0)
            {
                this.Die();
            }

            return damage;
        }

        public void TrueDamage(int amount)
        {
            this.Health -= amount;
            this.Float("-" + amount, GameCatalog.Hex("FF8A3D"));
            if (this.Health <= 0)
            {
                this.Die();
            }
        }

        public int HealBy(int amount)
        {
            int before = this.Health;
            this.Health = CombatMath.Min(this.MaxHealth, this.Health + amount);
            this.Float("+" + (this.Health - before), GameCatalog.Hex("7CFF9A"));
            return this.Health - before;
        }

        public int RestoreManaBy(int amount)
        {
            int before = this.Mana;
            this.Mana = CombatMath.Min(this.MaxMana, this.Mana + amount);
            int restored = this.Mana - before;
            this.Float("+" + restored + " Mana", GameCatalog.Hex("6EB6FF"));
            return restored;
        }

        private void RestoreTurnMana()
        {
            if (this.MaxMana <= 0 || this.rules == null)
            {
                return;
            }

            int restore = this.rules.manaTurnRestore;
            if (restore <= 0 || this.Mana >= this.MaxMana)
            {
                return;
            }

            int before = this.Mana;
            this.Mana = CombatMath.Min(this.MaxMana, this.Mana + restore);
            int restored = this.Mana - before;
            if (restored > 0)
            {
                this.Float("+" + restored + " Mana", GameCatalog.Hex("6EB6FF"));
            }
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

        public void AddCondition(Condition condition)
        {
            if (condition == null)
            {
                throw new ArgumentNullException(nameof(condition));
            }

            Condition existing = this.conditionRuntime.Find(this.conditions, condition.Template);
            if (existing != null)
            {
                existing.Refresh(condition.Duration, condition.Amount, condition.SourceUid);
                return;
            }

            this.conditions.Add(condition);
        }

        public void AddCondition(IConditionTemplate template, int duration, int amount, int sourceUid)
        {
            if (template == null)
            {
                return;
            }

            this.conditionRuntime.Apply(this.conditions, template, duration, amount, sourceUid);
            this.Float(template.Name, template.Color);
        }

        public Condition ApplyCondition(IConditionTemplate definition, int duration, int amount, int sourceUid)
        {
            return this.ApplyCondition(definition, duration, amount, sourceUid, null, null);
        }

        public Condition ApplyCondition(
            IConditionTemplate definition,
            int duration,
            int amount,
            int sourceUid,
            Character source,
            EffectResolver resolver)
        {
            Condition applied = this.conditionRuntime.Apply(this.conditions, definition, duration, amount, sourceUid);
            this.conditionRuntime.InvokeApplyEffects(applied, source, this, resolver);
            return applied;
        }

        public bool HasCondition(IConditionTemplate template)
        {
            return this.conditionRuntime.Find(this.conditions, template) != null;
        }

        public bool HasHide()
        {
            return this.conditionRuntime.ReadFlags(this.conditions).GrantsHide;
        }

        public bool HasMovementPrevention()
        {
            return this.conditionRuntime.ReadFlags(this.conditions).PreventsMovement;
        }

        public bool HasForcedTarget()
        {
            return this.conditionRuntime.ReadFlags(this.conditions).ForcesTarget;
        }

        public bool IsControlled()
        {
            return this.conditionRuntime.ReadFlags(this.conditions).IsControlled;
        }

        public void RemoveHide()
        {
            this.conditionRuntime.RemoveWhere(this.conditions, condition => condition.GrantsHide);
        }

        public void RemoveCondition(IConditionTemplate template)
        {
            this.conditionRuntime.RemoveWhere(this.conditions, condition => condition != null && TemplateIdentity<IConditionTemplate>.Same(condition.Template, template));
        }

        public ConditionControlFlags ReadConditionFlags()
        {
            return this.conditionRuntime.ReadFlags(this.conditions);
        }

        public ConditionTickResult TickConditions(
            Character source,
            EffectResolver resolver,
            Action<Condition, int> applyCompatibilityTickDamage)
        {
            this.conditionRuntime.BindTickDamage(this.conditions, resolver);
            return this.conditionRuntime.Tick(this.conditions, this, source, resolver, applyCompatibilityTickDamage);
        }

        public void RemoveConditions(Func<Condition, bool> predicate)
        {
            this.conditionRuntime.RemoveWhere(this.conditions, predicate);
        }

        public void AddMomentum(int amount)
        {
            this.MomentumDamage += amount;
        }

        public string ConditionLine()
        {
            var parts = new List<string>();
            for (int i = 0; i < this.conditions.Count; i++)
            {
                Condition runtime = this.conditions[i];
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
            string text = $"<b>{this.Tag}</b>  <color=#B8B0A0>{this.PresetName}</color>\n" +
                    $"Health {this.Health}/{this.MaxHealth}   AP {this.Ap}/{this.MaxAp}   Armor {this.Armor}/{this.MaxArmor}\n" +
                    $"Power {this.Power}  Toughness {this.Toughness}  Speed {this.Speed}   Init {this.Initiative}";
            string statusLine = this.ConditionLine();
            if (statusLine != string.Empty)
            {
                text += "\n" + statusLine;
            }

            if (this.equipment.Count > 0)
            {
                var names = new List<string>();
                for (int i = 0; i < this.equipment.Count; i++)
                {
                    if (this.equipment[i] != null)
                    {
                        names.Add(this.equipment[i].Name);
                    }
                }

                text += "\n<color=#B8B0A0>Equipment: " + string.Join(", ", names) + "</color>";
            }

            for (int i = 0; i < this.grantedConditions.Count; i++)
            {
                IConditionTemplate granted = this.grantedConditions[i];
                text += $"\n<color=#FFD54A>{granted.Name}</color>: {granted.Description}";
            }

            return text;
        }

        public List<FloatCue> DrainFloats()
        {
            var copy = new List<FloatCue>(this.pendingFloats);
            this.pendingFloats.Clear();
            return copy;
        }

        public CharacterSnapshot CreateSnapshot()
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

            var statusSnapshots = new ConditionSnapshot[this.conditions.Count];
            for (int i = 0; i < this.conditions.Count; i++)
            {
                statusSnapshots[i] = this.conditions[i].CreateSnapshot();
            }

            var grantedConditionNames = new string[this.grantedConditions.Count];
            for (int i = 0; i < this.grantedConditions.Count; i++)
            {
                grantedConditionNames[i] = this.grantedConditions[i].Name;
            }

            return new CharacterSnapshot(
                this.Uid,
                this.TemplateId,
                this.DisplayName,
                this.Side,
                this.PresetName,
                this.Roles,
                this.Color,
                this.BodyScale,
                this.Cell,
                this.Health,
                this.MaxHealth,
                this.Mana,
                this.MaxMana,
                this.Ap,
                this.MaxAp,
                this.Initiative,
                this.MoveRange,
                this.AttackRange,
                this.Armor,
                this.MaxArmor,
                this.ArmorValue(),
                this.Power,
                this.Toughness,
                this.Speed,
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
                this.IsDone,
                this.ConditionLine(),
                grantedConditionNames,
                abilitySnapshots,
                itemSnapshots,
                statusSnapshots);
        }

        private int ResolveMaxHealth(ICharacterTemplate definition, CombatRules rules)
        {
            if (this.Side == "party")
            {
                return CombatMath.Max(1, CombatRules.RoundHalfUp((12 + this.Toughness * 4) * rules.partyMemberHealthScale));
            }

            return CombatMath.Max(1, CombatRules.RoundHalfUp(definition.BaseHealth * rules.enemyStrength));
        }

        private void GrantStartingContent(ICharacterTemplate definition, CharacterSpawn spawn)
        {
            if (spawn.Catalog == null)
            {
                return;
            }

            bool applySupports = false;
            bool grantEquipment = true;
            bool grantInnateConditions = false;

            for (int i = 0; i < definition.Abilities.Length; i++)
            {
                IAbilityLoadout loadout = definition.Abilities[i];
                if (loadout == null || loadout.Ability == null)
                {
                    continue;
                }

                Ability ability = loadout.Ability.Create();
                if (applySupports && loadout.Supports != null)
                {
                    var linked = new List<IAbilityModifierTemplate>();
                    for (int s = 0; s < loadout.Supports.Length; s++)
                    {
                        IAbilityModifierTemplate modifier = spawn.Catalog.ModifierFor(loadout.Supports[s]);
                        if (modifier != null)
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
                for (int i = 0; i < definition.Equipment.Length; i++)
                {
                    IItemTemplate itemTemplate = definition.Equipment[i];
                    if (itemTemplate == null)
                    {
                        continue;
                    }

                    Item item = itemTemplate.Create();
                    this.items.Add(item);
                    this.equipment.Add(itemTemplate);
                    this.Power += item.Power;
                    this.Toughness += item.Toughness;
                    this.Speed += item.Speed;
                    this.MaxArmor += CombatRules.RoundHalfUp(item.Armor * this.armorScale);
                    this.Armor = this.MaxArmor;
                    if (item.Perk != null && item.Perk.HasPerk && item.PerkKind == EquipmentPerkKind.AbilityMod)
                    {
                        this.perks.Add(ToModifier(item));
                    }
                }
            }

            if (grantInnateConditions)
            {
                for (int i = 0; i < definition.Conditions.Length; i++)
                {
                    IConditionTemplate condition = definition.Conditions[i];
                    if (condition != null)
                    {
                        this.grantedConditions.Add(condition);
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

        private void InsertInnate(IAbilityTemplate template, int index, Ability ability)
        {
            for (int i = 0; i < this.abilities.Count; i++)
            {
                if (TemplateIdentity<IAbilityTemplate>.Same(this.abilities[i].Template, template))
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
                if (!InnateAbilities.IsInnate(this.abilities[i]) || !TemplateIdentity<IAbilityTemplate>.Same(this.abilities[i].Template, this.catalog.AttackAbility))
                {
                    continue;
                }

                this.abilities[i] = InnateAbilities.CreateAttackAbility(this.catalog, this.CurrentAttackRange());
                return;
            }
        }

        private void ApplySpeedActionPoints(CombatRules combatRules)
        {
            CombatRules rules = combatRules ?? this.rules;
            int maxAp = rules != null ? rules.maxAp : 6;
            this.MaxAp = CombatMath.Max(1, maxAp + this.Speed);
        }

        private void Die()
        {
            this.IsAlive = false;
            this.Health = 0;
        }

        private EffectResolver RequireEncounterEffects()
        {
            if (this.encounterEffects == null)
            {
                throw new InvalidOperationException("Character turn start requires the Combat Encounter Effect runner.");
            }

            return this.encounterEffects;
        }

        private void ApplyHostHeal(int amount, EffectTrigger trigger, string hostName)
        {
            EffectResolver resolver = this.RequireEncounterEffects();
            var heal = new CatalogEffectTemplate(hostName + ":heal", EffectKind.Heal, amount, amount, 0, 0, StatKind.None, null);
            EffectContext context = EffectContext.ForCharacter(
                this,
                this,
                hostName,
                trigger,
                1f,
                null,
                CellCoord.None,
                false,
                resolver.Grid,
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
