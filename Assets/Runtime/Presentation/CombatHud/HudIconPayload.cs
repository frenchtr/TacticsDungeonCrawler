using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Passives;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Hud
{
    /// <summary>
    /// Runtime payload for a reusable HUD icon.
    /// </summary>
    public sealed class HudIconPayload
    {
        public HudIconKind Kind { get; }
        public string Id { get; }
        public IItemTemplate Item { get; }
        public IPassiveTemplate Passive { get; }
        public IAbilityTemplate Ability { get; }
        public IItemTemplate SourceItem { get; }
        public IActorTemplate Hero { get; }
        public string SourceId { get; }
        public string HeroId => this.Hero != null ? this.Hero.Id : string.Empty;
        public string Location { get; }
        public bool FromPool { get; }
        public Sprite Sprite { get; }
        public string Caption { get; }

        public HudIconPayload(
            HudIconKind kind,
            string location,
            bool fromPool,
            Sprite sprite,
            string caption,
            IItemTemplate item = null,
            IPassiveTemplate passive = null,
            IAbilityTemplate ability = null,
            IItemTemplate sourceItem = null,
            IActorTemplate hero = null,
            string sourceId = null)
        {
            this.Kind = kind;
            this.Item = item;
            this.Passive = passive;
            this.Ability = ability;
            this.SourceItem = sourceItem;
            this.Hero = hero;
            this.Id = ReadId(item, passive, ability);
            this.Location = location;
            this.FromPool = fromPool;
            this.Sprite = sprite;
            this.Caption = caption;
            this.SourceId = !string.IsNullOrEmpty(sourceId)
                ? sourceId
                : (sourceItem != null ? sourceItem.Id : string.Empty);
        }

        private static string ReadId(IItemTemplate item, IPassiveTemplate passive, IAbilityTemplate ability)
        {
            if (item != null)
            {
                return item.Id;
            }

            if (passive != null)
            {
                return passive.Id;
            }

            if (ability != null)
            {
                return ability.Id;
            }

            return string.Empty;
        }
    }
}
