using Tactics.Runtime.Domain.Party;
namespace Tactics.Runtime.Domain.Party.Orbs
{
    public sealed class CompatibilityResult
    {
        public bool IsCompatible { get; }
        public string Reason { get; }

        private CompatibilityResult(bool isCompatible, string reason)
        {
            this.IsCompatible = isCompatible;
            this.Reason = reason ?? "";
        }

        public static CompatibilityResult Compatible()
        {
            return new CompatibilityResult(true, "");
        }

        public static CompatibilityResult Incompatible(string reason)
        {
            return new CompatibilityResult(false, reason);
        }
    }
}
