namespace Tactics.Runtime.Domain.ActionSlots
{
    /// <summary>
    /// Named group of Action Slots. A Container can lock or unlock on its own.
    /// </summary>
    public sealed class Container
    {
        public string Name { get; }

        public bool IsLocked { get; private set; }

        public Container(string name)
        {
            this.Name = name ?? string.Empty;
        }

        public void Lock()
        {
            this.IsLocked = true;
        }

        public void Unlock()
        {
            this.IsLocked = false;
        }
    }
}
