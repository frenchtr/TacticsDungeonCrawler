namespace Tactics.Runtime.Domain.Abilities
{
    /// <summary>
    /// Read-only copy of a runtime ability for HUD, AI, and views.
    /// </summary>
    public sealed class AbilitySnapshot
    {
        public string TemplateId { get; }
        public string Name { get; }
        public string Icon { get; }
        public string Description { get; }
        public int ActionPoints { get; }
        public int ManaCost { get; }
        public int Range { get; }
        public int AreaRadius { get; }
        public int Cooldown { get; }
        public int RemainingCooldown { get; }
        public TargetKind Target { get; }
        public AffectsKind Affects { get; }
        public bool IsTelegraphed { get; }
        public string[] Tags { get; }
        public float DamageMultiplier { get; }

        public AbilitySnapshot(
            string templateId,
            string name,
            string icon,
            string description,
            int actionPoints,
            int manaCost,
            int range,
            int areaRadius,
            int cooldown,
            int remainingCooldown,
            TargetKind target,
            AffectsKind affects,
            bool isTelegraphed,
            string[] tags,
            float damageMultiplier)
        {
            this.TemplateId = templateId;
            this.Name = name;
            this.Icon = icon;
            this.Description = description;
            this.ActionPoints = actionPoints;
            this.ManaCost = manaCost < 0 ? 0 : manaCost;
            this.Range = range;
            this.AreaRadius = areaRadius;
            this.Cooldown = cooldown;
            this.RemainingCooldown = remainingCooldown;
            this.Target = target;
            this.Affects = affects;
            this.IsTelegraphed = isTelegraphed;
            this.Tags = tags;
            this.DamageMultiplier = damageMultiplier;
        }
    }
}
