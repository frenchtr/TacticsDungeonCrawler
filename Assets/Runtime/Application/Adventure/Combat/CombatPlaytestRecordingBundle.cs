using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Names, ordinals, and completion rules for one Combat playtest recording bundle.
    /// </summary>
    public static class CombatPlaytestRecordingBundle
    {
        public const string AttackAction = "attack";
        public const string MoveAction = "move";
        public const string RecordingsFolderName = "recordings";
        public const string ClipExtension = ".webm";
        public const string CodecName = "vp8";
        public const string ContainerDocType = "webm";
        public const int StubFrameRate = 30;
        public const string BundleSuffix = ".bundle.json";
        public const string StartSnapshotSuffix = ".start.snapshot.json";
        public const string SettledSnapshotSuffix = ".settled.snapshot.json";
        public const string CommandLogSuffix = ".command-log.json";

        public static bool IsSupportedAction(string action)
        {
            return action == AttackAction || action == MoveAction;
        }

        public static string BeatName(string action, int ordinal)
        {
            if (!IsSupportedAction(action))
            {
                throw new ArgumentException("Recording action must be attack or move.", nameof(action));
            }

            if (ordinal < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(ordinal), "Recording ordinals start at 1.");
            }

            return "combat-" + action + "-" + ordinal.ToString(CultureInfo.InvariantCulture);
        }

        public static bool TryParseBeatName(string beatName, out string action, out int ordinal)
        {
            action = string.Empty;
            ordinal = 0;
            if (string.IsNullOrEmpty(beatName) || !beatName.StartsWith("combat-", StringComparison.Ordinal))
            {
                return false;
            }

            string rest = beatName.Substring("combat-".Length);
            int split = rest.LastIndexOf('-');
            if (split <= 0 || split == rest.Length - 1)
            {
                return false;
            }

            action = rest.Substring(0, split);
            if (!IsSupportedAction(action))
            {
                return false;
            }

            return int.TryParse(rest.Substring(split + 1), NumberStyles.None, CultureInfo.InvariantCulture, out ordinal)
                && ordinal >= 1;
        }

        public static bool IsSafeBeatName(string beatName)
        {
            if (string.IsNullOrEmpty(beatName))
            {
                return false;
            }

            if (beatName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                return false;
            }

            if (beatName.Contains("..") || beatName.Contains("/") || beatName.Contains("\\") || Path.IsPathRooted(beatName))
            {
                return false;
            }

            string action;
            int ordinal;
            return TryParseBeatName(beatName, out action, out ordinal);
        }

        public static string FolderPath(string outputRoot, string beatName)
        {
            RequireSafe(outputRoot, beatName);
            return Path.GetFullPath(Path.Combine(outputRoot, beatName));
        }

        public static string ClipPath(string outputRoot, string beatName)
        {
            return Path.Combine(FolderPath(outputRoot, beatName), beatName + ClipExtension);
        }

        public static string StartSnapshotPath(string outputRoot, string beatName)
        {
            return Path.Combine(FolderPath(outputRoot, beatName), beatName + StartSnapshotSuffix);
        }

        public static string SettledSnapshotPath(string outputRoot, string beatName)
        {
            return Path.Combine(FolderPath(outputRoot, beatName), beatName + SettledSnapshotSuffix);
        }

        public static string CommandLogPath(string outputRoot, string beatName)
        {
            return Path.Combine(FolderPath(outputRoot, beatName), beatName + CommandLogSuffix);
        }

        public static string BundleManifestPath(string outputRoot, string beatName)
        {
            return Path.Combine(FolderPath(outputRoot, beatName), beatName + BundleSuffix);
        }

        public static int NextOrdinal(string outputRoot, string action)
        {
            if (string.IsNullOrEmpty(outputRoot))
            {
                throw new ArgumentException("Recording output root is required.", nameof(outputRoot));
            }

            if (!IsSupportedAction(action))
            {
                throw new ArgumentException("Recording action must be attack or move.", nameof(action));
            }

            int highest = 0;
            if (!Directory.Exists(outputRoot))
            {
                return 1;
            }

            string[] folders = Directory.GetDirectories(outputRoot);
            for (int i = 0; i < folders.Length; i++)
            {
                string folderName = Path.GetFileName(folders[i]);
                string parsedAction;
                int ordinal;
                if (!TryParseBeatName(folderName, out parsedAction, out ordinal) || parsedAction != action)
                {
                    continue;
                }

                string completion = Path.Combine(folders[i], folderName + BundleSuffix);
                if (File.Exists(completion) && ordinal > highest)
                {
                    highest = ordinal;
                }
            }

            return highest + 1;
        }

        public static void RemoveIncompleteFolder(string outputRoot, string beatName)
        {
            if (!IsSafeBeatName(beatName) || string.IsNullOrEmpty(outputRoot) || !Directory.Exists(outputRoot))
            {
                return;
            }

            string folder = Path.GetFullPath(Path.Combine(outputRoot, beatName));
            string root = Path.GetFullPath(outputRoot);
            if (!folder.StartsWith(root, StringComparison.Ordinal) || !Directory.Exists(folder))
            {
                return;
            }

            if (File.Exists(Path.Combine(folder, beatName + BundleSuffix)))
            {
                return;
            }

            Directory.Delete(folder, true);
        }

        public static bool IsComplete(string outputRoot, string beatName)
        {
            if (!IsSafeBeatName(beatName) || string.IsNullOrEmpty(outputRoot))
            {
                return false;
            }

            string folder = Path.Combine(outputRoot, beatName);
            if (!Directory.Exists(folder))
            {
                return false;
            }

            return File.Exists(Path.Combine(folder, beatName + ClipExtension))
                && File.Exists(Path.Combine(folder, beatName + StartSnapshotSuffix))
                && File.Exists(Path.Combine(folder, beatName + SettledSnapshotSuffix))
                && File.Exists(Path.Combine(folder, beatName + CommandLogSuffix))
                && File.Exists(Path.Combine(folder, beatName + BundleSuffix));
        }

        public static string ManifestJson(string beatName, string action, int ordinal, float durationSeconds, int observedFrames)
        {
            StringBuilder json = new StringBuilder();
            json.Append('{');
            json.Append("\"beat\":\"").Append(beatName).Append("\",");
            json.Append("\"action\":\"").Append(action).Append("\",");
            json.Append("\"ordinal\":").Append(ordinal.ToString(CultureInfo.InvariantCulture)).Append(',');
            json.Append("\"complete\":true,");
            json.Append("\"clip\":\"").Append(beatName).Append(ClipExtension).Append("\",");
            json.Append("\"codec\":\"").Append(CodecName).Append("\",");
            json.Append("\"container\":\"").Append(ContainerDocType).Append("\",");
            json.Append("\"durationSeconds\":").Append(durationSeconds.ToString("0.###", CultureInfo.InvariantCulture)).Append(',');
            json.Append("\"observedFrames\":").Append(observedFrames.ToString(CultureInfo.InvariantCulture)).Append(',');
            json.Append("\"frameRate\":").Append(StubFrameRate.ToString(CultureInfo.InvariantCulture));
            json.Append('}');
            return json.ToString();
        }

        public static IReadOnlyList<string> RequiredFileNames(string beatName)
        {
            return new[]
            {
                beatName + ClipExtension,
                beatName + StartSnapshotSuffix,
                beatName + SettledSnapshotSuffix,
                beatName + CommandLogSuffix,
                beatName + BundleSuffix
            };
        }

        private static void RequireSafe(string outputRoot, string beatName)
        {
            if (string.IsNullOrEmpty(outputRoot))
            {
                throw new ArgumentException("Recording output root is required.", nameof(outputRoot));
            }

            if (!IsSafeBeatName(beatName))
            {
                throw new ArgumentException("Recording beat name is not safe.", nameof(beatName));
            }

            string folder = Path.GetFullPath(Path.Combine(outputRoot, beatName));
            string root = Path.GetFullPath(outputRoot);
            if (!folder.StartsWith(root, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Recording bundle path escaped the output root.");
            }
        }
    }
}
