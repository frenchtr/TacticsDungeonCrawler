using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// One action-bar Item the selected Character may attempt, including rejection reasons.
    /// </summary>
    public sealed class CombatLegalItem
    {
        public IItemTemplate Item { get; }
        public int Count { get; }
        public string RejectionReason { get; }
        public bool IsLegal => string.IsNullOrEmpty(this.RejectionReason);

        public CombatLegalItem(IItemTemplate item, int count, string rejectionReason)
        {
            this.Item = item;
            this.Count = count;
            this.RejectionReason = rejectionReason ?? string.Empty;
        }
    }
}
