using System;
using System.Collections.Generic;
using System.Linq;
using TacticsDungeonCrawler.Domain.Catalog;
using TacticsDungeonCrawler.Domain.Party;
using TacticsDungeonCrawler.Domain.Shared;
using PartyAggregate = TacticsDungeonCrawler.Domain.Party.Party;

namespace TacticsDungeonCrawler.Domain.Encounter
{
    public enum EncounterStatus
    {
        Active,
        Won,
        Lost
    }

    /// <summary>Combat session aggregate — separate from Run (hotspot default).</summary>
    public sealed class Encounter
    {
        readonly Dictionary<string, ICombatUnit> _units = new Dictionary<string, ICombatUnit>();
        readonly List<string> _initiative = new List<string>();
        readonly List<DomainEvent> _pending = new List<DomainEvent>();
        int _initiativeIndex;
        int _enemySerial;

        public string Id { get; }
        public Board Board { get; }
        public EncounterStatus Status { get; private set; } = EncounterStatus.Active;
        public string ActiveUnitId { get; private set; }
        public int RemainingAp { get; private set; }
        public bool IsBossEncounter { get; }
        public IReadOnlyList<string> InitiativeOrder => _initiative;
        public IReadOnlyDictionary<string, ICombatUnit> Units => _units;

        public Encounter(string id, Board board, bool isBossEncounter = false)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Board = board ?? throw new ArgumentNullException(nameof(board));
            IsBossEncounter = isBossEncounter;
        }

        public static Encounter CreateSandbox(PartyAggregate party, bool boss = false)
        {
            var board = new Board(8, 8);
            var encounter = new Encounter(boss ? "boss" : "sandbox", board, boss);

            var heroSpawns = new[]
            {
                new CellCoord(1, 1),
                new CellCoord(1, 3),
                new CellCoord(1, 5)
            };
            for (var i = 0; i < party.Heroes.Count; i++)
            {
                var hero = party.Heroes[i];
                encounter.AddHero(hero, heroSpawns[i]);
            }

            if (boss)
            {
                encounter.AddEnemy(MvpCatalog.GetEnemy("overlord"), new CellCoord(6, 3));
                encounter.AddEnemy(MvpCatalog.GetEnemy("grub"), new CellCoord(5, 1));
            }
            else
            {
                encounter.AddEnemy(MvpCatalog.GetEnemy("grub"), new CellCoord(6, 2));
                encounter.AddEnemy(MvpCatalog.GetEnemy("spitter"), new CellCoord(6, 5));
            }

            return encounter;
        }

        public static Encounter CreateBranchHard(PartyAggregate party)
        {
            var board = new Board(8, 8);
            var encounter = new Encounter("combat_2b", board);
            var heroSpawns = new[] { new CellCoord(1, 1), new CellCoord(1, 3), new CellCoord(1, 5) };
            for (var i = 0; i < party.Heroes.Count; i++)
                encounter.AddHero(party.Heroes[i], heroSpawns[i]);

            encounter.AddEnemy(MvpCatalog.GetEnemy("grub"), new CellCoord(5, 1));
            encounter.AddEnemy(MvpCatalog.GetEnemy("grub"), new CellCoord(6, 3));
            encounter.AddEnemy(MvpCatalog.GetEnemy("spitter"), new CellCoord(5, 5));
            encounter.AddEnemy(MvpCatalog.GetEnemy("spitter"), new CellCoord(7, 4));
            return encounter;
        }

        public void AddHero(Hero hero, CellCoord cell)
        {
            var unit = new HeroCombatUnit(hero);
            _units[unit.Id] = unit;
            Board.Place(unit.Id, cell);
        }

        public EnemyCombatUnit AddEnemy(EnemyDefinition def, CellCoord cell)
        {
            var id = $"{def.Id}_{++_enemySerial}";
            var unit = new EnemyCombatUnit(id, def);
            _units[id] = unit;
            Board.Place(id, cell);
            return unit;
        }

