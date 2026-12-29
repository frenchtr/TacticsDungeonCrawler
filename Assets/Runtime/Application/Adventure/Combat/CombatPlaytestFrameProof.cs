namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Decides whether a capture may be trusted from frame-count proof.
    /// </summary>
    public static class CombatPlaytestFrameProof
    {
        public const string FramesNotAdvancingReason = "Frames are not advancing.";
        public const string NographicsReason = "A nographics player cannot capture a player-facing Game View still.";
        public const string CompositedGameViewSource = "composited-game-view";

        public static bool HasAdvanced(int startFrame, int currentFrame)
        {
            return currentFrame != startFrame;
        }

        public static CombatPlaytestCaptureResult Evaluate(int startFrame, int currentFrame)
        {
            if (!HasAdvanced(startFrame, currentFrame))
            {
                return CombatPlaytestCaptureResult.Rejected(string.Empty, FramesNotAdvancingReason);
            }

            return CombatPlaytestCaptureResult.Trusted(string.Empty, string.Empty, string.Empty);
        }
    }
}
