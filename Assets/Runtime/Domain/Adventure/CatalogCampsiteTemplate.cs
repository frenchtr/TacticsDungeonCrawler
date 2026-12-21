namespace Tactics.Runtime.Domain.Adventure
{
    /// <summary>
    /// Unity-free Campsite blueprint used by the C# catalog and tests.
    /// </summary>
    public sealed class CatalogCampsiteTemplate : ICampsiteTemplate
    {
        public CatalogCampsiteTemplate(string id, string name)
        {
            this.Id = id ?? string.Empty;
            this.Name = name ?? string.Empty;
        }

        public string Id { get; }
        public string Name { get; }
    }
}
