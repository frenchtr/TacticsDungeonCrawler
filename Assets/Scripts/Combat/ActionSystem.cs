using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Tactics.Data;
using UnityEngine;

namespace Tactics.Combat
{
    public class Telegraph
    {
        public Vector2Int cell;
        public int radius, owner, index;
    }

    public class MoveResult
    {
        public bool ok;
        public string fail = "";
        public int uid;
        public List<Vector2Int> path = new List<Vector2Int>();
    }

    public class AbilityResult
    {
        public bool ok;
        public string fail = "";
        public int uid, index;
        public Vector2Int target;
        public bool telegraph;
        public bool teleported;
        public List<int> hits = new List<int>();
        public List<string> logs = new List<string>();
        public string banner;
    }

    public class ActionSystem
    {
        readonly GridBoard board;
        readonly CombatRules rules;
        readonly EncounterDef enc;
        readonly Dictionary<int, UnitState> units;
        public readonly List<Telegraph> telegraphs = new List<Telegraph>();
        public Func<bool> busyCheck;
        public Action<int> onDefeated;
        public Action<string> log;

        public ActionSystem(GridBoard board, CombatRules rules, EncounterDef enc, Dictionary<int, UnitState> units)
        {
            this.board = board;
            this.rules = rules;
            this.enc = enc;
            this.units = units;
        }

        bool IsBusy => busyCheck != null && busyCheck();

        public int Count(int uid) => units.TryGetValue(uid, out var c) ? c.abilities.Count : 0;

        public AbilityDef Spec(int uid, int i) =>
            units.TryGetValue(uid, out var c) && i >= 0 && i < c.abilities.Count ? c.abilities[i] : null;

        public int Cost(int uid, int i)
        {
            var sp = Spec(uid, i);
            var c = units[uid];
            int n = sp.ap;
            if (n > 0) n = Mathf.Max(1, CombatRules.RoundHalfUp(n * rules.abilityCostScale));
            if (enc.passives && sp.HasTag("spell") && !c.spellUsed)
            {
                int d = c.PassiveValue(p => p.firstSpellDiscount);
                if (d > 0) n = Mathf.Max(1, n - d);
            }
            return n;
        }

        public string Check(int uid, int i)
        {
            units.TryGetValue(uid, out var c);
            var sp = Spec(uid, i);
            if (c == null || sp == null) return "No such action";
            if (!c.alive) return "Defeated";
            if (IsBusy) return "Wait for the current action";
            if (c.cooldowns[i] > 0) return $"{sp.name} is on cooldown ({c.cooldowns[i]})";
            int cost = Cost(uid, i);
            if (c.ap < cost) return $"Not enough AP for {sp.name} (needs {cost})";
            return "";
        }

        public string CheckTarget(int uid, int i, Vector2Int t)
        {
            var r = Check(uid, i);
            return r != "" ? r : board.ReasonFrom(units[uid], Spec(uid, i), units[uid].cell, t);
        }

        public int MoveCost(int uid, Vector2Int t)
        {
            int s = board.PathLength(uid, t);
            return s <= 0 ? -1 : s * board.moveCost;
        }

        public string CanMove(int uid, Vector2Int t)
        {
            if (!units.TryGetValue(uid, out var c) || !c.alive) return "Defeated";
            if (IsBusy) return "Wait for the current action";
            if (c.rootedNow) return $"{c.displayName} is rooted";
            if (!board.IsFree(t)) return "That tile is blocked";
            if (c.movedThisTurn >= c.moveRange) return $"{c.displayName} has moved its full {c.moveRange} tiles this turn";
            if (MoveCost(uid, t) < 0) return "Out of reach (AP or move range)";
            return "";
        }

        public MoveResult PerformMove(int uid, Vector2Int t)
        {
            var fail = CanMove(uid, t);
            if (fail != "") return new MoveResult { ok = false, fail = fail, uid = uid };
            var c = units[uid];
            var path = board.Relocate(uid, t);
            if (path.Count == 0) return new MoveResult { ok = false, fail = "Out of reach (AP or move range)", uid = uid };
            c.SpendAP(path.Count * board.moveCost);
            c.movedThisTurn += path.Count;
            return new MoveResult { ok = true, uid = uid, path = path };
        }

        void OnKilled(UnitState t, UnitState src, AbilityResult result)
        {
            result.logs.Add($"{t.Tag} falls.");
            onDefeated?.Invoke(t.uid);
            if (enc.passives && src != null && src.alive)
            {
                int n = src.PassiveValue(p => p.onKillAP);
                if (n > 0)
                {
                    src.GainAP(n);
                    result.logs.Add($"{src.Tag} {src.PassiveName(p => p.onKillAP)}: +{n} AP");
                }
            }
        }

        float DamageMult(UnitState src, UnitState t, AbilityDef sp)
        {
            float m = sp.damageMult * src.DamageMultiplier();
            if (enc.passives) m *= src.PassiveBonusVs(t);
            return m;
        }

        void ApplyEffects(UnitState src, AbilityDef sp, UnitState t, AbilityResult result)
        {
            foreach (var e in sp.effects)
            {
                if (!t.alive) break;
                switch (e.type)
                {
                    case EffectKind.Damage:
                        int raw = UnityEngine.Random.Range(e.min, e.max + 1) + src.StatOf(e.stat) / 2;
                        int dealt = t.TakeDamage(CombatRules.RoundHalfUp(raw * DamageMult(src, t, sp)));
                        result.logs.Add($"{src.Tag} {sp.name} hits {t.Tag} for {dealt}.");
                        if (!t.alive) OnKilled(t, src, result);
                        break;
                    case EffectKind.Heal:
                        int n = t.HealBy(UnityEngine.Random.Range(e.min, e.max + 1) + src.StatOf(e.stat) / 2);
                        result.logs.Add($"{src.Tag} {sp.name} heals {t.Tag} for {n}.");
                        break;
                    case EffectKind.Status:
                        if (enc.statuses) t.AddStatus(e.status, e.dur + sp.durationBonus, e.amount, src.uid);
                        break;
                }
            }
        }

