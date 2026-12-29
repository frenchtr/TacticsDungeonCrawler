using System;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Replays a recording Command log on a new headless Playtest session.
    /// Submits the same logged commands TAC-102 Replay uses, then settles, without finishing the Encounter.
    /// </summary>
    public static class CombatPlaytestRecordingReplay
    {
        public static CombatPlaytestSession Replay(int seed, CombatPlaytestRecordedCommandLog commandLog)
        {
            if (commandLog == null)
            {
                throw new ArgumentNullException(nameof(commandLog));
            }

            CombatPlaytestSession session = new CombatPlaytestSession();
            session.Start(seed);
            for (int i = 0; i < commandLog.Commands.Count; i++)
            {
                Submit(session, commandLog.Commands[i]);
                if (session.Snapshot().IsBusy)
                {
                    session.Settle();
                }
            }

            if (session.Snapshot().IsBusy)
            {
                session.Settle();
            }

            return session;
        }

        public static CombatEncounterSnapshot SnapshotAfter(int seed, CombatPlaytestRecordedCommandLog commandLog, int commandCount)
        {
            CombatPlaytestSession session = new CombatPlaytestSession();
            session.Start(seed);
            int limit = commandCount;
            if (limit < 0)
            {
                limit = 0;
            }

            if (limit > commandLog.Commands.Count)
            {
                limit = commandLog.Commands.Count;
            }

            for (int i = 0; i < limit; i++)
            {
                Submit(session, commandLog.Commands[i]);
                if (session.Snapshot().IsBusy)
                {
                    session.Settle();
                }
            }

            return session.Snapshot();
        }

        private static void Submit(CombatPlaytestSession session, CombatPlaytestRecordedCommand command)
        {
            switch (command.Kind)
            {
                case CombatCommandKind.Select:
                    session.Select(command.Uid);
                    break;
                case CombatCommandKind.ChooseAbility:
                    session.ChooseAbility(command.Index);
                    break;
                case CombatCommandKind.Hover:
                    session.Hover(command.Cell);
                    break;
                case CombatCommandKind.HoverAction:
                    session.HoverAction(command.Index);
                    break;
                case CombatCommandKind.Confirm:
                    session.Confirm();
                    break;
                case CombatCommandKind.Cancel:
                    session.Cancel();
                    break;
                case CombatCommandKind.UseItem:
                    session.UseItem(command.ItemId);
                    break;
                case CombatCommandKind.EndTurn:
                    session.EndTurn();
                    break;
                default:
                    throw new InvalidOperationException("Recording Replay cannot submit " + command.Kind + ".");
            }
        }
    }
}
