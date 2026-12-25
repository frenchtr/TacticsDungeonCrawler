using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Linq;
using System.Text;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Conditions;
using Tactics.Runtime.Domain.Grid;
using Grid = Tactics.Runtime.Domain.Grid.Grid;

[assembly: InternalsVisibleTo("Tactics.Application")]
[assembly: InternalsVisibleTo("Tactics.Tests.EditMode")]


namespace Tactics.Runtime.Domain.Combat
{
    internal class ActionSystem
    {
        private readonly Tactics.Runtime.Domain.Grid.Grid grid;
        private readonly CombatRules rules;
        private readonly IEncounterTemplate enc;
        private readonly Dictionary<int, Character> characters;
        private readonly GameCatalog catalog;
        private readonly CombatRandom random;
        private readonly EffectResolver effects;
        private readonly GrantedConditionResolver grantedConditions;
        public readonly List<Telegraph> telegraphs = new List<Telegraph>();
        public Func<bool> busyCheck;
        public Action<int> onDefeated;
        public Action<string> log;

        public ActionSystem(Tactics.Runtime.Domain.Grid.Grid grid, CombatRules rules, IEncounterTemplate enc, Dictionary<int, Character> characters, GameCatalog catalog, CombatRandom random)
            : this(grid, rules, enc, characters, catalog, random, null, null)
        {
        }

        public ActionSystem(
            Tactics.Runtime.Domain.Grid.Grid grid,
            CombatRules rules,
            IEncounterTemplate enc,
            Dictionary<int, Character> characters,
            GameCatalog catalog,
            CombatRandom random,
            EffectResolver effects,
            GrantedConditionResolver grantedConditions)
        {
            this.grid = grid;
            this.rules = rules;
            this.enc = enc;
            this.characters = characters;
            this.catalog = catalog;
            this.random = random;
            this.grantedConditions = grantedConditions
                ?? (effects != null ? effects.GrantedConditions : null)
                ?? new GrantedConditionResolver();
            this.effects = effects ?? new EffectResolver(enc, catalog, random, this.grantedConditions, grid);
        }

        private bool IsBusy => this.busyCheck != null && this.busyCheck();

        public int Count(int uid)
        {
            return this.characters.TryGetValue(uid, out var c) ? c.Abilities.Count : 0;
        }

        public Ability Spec(int uid, int i)
        {
            return this.characters.TryGetValue(uid, out var c) && i >= 0 && i < c.Abilities.Count ? c.Abilities[i] : null;
        }

        public int Cost(int uid, int i)
        {
            var sp = this.Spec(uid, i);
            var c = this.characters[uid];
            int n = sp.ActionPoints;
            if (n > 0)
            {
                n = CombatMath.Max(1, CombatRules.RoundHalfUp(n * this.rules.abilityCostScale));
            }

            if (sp.HasTag("ability") && !c.HasUsedAbility)
            {
                int d = c.GrantedConditionValue(condition => condition.FirstAbilityDiscount);
                if (d > 0)
                {
                    n = CombatMath.Max(1, n - d);
                }
            }

            return n;
        }

        public string Check(int uid, int i)
        {
            this.characters.TryGetValue(uid, out var c);
            var sp = this.Spec(uid, i);
            if (c == null || sp == null)
            {
                return "No such action";
            }

            if (!c.IsAlive)
            {
                return "Defeated";
            }

            if (this.IsBusy)
            {
                return "Wait for the current action";
            }

            if (sp.RemainingCooldown > 0)
            {
                return $"{sp.Name} is on cooldown ({sp.RemainingCooldown})";
            }

            int cost = this.Cost(uid, i);
            bool shortActionPoints = c.Ap < cost;
            bool shortMana = sp.ManaCost > 0 && c.Mana < sp.ManaCost;
            if (shortActionPoints && shortMana)
            {
                return $"Not enough AP and Mana for {sp.Name} (needs {cost} AP, {sp.ManaCost} Mana)";
            }

            if (shortActionPoints)
            {
                return $"Not enough AP for {sp.Name} (needs {cost})";
            }

            if (shortMana)
            {
                return $"Not enough Mana for {sp.Name} (needs {sp.ManaCost})";
            }

            return "";
        }

        public string CheckTarget(int uid, int i, CellCoord t)
        {
            var r = this.Check(uid, i);
            return r != "" ? r : this.grid.ReasonFrom(this.characters[uid], this.Spec(uid, i), this.characters[uid].Cell, t);
        }

        public int MoveCost(int uid, CellCoord t)
        {
            int s = this.grid.PathLength(uid, t);
            return s <= 0 ? -1 : s * this.grid.moveCost;
        }

