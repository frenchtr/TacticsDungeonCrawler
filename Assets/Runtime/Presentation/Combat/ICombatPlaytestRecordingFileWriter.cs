namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Writes recording bundle files so tests can fail one named file.
    /// </summary>
    public interface ICombatPlaytestRecordingFileWriter
    {
        void WriteAllText(string path, string contents);

        void WriteAllBytes(string path, byte[] contents);
    }
}
