using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Application.Session;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Party.Loadouts;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Runtime.Presentation.Party
{
    /// <summary>
    /// One Health, Mana, and Action Points readout for a Character at one moment.
    /// Party cards, Party detail, and Combat panels read this same source.
    /// </summary>
    public readonly struct PartyCharacterResources
    {
        public PartyCharacterResources(
            int health,
            int maxHealth,
            int mana,
            int maxMana,
            int actionPoints,
            int maxActionPoints)
        {
            this.Health = health;
            this.MaxHealth = maxHealth;
            this.Mana = mana;
            this.MaxMana = maxMana;
            this.ActionPoints = actionPoints;
            this.MaxActionPoints = maxActionPoints;
        }

        public int Health { get; }

        public int MaxHealth { get; }

        public int Mana { get; }

        public int MaxMana { get; }

        public int ActionPoints { get; }

        public int MaxActionPoints { get; }

        public static PartyCharacterResources FromCombat(CharacterSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return default;
            }

            return new PartyCharacterResources(
                snapshot.Health,
                snapshot.MaxHealth,
                snapshot.Mana,
                snapshot.MaxMana,
                snapshot.Ap,
                snapshot.MaxAp);
        }

        public static PartyCharacterResources Resolve(
            PartyModel party,
            ICharacterTemplate member,
            GameSession game,
            CombatEncounterSnapshot combatSnapshot)
        {
            if (party == null || member == null)
            {
                return default;
            }

            CharacterSnapshot combatCharacter = FindCombatCharacter(combatSnapshot, member);
            if (combatCharacter != null)
            {
                return FromCombat(combatCharacter);
            }

            EvaluatedLoadout build = party.Evaluate(member);
            int maxHealth = build.MaxHealth;
            int maxMana = build.MaxMana < 0 ? 0 : build.MaxMana;
            int maxActionPoints = new CombatRules().maxAp + build.Speed;
            int health = maxHealth;
            int mana = maxMana;
            if (UsesCarriedAdventureResources(game))
            {
                health = Clamp(game.OutfitHealth(member), maxHealth);
                mana = Clamp(game.OutfitMana(member), maxMana);
            }

            return new PartyCharacterResources(
                health,
                maxHealth,
                mana,
                maxMana,
                maxActionPoints,
                maxActionPoints);
        }

        private static bool UsesCarriedAdventureResources(GameSession game)
        {
            return game != null
                && (game.IsAwaitingOutfit || game.IsAtCampsite || game.IsAtOutset || game.IsCombatEncounterInProgress);
        }

        private static int Clamp(int current, int maximum)
        {
            if (current > maximum)
            {
                return maximum;
            }

            return current < 0 ? 0 : current;
        }

        private static CharacterSnapshot FindCombatCharacter(
            CombatEncounterSnapshot snapshot,
            ICharacterTemplate member)
        {
            if (snapshot == null || snapshot.Characters == null || member == null)
            {
                return null;
            }

            for (int i = 0; i < snapshot.Characters.Count; i++)
            {
                CharacterSnapshot character = snapshot.Characters[i];
                if (character != null
                    && character.Side == "party"
                    && character.TemplateId == member.Id)
                {
                    return character;
                }
            }

            return null;
        }
    }
}
