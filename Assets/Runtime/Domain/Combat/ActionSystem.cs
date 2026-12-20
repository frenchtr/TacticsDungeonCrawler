using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Statuses;

namespace Tactics.Runtime.Domain.Combat
{
    public class ActionSystem
    {
        private readonly GridBoard board;
        private readonly CombatRules rules;
        private readonly EncounterDef enc;
        private readonly Dictionary<int, UnitState> units;
        private readonly GameCatalog catalog;
        private readonly CombatRandom random;
        private readonly EffectResolver effects;
        private readonly PassiveResolver passives;
        public readonly List<Telegraph> telegraphs = new List<Telegraph>();
        public Func<bool> busyCheck;
        public Action<int> onDefeated;
        public Action<string> log;

        public ActionSystem(GridBoard board, CombatRules rules, EncounterDef enc, Dictionary<int, UnitState> units, GameCatalog catalog, CombatRandom random)
        {
            this.board = board;
            this.rules = rules;
            this.enc = enc;
            this.units = units;
            this.catalog = catalog;
            this.random = random;
            this.passives = new PassiveResolver();
            this.effects = new EffectResolver(enc, catalog, random, this.passives, board);
        }

        private bool IsBusy => this.busyCheck != null && this.busyCheck();

        public int Count(int uid)
        {
            return this.units.TryGetValue(uid, out var c) ? c.abilities.Count : 0;
        }

        public AbilityDef Spec(int uid, int i)
        {
            return this.units.TryGetValue(uid, out var c) && i >= 0 && i < c.abilities.Count ? c.abilities[i] : null;
        }

        public int Cost(int uid, int i)
        {
            var sp = this.Spec(uid, i);
            var c = this.units[uid];
            int n = sp.ap;
            if (n > 0)
            {
                n = CombatMath.Max(1, CombatRules.RoundHalfUp(n * this.rules.abilityCostScale));
            }

            if (this.enc.passives && sp.HasTag("spell") && !c.hasUsedSpell)
            {
                int d = c.PassiveValue(p => p.firstSpellDiscount);
                if (d > 0)
                {
                    n = CombatMath.Max(1, n - d);
                }
            }

            return n;
        }

        public string Check(int uid, int i)
        {
            this.units.TryGetValue(uid, out var c);
            var sp = this.Spec(uid, i);
            if (c == null || sp == null)
            {
                return "No such action";
            }

            if (!c.isAlive)
            {
                return "Defeated";
            }

            if (this.IsBusy)
            {
                return "Wait for the current action";
            }

            if (c.cooldowns[i] > 0)
            {
                return $"{sp.name} is on cooldown ({c.cooldowns[i]})";
            }

            int cost = this.Cost(uid, i);
            if (c.ap < cost)
            {
                return $"Not enough AP for {sp.name} (needs {cost})";
            }

            return "";
        }

        public string CheckTarget(int uid, int i, HexCoord t)
        {
            var r = this.Check(uid, i);
            return r != "" ? r : this.board.ReasonFrom(this.units[uid], this.Spec(uid, i), this.units[uid].cell, t);
        }

        public int MoveCost(int uid, HexCoord t)
        {
            int s = this.board.PathLength(uid, t);
            return s <= 0 ? -1 : s * this.board.moveCost;
        }

        public string CanMove(int uid, HexCoord t)
        {
            if (!this.units.TryGetValue(uid, out var c) || !c.isAlive)
            {
                return "Defeated";
            }

            if (this.IsBusy)
            {
                return "Wait for the current action";
            }

            if (c.isRootedNow)
            {
                return $"{c.displayName} is rooted";
            }

            if (!this.board.IsFree(t))
            {
                return "That tile is blocked";
            }

            if (c.movedThisTurn >= c.moveRange)
            {
                return $"{c.displayName} has moved its full {c.moveRange} tiles this turn";
            }

            if (this.MoveCost(uid, t) < 0)
            {
                return "Out of reach (AP or move range)";
            }

            return "";
        }

        public MoveResult PerformMove(int uid, HexCoord t)
        {
            var fail = this.CanMove(uid, t);
            if (fail != "")
            {
                return new MoveResult { isOk = false, fail = fail, uid = uid };
            }

            var c = this.units[uid];
            var path = this.board.Relocate(uid, t);
            if (path.Count == 0)
            {
                return new MoveResult { isOk = false, fail = "Out of reach (AP or move range)", uid = uid };
            }

            c.SpendAP(path.Count * this.board.moveCost);
            c.movedThisTurn += path.Count;
            return new MoveResult { isOk = true, uid = uid, path = path };
        }