        public IReadOnlyList<DomainEvent> Start()
        {
            _pending.Clear();
            _pending.Add(new EncounterStarted(Id));
            RebuildInitiative();
            _pending.Add(new InitiativeOrdered(_initiative.ToArray()));
            BeginTurnForCurrent();
            return Drain();
        }

        void RebuildInitiative()
        {
            _initiative.Clear();
            _initiative.AddRange(
                _units.Values
                    .Where(u => !u.IsDownedOrDefeated)
                    .OrderByDescending(u => u.Speed)
                    .ThenBy(u => u.Side == UnitSide.Hero ? 0 : 1)
                    .ThenBy(u => u.Id)
                    .Select(u => u.Id));
            _initiativeIndex = 0;
        }

        void BeginTurnForCurrent()
        {
            SkipDownedInInitiative();
            if (Status != EncounterStatus.Active) return;
            if (_initiative.Count == 0 ||
                _initiative.All(id => !_units.ContainsKey(id) || _units[id].SkipsTurns))
            {
                ResolveWipeOrWin();
                return;
            }

            ActiveUnitId = _initiative[_initiativeIndex];
            var unit = _units[ActiveUnitId];
            if (unit.SkipsTurns)
            {
                ResolveWipeOrWin();
                return;
            }

            RemainingAp = unit.MaxAp;
            _pending.Add(new TurnStarted(ActiveUnitId, RemainingAp));

            if (unit.Side == UnitSide.Enemy)
                RunEnemyTurn((EnemyCombatUnit)unit);
        }

        void SkipDownedInInitiative()
        {
            if (_initiative.Count == 0) return;
            var guarded = 0;
            while (guarded < _initiative.Count)
            {
                var id = _initiative[_initiativeIndex];
                if (_units.TryGetValue(id, out var unit) && !unit.SkipsTurns)
                    return;
                _initiativeIndex = (_initiativeIndex + 1) % _initiative.Count;
                guarded++;
            }
        }

        public IReadOnlyList<DomainEvent> MoveActive(CellCoord to)
        {
            EnsureHeroActive();
            var from = Board.Find(ActiveUnitId);
            var dist = from.ManhattanTo(to);
            if (dist <= 0) throw new InvalidOperationException("Must move at least 1 Cell.");
            if (dist > RemainingAp) throw new InvalidOperationException("Not enough AP to move.");
            if (!Board.InBounds(to) || Board.IsOccupied(to))
                throw new InvalidOperationException("Illegal move.");

            Board.Move(ActiveUnitId, to);
            SpendAp(dist);
            _pending.Add(new HeroMoved(ActiveUnitId, from, to));
            return Drain();
        }

        public IReadOnlyList<DomainEvent> BasicAttack(string targetId)
        {
            EnsureHeroActive();
            if (!_units.TryGetValue(targetId, out var target) || target.Side != UnitSide.Enemy || target.IsDownedOrDefeated)
                throw new InvalidOperationException("Invalid Basic Attack target.");
            var from = Board.Find(ActiveUnitId);
            var to = Board.Find(targetId);
            var hero = ((HeroCombatUnit)_units[ActiveUnitId]).Hero;
            if (from.ManhattanTo(to) > 1)
                throw new InvalidOperationException("Basic Attack requires adjacency.");
            if (RemainingAp < 1)
                throw new InvalidOperationException("Not enough AP.");

            SpendAp(1);
            var damage = hero.EffectiveAttackPower;
            _pending.Add(new BasicAttackResolved(ActiveUnitId, targetId, damage));
            _pending.AddRange(target.ApplyDamage(damage));
            AfterActionCleanup();
            return Drain();
        }

