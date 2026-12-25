using System;
using System.Collections.Generic;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Adventure;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Domain.Party.Loadouts;
using Tactics.Runtime.Domain.Party.Orbs;

namespace Tactics.Runtime.Application.Adventure
{
    /// <summary>
    /// Owns Party, outing state, current Stop, doors, and Quest.
    /// </summary>
    public sealed class Adventure
    {
        private readonly GameCatalog catalog;
        private readonly CombatRandom random;
        private readonly Quest quest = new Quest();
        private AdventureDoor[] doors = Array.Empty<AdventureDoor>();
        private bool rewardsGranted;

        public Adventure(GameCatalog catalog, CombatRandom random, Party party)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            this.Party = party ?? throw new ArgumentNullException(nameof(party));
            this.CurrentEvent = new EventStop();
            this.CurrentShop = new ShopStop();
            this.StopPool = catalog.StopPool;
        }

        public Party Party { get; }

        public AdventureStopPool StopPool { get; }

        public Quest Quest => this.quest;

        public IEncounterTemplate CurrentEncounter { get; private set; }

        public CombatSession CurrentCombat { get; private set; }

        public OutsetStop CurrentOutset { get; private set; }

        public EventStop CurrentEvent { get; private set; }

        public CampsiteStop CurrentCampsite { get; private set; }

        public ShopStop CurrentShop { get; private set; }

        public IReadOnlyList<AdventureDoor> Doors => this.doors;

        public bool IsStarted { get; private set; }

        public bool IsAtOutset { get; private set; }

        public bool IsOver { get; private set; }

        public bool IsAwaitingOutfit { get; private set; }

        public Reward LastEncounterReward { get; private set; }

        public Summary Summary { get; private set; }

        public event Action OutsetRequested;

        public event Action CampsiteRequested;

        public event Action OutfitRequested;

        public event Action<CombatSession> CombatEncounterRequested;

        public event Action<Summary> SummaryReady;

        public void Begin()
        {
            if (this.IsStarted)
            {
                throw new InvalidOperationException("Adventure has already started.");
            }

            this.IsStarted = true;
            this.EnterOutset();
        }

        public void ChooseDoor(int doorIndex)
        {
            if (!this.IsStarted || this.IsOver || !this.IsAtOutset)
            {
                throw new InvalidOperationException("The Outset has no door to choose.");
            }

            if (doorIndex < 0 || doorIndex >= this.doors.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(doorIndex), "That door is not at the Outset.");
            }

