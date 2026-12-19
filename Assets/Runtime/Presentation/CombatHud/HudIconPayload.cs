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
        public string SourceId { get; }
        public string HeroId { get; }
        public string Location { get; }
        public bool FromPool { get; }
        public Sprite Sprite { get; }
        public string Caption { get; }

        public HudIconPayload(
            HudIconKind kind,
            string id,
            string location,
            bool fromPool,
            Sprite sprite,
            string caption,
            string sourceId = null,
            string heroId = null)
        {
            this.Kind = kind;
            this.Id = id;
            this.Location = location;
            this.FromPool = fromPool;
            this.Sprite = sprite;
            this.Caption = caption;
            this.SourceId = sourceId;
            this.HeroId = heroId;
        }
    }
}
