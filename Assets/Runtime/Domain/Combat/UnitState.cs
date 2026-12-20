using System;
using System.Collections.Generic;
using System.Linq;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Builds;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Orbs;
using Tactics.Runtime.Domain.Passives;
using Tactics.Runtime.Domain.Statuses;

namespace Tactics.Runtime.Domain.Combat
{
    public class UnitState
    {
        public int uid;
        public string displayName;
        public string team;
        public string defId;
        public string className;
        public string roles;
        public string ai;
        public ColorRgba color;
        public int hp;
        public int maxHp;
        public int ap;
        public int maxAp;
        public int initiative;
        public int moveRange;
        public int attackRange = 1;
        public int movedThisTurn;
        public int armor;
        public int str;
        public int dex;
        public int intl;
        public int con;
        public int wis;
        public int critChance;
        public int damageBonus;
        public int retaliationDamage;
        public int momentumGain;
        public int momentumDamage;
        public int renewalHeal;
        public int afterHealSelf;
        public int afterHealAp;
        public int defensiveArmorBonus;
        public float opportunistMult = 1f;
        public float controlledWeaponMult = 1f;
        public float executionerMult = 1f;
        public float lowHealthWeaponMult = 1f;
        public float bulwarkThreshold;
        public float bulwarkMult = 1f;
        public CharacterBuild build;
        public HexCoord cell;
        public bool isAlive = true;
        public bool isDone;
        public bool isStunnedNow;
        public bool isRootedNow;
        public bool hasUsedSpell;
        public bool isTelegraphPending;
        public int tauntSourceUid;
        public float bodyScale = 1f;

        public readonly Dictionary<string, StatusState> statuses = new Dictionary<string, StatusState>();
        private readonly Dictionary<string, Status> runtimeStatuses = new Dictionary<string, Status>();
        public readonly List<AbilityDef> abilities = new List<AbilityDef>();
        public readonly List<int> cooldowns = new List<int>();
        public readonly List<ModDef> perks = new List<ModDef>();
        public readonly List<PassiveDef> passives = new List<PassiveDef>();
        public readonly List<string> gearIds = new List<string>();
        public readonly List<FloatCue> pendingFloats = new List<FloatCue>();

        public bool IsHero => this.team == "hero";

        public string Tag => $"<color=#{this.color.ToHtmlRgb()}>{this.displayName}</color>";

        /// <summary>
        /// Runtime actor created from the catalog template at spawn. UnitState remains the play adapter.
        /// </summary>
        public Actor Runtime { get; private set; }

        private GameCatalog catalog;
        private CombatRules rules;
        private CombatRandom random;
        private EncounterDef encounter;
        private float dmgScale = 1f;
        private float armorScale = 1f;
        private bool isFirstTurn = true;
        private readonly StatusRuntime statusRuntime = new StatusRuntime();

        public void Init(int uid, string team, string defId, HexCoord cell, CombatRules rules, EncounterDef enc, GameCatalog catalog, CombatRandom random)
        {
            this.uid = uid;
            this.team = team;
            this.defId = defId;
            this.cell = cell;
            this.rules = rules;
            this.catalog = catalog;
            this.random = random;
            this.encounter = enc;
            this.maxAp = CombatMath.Max(1, rules.maxAp);
            this.armorScale = rules.armorScale;
            this.bodyScale = 1f;

            if (catalog == null || !catalog.ActorTemplates.TryGetValue(defId, out IActorTemplate template))
            {
                throw new ArgumentException("Unknown actor template: " + defId);
            }

            EncounterDefinition encounterDefinition = enc == null ? null : EncounterDefinition.FromDef(string.Empty, enc);
            this.Runtime = template.Create(new ActorSpawn(uid, team, cell, rules, encounterDefinition, random, catalog));
            this.BindFromActor(this.Runtime);
            this.ApplyPlayGrants(enc, catalog);

            this.hp = this.maxHp;
            this.isAlive = true;
            this.isFirstTurn = true;
            this.ap = CombatMath.Min(this.maxAp, rules.startAp);
            this.EnsureInnateAbilities();
        }

