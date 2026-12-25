using System.Collections.Generic;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.AI;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Tests.EditMode.Combat
{
    /// <summary>
    /// Scripted Skirmish plays used to compare Party Health spent and Kills.
    /// </summary>
    internal sealed class SkirmishPlayFixture
    {
        private const int GroupGuard = 40;

        public SkirmishPlayResult Run(string encounterId, SkirmishPlayKind play)
        {
            var world = new CombatTestWorld(encounterId);
            if (play == SkirmishPlayKind.Clustered)
            {
                this.ClusterParty(world);
            }

            int startHealth = this.PartyHealth(world);
            world.BeginTurns();
            int guard = 0;
            while (!world.Session.isOver && guard < GroupGuard)
            {
                TurnEntry entry = world.AdvanceTurn();
                if (entry == null)
                {
                    break;
                }

                IReadOnlyList<int> alive = world.AliveIn(entry);
                for (int i = 0; i < alive.Count; i++)
                {
                    world.BeginTurnOf(alive[i]);
                }

                if (entry.side == "party")
                {
                    world.Session.OnPlayerTurn();
                    for (int i = 0; i < alive.Count; i++)
                    {
                        if (!world.Session.isOver)
                        {
                            this.PlayPartyTurn(world, alive[i], play);
                        }
                    }
                }
                else
                {
                    for (int i = 0; i < alive.Count; i++)
                    {
                        if (!world.Session.isOver)
                        {
                            this.PlayEnemyTurn(world, alive[i]);
                        }
                    }
                }

                guard++;
            }

            world.Session.CheckEnd();
            CombatOutcome outcome = world.Session.Outcome();
            return new SkirmishPlayResult(
                world.Session.isOver,
                outcome.IsVictory,
                startHealth - this.PartyHealth(world),
                this.PartyKills(world),
                guard);
        }

        public static bool IsCheaper(SkirmishPlayResult candidate, SkirmishPlayResult baseline)
        {
            if (candidate.Kills < baseline.Kills)
            {
                return true;
            }

            return candidate.Kills == baseline.Kills && candidate.HealthSpent <= baseline.HealthSpent - 8;
        }

        public static bool SpendsClearlyMoreHealth(SkirmishPlayResult candidate, SkirmishPlayResult kitPlay)
        {
            return candidate.HealthSpent >= kitPlay.HealthSpent + 8;
        }

        private void PlayPartyTurn(CombatTestWorld world, int uid, SkirmishPlayKind play)
        {
            if (!world.Session.CanAct(uid))
            {
                return;
            }

            world.Session.Select(uid);
            CharacterSnapshot self = world.Session.Snapshot(uid);
            if (self == null || !self.IsAlive)
            {
                return;
            }

            if (play == SkirmishPlayKind.Clustered)
            {
                this.KeepClustered(world, uid);
            }

            if (play == SkirmishPlayKind.Kit)
            {
                this.PlayKitAbilities(world, uid, self.TemplateId);
            }

            if (play == SkirmishPlayKind.Defend)
            {
                this.TrySelfAbility(world, uid, "defend");
            }

            if (play == SkirmishPlayKind.MoveAttackDefend)
            {
                CharacterSnapshot wounded = world.Session.Snapshot(uid);
                if (wounded != null && wounded.IsAlive && wounded.Health * 2 <= wounded.MaxHealth)
                {
                    this.TrySelfAbility(world, uid, "defend");
                }
            }

            if (play == SkirmishPlayKind.Position)
            {
                this.PlayControlAbilities(world, uid, self.TemplateId);
            }

            int safety = 0;
            while (world.Session.CanAct(uid) && safety < 8)
            {
                safety++;
                CharacterSnapshot now = world.Session.Snapshot(uid);
                if (now == null || !now.IsAlive || now.Ap < 2)
                {
                    break;
                }

                if (this.TryAttackNearest(world, uid))
                {
                    continue;
                }

                if (!this.TryMoveTowardEnemy(world, uid))
                {
                    break;
                }
            }

            if (world.Session.CanAct(uid))
            {
                world.Session.Select(uid);
                world.Session.EndTurn();
            }
        }

        private void PlayKitAbilities(CombatTestWorld world, int uid, string templateId)
        {
            if (templateId == "rowan")
            {
                this.TrySelfAbility(world, uid, "s3_shield_wall");
                this.TrySelfAbility(world, uid, "s2_challenge");
            }
            else if (templateId == "sera")
            {
                this.TryAllyAbility(world, uid, "s2_ward");
                this.TryAllyAbility(world, uid, "s3_healing_light");
            }
            else if (templateId == "nyx")
            {
                this.TryEnemyAbility(world, uid, "s2_hamstring");
            }
            else if (templateId == "alden")
            {
                this.TrySelfAbility(world, uid, "s3_frost_nova");
                this.TryAreaAbility(world, uid, "s3_fireball");
            }
        }

        private void PlayControlAbilities(CombatTestWorld world, int uid, string templateId)
        {
            if (templateId == "nyx")
            {
                this.TryEnemyAbility(world, uid, "s2_hamstring");
            }
            else if (templateId == "alden")
            {
                this.TrySelfAbility(world, uid, "s3_frost_nova");
            }
        }

        private void ClusterParty(CombatTestWorld world)
        {
            this.PlaceIfPresent(world, "rowan", new CellCoord(5, 4));
            this.PlaceIfPresent(world, "sera", new CellCoord(5, 5));
            this.PlaceIfPresent(world, "nyx", new CellCoord(5, 6));
            this.PlaceIfPresent(world, "alden", new CellCoord(6, 6));
        }

        private void PlaceIfPresent(CombatTestWorld world, string templateId, CellCoord cell)
        {
            Character member = world.PartyMember(templateId);
            if (member == null || world.Grid.IsRock(cell) || world.Session.Occupant(cell) > 0)
            {
                return;
            }

            world.Place(member, cell);
        }

        private void KeepClustered(CombatTestWorld world, int uid)
        {
            CharacterSnapshot self = world.Session.Snapshot(uid);
            CellCoord center = this.PartyCenter(world);
            if (self == null || Square.Distance(self.Cell, center) <= 2)
            {
                return;
            }

            this.TryMoveTowardCell(world, uid, center);
        }

        private bool TryAttackNearest(CombatTestWorld world, int uid)
        {
            CharacterSnapshot self = world.Session.Snapshot(uid);
            int attack = this.AbilityIndex(self, "attack");
            if (attack < 0)
            {
                return false;
            }

            CharacterSnapshot target = this.NearestEnemyInRange(world, self, self.Abilities[attack].Range);
            if (target == null)
            {
                return false;
            }

            world.Session.Select(uid);
            AbilityResult result = world.Session.TryAbility(uid, attack, target.Cell);
            world.Session.FinishResolve();
            world.Session.CheckEnd();
            return result.isOk;
        }

        private bool TryMoveTowardEnemy(CombatTestWorld world, int uid)
        {
            CharacterSnapshot self = world.Session.Snapshot(uid);
            CharacterSnapshot enemy = this.NearestEnemy(world, self);
            if (self == null || enemy == null)
            {
                return false;
            }

            return this.TryMoveTowardCell(world, uid, enemy.Cell);
        }

        private bool TryMoveTowardControlTarget(CombatTestWorld world, int uid)
        {
            CharacterSnapshot self = world.Session.Snapshot(uid);
            CharacterSnapshot enemy = this.PreferredControlTarget(world, self, int.MaxValue);
            if (self == null || enemy == null)
            {
                return false;
            }

            return this.TryMoveTowardCell(world, uid, enemy.Cell);
        }

        private bool TryMoveTowardCell(CombatTestWorld world, int uid, CellCoord destination)
        {
            CharacterSnapshot self = world.Session.Snapshot(uid);
            if (self == null)
            {
                return false;
            }

            world.Session.Select(uid);
            CombatBoardSnapshot board = world.Session.Board();
            CellCoord best = self.Cell;
            int bestDistance = Square.Distance(self.Cell, destination);
            foreach (KeyValuePair<CellCoord, int> reachable in board.Reachable)
            {
                int distance = Square.Distance(reachable.Key, destination);
                if (distance < bestDistance)
                {
                    best = reachable.Key;
                    bestDistance = distance;
                }
            }

            if (best == self.Cell)
            {
                return false;
            }

            MoveResult moved = world.Session.TryMove(uid, best);
            world.Session.FinishWalk();
            return moved.isOk;
        }

        private void TrySelfAbility(CombatTestWorld world, int uid, string abilityId)
        {
            CharacterSnapshot self = world.Session.Snapshot(uid);
            int index = this.AbilityIndex(self, abilityId);
            if (index < 0 || self.Ap < self.Abilities[index].ActionPoints)
            {
                return;
            }

            world.Session.Select(uid);
            world.Session.TryAbility(uid, index, self.Cell);
            world.Session.FinishResolve();
            world.Session.CheckEnd();
        }

        private void TryEnemyAbility(CombatTestWorld world, int uid, string abilityId)
        {
            CharacterSnapshot self = world.Session.Snapshot(uid);
            int index = this.AbilityIndex(self, abilityId);
            if (index < 0)
            {
                return;
            }

            if (this.PreferredControlTarget(world, self, self.Abilities[index].Range) == null)
            {
                this.TryMoveTowardControlTarget(world, uid);
                self = world.Session.Snapshot(uid);
            }

            if (self == null)
            {
                return;
            }

            CharacterSnapshot target = this.PreferredControlTarget(world, self, self.Abilities[index].Range);
            if (target == null || self.Ap < self.Abilities[index].ActionPoints)
            {
                return;
            }

            world.Session.Select(uid);
            world.Session.TryAbility(uid, index, target.Cell);
            world.Session.FinishResolve();
            world.Session.CheckEnd();
        }

        private void TryAreaAbility(CombatTestWorld world, int uid, string abilityId)
        {
            CharacterSnapshot self = world.Session.Snapshot(uid);
            int index = this.AbilityIndex(self, abilityId);
            if (index < 0)
            {
                return;
            }

            CharacterSnapshot target = this.NearestEnemy(world, self);
            if (target == null || Square.Distance(self.Cell, target.Cell) > self.Abilities[index].Range)
            {
                return;
            }

            if (self.Ap < self.Abilities[index].ActionPoints)
            {
                return;
            }

            world.Session.Select(uid);
            world.Session.TryAbility(uid, index, target.Cell);
            world.Session.FinishResolve();
            world.Session.CheckEnd();
        }

        private void TryAllyAbility(CombatTestWorld world, int uid, string abilityId)
        {
            CharacterSnapshot self = world.Session.Snapshot(uid);
            int index = this.AbilityIndex(self, abilityId);
            if (index < 0)
            {
                return;
            }

            CharacterSnapshot ally = this.LowestHealthAlly(world, uid);
            if (ally == null)
            {
                return;
            }

            if (Square.Distance(self.Cell, ally.Cell) > self.Abilities[index].Range)
            {
                this.TryMoveTowardCell(world, uid, ally.Cell);
                self = world.Session.Snapshot(uid);
                ally = this.LowestHealthAlly(world, uid);
            }

            if (self == null || ally == null || Square.Distance(self.Cell, ally.Cell) > self.Abilities[index].Range)
            {
                return;
            }

            if (self.Ap < self.Abilities[index].ActionPoints)
            {
                return;
            }

            world.Session.Select(uid);
            world.Session.TryAbility(uid, index, ally.Cell);
            world.Session.FinishResolve();
            world.Session.CheckEnd();
        }

        private void PlayEnemyTurn(CombatTestWorld world, int uid)
        {
            int safety = 0;
            bool acted = false;
            bool moved = false;
            while (safety < 4)
            {
                safety++;
                CharacterSnapshot enemy = world.Session.Snapshot(uid);
                if (enemy == null || !enemy.IsAlive || enemy.Ap <= 0 || world.Session.isOver)
                {
                    break;
                }

                EnemyPlan plan = world.Session.PlanEnemy(uid);
                if (plan == null)
                {
                    break;
                }

                if (plan.move != enemy.Cell)
                {
                    MoveResult move = world.Session.TryMove(uid, plan.move);
                    world.Session.FinishWalk();
                    moved = moved || move.isOk;
                }

                AbilityResult ability = world.Session.TryAbility(uid, plan.abilityIndex, plan.target);
                world.Session.FinishResolve();
                world.Session.CheckEnd();
                if (!ability.isOk)
                {
                    break;
                }

                acted = true;
            }

            if (!acted && !moved)
            {
                this.TryMoveTowardEnemy(world, uid);
            }
        }

        private int PartyHealth(CombatTestWorld world)
        {
            int health = 0;
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                if (snapshot != null && snapshot.Side == "party" && snapshot.IsAlive)
                {
                    health += snapshot.Health;
                }
            }

            return health;
        }

        private int PartyKills(CombatTestWorld world)
        {
            int kills = 0;
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                if (snapshot != null && snapshot.Side == "party" && !snapshot.IsAlive)
                {
                    kills++;
                }
            }

            return kills;
        }

        private CharacterSnapshot PreferredControlTarget(CombatTestWorld world, CharacterSnapshot self, int range)
        {
            CharacterSnapshot skirmisher = this.NearestEnemyOfTemplate(world, self, "skirmish_skirmisher", range);
            if (skirmisher != null)
            {
                return skirmisher;
            }

            return this.NearestEnemyInRange(world, self, range);
        }

        private CharacterSnapshot NearestEnemyOfTemplate(
            CombatTestWorld world,
            CharacterSnapshot self,
            string templateId,
            int range)
        {
            CharacterSnapshot best = null;
            int bestDistance = int.MaxValue;
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                if (snapshot == null
                    || snapshot.Side != "enemy"
                    || !snapshot.IsAlive
                    || snapshot.TemplateId != templateId)
                {
                    continue;
                }

                int distance = Square.Distance(self.Cell, snapshot.Cell);
                if (distance <= range && distance < bestDistance)
                {
                    best = snapshot;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private CharacterSnapshot NearestEnemy(CombatTestWorld world, CharacterSnapshot self)
        {
            CharacterSnapshot best = null;
            int bestDistance = int.MaxValue;
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                if (snapshot == null || snapshot.Side != "enemy" || !snapshot.IsAlive)
                {
                    continue;
                }

                int distance = Square.Distance(self.Cell, snapshot.Cell);
                if (distance < bestDistance)
                {
                    best = snapshot;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private CharacterSnapshot NearestEnemyInRange(CombatTestWorld world, CharacterSnapshot self, int range)
        {
            CharacterSnapshot best = null;
            int bestDistance = int.MaxValue;
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                if (snapshot == null || snapshot.Side != "enemy" || !snapshot.IsAlive)
                {
                    continue;
                }

                int distance = Square.Distance(self.Cell, snapshot.Cell);
                if (distance <= range && distance < bestDistance)
                {
                    best = snapshot;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private CharacterSnapshot LowestHealthAlly(CombatTestWorld world, int uid)
        {
            CharacterSnapshot best = null;
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                if (snapshot == null || snapshot.Side != "party" || !snapshot.IsAlive)
                {
                    continue;
                }

                if (best == null || snapshot.Health < best.Health)
                {
                    best = snapshot;
                }
            }

            return best;
        }

        private CellCoord PartyCenter(CombatTestWorld world)
        {
            int x = 0;
            int z = 0;
            int count = 0;
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                if (snapshot != null && snapshot.Side == "party" && snapshot.IsAlive)
                {
                    x += snapshot.Cell.x;
                    z += snapshot.Cell.z;
                    count++;
                }
            }

            if (count == 0)
            {
                return new CellCoord(0, 0);
            }

            return new CellCoord(x / count, z / count);
        }

        private int AbilityIndex(CharacterSnapshot snapshot, string abilityId)
        {
            if (snapshot == null)
            {
                return -1;
            }

            for (int i = 0; i < snapshot.Abilities.Count; i++)
            {
                if (snapshot.Abilities[i].TemplateId == abilityId)
                {
                    return i;
                }
            }

            return -1;
        }
    }

    internal enum SkirmishPlayKind
    {
        AttackSpam,
        MoveAttackDefend,
        Kit,
        Defend,
        Position,
        Clustered
    }

    internal sealed class SkirmishPlayResult
    {
        public bool Finished { get; }

        public bool IsVictory { get; }

        public bool IsDefeat => this.Finished && !this.IsVictory;

        public int HealthSpent { get; }

        public int Kills { get; }

        public int Groups { get; }

        public SkirmishPlayResult(bool finished, bool isVictory, int healthSpent, int kills, int groups)
        {
            this.Finished = finished;
            this.IsVictory = isVictory;
            this.HealthSpent = healthSpent;
            this.Kills = kills;
            this.Groups = groups;
        }

        public override string ToString()
        {
            string outcome = !this.Finished ? "Timeout" : (this.IsVictory ? "Victory" : "Defeat");
            return outcome + " healthSpent=" + this.HealthSpent + " kills=" + this.Kills + " groups=" + this.Groups;
        }
    }
}
