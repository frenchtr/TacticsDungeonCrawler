using System.Collections.Generic;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Party;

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

        public CombatTestWorld(string encounterId, GameCatalog catalog, PartyOrbLoadout orbLoadout, Party partyLoadout)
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

        public Character PartyMember(string defId)
        {
            foreach (int uid in this.Session.PartyMemberUids)
            {
                Character character = this.Session.Characters[uid];
                if (character.TemplateId == defId)
                {
                    return character;
                }
            }

            return null;
        }

        public Character Enemy(string defId)
        {
            foreach (int uid in this.Session.EnemyUids)
            {
                Character character = this.Session.Characters[uid];
                if (character.TemplateId == defId)
                {
                    return character;
                }
            }

            return null;
        }

        public List<Character> Enemies(string defId)
        {
            var list = new List<Character>();
            foreach (int uid in this.Session.EnemyUids)
            {
                Character character = this.Session.Characters[uid];
                if (character.TemplateId == defId)
                {
                    list.Add(character);
                }
            }

            return list;
        }

        public void Place(Character character, CellCoord cell)
        {
            this.Session.Grid.Remove(character.Uid);
            character.SetCell(cell);
            this.Session.Grid.Register(character);
        }

        public void Ready(Character character)
        {
            character.SetActionPoints(character.MaxAp);
            character.MovedThisTurn = 0;
            character.IsDone = false;
            for (int i = 0; i < character.Abilities.Count; i++)
            {
                character.Abilities[i].SetRemainingCooldown(0);
            }
        }

        public int AbilityIndex(Character character, string abilityId)
        {
            for (int i = 0; i < character.Abilities.Count; i++)
            {
                if (character.Abilities[i].TemplateId == abilityId)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
