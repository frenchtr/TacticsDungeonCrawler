using System;
using System.Collections.Generic;
using TacticsDungeonCrawler.Domain.Catalog;
using TacticsDungeonCrawler.Domain.Party;
using TacticsDungeonCrawler.Domain.Shared;

namespace TacticsDungeonCrawler.Domain.Encounter
{
    public interface ICombatUnit
    {
        string Id { get; }
        string DisplayName { get; }
        UnitSide Side { get; }
        int Hp { get; }
        int MaxHp { get; }
        int Speed { get; }
        int MaxAp { get; }
        bool IsDownedOrDefeated { get; }
        bool SkipsTurns { get; }
        int AttackPower { get; }
        int AttackRange { get; }
        IReadOnlyList<DomainEvent> ApplyDamage(int amount);
        IReadOnlyList<DomainEvent> ApplyHealing(int amount);
    }

    public sealed class HeroCombatUnit : ICombatUnit
    {
        public Hero Hero { get; }
        public string Id => Hero.Id;
        public string DisplayName => Hero.DisplayName;
        public UnitSide Side => UnitSide.Hero;
        public int Hp => Hero.Hp;
        public int MaxHp => Hero.MaxHp;
        public int Speed => Hero.Speed;
        public int MaxAp => Hero.MaxAp;
        public bool IsDownedOrDefeated => Hero.IsDowned;
        public bool SkipsTurns => Hero.IsDowned;
        public int AttackPower => Hero.EffectiveAttackPower;
        public int AttackRange => 1;

        public HeroCombatUnit(Hero hero) => Hero = hero ?? throw new ArgumentNullException(nameof(hero));

        public IReadOnlyList<DomainEvent> ApplyDamage(int amount) => Hero.ApplyDamage(amount);
        public IReadOnlyList<DomainEvent> ApplyHealing(int amount) => Hero.ApplyHealing(amount);
    }

    public sealed class EnemyCombatUnit : ICombatUnit
    {
        public string Id { get; }
        public string DefinitionId { get; }
        public string DisplayName { get; }
        public UnitSide Side => UnitSide.Enemy;
        public int MaxHp { get; }
        public int Hp { get; private set; }
        public int Speed { get; }
        public int MaxAp { get; }
        public int AttackPower { get; }
        public int AttackRange { get; }
        public bool IsBoss { get; }
        public bool IsDownedOrDefeated => Hp <= 0;
        public bool SkipsTurns => Hp <= 0;

        readonly Dictionary<string, int> _statuses = new Dictionary<string, int>();

        public EnemyCombatUnit(string instanceId, EnemyDefinition def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            Id = instanceId;
            DefinitionId = def.Id;
            DisplayName = def.DisplayName;
            MaxHp = def.MaxHp;
            Hp = def.MaxHp;
            Speed = def.Speed;
            MaxAp = def.MaxAp;
            AttackPower = def.AttackPower;
            AttackRange = def.AttackRange;
            IsBoss = def.IsBoss;
        }

        public bool IsRooted => _statuses.ContainsKey("root") && _statuses["root"] > 0;
        public bool IsMarked => _statuses.ContainsKey("mark") && _statuses["mark"] > 0;

        public void ApplyStatus(string statusId, int duration) => _statuses[statusId] = duration;

        public IReadOnlyList<DomainEvent> TickStatuses()
        {
            var events = new List<DomainEvent>();
            var keys = new List<string>(_statuses.Keys);
            foreach (var key in keys)
            {
                _statuses[key]--;
                if (_statuses[key] <= 0)
                {
                    _statuses.Remove(key);
                    events.Add(new StatusExpired(Id, key));
                }
            }
            return events;
        }

        public IReadOnlyList<DomainEvent> ApplyDamage(int amount)
        {
            if (Hp <= 0 || amount <= 0) return Array.Empty<DomainEvent>();
            var mult = IsMarked ? 2 : 1;
            var dealt = amount * mult;
            Hp = Math.Max(0, Hp - dealt);
            var events = new List<DomainEvent> { new DamageApplied(Id, dealt, Hp) };
            if (Hp == 0)
                events.Add(new EnemyDefeated(Id));
            return events;
        }

        public IReadOnlyList<DomainEvent> ApplyHealing(int amount)
        {
            if (amount <= 0 || Hp <= 0) return Array.Empty<DomainEvent>();
            Hp = Math.Min(MaxHp, Hp + amount);
            return new DomainEvent[] { new HealingApplied(Id, amount, Hp) };
        }
    }
}