        private void BindFromActor(Actor actor)
        {
            this.color = actor.Color;
            this.displayName = actor.DisplayName;
            this.className = actor.ClassName;
            this.roles = actor.Roles;
            this.ai = actor.Ai;
            this.str = actor.Str;
            this.dex = actor.Dex;
            this.intl = actor.Int;
            this.con = actor.Con;
            this.wis = actor.Wis;
            this.armor = actor.Armor;
            this.moveRange = actor.MoveRange;
            this.attackRange = actor.AttackRange;
            this.initiative = actor.Initiative;
            this.bodyScale = actor.BodyScale;
            this.maxHp = actor.MaxHp;
            this.dmgScale = this.IsHero ? this.rules.heroDamageScale : this.rules.enemyStrength;
        }

        private void ApplyPlayGrants(EncounterDef enc, GameCatalog catalog)
        {
            if (this.IsHero)
            {
                var d = catalog.Heroes[this.defId];
                if (enc.equipment && !enc.builds)
                {
                    foreach (var itemId in d.equipment)
                    {
                        if (!catalog.Items.TryGetValue(itemId, out var it))
                        {
                            continue;
                        }

                        this.str += it.str;
                        this.dex += it.dex;
                        this.intl += it.intl;
                        this.con += it.con;
                        this.wis += it.wis;
                        this.armor += it.armor;
                        if (it.perk != null)
                        {
                            this.perks.Add(it.perk);
                        }

                        this.gearIds.Add(itemId);
                    }
                }

                this.maxHp = CombatMath.Max(1, CombatRules.RoundHalfUp((12 + this.con * 4) * this.rules.heroHealthScale));
                foreach (var a in d.abilities)
                {
                    this.abilities.Add(this.CloneAbility(a.id, a.supports, enc));
                    this.cooldowns.Add(0);
                }

                if (enc.passives && !enc.builds)
                {
                    foreach (var p in d.passives)
                    {
                        this.passives.Add(catalog.Passives[p]);
                    }
                }

                return;
            }

            var enemy = catalog.Enemies[this.defId];
            this.maxHp = CombatMath.Max(1, CombatRules.RoundHalfUp(enemy.hp * this.rules.enemyStrength));
            foreach (var a in enemy.abilities)
            {
                this.abilities.Add(this.CloneAbility(a, Array.Empty<string>(), enc));
                this.cooldowns.Add(0);
            }
        }

        private AbilityDef CloneAbility(string id, string[] supports, EncounterDef enc)
        {
            Ability ability = AbilityComposition.Create(this.catalog.Abilities[id]);
            if (enc.supports && supports != null)
            {
                var linkedSupports = new List<ModDef>();
                foreach (var sid in supports)
                {
                    if (this.catalog.Supports.TryGetValue(sid, out var support))
                    {
                        linkedSupports.Add(support);
                    }
                }

                AbilityComposition.ApplyMatchingModifiers(ability, linkedSupports, "support");
            }

            if (enc.equipment)
            {
                AbilityComposition.ApplyMatchingModifiers(ability, this.perks, "perk");
            }

            return ability.ToAbilityDef();
        }

        public void ReplaceAbilities(List<AbilityDef> granted)
        {
            this.abilities.Clear();
            this.cooldowns.Clear();
            if (granted == null)
            {
                this.EnsureInnateAbilities();
                return;
            }

            foreach (var ability in granted)
            {
                if (ability == null || InnateAbilities.IsInnate(ability.id))
                {
                    continue;
                }

                this.abilities.Add(ability);
                this.cooldowns.Add(0);
            }

            this.EnsureInnateAbilities();
        }

        public void AppendAbilities(List<AbilityDef> granted)
        {
            if (granted == null)
            {
                return;
            }

            foreach (var ability in granted)
            {
                if (ability == null || InnateAbilities.IsInnate(ability.id))
                {
                    continue;
                }

                Ability runtime = AbilityComposition.Create(ability);
                runtime.SetSupportNames(ability.supportNames);
                AbilityComposition.ApplyMatchingModifiers(runtime, this.perks, "perk");
                this.abilities.Add(runtime.ToAbilityDef());
                this.cooldowns.Add(0);
            }

            this.EnsureInnateAbilities();
        }

