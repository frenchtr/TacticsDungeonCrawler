using System.Collections;
using Tactics.Runtime.Domain.Combat.AI;
using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    public class EnemyTurn
    {
        private readonly CombatSession session;
        private readonly EnemyPlanner planner;
        private readonly ActionSystem actions;
        private readonly System.Collections.Generic.Dictionary<int, Tactics.Runtime.Domain.Characters.Character> characters;

        public EnemyTurn(CombatSession session, EnemyPlanner planner, ActionSystem actions, System.Collections.Generic.Dictionary<int, Tactics.Runtime.Domain.Characters.Character> characters)
        {
            this.session = session;
            this.planner = planner;
            this.actions = actions;
            this.characters = characters;
        }

        private IEnumerator WaitActions()
        {
            while (this.session.IsBusy)
            {
                yield return null;
            }
        }

        public IEnumerator TakeTurn(int uid)
        {
            var c = this.characters[uid];
            if (this.actions.HasTelegraph(uid))
            {
                this.session.ResolveTelegraph(uid);
                yield return new UnityEngine.WaitForSeconds(0.6f);
                if (this.session.CheckEnd())
                {
                    yield break;
                }
            }

            if (c.IsStunnedNow)
            {
                this.session.Log($"{c.DisplayName} is stunned and loses its turn.");
                yield return new UnityEngine.WaitForSeconds(0.4f);
                yield break;
            }

            bool hasMoved = false;
            bool hasActed = false;
            for (int n = 0; n < 4; n++)
            {
                if (!c.IsAlive || c.Ap <= 0 || this.session.isOver)
                {
                    break;
                }

                var p = this.planner.MakePlan(uid);
                if (p == null)
                {
                    break;
                }

                if (p.move != c.Cell)
                {
                    this.session.TryMove(uid, p.move);
                    yield return this.WaitActions();
                    hasMoved = true;
                }

                if (!this.session.TryAbility(uid, p.abilityIndex, p.target).isOk)
                {
                    break;
                }

                hasActed = true;
                yield return this.WaitActions();
                yield return new UnityEngine.WaitForSeconds(this.session.EnemyStepDelay);
                if (this.session.CheckEnd())
                {
                    break;
                }
            }

            if (!hasActed && !hasMoved && c.IsAlive && !this.session.isOver)
            {
                var approach = this.planner.ChooseApproachCell(uid);
                if (approach != null && this.session.TryMove(uid, approach.Value).isOk)
                {
                    yield return this.WaitActions();
                }
                else
                {
                    this.session.Log($"{c.DisplayName} holds position.");
                }
            }
        }
    }
}
