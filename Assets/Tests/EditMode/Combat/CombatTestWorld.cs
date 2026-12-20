using System.Collections.Generic;
using Tactics.Runtime.Application.Combat;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Builds;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Orbs;

namespace Tactics.Tests.EditMode.Combat
{
    internal sealed class CombatTestWorld
    {
        public CombatSession Session { get; }

        public CombatTestWorld(string encounterId)
            : this(encounterId, new GameCatalog(), null)
        {
        }

        public CombatTestWorld(string encounterId, GameCatalog catalog, PartyOrbLoadout loadout)
            : this(encounterId, catalog, loadout, null)
        {
        }

        public CombatTestWorld(string encounterId, GameCatalog catalog, PartyOrbLoadout orbLoadout, PartyLoadout partyLoadout)
        {
            this.Session = new CombatSession(
                CatalogFind.Encounter(catalog, encounterId),
                new CombatRules(),
                0f,
                catalog,
                new CombatRandom((minInclusive, maxExclusive) => minInclusive),
                orbLoadout,
                partyLoadout);
            this.Session.Build();
        }

        public Actor Hero(string defId)
        {
            foreach (int uid in this.Session.HeroUids)
            {
                Actor unit = this.Session.Units[uid];
                if (unit.TemplateId == defId)
                {
                    return unit;
                }
            }

            return null;
        }

        public Actor Enemy(string defId)
        {
            foreach (int uid in this.Session.EnemyUids)
            {
                Actor unit = this.Session.Units[uid];
                if (unit.TemplateId == defId)
                {
                    return unit;
                }
            }

            return null;
        }

        public List<Actor> Enemies(string defId)
        {
            var list = new List<Actor>();
            foreach (int uid in this.Session.EnemyUids)
            {
                Actor unit = this.Session.Units[uid];
                if (unit.TemplateId == defId)
                {
                    list.Add(unit);
                }
            }

            return list;
        }

        public void Place(Actor unit, HexCoord cell)
        {
            this.Session.Board.Remove(unit.Uid);
            unit.SetCell(cell);
            this.Session.Board.Register(unit);
        }

        public void Ready(Actor unit)
        {
            unit.SetActionPoints(unit.MaxAp);
            unit.MovedThisTurn = 0;
            unit.IsDone = false;
            for (int i = 0; i < unit.Abilities.Count; i++)
            {
                unit.Abilities[i].SetRemainingCooldown(0);
            }
        }

        public int AbilityIndex(Actor unit, string abilityId)
        {
            for (int i = 0; i < unit.Abilities.Count; i++)
            {
                if (unit.Abilities[i].TemplateId == abilityId)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