        public int CurrentAttackRange()
        {
            if (this.build != null)
            {
                foreach (var item in this.build.EquippedItems)
                {
                    if (item != null && item.SlotKind == EquipmentSlot.Weapon && item.range > 0)
                    {
                        return item.range;
                    }
                }
            }

            foreach (var itemId in this.gearIds)
            {
                if (this.catalog != null && this.catalog.Items.TryGetValue(itemId, out var item) && item.SlotKind == EquipmentSlot.Weapon && item.range > 0)
                {
                    return item.range;
                }
            }

            return this.attackRange > 0 ? this.attackRange : 1;
        }

        public void EnsureInnateAbilities()
        {
            if (this.catalog == null || !this.catalog.Abilities.ContainsKey(InnateAbilities.AttackId) || !this.catalog.Abilities.ContainsKey(InnateAbilities.DefendId))
            {
                return;
            }

            this.InsertInnate(InnateAbilities.DefendId, 0, InnateAbilities.CreateDefend(this.catalog));
            this.InsertInnate(InnateAbilities.AttackId, 0, InnateAbilities.CreateAttack(this.catalog, this.CurrentAttackRange()));
            this.RefreshAttackAbility();
        }

        private void InsertInnate(string abilityId, int index, AbilityDef ability)
        {
            for (int i = 0; i < this.abilities.Count; i++)
            {
                if (this.abilities[i].id == abilityId)
                {
                    return;
                }
            }

            int insertAt = index < this.abilities.Count ? index : this.abilities.Count;
            this.abilities.Insert(insertAt, ability);
            this.cooldowns.Insert(insertAt, 0);
        }

        private void RefreshAttackAbility()
        {
            for (int i = 0; i < this.abilities.Count; i++)
            {
                if (this.abilities[i].id != InnateAbilities.AttackId)
                {
                    continue;
                }

                this.abilities[i] = InnateAbilities.CreateAttack(this.catalog, this.CurrentAttackRange());
                return;
            }
        }

        public void ApplyBuild(CharacterBuild evaluated, CombatRules combatRules)
        {
            if (evaluated == null)
            {
                throw new ArgumentNullException(nameof(evaluated));
            }

            this.build = evaluated;
            this.str = evaluated.Str;
            this.dex = evaluated.Dex;
            this.intl = evaluated.Int;
            this.con = evaluated.Con;
            this.wis = evaluated.Wis;
            this.armor = evaluated.Armor;
            this.moveRange = evaluated.MoveRange;
            this.critChance = evaluated.CritChance;
            this.damageBonus = evaluated.DamageBonus;
            this.retaliationDamage = evaluated.RetaliationDamage;
            this.momentumGain = evaluated.MomentumBonus;
            this.renewalHeal = evaluated.RenewalHeal;
            this.afterHealSelf = evaluated.AfterHealSelf;
            this.afterHealAp = evaluated.AfterHealAp;
            this.defensiveArmorBonus = evaluated.DefensiveArmorBonus;
            this.opportunistMult = evaluated.OpportunistMult;
            this.controlledWeaponMult = evaluated.ControlledDamageMult;
            this.executionerMult = evaluated.ExecutionerMult;
            this.lowHealthWeaponMult = evaluated.LowHealthDamageMult;
            this.bulwarkThreshold = evaluated.BulwarkThreshold;
            this.bulwarkMult = evaluated.BulwarkMult;
            this.passives.Clear();
            this.passives.AddRange(evaluated.Passives);
            this.perks.Clear();
            this.perks.AddRange(evaluated.AbilityPerks);
            this.gearIds.Clear();
            this.gearIds.AddRange(evaluated.EquipmentIds);
            this.attackRange = evaluated.AttackRange > 0 ? evaluated.AttackRange : this.attackRange;
            this.RefreshAttackAbility();
            float healthScale = combatRules != null ? combatRules.heroHealthScale : 1f;
            this.maxHp = CombatMath.Max(1, CombatRules.RoundHalfUp(evaluated.MaxHp * healthScale));
            this.hp = this.maxHp;
        }

        public int StatOf(StatKind s)
        {
            if (s == StatKind.Str)
            {
                return this.str;
            }

            if (s == StatKind.Dex)
            {
                return this.dex;
            }

            if (s == StatKind.Int)
            {
                return this.intl;
            }

            if (s == StatKind.Con)
            {
                return this.con;
            }

            if (s == StatKind.Wis)
            {
                return this.wis;
            }

            return 0;
        }

