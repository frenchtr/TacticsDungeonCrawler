using System;
using Tactics.Runtime.Domain.Abilities;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Content
{
    /// <summary>
    /// Serializable ability grant stored on an actor template.
    /// </summary>
    [Serializable]
    public sealed class AbilityLoadoutData : IAbilityLoadout
    {
        [SerializeField] private string abilityId;
        [SerializeField] private string[] supportIds;

        public string AbilityId => this.abilityId;
        public string[] SupportIds => this.supportIds ?? Array.Empty<string>();

        public AbilityLoadoutData()
        {
        }

        public AbilityLoadoutData(string abilityId, string[] supportIds)
        {
            this.abilityId = abilityId ?? string.Empty;
            this.supportIds = supportIds ?? Array.Empty<string>();
        }
    }
}
