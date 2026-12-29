namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Presentation timing for Combat walk, punch, shrink, and resolve waits.
    /// Production uses scaled Unity time. Tests inject a clock they can advance.
    /// </summary>
    public interface ICombatPresentationClock
    {
        /// <summary>
        /// Scaled seconds elapsed since the previous presentation step.
        /// </summary>
        float DeltaTime { get; }

        /// <summary>
        /// Yield instruction that completes after <paramref name="seconds"/> of this clock.
        /// </summary>
        object WaitForSeconds(float seconds);

        /// <summary>
        /// Yield instruction that completes on the next presentation step.
        /// </summary>
        object WaitForStep();
    }
}