        public int PassiveValue(Func<PassiveDef, int> f)
        {
            foreach (var p in this.passives)
            {
                int v = f(p);
                if (v != 0)
                {
                    return v;
                }
            }

            return 0;
        }

        public string PassiveName(Func<PassiveDef, int> f)
        {
            foreach (var p in this.passives)
            {
                if (f(p) != 0)
                {
                    return p.name;
                }
            }

            return "";
        }

        public float PassiveBonusVs(UnitState t)
        {
            foreach (var p in this.passives)
            {
                if (p.bonusVs != null && p.bonusVs.Any(t.HasStatus))
                {
                    return p.bonusMult;
                }
            }

            return 1f;
        }

        public bool BeginTurn(bool useStatuses)
        {
            if (!this.isAlive)
            {
                return false;
            }

            if (this.isFirstTurn)
            {
                this.isFirstTurn = false;
                this.ap = CombatMath.Min(this.maxAp, this.rules.startAp);
            }
            else
            {
                this.ap = CombatMath.Min(this.maxAp, this.ap + this.rules.apPerRound);
            }

            this.movedThisTurn = 0;
            this.hasUsedSpell = false;
            this.isDone = false;
            this.momentumDamage = 0;
            for (int i = 0; i < this.cooldowns.Count; i++)
            {
                if (this.cooldowns[i] > 0)
                {
                    this.cooldowns[i]--;
                }
            }

            int regen = this.PassiveValue(p => p.turnStartHeal);
            if (regen > 0 && this.hp < this.maxHp)
            {
                this.ApplyHostHeal(regen, EffectTrigger.OnTurnStart, this.PassiveName(p => p.turnStartHeal));
            }

            this.isStunnedNow = false;
            this.isRootedNow = false;
            this.tauntSourceUid = 0;
            if (useStatuses)
            {
                EffectResolver resolver = this.CreateStatusEffectResolver();
                this.statusRuntime.BindTickDamage(this.runtimeStatuses.Values, resolver);
                StatusTickResult tick = this.statusRuntime.Tick(
                    this.runtimeStatuses,
                    this,
                    resolver,
                    (status, damage) =>
                    {
                        if (this.isAlive)
                        {
                            this.TrueDamage(damage);
                        }
                    });

                this.SyncStatusAdapters();
                if (!this.isAlive)
                {
                    return false;
                }

                this.isStunnedNow = tick.Flags.PreventsActions;
                this.isRootedNow = tick.Flags.PreventsMovement;
                this.tauntSourceUid = tick.Flags.ForcedTargetSourceUid;
            }

            return true;
        }

        public bool SpendAP(int n)
        {
            if (n > this.ap)
            {
                return false;
            }

            this.ap -= n;
            return true;
        }

        public void GainAP(int n)
        {
            this.ap += n;
            this.Float($"+{n} AP", GameCatalog.Hex("FFD54A"));
        }

        public int ArmorValue()
        {
            int a = CombatRules.RoundHalfUp(this.armor * this.armorScale);
            IEnumerable<Status> runtime = this.runtimeStatuses.Values;
            a += this.statusRuntime.ArmorBonus(runtime);
            if (this.statusRuntime.AppliesDefensiveArmorBonus(runtime))
            {
                a += this.defensiveArmorBonus;
            }

            return a;
        }

        public float DamageMultiplier()
        {
            float multiplier = this.dmgScale;
            multiplier *= this.statusRuntime.OutgoingDamageMultiplier(this.runtimeStatuses.Values);
            return multiplier;
        }

        public int TakeDamage(int amount)
        {
            return this.TakeDamage(amount, false);
        }

