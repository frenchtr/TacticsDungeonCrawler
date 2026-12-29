using System;
using System.IO;
using Tactics.Runtime.Presentation.Combat;

namespace Tactics.Tests.PlayMode.Combat
{
    /// <summary>
    /// File writer that fails when the path contains a chosen suffix.
    /// </summary>
    public sealed class FailingCombatPlaytestRecordingFileWriter : ICombatPlaytestRecordingFileWriter
    {
        private readonly string failSuffix;

        public FailingCombatPlaytestRecordingFileWriter(string failSuffix)
        {
            this.failSuffix = failSuffix;
        }

        public void WriteAllText(string path, string contents)
        {
            if (!string.IsNullOrEmpty(this.failSuffix) && path.EndsWith(this.failSuffix, StringComparison.Ordinal))
            {
                throw new IOException("Injected bundle write failure.");
            }

            File.WriteAllText(path, contents);
        }

        public void WriteAllBytes(string path, byte[] contents)
        {
            File.WriteAllBytes(path, contents);
        }
    }
}