            AdventureDoor chosen = this.doors[doorIndex];
            this.doors = Array.Empty<AdventureDoor>();
            this.IsAtOutset = false;
            this.CurrentOutset = null;
            this.StartStop(chosen);
        }

        public void CompleteCombatEncounter(bool victory)
        {
            if (!this.IsStarted || this.IsOver || this.IsAwaitingOutfit)
            {
                throw new InvalidOperationException("Adventure has no Combat Encounter to complete.");
            }

            this.CaptureCarriedResources();
            this.Party.RemoveKilledMembers();
            if (!victory)
            {
                this.EndInDefeat();
                return;
            }

            this.quest.RecordSkirmishVictory();
            this.GrantEncounterReward();
            if (!this.quest.IsCompleted)
            {
                this.BeginOutfitBeat();
                return;
            }

            this.GrantAdventureReward();
            this.EndWithSummary(false);
        }

        public void ContinueAfterRest()
        {
            if (!this.IsStarted || this.IsOver || this.CurrentCampsite == null)
            {
                throw new InvalidOperationException("The Adventure is not at a Campsite.");
            }

            this.CurrentCampsite = null;
            this.EnterOutset();
        }

        public void ContinueAfterOutfit()
        {
            if (!this.IsStarted || this.IsOver || !this.IsAwaitingOutfit)
            {
                throw new InvalidOperationException("The Adventure is not waiting to continue after Victory.");
            }

            this.IsAwaitingOutfit = false;
            this.LastEncounterReward = null;
            this.EnterOutset();
        }

        /// <summary>
        /// Uses a Consumable on the post-Victory outfit beat or at a Campsite.
        /// The Combat effect applies to carried Health and carried Mana. A Killed Character stays Killed.
        /// </summary>
        public CompatibilityResult TryUseOutfitConsumable(ICharacterTemplate partyMember, IItemTemplate item)
        {
            if (!this.IsStarted || this.IsOver || (!this.IsAwaitingOutfit && this.CurrentCampsite == null))
            {
                return CompatibilityResult.Incompatible("Consumables can be used after a non-final Victory or at a Campsite.");
            }

            if (partyMember == null)
            {
                return CompatibilityResult.Incompatible("Choose a Character to use that Consumable.");
            }

            if (item == null || !item.IsConsumable)
            {
                return CompatibilityResult.Incompatible("That Item cannot be used.");
            }

            if (this.Party.AvailableCount(item) <= 0)
            {
                return CompatibilityResult.Incompatible(item.Name + " is not in the Inventory.");
            }

            int carriedHealth = this.CarriedHealthOrFull(partyMember);
            if (carriedHealth <= 0)
            {
                return CompatibilityResult.Incompatible("A Killed Character stays Killed.");
            }

            Character character = partyMember.Create(
                new CharacterSpawn(
                    1,
                    "party",
                    new CellCoord(0, 0),
                    new CombatRules(),
                    this.CurrentEncounter,
                    this.random,
                    this.catalog));
            character.ApplyLoadout(this.Party.Evaluate(partyMember), new CombatRules());
            int nextHealth = carriedHealth;
            if (nextHealth > character.MaxHealth)
            {
                nextHealth = character.MaxHealth;
            }

            character.SetHealth(nextHealth);
            int carriedMana = this.CarriedManaOrFull(partyMember);
            int nextMana = carriedMana;
            if (nextMana > character.MaxMana)
            {
                nextMana = character.MaxMana;
            }

            character.SetMana(nextMana);

            var resolver = new EffectResolver(this.CurrentEncounter, this.catalog, this.random, new GrantedConditionResolver(), null);
            EffectContext context = EffectContext.ForCharacter(
                character,
                character,
                item,
                EffectTrigger.OnItemUse,
                1f,
                null,
                character.Cell,
                false,
                null,
                0,
                item.Name,
                null);
            resolver.ApplyEffects(item.UseEffects, context);
            this.Party.RecordCarriedHealth(partyMember, character.Health);
            this.Party.RecordCarriedMana(partyMember, character.Mana);
            return this.Party.TryUseItem(item);
        }

        public int OutfitHealth(ICharacterTemplate partyMember)
        {
            return this.CarriedHealthOrFull(partyMember);
        }

        public int OutfitMana(ICharacterTemplate partyMember)
        {
            return this.CarriedManaOrFull(partyMember);
        }

        private int CarriedHealthOrFull(ICharacterTemplate partyMember)
        {
            if (this.Party.TryGetCarriedHealth(partyMember, out int carriedHealth))
            {
                return carriedHealth;
            }

            return this.Party.Evaluate(partyMember).MaxHealth;
        }

        private int CarriedManaOrFull(ICharacterTemplate partyMember)
        {
            if (this.Party.TryGetCarriedMana(partyMember, out int carriedMana))
            {
                return carriedMana;
            }

            return this.Party.Evaluate(partyMember).MaxMana;
        }

        private void EnterOutset()
        {
            this.CurrentOutset = new OutsetStop();
            this.IsAtOutset = true;
            this.CurrentEncounter = null;
            this.CurrentCombat = null;
            this.CurrentCampsite = null;
            this.doors = AdventureDoorDraw.DrawPair(this.StopPool, this.random);
            this.OutsetRequested?.Invoke();
        }

        private void StartStop(AdventureDoor door)
        {
            if (door == null)
            {
                throw new InvalidOperationException("The chosen door has no Stop.");
            }

            if (door.Kind == AdventureStopKind.Campsite)
            {
                this.StartCampsite(door.Campsite);
                return;
            }

            this.StartSkirmish(door.Skirmish);
        }

        private void StartSkirmish(IEncounterTemplate encounter)
        {
            if (encounter == null)
            {
                throw new InvalidOperationException("The chosen door is missing its Skirmish.");
            }

            this.CurrentEncounter = encounter;
            this.CurrentCombat = new CombatSession(
                encounter,
                new CombatRules(),
                0.35f,
                this.catalog,
                this.random,
                this.Party);
            this.CurrentCombat.Build();
            this.CombatEncounterRequested?.Invoke(this.CurrentCombat);
        }

        private void StartCampsite(ICampsiteTemplate campsite)
        {
            if (campsite == null)
            {
                throw new InvalidOperationException("The chosen door is missing its Campsite.");
            }

            this.CurrentCampsite = new CampsiteStop(campsite);
            this.Party.Rest();
            this.CampsiteRequested?.Invoke();
        }

        private void CaptureCarriedResources()
        {
            if (this.CurrentCombat == null)
            {
                return;
            }

            foreach (int uid in this.CurrentCombat.PartyMemberUids)
            {
                if (!this.CurrentCombat.Characters.TryGetValue(uid, out Character character) || character == null || character.Template == null)
                {
                    continue;
                }

                this.Party.RecordCarriedHealth(character.Template, character.Health);
                this.Party.RecordCarriedMana(character.Template, character.Mana);
            }
        }

        private void GrantEncounterReward()
        {
            Reward encounterReward = Reward.Roll(this.catalog, true, this.random);
            this.Party.Grant(encounterReward);
            this.LastEncounterReward = encounterReward;
        }

        private void BeginOutfitBeat()
        {
            this.IsAwaitingOutfit = true;
            this.IsAtOutset = false;
            this.doors = Array.Empty<AdventureDoor>();
            this.CurrentOutset = null;
            this.CurrentCombat = null;
            this.CurrentCampsite = null;
            this.OutfitRequested?.Invoke();
        }

        private void GrantAdventureReward()
        {
            if (this.rewardsGranted)
            {
                return;
            }

            Reward adventureReward = Reward.Roll(this.catalog, true, this.random);
            this.Party.Grant(adventureReward);
            this.Summary = new Summary(
                false,
                "The Quest is complete. Return to Town.",
                this.LastEncounterReward,
                adventureReward);
            this.rewardsGranted = true;
        }

        private void EndInDefeat()
        {
            this.Party.ClearInventory();
            this.Summary = new Summary(
                true,
                "The Inventory is empty. Return to Town.",
                Reward.DefeatGrant(this.catalog),
                Reward.DefeatGrant(this.catalog));
            this.EndWithSummary(true);
        }

        private void EndWithSummary(bool isDefeat)
        {
            this.IsOver = true;
            this.IsAwaitingOutfit = false;
            this.IsAtOutset = false;
            this.doors = Array.Empty<AdventureDoor>();
            this.CurrentOutset = null;
            this.CurrentEncounter = null;
            this.CurrentCombat = null;
            this.CurrentEvent = null;
            this.CurrentCampsite = null;
            this.CurrentShop = null;
            if (this.Summary == null)
            {
                this.Summary = new Summary(isDefeat, string.Empty, null, null);
            }

            this.SummaryReady?.Invoke(this.Summary);
        }
    }
}
