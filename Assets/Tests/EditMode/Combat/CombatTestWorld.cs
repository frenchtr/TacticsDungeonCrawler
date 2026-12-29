using System;
using System.Collections.Generic;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Combat.Turns;
using Tactics.Runtime.Domain.Party.Orbs;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Party;
using GridBoard = Tactics.Runtime.Domain.Grid.Grid;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.EditMode.Combat
{
    /// <summary>
    /// Combat Encounter fixture. Reads go through the public Combat interface.
    /// Setup that has no public command stays on the smallest internal seam.
    /// </summary>
    internal sealed class CombatTestWorld
    {
        public CombatSession Session { get; }

        /// <summary>
        /// Live occupancy board. Effect tests need the same Grid the Encounter registered.
        /// </summary>
        internal GridBoard Grid => this.Session.Grid;

        public CombatTestWorld(string encounterId)
            : this(encounterId, new GameCatalog(), null)
        {
        }

        public CombatTestWorld(string encounterId, GameCatalog catalog, PartyModel partyLoadout)
        {
            this.Session = new CombatSession(
                CatalogFind.Encounter(catalog, encounterId),
                new CombatRules(),
                0f,
                catalog,
                new CombatRandom((minInclusive, maxExclusive) => minInclusive),
                partyLoadout ?? StartingPartyFixture.CreateOutfitted(catalog));
            this.Session.Build();
        }

        public Character PartyMember(string defId)
        {
            return this.FindCharacter(defId, "party");
        }

        public Character Enemy(string defId)
        {
            return this.FindCharacter(defId, "enemy");
        }

        public List<Character> Enemies(string defId)
        {
            var list = new List<Character>();
            IReadOnlyList<CharacterSnapshot> snapshots = this.EnemiesSnapshots(defId);
            for (int i = 0; i < snapshots.Count; i++)
            {
                list.Add(this.Character(snapshots[i].Uid));
            }

            return list;
        }

        public List<CharacterSnapshot> EnemiesSnapshots(string defId)
        {
            var list = new List<CharacterSnapshot>();
            IReadOnlyList<int> present = this.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = this.Session.Snapshot(present[i]);
                if (snapshot != null && snapshot.Side == "enemy" && snapshot.TemplateId == defId)
                {
                    list.Add(snapshot);
                }
            }

            return list;
        }

        public Character SpawnEnemy(string defId, CellCoord cell)
        {
            ICharacterTemplate template = CatalogFind.Character(this.Session.Catalog, defId);
            int uid = 1;
            IReadOnlyList<int> present = this.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                if (present[i] >= uid)
                {
                    uid = present[i] + 1;
                }
            }

            Character character = template.Create(new CharacterSpawn(
                uid,
                "enemy",
                cell,
                this.Session.Rules,
                this.Session.Encounter,
                new CombatRandom((min, max) => min),
                this.Session.Catalog));
            character.BindEncounterEffects(this.Session.Effects);
            this.Session.Characters[uid] = character;
            this.Session.EnemyUids.Add(uid);
            this.Session.Grid.Register(character);
            this.Session.Turns.Register(character);
            return character;
        }

        public void Place(Character character, CellCoord cell)
        {
            this.Place(character.Uid, cell);
        }

        public void Place(int uid, CellCoord cell)
        {
            Character character = this.Character(uid);
            this.Session.Grid.Remove(character.Uid);
            character.SetCell(cell);
            this.Session.Grid.Register(character);
        }

        public void Ready(Character character)
        {
            this.Ready(character.Uid);
        }

        public void Ready(int uid)
        {
            Character character = this.Character(uid);
            character.SetActionPoints(character.MaxAp);
            character.MovedThisTurn = 0;
            character.IsDone = false;
            for (int i = 0; i < character.Abilities.Count; i++)
            {
                character.Abilities[i].SetRemainingCooldown(0);
            }
        }

        public void SetHealth(int uid, int health)
        {
            this.Character(uid).SetHealth(health);
        }

        public void SetMana(int uid, int mana)
        {
            this.Character(uid).SetMana(mana);
        }

        public void SetActionPoints(int uid, int actionPoints)
        {
            this.Character(uid).SetActionPoints(actionPoints);
        }

        public void SetMovedThisTurn(int uid, int movedThisTurn)
        {
            this.Character(uid).MovedThisTurn = movedThisTurn;
        }

        public int AbilityIndex(Character character, string abilityId)
        {
            return this.AbilityIndex(character.Uid, abilityId);
        }

        public int AbilityIndex(int uid, string abilityId)
        {
            CharacterSnapshot snapshot = this.Session.Snapshot(uid);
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

        public CharacterSnapshot Snapshot(string defId, string side)
        {
            IReadOnlyList<int> present = this.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = this.Session.Snapshot(present[i]);
                if (snapshot != null && snapshot.Side == side && snapshot.TemplateId == defId)
                {
                    return snapshot;
                }
            }

            return null;
        }

        public CharacterSnapshot PartySnapshot(string defId)
        {
            return this.Snapshot(defId, "party");
        }

        public CharacterSnapshot EnemySnapshot(string defId)
        {
            return this.Snapshot(defId, "enemy");
        }

        /// <summary>
        /// Advances until the named Party member can act, then Selects that member.
        /// Turn skip stays on the internal setup seam.
        /// </summary>
        public Character SelectActingPartyMember(string templateId)
        {
            Character character = this.PartyMember(templateId);
            if (character == null)
            {
                throw new InvalidOperationException("The Combat Encounter is missing Party member " + templateId + ".");
            }

            for (int step = 0; step < 24; step++)
            {
                if (this.Session.CanAct(character.Uid))
                {
                    this.Ready(character);
                    this.Session.Submit(CombatCommand.Select(character.Uid));
                    return character;
                }

                CombatEncounterSnapshot snapshot = this.Session.EncounterSnapshot();
                if (snapshot.Selected > 0 && snapshot.CanAct(snapshot.Selected))
                {
                    this.Session.Submit(CombatCommand.EndTurn());
                    continue;
                }

                this.Session.AdvanceToNextGroup();
                this.SkipToPartyPhase();
            }

            throw new InvalidOperationException(templateId + " never received a Party Turn.");
        }

        public static bool HasCondition(CharacterSnapshot snapshot, string conditionId)
        {
            if (snapshot == null || snapshot.Conditions == null)
            {
                return false;
            }

            for (int i = 0; i < snapshot.Conditions.Count; i++)
            {
                if (snapshot.Conditions[i] != null && snapshot.Conditions[i].TemplateId == conditionId)
                {
                    return true;
                }
            }

            return false;
        }

        public string AbilityTemplateId(int uid, int abilityIndex)
        {
            CharacterSnapshot snapshot = this.Session.Snapshot(uid);
            if (snapshot == null || abilityIndex < 0 || abilityIndex >= snapshot.Abilities.Count)
            {
                return string.Empty;
            }

            return snapshot.Abilities[abilityIndex].TemplateId;
        }

        public void DefeatSide(string side)
        {
            IReadOnlyList<int> present = this.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = this.Session.Snapshot(present[i]);
                if (snapshot != null && snapshot.Side == side)
                {
                    this.Character(present[i]).SetHealth(0);
                }
            }
        }

        /// <summary>
        /// Ordinary player Move: Hover the destination Cell, Confirm, then FinishWalk.
        /// </summary>
        public CombatCommandResult ConfirmMove(CellCoord destination)
        {
            this.Session.Submit(CombatCommand.Hover(destination));
            CombatCommandResult result = this.Session.Submit(CombatCommand.Confirm());
            if (result.IsOk)
            {
                this.Session.FinishWalk();
            }

            return result;
        }

        /// <summary>
        /// Ordinary targeted Ability: ChooseAbility, Hover, Confirm, then FinishResolve.
        /// </summary>
        public CombatCommandResult ConfirmTargeted(int abilityIndex, CellCoord cell)
        {
            this.Session.Submit(CombatCommand.ChooseAbility(abilityIndex));
            this.Session.Submit(CombatCommand.Hover(cell));
            CombatCommandResult result = this.Session.Submit(CombatCommand.Confirm());
            this.Session.FinishResolve();
            return result;
        }

        /// <summary>
        /// Builds (already done by the constructor), starts Turns, and yields a Party player phase.
        /// A leading enemy Initiative Group is skipped with the internal Turn seam.
        /// </summary>
        public void OpenCombat()
        {
            this.Session.StartTurns();
            this.SkipToPartyPhase();

            if (this.Session.CurrentSide != "party" || this.Session.Selected <= 0)
            {
                throw new InvalidOperationException("OpenCombat did not reach a Party player phase.");
            }
        }

        public void BeginTurns()
        {
            this.Session.Turns.Begin();
        }

        public TurnEntry AdvanceTurn()
        {
            return this.Session.Turns.Advance();
        }

        public IReadOnlyList<int> AliveIn(TurnEntry entry)
        {
            return this.Session.Turns.AliveCharacters(entry);
        }

        public IReadOnlyList<int> AliveInCurrentGroup()
        {
            return this.Session.AliveInCurrentGroup();
        }

        public void BeginTurnOf(int uid)
        {
            this.Session.Turns.BeginTurnOf(uid);
        }

        public Character SelectedCharacter()
        {
            return this.Character(this.Session.Selected);
        }

        private Character FindCharacter(string defId, string side)
        {
            CharacterSnapshot snapshot = this.Snapshot(defId, side);
            if (snapshot == null)
            {
                return null;
            }

            return this.Character(snapshot.Uid);
        }

        private void SkipToPartyPhase()
        {
            int guard = 0;
            while (!this.Session.isOver && this.Session.CurrentSide != "party" && guard < 16)
            {
                this.Session.AdvanceToNextGroup();
                guard++;
            }
        }

        private Character Character(int uid)
        {
            return this.Session.Characters[uid];
        }
    }
}
