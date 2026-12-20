using System.Collections.Generic;
using Tactics.Runtime.Application.Combat;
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
                encounterId,
                new CombatRules(),
                0f,
                catalog,
                new CombatRandom((minInclusive, maxExclusive) => minInclusive),
                orbLoadout,
                partyLoadout);
            this.Session.Build();
        }

        public UnitState Hero(string defId)
        {
            foreach (int uid in this.Session.HeroUids)
            {
                var unit = this.Session.Units[uid];
                if (unit.defId == defId)
                {
                    return unit;
                }
            }

            return null;
        }

        public UnitState Enemy(string defId)
        {
            foreach (int uid in this.Session.EnemyUids)
            {
                var unit = this.Session.Units[uid];
                if (unit.defId == defId)
                {
                    return unit;
                }
            }

            return null;
        }

        public List<UnitState> Enemies(string defId)
        {
            var list = new List<UnitState>();
            foreach (int uid in this.Session.EnemyUids)
            {
                var unit = this.Session.Units[uid];
                if (unit.defId == defId)
                {
                    list.Add(unit);
                }
            }

            return list;
        }

        public void Place(UnitState unit, HexCoord cell)
        {
            this.Session.Board.Remove(unit.uid);
            unit.cell = cell;
            this.Session.Board.Register(unit);
        }

        public void Ready(UnitState unit)
        {
            unit.ap = unit.maxAp;
            unit.movedThisTurn = 0;
            unit.isDone = false;
            unit.isRootedNow = false;
            for (int i = 0; i < unit.cooldowns.Count; i++)
            {
                unit.cooldowns[i] = 0;
            }
        }

        public int AbilityIndex(UnitState unit, string abilityId)
        {
            for (int i = 0; i < unit.abilities.Count; i++)
            {
                if (unit.abilities[i].id == abilityId)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
