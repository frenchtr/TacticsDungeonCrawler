using System;
using System.Collections.Generic;
using System.Linq;
using Tactics.Data;
using UnityEngine;

namespace Tactics.Combat
{
    public class StatusState
    {
        public int dur, stacks = 1, amount, source;
    }

    public struct FloatCue
    {
        public int uid;
        public string text;
        public Color color;
    }

    public class UnitState
    {
        public int uid;
        public string displayName, team, defId, className, roles, ai;
        public Color color;
        public int hp, maxHp, ap, maxAp, initiative, moveRange, movedThisTurn, armor, str, dex, intl, con;
        public Vector2Int cell;
        public bool alive = true, done, stunnedNow, rootedNow, spellUsed, pendingTelegraph;
        public int tauntSourceUid;
        public float bodyScale = 1f;

        public readonly Dictionary<string, StatusState> statuses = new Dictionary<string, StatusState>();
        public readonly List<AbilityDef> abilities = new List<AbilityDef>();
        public readonly List<int> cooldowns = new List<int>();
        public readonly List<ModDef> perks = new List<ModDef>();
        public readonly List<PassiveDef> passives = new List<PassiveDef>();
        public readonly List<string> gearIds = new List<string>();

        public bool IsHero => team == "hero";
        public string Tag => $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{displayName}</color>";

        CombatRules rules;
        float dmgScale = 1f, armorScale = 1f;
        bool firstTurn = true;
        public readonly List<FloatCue> pendingFloats = new List<FloatCue>();

        public void Init(int uid, string team, string defId, Vector2Int cell, CombatRules rules, EncounterDef enc)
        {
            this.uid = uid;
            this.team = team;
            this.defId = defId;
            this.cell = cell;
            this.rules = rules;
            maxAp = Mathf.Max(1, rules.maxAp);
            armorScale = rules.armorScale;
            bodyScale = 1f;

            if (IsHero)
            {
                var d = GameCatalog.Heroes[defId];
                color = d.color;
                displayName = d.name;
                className = d.cls;
                roles = d.roles;
                str = d.str;
                dex = d.dex;
                intl = d.intl;
                con = d.con;
                armor = d.armor;
                moveRange = d.moveRange;
                initiative = d.initiative + UnityEngine.Random.Range(1, 5);
                dmgScale = rules.heroDamageScale;
                if (enc.equipment)
                {
                    foreach (var itemId in d.equipment)
                    {
                        if (!GameCatalog.Items.TryGetValue(itemId, out var it)) continue;
                        str += it.str;
                        dex += it.dex;
                        intl += it.intl;
                        con += it.con;
                        armor += it.armor;
                        if (it.perk != null) perks.Add(it.perk);
                        gearIds.Add(itemId);
                    }
                }
                maxHp = Mathf.Max(1, CombatRules.RoundHalfUp((12 + con * 4) * rules.heroHealthScale));
                foreach (var a in d.abilities)
                {
                    abilities.Add(CloneAbility(a.id, a.supports, enc));
                    cooldowns.Add(0);
                }
                if (enc.passives)
                    foreach (var p in d.passives)
                        passives.Add(GameCatalog.Passives[p]);
            }
            else
            {
                var d = GameCatalog.Enemies[defId];
                color = d.color;
                displayName = d.shortName;
                className = d.name;
                roles = d.ai;
                ai = d.ai;
                str = d.str;
                dex = d.dex;
                intl = d.intl;
                con = d.con;
                armor = d.armor;
                moveRange = d.moveRange;
                initiative = d.initiative + UnityEngine.Random.Range(1, 5);
                dmgScale = rules.enemyStrength;
                maxHp = Mathf.Max(1, CombatRules.RoundHalfUp(d.hp * rules.enemyStrength));
                foreach (var a in d.abilities)
                {
                    abilities.Add(CloneAbility(a, Array.Empty<string>(), enc));
                    cooldowns.Add(0);
                }
                bodyScale = d.scale;
            }

            hp = maxHp;
            alive = true;
            firstTurn = true;
            ap = Mathf.Min(maxAp, rules.startAp);
        }

