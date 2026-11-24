// STUB: Domain/Encounter — prefer Domain branch types on merge; keep ubiquitous language identical.
using System;
using System.Collections.Generic;

namespace TacticsDungeonCrawler.Domain.Encounter
{
    public class Unit
    {
        public string Id { get; }
        public string DisplayName { get; }
        public Team Team { get; }
        public int MaxHp { get; }
        public int Hp { get; private set; }
        public int MaxAp { get; }
        public int Ap { get; private set; }
        public int Initiative { get; }
        public CellCoord Position { get; private set; }
        public bool IsDowned => Hp <= 0;
        public IReadOnlyList<AbilityDefinition> Abilities { get; }

        public Unit(
            string id,
            string displayName,
            Team team,
            int maxHp,
            int maxAp,
            int initiative,
            CellCoord position,
            IReadOnlyList<AbilityDefinition> abilities)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            DisplayName = displayName ?? id;
            Team = team;
            MaxHp = maxHp;
            Hp = maxHp;
            MaxAp = maxAp;
            Ap = maxAp;
            Initiative = initiative;
            Position = position;
            Abilities = abilities ?? Array.Empty<AbilityDefinition>();
        }

        public void PlaceAt(CellCoord coord) => Position = coord;

        public void RefreshAp() => Ap = MaxAp;

        public bool TrySpendAp(int cost)
        {
            if (cost < 0 || Ap < cost)
                return false;
            Ap -= cost;
            return true;
        }

        public int ApplyDamage(int amount)
        {
            if (amount <= 0 || IsDowned)
                return 0;
            var dealt = Math.Min(amount, Hp);
            Hp -= dealt;
            return dealt;
        }

        public int ApplyHealing(int amount)
        {
            if (amount <= 0 || IsDowned)
                return 0;
            var before = Hp;
            Hp = Math.Min(MaxHp, Hp + amount);
            return Hp - before;
        }

        public AbilityDefinition FindAbility(string abilityId)
        {
            foreach (var a in Abilities)
            {
                if (a.Id == abilityId)
                    return a;
            }

            return null;
        }

        public AbilityDefinition BasicAttack
        {
            get
            {
                foreach (var a in Abilities)
                {
                    if (a.IsBasicAttack)
                        return a;
                }

                return Abilities.Count > 0 ? Abilities[0] : null;
            }
        }
    }

    public sealed class Hero : Unit
    {
        public HeroRole Role { get; }

        public Hero(
            string id,
            string displayName,
            HeroRole role,
            int maxHp,
            int maxAp,
            int initiative,
            CellCoord position,
            IReadOnlyList<AbilityDefinition> abilities)
            : base(id, displayName, Team.Hero, maxHp, maxAp, initiative, position, abilities)
        {
            Role = role;
        }
    }

    public sealed class Enemy : Unit
    {
        public Enemy(
            string id,
            string displayName,
            int maxHp,
            int maxAp,
            int initiative,
            CellCoord position,
            IReadOnlyList<AbilityDefinition> abilities)
            : base(id, displayName, Team.Enemy, maxHp, maxAp, initiative, position, abilities)
        {
        }
    }
}
