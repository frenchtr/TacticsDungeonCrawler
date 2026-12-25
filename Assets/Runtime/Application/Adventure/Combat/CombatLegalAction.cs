using Tactics.Runtime.Domain.Abilities;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// One Ability the selected Character may attempt, including rejection reasons.
    /// </summary>
    public sealed class CombatLegalAction
    {
        public int Index { get; }
        public string TemplateId { get; }
        public string Name { get; }
        public int Cost { get; }
        public int ManaCost { get; }
        public string RejectionReason { get; }
        public bool IsLegal => string.IsNullOrEmpty(this.RejectionReason);
        public bool IsPending { get; }
        public int RemainingCooldown { get; }
        public string Description { get; }
        public TargetKind Target { get; }

        public CombatLegalAction(
            int index,
            string templateId,
            string name,
            int cost,
            int manaCost,
            string rejectionReason,
            bool isPending,
            int remainingCooldown,
            string description,
            TargetKind target)
        {
            this.Index = index;
            this.TemplateId = templateId ?? string.Empty;
            this.Name = name ?? string.Empty;
            this.Cost = cost;
            this.ManaCost = manaCost < 0 ? 0 : manaCost;
            this.RejectionReason = rejectionReason ?? string.Empty;
            this.IsPending = isPending;
            this.RemainingCooldown = remainingCooldown;
            this.Description = description ?? string.Empty;
            this.Target = target;
        }
    }
}