        public IReadOnlyList<DomainEvent> UseAbility(string abilityId, CellCoord? targetCell)
        {
            EnsureHeroActive();
            var heroUnit = (HeroCombatUnit)_units[ActiveUnitId];
            var ability = heroUnit.Hero.GetAbility(abilityId);
            var resolution = AbilityResolver.Resolve(heroUnit.Hero, ability, targetCell, Board, _units);
            if (RemainingAp < resolution.ApCost)
                throw new InvalidOperationException("Not enough AP for Ability.");

            SpendAp(resolution.ApCost);
            _pending.AddRange(resolution.Events);
            AfterActionCleanup();
            return Drain();
        }

        public IReadOnlyList<DomainEvent> EndTurn()
        {
            if (Status != EncounterStatus.Active)
                return Array.Empty<DomainEvent>();
            if (ActiveUnitId == null)
                return Array.Empty<DomainEvent>();

            _pending.Add(new TurnEnded(ActiveUnitId));
            if (_units[ActiveUnitId] is EnemyCombatUnit enemy)
                _pending.AddRange(enemy.TickStatuses());

            AdvanceInitiative();
            return Drain();
        }

        void AdvanceInitiative()
        {
            RemoveDefeatedEnemiesFromBoard();
            if (ResolveWipeOrWin()) return;

            // Refresh initiative list keeping relative order of living units
            var living = _initiative.Where(id => _units.ContainsKey(id) && !_units[id].IsDownedOrDefeated).ToList();
            if (living.Count == 0)
            {
                ResolveWipeOrWin();
                return;
            }

            var current = ActiveUnitId;
            _initiative.Clear();
            _initiative.AddRange(living);
            var idx = _initiative.IndexOf(current);
            _initiativeIndex = idx < 0 ? 0 : (idx + 1) % _initiative.Count;
            BeginTurnForCurrent();
        }

        void RunEnemyTurn(EnemyCombatUnit enemy)
        {
            if (enemy.IsRooted)
            {
                // Still can attack if in range; skip move
            }

            var heroes = _units.Values
                .Where(u => u.Side == UnitSide.Hero && !u.IsDownedOrDefeated)
                .Cast<HeroCombatUnit>()
                .ToList();
            if (heroes.Count == 0)
            {
                ResolveWipeOrWin();
                return;
            }

            var enemyCell = Board.Find(enemy.Id);
            var target = heroes
                .OrderBy(h => enemyCell.ManhattanTo(Board.Find(h.Id)))
                .First();
            var targetCell = Board.Find(target.Id);
            var dist = enemyCell.ManhattanTo(targetCell);

            if (!enemy.IsRooted && dist > enemy.AttackRange)
            {
                var step = StepToward(enemyCell, targetCell);
                if (step.HasValue && RemainingAp > 0 && !Board.IsOccupied(step.Value))
                {
                    Board.Move(enemy.Id, step.Value);
                    SpendAp(1);
                    _pending.Add(new EnemyMoved(enemy.Id, enemyCell, step.Value));
                    enemyCell = step.Value;
                    dist = enemyCell.ManhattanTo(targetCell);
                }
            }

            if (dist <= enemy.AttackRange && RemainingAp > 0)
            {
                SpendAp(1);
                _pending.Add(new BasicAttackResolved(enemy.Id, target.Id, enemy.AttackPower));
                _pending.AddRange(target.ApplyDamage(enemy.AttackPower));
            }

            AfterActionCleanup();
            // Auto end enemy turn
            _pending.Add(new TurnEnded(enemy.Id));
            _pending.AddRange(enemy.TickStatuses());
            if (!ResolveWipeOrWin())
            {
                RemoveDefeatedEnemiesFromBoard();
                var living = _initiative.Where(id => _units.ContainsKey(id) && !_units[id].IsDownedOrDefeated).ToList();
                var current = ActiveUnitId;
                _initiative.Clear();
                _initiative.AddRange(living);
                var idx = _initiative.IndexOf(current);
                _initiativeIndex = idx < 0 ? 0 : (idx + 1) % Math.Max(1, _initiative.Count);
                if (_initiative.Count > 0)
                    BeginTurnForCurrent();
            }
        }