        private void OnKilled(UnitState t, UnitState src, AbilityResult result)
        {
            result.logs.Add($"{t.Tag} falls.");
            this.onDefeated?.Invoke(t.uid);
            if (this.enc.passives && src != null && src.isAlive)
            {
                int n = src.PassiveValue(p => p.onKillAP);
                if (n > 0)
                {
                    var gainAp = new EffectDefinition(
                        "bloodlust:on-kill",
                        EffectKind.GainAP,
                        0,
                        0,
                        0,
                        n,
                        StatKind.None,
                        string.Empty);
                    EffectContext context = EffectContext.ForUnits(
                        src,
                        src,
                        src.PassiveName(p => p.onKillAP),
                        EffectTrigger.OnEnemyDefeated,
                        1f,
                        null,
                        HexCoord.None,
                        false,
                        this.board,
                        0,
                        src.PassiveName(p => p.onKillAP),
                        null);
                    this.effects.ApplyEffects(new[] { gainAp }, context);
                    result.logs.Add($"{src.Tag} {src.PassiveName(p => p.onKillAP)}: +{n} AP");
                }
            }

            this.passives.AfterKill(src, t, result);
        }

        private float DamageMult(UnitState src, UnitState t, AbilityDef sp)
        {
            float m = sp.damageMult * src.DamageMultiplier();
            if (this.enc.passives)
            {
                m *= src.PassiveBonusVs(t);
            }

            return m;
        }

        private void ApplyEffects(UnitState src, AbilityDef sp, UnitState t, AbilityResult result)
        {
            this.effects.Apply(src, sp, t, result, this.DamageMult(src, t, sp), this.OnKilled);
        }

        public AbilityResult Perform(int uid, int i, HexCoord t)
        {
            var fail = this.CheckTarget(uid, i, t);
            if (fail != "")
            {
                return new AbilityResult { isOk = false, fail = fail, uid = uid, index = i, target = t };
            }

            var c = this.units[uid];
            var sp = this.Spec(uid, i);
            var result = new AbilityResult { isOk = true, uid = uid, index = i, target = t };
            c.SpendAP(this.Cost(uid, i));
            if (c.HasStealth() && (sp.HasTag("attack") || sp.effects.Any(e => e.type == EffectKind.Damage)))
            {
                c.RemoveStealth();
            }

            if (sp.HasTag("spell"))
            {
                c.hasUsedSpell = true;
            }

            c.cooldowns[i] = sp.cooldown;

            if (sp.telegraph && this.enc.telegraphs)
            {
                this.telegraphs.Add(new Telegraph { cell = t, radius = sp.aoe, owner = uid, index = i });
                c.isTelegraphPending = true;
                c.SpendAP(c.ap);
                result.isTelegraph = true;
                result.logs.Add($"{c.Tag} raises its club. <color=#FF5050>Red tiles will be smashed on its next turn!</color>");
                result.banner = $"<color=#FF5050>{c.displayName} winds up {sp.name} - get out of the red tiles!</color>";
                return result;
            }

            this.effects.ApplyCastEffects(c, sp, t, result, this.OnKilled);
            this.ResolveCasts(c, sp, t, result);
            return result;
        }

        public bool HasTelegraph(int uid)
        {
            return this.telegraphs.Any(t => t.owner == uid);
        }

        public void ClearTelegraphs(int uid)
        {
            this.telegraphs.RemoveAll(t => t.owner == uid);
            if (this.units.TryGetValue(uid, out var c))
            {
                c.isTelegraphPending = false;
            }
        }

        public AbilityResult ResolveTelegraph(int uid)
        {
            var t = this.telegraphs.FirstOrDefault(x => x.owner == uid);
            if (t == null)
            {
                return new AbilityResult { isOk = false, uid = uid };
            }

            this.telegraphs.Remove(t);
            var c = this.units[uid];
            var sp = this.Spec(uid, t.index);
            c.isTelegraphPending = false;
            var result = new AbilityResult
            {
                isOk = true,
                uid = uid,
                index = t.index,
                target = t.cell,
                banner = $"<color=#FF5050>{c.displayName} brings down {sp.name}!</color>"
            };
            this.ResolveCasts(c, sp, t.cell, result);
            return result;
        }

