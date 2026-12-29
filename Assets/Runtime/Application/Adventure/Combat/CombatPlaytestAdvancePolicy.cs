using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Scripted policy that drinks a Health Potion when a Party member is below half Health,
    /// otherwise Attacks the nearest living enemy, moves toward that enemy, or Ends Turn.
    /// </summary>
    public sealed class CombatPlaytestAdvancePolicy : ICombatPlaytestPolicy
    {
        private const int GridSize = 16;
        private const string HealthPotionId = "health_potion";
        private const string AttackAbilityId = "attack";

        public void SubmitNextAction(CombatPlaytestSession session)
        {
            CombatEncounterSnapshot snapshot = session.Snapshot();
            int actorUid = ChooseActorUid(snapshot);
            if (actorUid > 0 && snapshot.Selected != actorUid)
            {
                session.Select(actorUid);
                snapshot = session.Snapshot();
            }

            if (TryUseHealthPotion(session, snapshot))
            {
                return;
            }

            CharacterSnapshot enemy = NearestLivingEnemy(snapshot);
            if (enemy != null && TryAttack(session, snapshot, enemy))
            {
                return;
            }

            if (enemy != null && TryMoveToward(session, snapshot, enemy.Cell))
            {
                return;
            }

            session.EndTurn();
        }

        private static int ChooseActorUid(CombatEncounterSnapshot snapshot)
        {
            int woundedReady = FirstReadyUidBelowHalfHealth(snapshot);
            if (woundedReady > 0 && HasLegalHealthPotion(snapshot))
            {
                return woundedReady;
            }

            if (snapshot.Selected > 0 && snapshot.CanAct(snapshot.Selected))
            {
                return snapshot.Selected;
            }

            if (snapshot.ReadyUids != null && snapshot.ReadyUids.Count > 0)
            {
                return snapshot.ReadyUids[0];
            }

            return snapshot.Selected;
        }

        private static int FirstReadyUidBelowHalfHealth(CombatEncounterSnapshot snapshot)
        {
            if (snapshot.ReadyUids == null)
            {
                return 0;
            }

            for (int i = 0; i < snapshot.ReadyUids.Count; i++)
            {
                CharacterSnapshot character = snapshot.Character(snapshot.ReadyUids[i]);
                if (character != null && IsBelowHalfHealth(character))
                {
                    return character.Uid;
                }
            }

            return 0;
        }

        private static bool TryUseHealthPotion(CombatPlaytestSession session, CombatEncounterSnapshot snapshot)
        {
            CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
            if (selected == null || !IsBelowHalfHealth(selected) || !HasLegalHealthPotion(snapshot))
            {
                return false;
            }

            CombatCommandResult result = session.UseItem(HealthPotionId);
            return result.IsOk;
        }

        private static bool TryAttack(
            CombatPlaytestSession session,
            CombatEncounterSnapshot snapshot,
            CharacterSnapshot enemy)
        {
            CombatLegalAction attack = FindLegalAttack(snapshot);
            if (attack == null)
            {
                return false;
            }

            session.ChooseAbility(attack.Index);
            session.Hover(enemy.Cell);
            CombatForecast forecast = session.Snapshot().ForecastFor(enemy.Uid);
            if (forecast.DamageMax <= 0)
            {
                session.Cancel();
                return false;
            }

            CombatCommandResult confirm = session.Confirm();
            if (confirm.IsOk)
            {
                return true;
            }

            session.Cancel();
            return false;
        }

        private static bool TryMoveToward(
            CombatPlaytestSession session,
            CombatEncounterSnapshot snapshot,
            CellCoord target)
        {
            CellCoord step = ReachableCellToward(session, snapshot, target);
            if (step == CellCoord.None)
            {
                return false;
            }

            session.Hover(step);
            CombatCommandResult confirm = session.Confirm();
            return confirm.IsOk;
        }

        private static CombatLegalAction FindLegalAttack(CombatEncounterSnapshot snapshot)
        {
            if (snapshot.LegalActions == null)
            {
                return null;
            }

            for (int i = 0; i < snapshot.LegalActions.Count; i++)
            {
                CombatLegalAction action = snapshot.LegalActions[i];
                if (action == null || !action.IsLegal || action.Target == TargetKind.Self)
                {
                    continue;
                }

                if (action.TemplateId == AttackAbilityId)
                {
                    return action;
                }
            }

            return null;
        }

        private static CharacterSnapshot NearestLivingEnemy(CombatEncounterSnapshot snapshot)
        {
            CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
            CharacterSnapshot nearest = null;
            int bestDistance = int.MaxValue;
            for (int i = 0; i < snapshot.Characters.Count; i++)
            {
                CharacterSnapshot character = snapshot.Characters[i];
                if (character == null || character.Side != "enemy" || !character.IsAlive)
                {
                    continue;
                }

                int distance = selected == null ? 0 : Distance(selected.Cell, character.Cell);
                if (nearest == null || distance < bestDistance)
                {
                    nearest = character;
                    bestDistance = distance;
                }
            }

            return nearest;
        }

        private static CellCoord ReachableCellToward(
            CombatPlaytestSession session,
            CombatEncounterSnapshot snapshot,
            CellCoord target)
        {
            CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
            if (selected == null)
            {
                return CellCoord.None;
            }

            int currentDistance = Distance(selected.Cell, target);
            int maxRadius = selected.Ap > 0 ? selected.Ap : GridSize;
            if (maxRadius > GridSize)
            {
                maxRadius = GridSize;
            }

            for (int radius = 1; radius <= maxRadius; radius++)
            {
                CellCoord best = CellCoord.None;
                int bestDistance = currentDistance;
                for (int x = 0; x < GridSize; x++)
                {
                    for (int z = 0; z < GridSize; z++)
                    {
                        CellCoord cell = new CellCoord(x, z);
                        if (Distance(selected.Cell, cell) != radius)
                        {
                            continue;
                        }

                        int distance = Distance(cell, target);
                        if (distance >= currentDistance)
                        {
                            continue;
                        }

                        session.Hover(cell);
                        CombatEncounterSnapshot hovered = session.Snapshot();
                        if (hovered.PreviewSpend <= 0 || hovered.Pending >= 0)
                        {
                            continue;
                        }

                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            best = cell;
                        }
                    }
                }

                if (best != CellCoord.None)
                {
                    return best;
                }
            }

            return CellCoord.None;
        }

        private static bool HasLegalHealthPotion(CombatEncounterSnapshot snapshot)
        {
            if (snapshot.LegalItems == null)
            {
                return false;
            }

            for (int i = 0; i < snapshot.LegalItems.Count; i++)
            {
                CombatLegalItem item = snapshot.LegalItems[i];
                if (item != null && item.IsLegal && item.Item != null && item.Item.Id == HealthPotionId)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsBelowHalfHealth(CharacterSnapshot character)
        {
            return character.MaxHealth > 0 && character.Health * 2 < character.MaxHealth;
        }

        private static int Distance(CellCoord from, CellCoord to)
        {
            int dx = from.x - to.x;
            if (dx < 0)
            {
                dx = -dx;
            }

            int dz = from.z - to.z;
            if (dz < 0)
            {
                dz = -dz;
            }

            return dx > dz ? dx : dz;
        }
    }
}