        AbilityDef CloneAbility(string id, string[] supports, EncounterDef enc)
        {
            var sp = GameCatalog.Abilities[id].Clone();
            if (enc.supports && supports != null)
            {
                foreach (var sid in supports)
                {
                    if (GameCatalog.Supports.TryGetValue(sid, out var s) && sp.Matches(s.requires))
                    {
                        sp.Apply(s);
                        sp.supportNames.Add(s.name);
                    }
                }
            }
            if (enc.equipment)
            {
                foreach (var p in perks)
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

        public int StatOf(StatKind s) =>
            s == StatKind.Str ? str : s == StatKind.Dex ? dex : s == StatKind.Int ? intl : s == StatKind.Con ? con : 0;

        public int PassiveValue(Func<PassiveDef, int> f)
        {
            foreach (var p in passives)
            {
                int v = f(p);
                if (v != 0) return v;
            }
            return 0;
        }

        public string PassiveName(Func<PassiveDef, int> f)
        {
            foreach (var p in passives)
                if (f(p) != 0) return p.name;
            return "";
        }

        public float PassiveBonusVs(UnitState t)
        {
            foreach (var p in passives)
                if (p.bonusVs != null && p.bonusVs.Any(t.HasStatus)) return p.bonusMult;
            return 1f;
        }

        public bool BeginTurn(bool useStatuses)
        {
            if (!alive) return false;
            if (firstTurn)
            {
                firstTurn = false;
                ap = Mathf.Min(maxAp, rules.startAp);
            }
            else ap = Mathf.Min(maxAp, ap + rules.apPerRound);

            movedThisTurn = 0;
            spellUsed = false;
            done = false;
            for (int i = 0; i < cooldowns.Count; i++)
                if (cooldowns[i] > 0) cooldowns[i]--;

            int regen = PassiveValue(p => p.turnStartHeal);
            if (regen > 0 && hp < maxHp) HealBy(regen);

            stunnedNow = false;
            rootedNow = false;
            tauntSourceUid = 0;
            if (useStatuses)
            {
                foreach (var kv in statuses.ToList())
                {
                    var def = GameCatalog.Statuses[kv.Key];
                    if (def.dot > 0 && alive) TrueDamage(def.dot * kv.Value.stacks);
                }
                if (!alive) return false;
                stunnedNow = statuses.ContainsKey("stun");
                rootedNow = statuses.ContainsKey("root");
                if (statuses.TryGetValue("taunt", out var ts) && ts.source > 0) tauntSourceUid = ts.source;
                foreach (var id in statuses.Keys.ToList())
                    if (--statuses[id].dur <= 0) statuses.Remove(id);
            }
            return true;
        }

        public bool SpendAP(int n)
        {
            if (n > ap) return false;
            ap -= n;
            return true;
        }

        public void GainAP(int n)
        {
            ap += n;
            Float($"+{n} AP", GameCatalog.Hex("FFD54A"));
        }

        public int ArmorValue()
        {
            int a = CombatRules.RoundHalfUp(armor * armorScale);
            if (statuses.ContainsKey("guard")) a += GameCatalog.Statuses["guard"].armor;
            return a;
        }

        public float DamageMultiplier() =>
            statuses.ContainsKey("weaken") ? GameCatalog.Statuses["weaken"].mult * dmgScale : dmgScale;

        public int TakeDamage(int amount)
        {
            if (!alive) return 0;
            int dmg = Mathf.Max(1, amount - ArmorValue());
            int absorbed = 0;
            if (statuses.TryGetValue("shield", out var sh) && sh.amount > 0)
            {
                absorbed = Mathf.Min(sh.amount, dmg);
                sh.amount -= absorbed;
                dmg -= absorbed;
                if (sh.amount <= 0) statuses.Remove("shield");
            }
            hp -= dmg;
            Float((dmg > 0 ? "-" + dmg : "Blocked") + (absorbed > 0 ? $" ({absorbed} absorbed)" : ""),
                IsHero ? GameCatalog.Hex("FF5A5A") : Color.white);
            if (hp <= 0) Die();
            return dmg;
        }

        public void TrueDamage(int amount)
        {
            hp -= amount;
            Float("-" + amount, GameCatalog.Hex("FF8A3D"));
            if (hp <= 0) Die();
        }

        public int HealBy(int amount)
        {
            int before = hp;
            hp = Mathf.Min(maxHp, hp + amount);
            Float("+" + (hp - before), GameCatalog.Hex("7CFF9A"));
            return hp - before;
        }

        void Die()
        {
            alive = false;
            hp = 0;
        }

        public void AddStatus(string id, int dur, int amount, int source)
        {
            if (!GameCatalog.Statuses.TryGetValue(id, out var def)) return;
            if (statuses.TryGetValue(id, out var s))
            {
                s.dur = Mathf.Max(s.dur, dur);
                if (def.stacks) s.stacks = Mathf.Min(3, s.stacks + 1);
                if (amount > 0) s.amount = Mathf.Max(s.amount, amount);
                if (source > 0) s.source = source;
            }
            else statuses[id] = new StatusState { dur = dur, stacks = 1, amount = amount, source = source };
            Float(def.name, def.color);
        }

        public bool HasStatus(string id) => statuses.ContainsKey(id);

        public string StatusLine()
        {
            var parts = new List<string>();
            foreach (var kv in statuses)
            {
                var def = GameCatalog.Statuses[kv.Key];
                var txt = def.name;
                if (kv.Key == "shield") txt += " " + kv.Value.amount;
                if (def.stacks && kv.Value.stacks > 1) txt += " x" + kv.Value.stacks;
                parts.Add($"<color=#{ColorUtility.ToHtmlStringRGB(def.color)}>{txt}</color>");
            }
            if (pendingTelegraph) parts.Add("<color=#FF4040>Winding up!</color>");
            return string.Join(" ", parts);
        }

        public string Describe()
        {
            var s = $"<b>{Tag}</b>  <color=#B8B0A0>{className}</color>\n" +
                    $"HP {hp}/{maxHp}   AP {ap}/{maxAp}   Armor {ArmorValue()}\n" +
                    $"STR {str}  DEX {dex}  INT {intl}  CON {con}   Init {initiative}";
            var st = StatusLine();
            if (st != "") s += "\n" + st;
            if (gearIds.Count > 0)
                s += "\n<color=#B8B0A0>Gear: " + string.Join(", ", gearIds.Select(g => GameCatalog.Items[g].name)) + "</color>";
            foreach (var p in passives) s += $"\n<color=#FFD54A>{p.name}</color>: {p.desc}";
            return s;
        }

        void Float(string text, Color col) =>
            pendingFloats.Add(new FloatCue { uid = uid, text = text, color = col });

        public List<FloatCue> DrainFloats()
        {
            var copy = new List<FloatCue>(pendingFloats);
            pendingFloats.Clear();
            return copy;
        }
    }
}