        public int TakeDamage(int amount, bool skipRetaliationGuard)
        {
            if (!this.isAlive)
            {
                return 0;
            }

            int incoming = amount;
            if (!skipRetaliationGuard && this.bulwarkMult < 1f && this.maxHp > 0 && (float)this.hp / this.maxHp >= this.bulwarkThreshold)
            {
                incoming = CombatMath.Max(1, CombatRules.RoundHalfUp(incoming * this.bulwarkMult));
            }

            int dmg = CombatMath.Max(1, incoming - this.ArmorValue());
            int absorbed = 0;
            Status absorbing = this.statusRuntime.FindAbsorbingStatus(this.runtimeStatuses.Values);
            if (absorbing != null)
            {
                absorbed = this.statusRuntime.AbsorbDamage(absorbing, dmg);
                dmg -= absorbed;
                if (absorbing.Amount <= 0)
                {
                    this.runtimeStatuses.Remove(absorbing.TemplateId);
                    this.statuses.Remove(absorbing.TemplateId);
                }
            }

            this.hp -= dmg;
            this.Float((dmg > 0 ? "-" + dmg : "Blocked") + (absorbed > 0 ? $" ({absorbed} absorbed)" : ""),
                this.IsHero ? GameCatalog.Hex("FF5A5A") : ColorRgba.White);
            if (this.hp <= 0)
            {
                this.Die();
            }

            return dmg;
        }

        public void TrueDamage(int amount)
        {
            this.hp -= amount;
            this.Float("-" + amount, GameCatalog.Hex("FF8A3D"));
            if (this.hp <= 0)
            {
                this.Die();
            }
        }

        public int HealBy(int amount)
        {
            int before = this.hp;
            this.hp = CombatMath.Min(this.maxHp, this.hp + amount);
            this.Float("+" + (this.hp - before), GameCatalog.Hex("7CFF9A"));
            return this.hp - before;
        }

        private void Die()
        {
            this.isAlive = false;
            this.hp = 0;
        }

        public void AddStatus(string id, int dur, int amount, int source)
        {
            if (this.catalog == null || !this.catalog.StatusTemplates.TryGetValue(id, out IStatusTemplate template))
            {
                return;
            }

            Status applied = this.statusRuntime.Apply(this.runtimeStatuses, template.Definition, dur, amount, source);
            this.statuses[id] = new StatusState(applied);
            this.Float(template.Definition.Name, template.Definition.Color);
        }

        public bool HasStatus(string id)
        {
            return this.runtimeStatuses.ContainsKey(id);
        }

        public bool HasStealth()
        {
            return this.statusRuntime.ReadFlags(this.runtimeStatuses.Values).GrantsStealth;
        }

        public bool HasMovementPrevention()
        {
            return this.statusRuntime.ReadFlags(this.runtimeStatuses.Values).PreventsMovement;
        }

        public bool HasForcedTarget()
        {
            return this.statusRuntime.ReadFlags(this.runtimeStatuses.Values).ForcesTarget;
        }

        public bool IsControlled()
        {
            return this.statusRuntime.ReadFlags(this.runtimeStatuses.Values).IsControlled;
        }

        public void RemoveStealth()
        {
            this.statusRuntime.RemoveWhere(this.runtimeStatuses, status => status.GrantsStealth);
            this.SyncStatusAdapters();
        }

        public void RemoveStatus(string id)
        {
            this.runtimeStatuses.Remove(id);
            this.statuses.Remove(id);
        }

        public IReadOnlyDictionary<string, Status> ActiveStatuses()
        {
            return this.runtimeStatuses;
        }

        public string StatusLine()
        {
            var parts = new List<string>();
            foreach (var kv in this.statuses)
            {
                Status runtime = kv.Value.Runtime;
                var txt = runtime.Name;
                if (runtime.AbsorbsDamage)
                {
                    txt += " " + runtime.Amount;
                }

                if (runtime.CanStack && runtime.Stacks > 1)
                {
                    txt += " x" + runtime.Stacks;
                }

                parts.Add($"<color=#{runtime.Color.ToHtmlRgb()}>{txt}</color>");
            }

            if (this.isTelegraphPending)
            {
                parts.Add("<color=#FF4040>Winding up!</color>");
            }

            return string.Join(" ", parts);
        }

        public string Describe()
        {
            var s = $"<b>{this.Tag}</b>  <color=#B8B0A0>{this.className}</color>\n" +
                    $"HP {this.hp}/{this.maxHp}   AP {this.ap}/{this.maxAp}   Armor {this.ArmorValue()}\n" +
                    $"STR {this.str}  DEX {this.dex}  INT {this.intl}  CON {this.con}  WIS {this.wis}   Init {this.initiative}";
            var st = this.StatusLine();
            if (st != "")
            {
                s += "\n" + st;
            }

            if (this.gearIds.Count > 0)
            {
                s += "\n<color=#B8B0A0>Gear: " + string.Join(", ", this.gearIds.Select(g => this.catalog.Items[g].name)) + "</color>";
            }

            foreach (var p in this.passives)
            {
                s += $"\n<color=#FFD54A>{p.name}</color>: {p.desc}";
            }

            return s;
        }

