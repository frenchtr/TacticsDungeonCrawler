using System;
using System.Collections.Generic;
using System.Linq;
using Tactics.Runtime.Domain.Builds;
using Tactics.Runtime.Domain.Data;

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
        public readonly List<AbilityDef> abilities = new List<AbilityDef>();
        public readonly List<int> cooldowns = new List<int>();
        public readonly List<ModDef> perks = new List<ModDef>();
        public readonly List<PassiveDef> passives = new List<PassiveDef>();
        public readonly List<string> gearIds = new List<string>();
        public readonly List<FloatCue> pendingFloats = new List<FloatCue>();

        public bool IsHero => this.team == "hero";

        public string Tag => $"<color=#{this.color.ToHtmlRgb()}>{this.displayName}</color>";

        private GameCatalog catalog;
        private CombatRules rules;
        private CombatRandom random;
        private float dmgScale = 1f;
        private float armorScale = 1f;
        private bool isFirstTurn = true;

        public void Init(int uid, string team, string defId, HexCoord cell, CombatRules rules, EncounterDef enc, GameCatalog catalog, CombatRandom random)
        {
            this.uid = uid;
            this.team = team;
            this.defId = defId;
            this.cell = cell;
            this.rules = rules;
            this.catalog = catalog;
            this.random = random;
            this.maxAp = CombatMath.Max(1, rules.maxAp);
            this.armorScale = rules.armorScale;
            this.bodyScale = 1f;

            if (this.IsHero)
            {
                var d = catalog.Heroes[defId];
                this.color = d.color;
                this.displayName = d.name;
                this.className = d.cls;
                this.roles = d.roles;
                this.str = d.str;
                this.dex = d.dex;
                this.intl = d.intl;
                this.con = d.con;
                this.wis = d.wis;
                this.armor = d.armor;
                this.moveRange = d.moveRange;
                this.attackRange = d.attackRange > 0 ? d.attackRange : 1;
                this.initiative = d.initiative + random.Range(1, 5);
                this.dmgScale = rules.heroDamageScale;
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

                this.maxHp = CombatMath.Max(1, CombatRules.RoundHalfUp((12 + this.con * 4) * rules.heroHealthScale));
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
            }
            else
            {
                var d = catalog.Enemies[defId];
                this.color = d.color;
                this.displayName = d.shortName;
                this.className = d.name;
                this.roles = d.ai;
                this.ai = d.ai;
                this.str = d.str;
                this.dex = d.dex;
                this.intl = d.intl;
                this.con = d.con;
                this.wis = d.wis;
                this.armor = d.armor;
                this.moveRange = d.moveRange;
                this.attackRange = d.attackRange > 0 ? d.attackRange : 1;
                this.initiative = d.initiative + random.Range(1, 5);
                this.dmgScale = rules.enemyStrength;
                this.maxHp = CombatMath.Max(1, CombatRules.RoundHalfUp(d.hp * rules.enemyStrength));
                foreach (var a in d.abilities)
                {
                    this.abilities.Add(this.CloneAbility(a, Array.Empty<string>(), enc));
                    this.cooldowns.Add(0);
                }

                this.bodyScale = d.scale;
            }

            this.hp = this.maxHp;
            this.isAlive = true;
            this.isFirstTurn = true;
            this.ap = CombatMath.Min(this.maxAp, rules.startAp);
            this.EnsureInnateAbilities();
        }

        private AbilityDef CloneAbility(string id, string[] supports, EncounterDef enc)
        {
            var sp = this.catalog.Abilities[id].Clone();
            if (enc.supports && supports != null)
            {
                foreach (var sid in supports)
                {
                    if (this.catalog.Supports.TryGetValue(sid, out var s) && sp.Matches(s.requires))
                    {
                        sp.Apply(s);
                        sp.supportNames.Add(s.name);
                    }
                }
            }

            if (enc.equipment)
            {
                foreach (var p in this.perks)
                {
                    if (sp.Matches(p.requires))
                    {
                        sp.Apply(p);
                        sp.perkNames.Add(p.name);
                    }
                }
            }

            return sp;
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

                var clone = ability.Clone();
                clone.supportNames = new List<string>(ability.supportNames);
                foreach (var perk in this.perks)
                {
                    if (clone.Matches(perk.requires))
                    {
                        clone.Apply(perk);
                        clone.perkNames.Add(perk.name);
                    }
                }

                this.abilities.Add(clone);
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
                this.HealBy(regen);
            }

            this.isStunnedNow = false;
            this.isRootedNow = false;
            this.tauntSourceUid = 0;
            if (useStatuses)
            {
                foreach (var kv in this.statuses.ToList())
                {
                    var def = this.catalog.Statuses[kv.Key];
                    if (def.dot > 0 && this.isAlive)
                    {
                        this.TrueDamage(def.dot * kv.Value.stacks);
                    }
                }

                if (!this.isAlive)
                {
                    return false;
                }

                this.isStunnedNow = this.HasStatusBehavior(def => def.preventsActions, "stun");
                this.isRootedNow = this.HasStatusBehavior(def => def.preventsMovement, "root");
                this.tauntSourceUid = this.FindForcedTargetSource();

                foreach (var id in this.statuses.Keys.ToList())
                {
                    if (--this.statuses[id].dur <= 0)
                    {
                        this.statuses.Remove(id);
                    }
                }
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
            foreach (var kv in this.statuses)
            {
                if (this.catalog.Statuses.TryGetValue(kv.Key, out var status) && status.armor > 0)
                {
                    a += status.armor;
                }
            }

            if (this.statuses.ContainsKey("guard"))
            {
                a += this.defensiveArmorBonus;
            }

            return a;
        }

        public float DamageMultiplier()
        {
            float multiplier = this.dmgScale;
            foreach (var kv in this.statuses)
            {
                if (!this.catalog.Statuses.TryGetValue(kv.Key, out var status))
                {
                    continue;
                }

                if (status.modifiesOutgoingDamage || kv.Key == "weaken")
                {
                    multiplier *= status.mult;
                }
            }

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
            string absorbId = this.FindAbsorbStatusId();
            if (absorbId != null && this.statuses.TryGetValue(absorbId, out var sh) && sh.amount > 0)
            {
                absorbed = CombatMath.Min(sh.amount, dmg);
                sh.amount -= absorbed;
                dmg -= absorbed;
                if (sh.amount <= 0)
                {
                    this.statuses.Remove(absorbId);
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
            if (!this.catalog.Statuses.TryGetValue(id, out var def))
            {
                return;
            }

            if (this.statuses.TryGetValue(id, out var s))
            {
                s.dur = CombatMath.Max(s.dur, dur);
                if (def.stacks)
                {
                    s.stacks = CombatMath.Min(3, s.stacks + 1);
                }

                if (amount > 0)
                {
                    s.amount = CombatMath.Max(s.amount, amount);
                }

                if (source > 0)
                {
                    s.source = source;
                }
            }
            else
            {
                this.statuses[id] = new StatusState { dur = dur, stacks = 1, amount = amount, source = source };
            }

            this.Float(def.name, def.color);
        }

        public bool HasStatus(string id)
        {
            return this.statuses.ContainsKey(id);
        }

        public bool HasStealth()
        {
            return this.HasStatusBehavior(def => def.grantsStealth, "stealth");
        }

        private bool HasStatusBehavior(Func<StatusDef, bool> predicate, string fallbackId)
        {
            foreach (var kv in this.statuses)
            {
                if (kv.Key == fallbackId)
                {
                    return true;
                }

                if (this.catalog.Statuses.TryGetValue(kv.Key, out var def) && predicate(def))
                {
                    return true;
                }
            }

            return false;
        }

        private int FindForcedTargetSource()
        {
            foreach (var kv in this.statuses)
            {
                bool isTaunt = kv.Key == "taunt";
                if (this.catalog.Statuses.TryGetValue(kv.Key, out var def) && def.forcesTarget)
                {
                    isTaunt = true;
                }

                if (isTaunt && kv.Value.source > 0)
                {
                    return kv.Value.source;
                }
            }

            return 0;
        }

        private string FindAbsorbStatusId()
        {
            foreach (var kv in this.statuses)
            {
                if (kv.Key == "shield")
                {
                    return kv.Key;
                }

                if (this.catalog.Statuses.TryGetValue(kv.Key, out var def) && def.absorbsDamage)
                {
                    return kv.Key;
                }
            }

            return null;
        }

        public void RemoveStatus(string id)
        {
            this.statuses.Remove(id);
        }

        public string StatusLine()
        {
            var parts = new List<string>();
            foreach (var kv in this.statuses)
            {
                var def = this.catalog.Statuses[kv.Key];
                var txt = def.name;
                if (def.absorbsDamage || kv.Key == "shield")
                {
                    txt += " " + kv.Value.amount;
                }

                if (def.stacks && kv.Value.stacks > 1)
                {
                    txt += " x" + kv.Value.stacks;
                }

                parts.Add($"<color=#{def.color.ToHtmlRgb()}>{txt}</color>");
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
    }
}
