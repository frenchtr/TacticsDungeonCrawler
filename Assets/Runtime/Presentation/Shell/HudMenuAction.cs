namespace Tactics.Runtime.Presentation.Shell
{
    /// <summary>
    /// One context-menu command for a HUD icon.
    /// </summary>
    public sealed class HudMenuAction
    {
        public string Label { get; }
        public System.Action Invoke { get; }

        public HudMenuAction(string label, System.Action invoke)
        {
            this.Label = label;
            this.Invoke = invoke;
        }
    }
}
