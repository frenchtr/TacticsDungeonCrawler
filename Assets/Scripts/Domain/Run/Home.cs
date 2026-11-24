namespace TacticsDungeon.Domain.Run
{
    /// <summary>
    /// Meta Home hub. Present for ubiquitous language; MVP meta progression is OUT of scope.
    /// </summary>
    public sealed class Home
    {
        public string DisplayName { get; }

        public Home(string displayName = "Home")
        {
            DisplayName = displayName ?? "Home";
        }

        public Run StartRun(Party.Party party = null)
            => Run.CreateNew(party);
    }
}
