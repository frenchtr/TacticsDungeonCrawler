using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Default Combat presentation clock. Reads scaled <see cref="Time.deltaTime"/> and
    /// waits with <see cref="WaitForSeconds"/>, so pause still freezes motion.
    /// </summary>
    public sealed class UnityCombatPresentationClock : ICombatPresentationClock
    {
        public static readonly UnityCombatPresentationClock Shared = new UnityCombatPresentationClock();

        public float DeltaTime => Time.deltaTime;

        public object WaitForSeconds(float seconds)
        {
            return new WaitForSeconds(seconds);
        }

        public object WaitForStep()
        {
            return null;
        }
    }
}
