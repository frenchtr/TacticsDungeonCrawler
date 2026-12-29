namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Scripted policy that only Selects a ready Party member and Ends Turn.
    /// </summary>
    public sealed class CombatPlaytestPassPolicy : ICombatPlaytestPolicy
    {
        public void SubmitNextAction(CombatPlaytestSession session)
        {
            CombatEncounterSnapshot snapshot = session.Snapshot();
            int readyUid = FirstReadyUid(snapshot);
            if (readyUid > 0 && snapshot.Selected != readyUid)
            {
                session.Select(readyUid);
            }

            session.EndTurn();
        }

        private static int FirstReadyUid(CombatEncounterSnapshot snapshot)
        {
            if (snapshot.ReadyUids == null || snapshot.ReadyUids.Count == 0)
            {
                return snapshot.Selected;
            }

            return snapshot.ReadyUids[0];
        }
    }
}