        CellCoord? StepToward(CellCoord from, CellCoord to)
        {
            var options = new List<CellCoord>();
            if (to.X != from.X)
                options.Add(new CellCoord(from.X + Math.Sign(to.X - from.X), from.Y));
            if (to.Y != from.Y)
                options.Add(new CellCoord(from.X, from.Y + Math.Sign(to.Y - from.Y)));
            foreach (var opt in options)
            {
                if (Board.InBounds(opt) && !Board.IsOccupied(opt))
                    return opt;
            }
            return null;
        }

        void AfterActionCleanup()
        {
            RemoveDefeatedEnemiesFromBoard();
            ResolveWipeOrWin();
        }

        void RemoveDefeatedEnemiesFromBoard()
        {
            foreach (var unit in _units.Values.Where(u => u.Side == UnitSide.Enemy && u.IsDownedOrDefeated).ToList())
                Board.Remove(unit.Id);
        }

        bool ResolveWipeOrWin()
        {
            var heroesAlive = _units.Values.Any(u => u.Side == UnitSide.Hero && !u.IsDownedOrDefeated);
            var enemiesAlive = _units.Values.Any(u => u.Side == UnitSide.Enemy && !u.IsDownedOrDefeated);

            if (!heroesAlive)
            {
                Status = EncounterStatus.Lost;
                _pending.Add(new EncounterLost(Id));
                ActiveUnitId = null;
                RemainingAp = 0;
                return true;
            }

            if (!enemiesAlive)
            {
                Status = EncounterStatus.Won;
                _pending.Add(new EncounterWon(Id));
                ActiveUnitId = null;
                RemainingAp = 0;
                return true;
            }

            return false;
        }

        void EnsureHeroActive()
        {
            if (Status != EncounterStatus.Active)
                throw new InvalidOperationException("Encounter is not active.");
            if (ActiveUnitId == null || !_units.TryGetValue(ActiveUnitId, out var unit) || unit.Side != UnitSide.Hero)
                throw new InvalidOperationException("Not a Hero turn.");
            if (unit.SkipsTurns)
                throw new InvalidOperationException("Downed Hero skips Turns.");
        }

        void SpendAp(int amount)
        {
            if (amount > RemainingAp) throw new InvalidOperationException("AP cannot go negative.");
            RemainingAp -= amount;
            _pending.Add(new ActionPointsSpent(ActiveUnitId, amount, RemainingAp));
        }

        IReadOnlyList<DomainEvent> Drain()
        {
            var copy = _pending.ToArray();
            _pending.Clear();
            return copy;
        }

        public HeroCombatUnit ActiveHeroOrNull()
        {
            if (ActiveUnitId != null && _units.TryGetValue(ActiveUnitId, out var u) && u is HeroCombatUnit hero)
                return hero;
            return null;
        }

        public LootTable BuildVictoryLoot(bool hardBranch, bool grantOrb)
        {
            var gold = hardBranch ? 35 : (IsBossEncounter ? 50 : 20);
            var items = new List<string>();
            var orbs = new List<OrbKind>();

            if (hardBranch)
                items.Add("ember_edge");
            else if (IsBossEncounter)
                items.Add("ward_plate");
            else if (new Random(Id.GetHashCode()).NextDouble() < 0.5)
                items.Add("iron_blade");

            if (grantOrb)
                orbs.Add(OrbKind.Bloodprice);
            else if (IsBossEncounter)
                orbs.Add(OrbKind.Widen);

            return new LootTable(gold, items.ToArray(), orbs.ToArray());
        }
    }

    public readonly struct LootTable
    {
        public int Gold { get; }
        public string[] ItemDefIds { get; }
        public OrbKind[] Orbs { get; }

        public LootTable(int gold, string[] itemDefIds, OrbKind[] orbs)
        {
            Gold = gold;
            ItemDefIds = itemDefIds;
            Orbs = orbs;
        }
    }
}