        public string CanMove(int uid, CellCoord t)
        {
            if (!this.characters.TryGetValue(uid, out var c) || !c.IsAlive)
            {
                return "Defeated";
            }

            if (this.IsBusy)
            {
                return "Wait for the current action";
            }

            if (c.IsRootedNow)
            {
                return $"{c.DisplayName} is rooted";
            }

            if (!this.grid.IsFree(t))
            {
                return "That Cell is blocked";
            }

            if (c.MovedThisTurn >= c.MoveRange)
            {
                return $"{c.DisplayName} has moved its full {c.MoveRange} Cells this Turn";
            }

            if (this.MoveCost(uid, t) < 0)
            {
                return "Out of reach (AP or move range)";
            }

            return "";
        }

        public MoveResult PerformMove(int uid, CellCoord t)
        {
            var fail = this.CanMove(uid, t);
            if (fail != "")
            {
                return new MoveResult { isOk = false, fail = fail, uid = uid };
            }

            var c = this.characters[uid];
            var path = this.grid.Relocate(uid, t);
            if (path.Count == 0)
            {
                return new MoveResult { isOk = false, fail = "Out of reach (AP or move range)", uid = uid };
            }

            c.SpendAP(path.Count * this.grid.moveCost);
            c.MovedThisTurn += path.Count;
            return new MoveResult { isOk = true, uid = uid, path = path };
        }

        private void OnKilled(Character t, Character src, AbilityResult result)
        {
            result.logs.Add($"{t.Tag} is killed.");
            this.onDefeated?.Invoke(t.Uid);
            if (src != null && src.IsAlive)
            {
                int n = src.GrantedConditionValue(condition => condition.OnKillActionPoints);
                if (n > 0)
                {
                    var gainAp = new CatalogEffectTemplate(
                        "bloodlust:on-kill",
                        EffectKind.GainAP,
                        0,
                        0,
                        0,
                        n,
                        StatKind.None,
                        null);
                    EffectContext context = EffectContext.ForCharacter(
                        src,
                        src,
                        src.GrantedConditionName(condition => condition.OnKillActionPoints),
                        EffectTrigger.OnEnemyDefeated,
                        1f,
                        null,
                        CellCoord.None,
                        false,
                        this.grid,
                        0,
                        src.GrantedConditionName(condition => condition.OnKillActionPoints),
                        null);
                    this.effects.ApplyEffects(new IEffectTemplate[] { gainAp }, context);
                    result.logs.Add($"{src.Tag} {src.GrantedConditionName(condition => condition.OnKillActionPoints)}: +{n} AP");
                }
            }

            this.grantedConditions.AfterKill(src, t, result);
        }

        private float DamageMult(Character src, Character t, Ability sp)
        {
            float m = sp.DamageMultiplier * src.DamageMultiplier();
            m *= src.GrantedConditionBonusVs(t);

            return m;
        }

        private void ApplyEffects(Character src, Ability sp, Character t, AbilityResult result)
        {
            this.effects.Apply(src, sp, t, result, this.DamageMult(src, t, sp), this.OnKilled);
        }

