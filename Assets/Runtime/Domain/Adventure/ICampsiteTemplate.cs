namespace Tactics.Runtime.Domain.Adventure
{
    /// <summary>
    /// Authored Campsite Stop. Rest play is owned by later Adventure work.
    /// </summary>
    public interface ICampsiteTemplate
    {
        string Id { get; }
        string Name { get; }
    }
}
