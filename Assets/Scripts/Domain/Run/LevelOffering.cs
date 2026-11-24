using System;
using System.Collections.Generic;
using TacticsDungeon.Domain.Shared;

namespace TacticsDungeon.Domain.Run
{
    /// <summary>
    /// Post-encounter level choice for a Hero. Presentation is owned by run-flow sibling.
    /// </summary>
    public sealed class LevelOffering
    {
        public EntityId HeroId { get; }
        public IReadOnlyList<string> AbilityChoices { get; }
        public bool IsResolved { get; private set; }
        public string ChosenAbilityId { get; private set; }

        public LevelOffering(EntityId heroId, IReadOnlyList<string> abilityChoices)
        {
            HeroId = heroId;
            AbilityChoices = abilityChoices ?? Array.Empty<string>();
            if (AbilityChoices.Count == 0)
                throw new ArgumentException("LevelOffering requires choices.", nameof(abilityChoices));
        }

        public void Choose(string abilityId)
        {
            if (IsResolved)
                throw new InvalidOperationException("LevelOffering already resolved.");

            var found = false;
            foreach (var choice in AbilityChoices)
            {
                if (choice == abilityId)
                {
                    found = true;
                    break;
                }
            }

            if (!found)
                throw new InvalidOperationException($"'{abilityId}' is not a valid LevelOffering choice.");

            ChosenAbilityId = abilityId;
            IsResolved = true;
        }
    }
}
