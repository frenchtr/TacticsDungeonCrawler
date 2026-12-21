using Tactics.Runtime.Domain.Party;
namespace Tactics.Runtime.Domain.Party.Loadouts
{
    /// <summary>
    /// One named source that contributes to a character's evaluated statistics.
    /// </summary>
    public sealed class StatContribution
    {
        public string Source { get; }
        public string Stat { get; }
        public int Amount { get; }

        public StatContribution(string source, string stat, int amount)
        {
            this.Source = source;
            this.Stat = stat;
            this.Amount = amount;
        }
    }
}