        public AbilityResult Perform(int uid, int i, Vector2Int t)
        {
            var fail = CheckTarget(uid, i, t);
            if (fail != "") return new AbilityResult { ok = false, fail = fail, uid = uid, index = i, target = t };

            var c = units[uid];
            var sp = Spec(uid, i);
            var result = new AbilityResult { ok = true, uid = uid, index = i, target = t };
            c.SpendAP(Cost(uid, i));
            if (sp.HasTag("spell")) c.spellUsed = true;
            c.cooldowns[i] = sp.cooldown;

            if (sp.telegraph && enc.telegraphs)
            {
                telegraphs.Add(new Telegraph { cell = t, radius = sp.aoe, owner = uid, index = i });
                c.pendingTelegraph = true;
                c.SpendAP(c.ap);
                result.telegraph = true;
                result.logs.Add($"{c.Tag} raises its club. <color=#FF5050>Red tiles will be smashed on its next turn!</color>");
                result.banner = $"<color=#FF5050>{c.displayName} winds up {sp.name} - get out of the red tiles!</color>";
                return result;
            }

            if (sp.effects.Any(e => e.type == EffectKind.Teleport))
            {
                board.Teleport(c.uid, t);
                result.teleported = true;
                result.logs.Add($"{c.Tag} shadowsteps.");
            }

            var hit = board.Affected(c, sp, t);
            result.hits = hit;
            if (hit.Count == 0 && sp.target != TargetKind.Tile)
                result.logs.Add($"{c.Tag} {sp.name} hits nothing.");
            foreach (var u in hit) ApplyEffects(c, sp, units[u], result);
            return result;
        }

        public bool HasTelegraph(int uid) => telegraphs.Any(t => t.owner == uid);

        public void ClearTelegraphs(int uid)
        {
            telegraphs.RemoveAll(t => t.owner == uid);
            if (units.TryGetValue(uid, out var c)) c.pendingTelegraph = false;
        }

        public AbilityResult ResolveTelegraph(int uid)
        {
            var t = telegraphs.FirstOrDefault(x => x.owner == uid);
            if (t == null) return new AbilityResult { ok = false, uid = uid };
            telegraphs.Remove(t);
            var c = units[uid];
            var sp = Spec(uid, t.index);
            c.pendingTelegraph = false;
            var result = new AbilityResult
            {
                ok = true,
                uid = uid,
                index = t.index,
                target = t.cell,
                banner = $"<color=#FF5050>{c.displayName} brings down {sp.name}!</color>"
            };
            var hit = board.Affected(c, sp, t.cell);
            result.hits = hit;
            if (hit.Count == 0) result.logs.Add($"{c.Tag} {sp.name} hits only dirt.");
            foreach (var u in hit) ApplyEffects(c, sp, units[u], result);
            return result;
        }

        public (int min, int max) Predict(int uid, int i, int targetUid)
        {
            if (!units.TryGetValue(targetUid, out var t)) return (0, 0);
            var c = units[uid];
            var sp = Spec(uid, i);
            int lo = 0, hi = 0;
            foreach (var e in sp.effects)
            {
                if (e.type != EffectKind.Damage) continue;
                int b = c.StatOf(e.stat) / 2;
                float m = DamageMult(c, t, sp);
                lo += Mathf.Max(1, CombatRules.RoundHalfUp((e.min + b) * m) - t.ArmorValue());
                hi += Mathf.Max(1, CombatRules.RoundHalfUp((e.max + b) * m) - t.ArmorValue());
            }
            return (lo, hi);
        }

        public string Describe(int uid, int i)
        {
            var sp = Spec(uid, i);
            var c = units[uid];
            var sb = new StringBuilder();
            sb.Append($"<b>{sp.name}</b>   {Cost(uid, i)} AP");
            if (sp.range > 0) sb.Append($"  ·  range {sp.range}");
            if (sp.aoe > 0) sb.Append($"  ·  area {sp.aoe}");
            if (sp.cooldown > 0) sb.Append($"  ·  cooldown {sp.cooldown}");
            sb.Append("\n").Append(sp.desc);
            foreach (var e in sp.effects)
            {
                int b = c.StatOf(e.stat) / 2;
                if (e.type == EffectKind.Damage)
                    sb.Append($"\nDamage {e.min + b}-{e.max + b}" + (sp.damageMult != 1f ? $" x{sp.damageMult:0.##}" : ""));
                else if (e.type == EffectKind.Heal) sb.Append($"\nHeal {e.min + b}-{e.max + b}");
                else if (e.type == EffectKind.Status && enc.statuses)
                    sb.Append($"\nApplies {GameCatalog.Statuses[e.status].name} ({e.dur + sp.durationBonus} turns)");
            }
            if (sp.projectiles > 1) sb.Append($"\n{sp.projectiles} projectiles");
            if (sp.supportNames.Count > 0) sb.Append("\n<color=#8FE3FF>Orbs: " + string.Join(", ", sp.supportNames) + "</color>");
            if (sp.perkNames.Count > 0) sb.Append("\n<color=#FFD54A>Gear: " + string.Join(", ", sp.perkNames) + "</color>");
            var r = Check(uid, i);
            if (r != "") sb.Append($"\n<color=#FF7A6A>{r}</color>");
            return sb.ToString();
        }
    }
}
