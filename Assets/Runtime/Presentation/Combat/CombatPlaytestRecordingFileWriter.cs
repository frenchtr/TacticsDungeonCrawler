using System.IO;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Production file writer for recording bundles.
    /// </summary>
    public sealed class CombatPlaytestRecordingFileWriter : ICombatPlaytestRecordingFileWriter
    {
        public void WriteAllText(string path, string contents)
        {
            File.WriteAllText(path, contents);
        }

        public void WriteAllBytes(string path, byte[] contents)
        {
            File.WriteAllBytes(path, contents);
        }
    }
}
