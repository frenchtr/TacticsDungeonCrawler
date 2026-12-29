using System.Collections.Generic;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Ordered playtest commands recorded on a Transcript, used with the seed to replay a session.
    /// </summary>
    public sealed class CombatPlaytestCommandLog
    {
        private readonly List<CombatPlaytestLoggedCommand> commands;

        public IReadOnlyList<CombatPlaytestLoggedCommand> Commands => this.commands;

        public CombatPlaytestCommandLog(IReadOnlyList<CombatPlaytestLoggedCommand> commands)
        {
            this.commands = new List<CombatPlaytestLoggedCommand>();
            if (commands == null)
            {
                return;
            }

            for (int i = 0; i < commands.Count; i++)
            {
                if (commands[i] != null)
                {
                    this.commands.Add(commands[i]);
                }
            }
        }

        public static CombatPlaytestCommandLog FromTranscript(CombatPlaytestTranscript transcript)
        {
            List<CombatPlaytestLoggedCommand> commands = new List<CombatPlaytestLoggedCommand>();
            if (transcript == null)
            {
                return new CombatPlaytestCommandLog(commands);
            }

            IReadOnlyList<CombatPlaytestTranscriptEntry> entries = transcript.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                CombatPlaytestTranscriptEntry entry = entries[i];
                commands.Add(new CombatPlaytestLoggedCommand(
                    entry.Kind,
                    entry.Uid,
                    entry.Index,
                    entry.Cell,
                    entry.ItemId));
            }

            return new CombatPlaytestCommandLog(commands);
        }
    }
}
