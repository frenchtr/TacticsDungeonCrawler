using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Conditions
{
    /// <summary>
    /// Read-only copy of a runtime condition for HUD, AI, and views.
    /// </summary>
    public sealed class ConditionSnapshot
    {
        public string TemplateId { get; }
        public string Name { get; }
        public int Duration { get; }
        public int Stacks { get; }
        public int Amount { get; }
        public int SourceUid { get; }
        public bool PreventsActions { get; }
        public bool PreventsMovement { get; }
        public bool ForcesTarget { get; }
        public bool AbsorbsDamage { get; }
        public bool GrantsStealth { get; }
        public ColorRgba Color { get; }

        public ConditionSnapshot(
            string templateId,
            string name,
            int duration,
            int stacks,
            int amount,
            int sourceUid,
            bool preventsActions,
            bool preventsMovement,
            bool forcesTarget,
            bool absorbsDamage,
            bool grantsStealth,
            ColorRgba color)
        {
            this.TemplateId = templateId;
            this.Name = name;
            this.Duration = duration;
            this.Stacks = stacks;
            this.Amount = amount;
            this.SourceUid = sourceUid;
            this.PreventsActions = preventsActions;
            this.PreventsMovement = preventsMovement;
            this.ForcesTarget = forcesTarget;
            this.AbsorbsDamage = absorbsDamage;
            this.GrantsStealth = grantsStealth;
            this.Color = color;
        }
    }
}
