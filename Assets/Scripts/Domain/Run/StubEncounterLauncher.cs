namespace TacticsDungeonCrawler.Domain.Run
{
    /// <summary>
    /// Placeholder Encounter launcher until the Encounter sandbox branch merges.
    /// Presentation shows Win/Lose buttons that call <see cref="Resolve"/>.
    /// </summary>
    public sealed class StubEncounterLauncher : IEncounterLauncher
    {
        EncounterLaunchRequest _active;

        public bool IsEncounterActive => _active != null;
        public EncounterLaunchRequest ActiveRequest => _active;

        public void Launch(EncounterLaunchRequest request)
        {
            _active = request;
        }

        public void Cancel()
        {
            _active = null;
        }

        public void Resolve(bool won)
        {
            if (_active == null)
                return;

            var request = _active;
            _active = null;
            var result = won
                ? EncounterResult.Victory(request.RunId, request.RoomId, request.EncounterId)
                : EncounterResult.Defeat(request.RunId, request.RoomId, request.EncounterId);
            request.ResultHandler?.OnEncounterResolved(result);
        }
    }
}
