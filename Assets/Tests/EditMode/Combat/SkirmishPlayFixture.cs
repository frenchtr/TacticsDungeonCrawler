using System.Collections.Generic;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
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
            int startHealth = this.PartyHealth(world);
            int maxPartySpread = this.PartySpread(world);
            world.OpenCombat();
            int guard = 0;
            while (!world.Session.isOver && guard < GroupGuard)
            {
                CombatEncounterSnapshot snapshot = world.Session.EncounterSnapshot();
                if (snapshot.CurrentSide == "party")
                {
                    IReadOnlyList<int> ready = snapshot.ReadyUids;
                    for (int i = 0; i < ready.Count; i++)
                    {
                        if (!world.Session.isOver)
                        {
                            this.PlayPartyTurn(world, ready[i], play);
                        }
                    }
                }
                else
                {
                    IReadOnlyList<int> alive = world.AliveInCurrentGroup();
                    for (int i = 0; i < alive.Count; i++)
                    {
                        if (!world.Session.isOver)
                        {
                            this.PlayEnemyTurn(world, alive[i]);
                        }
                    }
                }

                if (!world.Session.isOver)
                {
                    world.Session.AdvanceToNextGroup();
                }

                int spread = this.PartySpread(world);
                if (spread > maxPartySpread)
                {
                    maxPartySpread = spread;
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
                guard,
                maxPartySpread);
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

            world.Session.Submit(CombatCommand.Select(uid));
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

                if (play == SkirmishPlayKind.Clustered)
                {
                    if (!this.TryMoveTowardEnemyWhileClustered(world, uid))
                    {
                        break;
                    }

                    continue;
                }

                if (!this.TryMoveTowardEnemy(world, uid))
                {
                    break;
                }
            }

            if (play == SkirmishPlayKind.Clustered)
            {
                this.KeepClustered(world, uid);
            }

            if (world.Session.CanAct(uid))
            {
                world.Session.Submit(CombatCommand.Select(uid));
                world.Session.Submit(CombatCommand.EndTurn());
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

        private void KeepClustered(CombatTestWorld world, int uid)
        {
            int safety = 0;
            while (world.Session.CanAct(uid) && safety < 8)
            {
                safety++;
                CharacterSnapshot self = world.Session.Snapshot(uid);
                CellCoord center = this.PartyCenter(world);
                if (self == null || !self.IsAlive || Square.Distance(self.Cell, center) <= 2)
                {
                    return;
                }

                if (!this.TryMoveTowardCell(world, uid, center))
                {
                    return;
                }
            }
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

            world.Session.Submit(CombatCommand.Select(uid));
            CombatCommandResult result = this.ConfirmTargeted(world, attack, target.Cell);
            world.Session.CheckEnd();
            return result.IsOk;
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

        private bool TryMoveTowardEnemyWhileClustered(CombatTestWorld world, int uid)
        {
            CharacterSnapshot self = world.Session.Snapshot(uid);
            CharacterSnapshot enemy = this.NearestEnemy(world, self);
            if (self == null || enemy == null)
            {
                return false;
            }

            world.Session.Submit(CombatCommand.Select(uid));
            CombatBoardSnapshot board = world.Session.Board();
            CellCoord best = self.Cell;
            int bestDistance = Square.Distance(self.Cell, enemy.Cell);
            foreach (KeyValuePair<CellCoord, int> reachable in board.Reachable)
            {
                if (!this.StaysClustered(world, uid, reachable.Key))
                {
                    continue;
                }

                int distance = Square.Distance(reachable.Key, enemy.Cell);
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

            return this.ConfirmMove(world, best).IsOk;
        }

        private bool StaysClustered(CombatTestWorld world, int uid, CellCoord destination)
        {
            return Square.Distance(destination, this.PartyCenterIfMemberAt(world, uid, destination)) <= 2;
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

            world.Session.Submit(CombatCommand.Select(uid));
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

            return this.ConfirmMove(world, best).IsOk;
        }

        private void TrySelfAbility(CombatTestWorld world, int uid, string abilityId)
        {
            CharacterSnapshot self = world.Session.Snapshot(uid);
            int index = this.AbilityIndex(self, abilityId);
            if (index < 0 || self.Ap < self.Abilities[index].ActionPoints)
            {
                return;
            }

            world.Session.Submit(CombatCommand.Select(uid));
            this.ResolveAbility(world, uid, index, self.Cell);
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

            world.Session.Submit(CombatCommand.Select(uid));
            this.ResolveAbility(world, uid, index, target.Cell);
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

            world.Session.Submit(CombatCommand.Select(uid));
            this.ResolveAbility(world, uid, index, target.Cell);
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

            world.Session.Submit(CombatCommand.Select(uid));
            this.ResolveAbility(world, uid, index, ally.Cell);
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
                this.TryEnemyMoveTowardNearestPartyMember(world, uid);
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

        private int PartySpread(CombatTestWorld world)
        {
            CellCoord center = this.PartyCenter(world);
            int spread = 0;
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                if (snapshot == null || snapshot.Side != "party" || !snapshot.IsAlive)
                {
                    continue;
                }

                int distance = Square.Distance(snapshot.Cell, center);
                if (distance > spread)
                {
                    spread = distance;
                }
            }

            return spread;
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

        private CellCoord PartyCenterIfMemberAt(CombatTestWorld world, int uid, CellCoord destination)
        {
            int x = 0;
            int z = 0;
            int count = 0;
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                if (snapshot == null || snapshot.Side != "party" || !snapshot.IsAlive)
                {
                    continue;
                }

                if (present[i] == uid)
                {
                    x += destination.x;
                    z += destination.z;
                }
                else
                {
                    x += snapshot.Cell.x;
                    z += snapshot.Cell.z;
                }

                count++;
            }

            if (count == 0)
            {
                return destination;
            }

            return new CellCoord(x / count, z / count);
        }

        private void TryEnemyMoveTowardNearestPartyMember(CombatTestWorld world, int uid)
        {
            CharacterSnapshot enemy = world.Session.Snapshot(uid);
            CharacterSnapshot nearest = null;
            int bestDistance = int.MaxValue;
            IReadOnlyList<int> present = world.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = world.Session.Snapshot(present[i]);
                if (snapshot == null || snapshot.Side != "party" || !snapshot.IsAlive)
                {
                    continue;
                }

                int distance = Square.Distance(enemy.Cell, snapshot.Cell);
                if (distance < bestDistance)
                {
                    nearest = snapshot;
                    bestDistance = distance;
                }
            }

            if (enemy == null || nearest == null)
            {
                return;
            }

            CombatBoardSnapshot board = world.Session.Board();
            CellCoord best = enemy.Cell;
            int bestToward = Square.Distance(enemy.Cell, nearest.Cell);
            foreach (KeyValuePair<CellCoord, int> reachable in board.Reachable)
            {
                int distance = Square.Distance(reachable.Key, nearest.Cell);
                if (distance < bestToward)
                {
                    best = reachable.Key;
                    bestToward = distance;
                }
            }

            if (best == enemy.Cell)
            {
                return;
            }

            MoveResult moved = world.Session.TryMove(uid, best);
            world.Session.FinishWalk();
        }

        private CombatCommandResult ConfirmMove(CombatTestWorld world, CellCoord destination)
        {
            world.Session.Submit(CombatCommand.Hover(destination));
            CombatCommandResult moved = world.Session.Submit(CombatCommand.Confirm());
            if (moved.IsOk)
            {
                world.Session.FinishWalk();
            }

            return moved;
        }

        private CombatCommandResult ConfirmTargeted(CombatTestWorld world, int abilityIndex, CellCoord cell)
        {
            world.Session.Submit(CombatCommand.ChooseAbility(abilityIndex));
            world.Session.Submit(CombatCommand.Hover(cell));
            CombatCommandResult result = world.Session.Submit(CombatCommand.Confirm());
            world.Session.FinishResolve();
            return result;
        }

        private void ResolveAbility(CombatTestWorld world, int uid, int index, CellCoord cell)
        {
            CharacterSnapshot self = world.Session.Snapshot(uid);
            if (self != null && index >= 0 && index < self.Abilities.Count && self.Abilities[index].Target == TargetKind.Self)
            {
                world.Session.Submit(CombatCommand.ChooseAbility(index));
                world.Session.FinishResolve();
                return;
            }

            this.ConfirmTargeted(world, index, cell);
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

        public int MaxPartySpread { get; }

        public SkirmishPlayResult(bool finished, bool isVictory, int healthSpent, int kills, int groups, int maxPartySpread)
        {
            this.Finished = finished;
            this.IsVictory = isVictory;
            this.HealthSpent = healthSpent;
            this.Kills = kills;
            this.Groups = groups;
            this.MaxPartySpread = maxPartySpread;
        }

        public override string ToString()
        {
            string outcome = !this.Finished ? "Timeout" : (this.IsVictory ? "Victory" : "Defeat");
            return outcome + " healthSpent=" + this.HealthSpent + " kills=" + this.Kills + " groups=" + this.Groups + " spread=" + this.MaxPartySpread;
        }
    }
}