        private void ResolveCasts(UnitState source, AbilityDef ability, HexCoord target, AbilityResult result)
        {
            int casts = ability.casts < 1 ? 1 : ability.casts;
            var allHits = new List<int>();
            for (int cast = 0; cast < casts; cast++)
            {
                var hit = this.board.Affected(source, ability, target);
                if (cast == 0)
                {
                    result.hits = hit;
                    if (hit.Count == 0 && ability.target != TargetKind.Tile)
                    {
                        result.logs.Add($"{source.Tag} {ability.name} hits nothing.");
                    }
                }

                if (casts > 1)
                {
                    result.logs.Add($"{source.Tag} {ability.name} cast {cast + 1}/{casts}.");
                }

                foreach (var uid in hit)
                {
                    if (!allHits.Contains(uid))
                    {
                        allHits.Add(uid);
                    }

                    this.ApplyEffects(source, ability, this.units[uid], result);
                }
            }

            result.hits = allHits;
        }

        public (int min, int max) Predict(int uid, int i, int targetUid)
        {
            if (!this.units.TryGetValue(targetUid, out var t))
            {
                return (0, 0);
            }

            var c = this.units[uid];
            var sp = this.Spec(uid, i);
            int lo = 0;
            int hi = 0;
            foreach (var e in sp.effects)
            {
                if (e.type != EffectKind.Damage)
                {
                    continue;
                }

                int b = c.StatOf(e.stat) / 2 + c.damageBonus;
                float m = this.DamageMult(c, t, sp) * this.passives.OutgoingDamageMultiplier(c, t, sp);
                lo += CombatMath.Max(1, CombatRules.RoundHalfUp((e.min + b) * m) - t.ArmorValue());
                hi += CombatMath.Max(1, CombatRules.RoundHalfUp((e.max + b) * m) - t.ArmorValue());
            }

            int casts = sp.casts < 1 ? 1 : sp.casts;
            return (lo * casts, hi * casts);
        }

        public string Describe(int uid, int i)
        {
            var sp = this.Spec(uid, i);
            var c = this.units[uid];
            var sb = new StringBuilder();
            sb.Append($"<b>{sp.name}</b>   {this.Cost(uid, i)} AP");
            if (sp.range > 0)
            {
                sb.Append($"  ·  range {sp.range}");
            }

            if (sp.aoe > 0)
            {
                sb.Append($"  ·  area {sp.aoe}");
            }

            if (sp.cooldown > 0)
            {
                sb.Append($"  ·  cooldown {sp.cooldown}");
            }

            sb.Append("\n").Append(sp.desc);
            foreach (var e in sp.effects)
            {
                int b = c.StatOf(e.stat) / 2 + c.damageBonus;
                if (e.type == EffectKind.Damage)
                {
                    sb.Append($"\nDamage {e.min + b}-{e.max + b}" + (sp.damageMult != 1f ? $" x{sp.damageMult:0.##}" : ""));
                }
                else if (e.type == EffectKind.Heal)
                {
                    sb.Append($"\nHeal {e.min + b}-{e.max + b}");
                }
                else if (e.type == EffectKind.Status && this.enc.statuses)
                {
                    sb.Append($"\nApplies {this.catalog.Statuses[e.status].name} ({e.dur + sp.durationBonus} turns)");
                }
            }

            if (sp.projectiles > 1)
            {
                sb.Append($"\n{sp.projectiles} projectiles");
            }

            if (sp.casts > 1)
            {
                sb.Append($"\n{sp.casts} casts");
            }

            if (sp.supportNames.Count > 0)
            {
                sb.Append("\n<color=#8FE3FF>Orbs: " + string.Join(", ", sp.supportNames) + "</color>");
            }

            if (sp.perkNames.Count > 0)
            {
                sb.Append("\n<color=#FFD54A>Gear: " + string.Join(", ", sp.perkNames) + "</color>");
            }

            var r = this.Check(uid, i);
            if (r != "")
            {
                sb.Append($"\n<color=#FF7A6A>{r}</color>");
            }

            return sb.ToString();
        }
    }
}