        public AbilityResult Perform(int uid, int i, CellCoord t)
        {
            var fail = this.CheckTarget(uid, i, t);
            if (fail != "")
            {
                return new AbilityResult { isOk = false, fail = fail, uid = uid, index = i, target = t };
            }

            var c = this.characters[uid];
            var sp = this.Spec(uid, i);
            var result = new AbilityResult { isOk = true, uid = uid, index = i, target = t };
            c.SpendAP(this.Cost(uid, i));
            if (sp.ManaCost > 0)
            {
                c.SpendMana(sp.ManaCost);
                result.logs.Add($"{c.Tag} spends {sp.ManaCost} Mana.");
            }

            if (c.HasHide() && (sp.HasTag("attack") || sp.Effects.Any(e => e.Kind == EffectKind.Damage)))
            {
                c.RemoveHide();
            }

            if (sp.HasTag("ability"))
            {
                c.HasUsedAbility = true;
            }

            sp.StartCooldown();

            if (sp.IsTelegraphed)
            {
                this.telegraphs.Add(new Telegraph { cell = t, radius = sp.AreaRadius, owner = uid, index = i });
                c.IsTelegraphPending = true;
                c.SpendAP(c.Ap);
                result.isTelegraph = true;
                result.logs.Add($"{c.Tag} raises its club. <color=#FF5050>Red Cells will be smashed on its next turn!</color>");
                result.banner = $"<color=#FF5050>{c.DisplayName} winds up {sp.Name} - get out of the red Cells!</color>";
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
            if (this.characters.TryGetValue(uid, out var c))
            {
                c.IsTelegraphPending = false;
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
            var c = this.characters[uid];
            var sp = this.Spec(uid, t.index);
            c.IsTelegraphPending = false;
            var result = new AbilityResult
            {
                isOk = true,
                uid = uid,
                index = t.index,
                target = t.cell,
                banner = $"<color=#FF5050>{c.DisplayName} brings down {sp.Name}!</color>"
            };
            this.ResolveCasts(c, sp, t.cell, result);
            return result;
        }

        private void ResolveCasts(Character source, Ability ability, CellCoord target, AbilityResult result)
        {
            int casts = ability.Casts < 1 ? 1 : ability.Casts;
            var allHits = new List<int>();
            for (int cast = 0; cast < casts; cast++)
            {
                var hit = this.grid.Affected(source, ability, target);
                if (cast == 0)
                {
                    result.hits = hit;
                    if (hit.Count == 0 && ability.Target != TargetKind.Cell)
                    {
                        result.logs.Add($"{source.Tag} {ability.Name} hits nothing.");
                    }
                }

                if (casts > 1)
                {
                    result.logs.Add($"{source.Tag} {ability.Name} cast {cast + 1}/{casts}.");
                }

                foreach (var uid in hit)
                {
                    if (!allHits.Contains(uid))
                    {
                        allHits.Add(uid);
                    }

                    this.ApplyEffects(source, ability, this.characters[uid], result);
                }
            }

            result.hits = allHits;
        }

        public (int min, int max) Predict(int uid, int i, int targetUid)
        {
            if (!this.characters.TryGetValue(targetUid, out var t))
            {
                return (0, 0);
            }

            var c = this.characters[uid];
            var sp = this.Spec(uid, i);
            int lo = 0;
            int hi = 0;
            foreach (var e in sp.Effects)
            {
                if (e.Kind != EffectKind.Damage)
                {
                    continue;
                }

                int b = c.StatOf(e.Stat) / 2 + c.DamageBonus;
                float m = this.DamageMult(c, t, sp) * this.grantedConditions.OutgoingDamageMultiplier(c, t, sp);
                lo += CombatMath.Max(1, CombatRules.RoundHalfUp((e.Min + b) * m) - t.ArmorValue());
                hi += CombatMath.Max(1, CombatRules.RoundHalfUp((e.Max + b) * m) - t.ArmorValue());
            }

            int casts = sp.Casts < 1 ? 1 : sp.Casts;
            return (lo * casts, hi * casts);
        }

        public string Describe(int uid, int i)
        {
            var sp = this.Spec(uid, i);
            var c = this.characters[uid];
            var sb = new StringBuilder();
            sb.Append($"<b>{sp.Name}</b>   {this.Cost(uid, i)} AP");
            if (sp.ManaCost > 0)
            {
                sb.Append($"  ·  {sp.ManaCost} Mana");
            }
            if (sp.Range > 0)
            {
                sb.Append($"  ·  range {sp.Range}");
            }

            if (sp.AreaRadius > 0)
            {
                sb.Append($"  ·  area {sp.AreaRadius}");
            }

            if (sp.Cooldown > 0)
            {
                sb.Append($"  ·  cooldown {sp.Cooldown}");
            }

            sb.Append("\n").Append(sp.Description);
            foreach (var e in sp.Effects)
            {
                int b = c.StatOf(e.Stat) / 2 + c.DamageBonus;
                if (e.Kind == EffectKind.Damage)
                {
                    sb.Append($"\nDamage {e.Min + b}-{e.Max + b}" + (sp.DamageMultiplier != 1f ? $" x{sp.DamageMultiplier:0.##}" : ""));
                }
                else if (e.Kind == EffectKind.Heal)
                {
                    sb.Append($"\nHeal {e.Min + b}-{e.Max + b}");
                }
                else if (e.Kind == EffectKind.Condition)
                {
                    sb.Append($"\nApplies {(e.Condition != null ? e.Condition.Name : "condition")} ({e.Duration + sp.DurationBonus} turns)");
                }
            }

            if (sp.Projectiles > 1)
            {
                sb.Append($"\n{sp.Projectiles} projectiles");
            }

            if (sp.Casts > 1)
            {
                sb.Append($"\n{sp.Casts} casts");
            }

            if (sp.SupportNames.Count > 0)
            {
                sb.Append("\n<color=#8FE3FF>Orbs: " + string.Join(", ", sp.SupportNames) + "</color>");
            }

            if (sp.PerkNames.Count > 0)
            {
                sb.Append("\n<color=#FFD54A>Equipment: " + string.Join(", ", sp.PerkNames) + "</color>");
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