        private void SyncStatusAdapters()
        {
            var expired = new List<string>();
            foreach (var pair in this.statuses)
            {
                if (!this.runtimeStatuses.ContainsKey(pair.Key))
                {
                    expired.Add(pair.Key);
                }
            }

            for (int i = 0; i < expired.Count; i++)
            {
                this.statuses.Remove(expired[i]);
            }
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

            var heal = new EffectDefinition(hostName + ":heal", EffectKind.Heal, amount, amount, 0, 0, StatKind.None, string.Empty);
            EffectContext context = EffectContext.ForUnits(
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
            resolver.ApplyEffects(new[] { heal }, context);
        }

        private void Float(string text, ColorRgba col)
        {
            this.pendingFloats.Add(new FloatCue { uid = this.uid, text = text, color = col });
        }

        public List<FloatCue> DrainFloats()
        {
            var copy = new List<FloatCue>(this.pendingFloats);
            this.pendingFloats.Clear();
            return copy;
        }

        /// <summary>
        /// Read-only copy of the live adapter state, including build-derived combat stats.
        /// </summary>
        public ActorSnapshot CreateSnapshot()
        {
            var abilitySnapshots = new AbilitySnapshot[this.abilities.Count];
            for (int i = 0; i < this.abilities.Count; i++)
            {
                AbilityDef ability = this.abilities[i];
                int remaining = i < this.cooldowns.Count ? this.cooldowns[i] : 0;
                abilitySnapshots[i] = new AbilitySnapshot(
                    ability.id,
                    ability.name,
                    ability.icon,
                    ability.desc,
                    ability.ap,
                    ability.range,
                    ability.aoe,
                    ability.cooldown,
                    remaining,
                    ability.target,
                    ability.affects,
                    ability.telegraph,
                    ability.tags ?? Array.Empty<string>(),
                    ability.damageMult);
            }

            var itemSnapshots = new ItemSnapshot[this.gearIds.Count];
            for (int i = 0; i < this.gearIds.Count; i++)
            {
                itemSnapshots[i] = this.CreateItemSnapshot(this.gearIds[i]);
            }

            var statusSnapshots = new StatusSnapshot[this.runtimeStatuses.Count];
            int statusIndex = 0;
            foreach (Status status in this.runtimeStatuses.Values)
            {
                statusSnapshots[statusIndex] = status.CreateSnapshot();
                statusIndex++;
            }

            return new ActorSnapshot(
                this.uid,
                this.defId,
                this.displayName,
                this.team,
                this.className,
                this.roles,
                this.color,
                this.cell,
                this.hp,
                this.maxHp,
                this.ap,
                this.maxAp,
                this.initiative,
                this.moveRange,
                this.attackRange,
                this.armor,
                this.str,
                this.dex,
                this.intl,
                this.con,
                this.wis,
                this.critChance,
                this.damageBonus,
                this.retaliationDamage,
                this.momentumGain,
                this.renewalHeal,
                this.afterHealSelf,
                this.afterHealAp,
                this.defensiveArmorBonus,
                this.opportunistMult,
                this.controlledWeaponMult,
                this.executionerMult,
                this.lowHealthWeaponMult,
                this.bulwarkThreshold,
                this.bulwarkMult,
                this.isAlive,
                this.IsHero,
                abilitySnapshots,
                itemSnapshots,
                statusSnapshots);
        }

        private ItemSnapshot CreateItemSnapshot(string itemId)
        {
            if (this.catalog != null && this.catalog.ItemTemplates.TryGetValue(itemId, out IItemTemplate template))
            {
                return template.Create().CreateSnapshot();
            }

            return new ItemSnapshot(
                itemId,
                itemId,
                string.Empty,
                string.Empty,
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                false,
                EquipmentSlot.Weapon,
                EquipmentPerkKind.None,
                1);
        }
    }
}
