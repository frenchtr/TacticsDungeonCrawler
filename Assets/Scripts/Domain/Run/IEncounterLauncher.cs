namespace TacticsDungeonCrawler.Domain.Run
{
    /// <summary>
    /// Port for the Encounter bounded context.
    /// Run flow calls this when entering Combat/Boss rooms.
    /// Encounter team should implement a real launcher; MVP ships a stub that the UI can "Win" / "Lose".
    /// </summary>
    public interface IEncounterLauncher
    {
        /// <summary>Begin an Encounter for the given room. May be async in real impl; stub is sync.</summary>
        void Launch(EncounterLaunchRequest request);

        /// <summary>True while an Encounter is open and awaiting resolution.</summary>
        bool IsEncounterActive { get; }

        /// <summary>Optional: cancel / abandon without resolving (e.g. leave to Home).</summary>
        void Cancel();
    }

    /// <summary>
    /// Callback the Encounter context must invoke when combat ends.
    /// Wired by RunSession so RoomResolved / loot / Wipe handling stay in the Run shell.
    /// </summary>
    public interface IEncounterResultHandler
    {
        void OnEncounterResolved(EncounterResult result);
    }

    public sealed class EncounterLaunchRequest
    {
        public string RunId { get; }
        public RoomId RoomId { get; }
        public RoomKind RoomKind { get; }
        public string EncounterId { get; }
        public bool IsBoss { get; }
        public IEncounterResultHandler ResultHandler { get; }

        public EncounterLaunchRequest(
            string runId,
            RoomId roomId,
            RoomKind roomKind,
            string encounterId,
            bool isBoss,
            IEncounterResultHandler resultHandler)
        {
            RunId = runId;
            RoomId = roomId;
            RoomKind = roomKind;
            EncounterId = encounterId;
            IsBoss = isBoss;
            ResultHandler = resultHandler;
        }
    }

    public sealed class EncounterResult
    {
        public string RunId { get; }
        public RoomId RoomId { get; }
        public bool Won { get; }
        public string EncounterId { get; }

        public EncounterResult(string runId, RoomId roomId, bool won, string encounterId)
        {
            RunId = runId;
            RoomId = roomId;
            Won = won;
            EncounterId = encounterId;
        }

        public static EncounterResult Victory(string runId, RoomId roomId, string encounterId) =>
            new EncounterResult(runId, roomId, true, encounterId);

        public static EncounterResult Defeat(string runId, RoomId roomId, string encounterId) =>
            new EncounterResult(runId, roomId, false, encounterId);
    }
}
