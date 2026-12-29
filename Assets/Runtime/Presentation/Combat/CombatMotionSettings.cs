using PrimeTween;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Shared Combat motion knobs. Character views read walk duration and ease from this asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Tactics/Combat Motion Settings")]
    public sealed class CombatMotionSettings : ScriptableObject
    {
        public const float DefaultWalkStepSeconds = 0.12f;
        public const Ease DefaultWalkEase = Ease.Linear;

        [Header("Walk")]
        [SerializeField]
        [Tooltip("Seconds spent walking each Cell. Must be greater than zero.")]
        private float walkStepSeconds = DefaultWalkStepSeconds;

        [SerializeField]
        [Tooltip("Ease applied to each Cell step. Back and Elastic eases are rejected.")]
        private Ease walkEase = DefaultWalkEase;

        public float WalkStepSeconds => this.walkStepSeconds;

        public Ease WalkEase => this.walkEase;

        public float ResolvedWalkStepSeconds
        {
            get
            {
                if (this.walkStepSeconds > 0f)
                {
                    return this.walkStepSeconds;
                }

                return DefaultWalkStepSeconds;
            }
        }

        public Ease ResolvedWalkEase
        {
            get
            {
                if (IsAllowedWalkEase(this.walkEase))
                {
                    return this.walkEase;
                }

                return DefaultWalkEase;
            }
        }

        public static bool IsAllowedWalkEase(Ease ease)
        {
            switch (ease)
            {
                case Ease.InElastic:
                case Ease.OutElastic:
                case Ease.InOutElastic:
                case Ease.InBack:
                case Ease.OutBack:
                case Ease.InOutBack:
                    return false;
                default:
                    return ease != Ease.Custom;
            }
        }

        public void ConfigureWalk(float stepSeconds, Ease ease)
        {
            this.walkStepSeconds = stepSeconds;
            this.walkEase = ease;
        }

        private void OnValidate()
        {
            this.ValidateKnobs(true);
        }

        private void ValidateKnobs(bool logWarnings)
        {
            if (this.walkStepSeconds <= 0f)
            {
                if (logWarnings)
                {
                    Debug.LogWarning("CombatMotionSettings walk duration must be greater than zero. Using 0.12 seconds.");
                }

                this.walkStepSeconds = DefaultWalkStepSeconds;
            }

            if (!IsAllowedWalkEase(this.walkEase))
            {
                if (logWarnings)
                {
                    Debug.LogWarning("CombatMotionSettings rejected a Back or Elastic walk ease. Using Linear.");
                }

                this.walkEase = DefaultWalkEase;
            }
        }
    }
}
