using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Checks a completed recording bundle and decodes its VP8 WebM clip.
    /// </summary>
    public static class CombatPlaytestRecordingBundleValidator
    {
        public static CombatPlaytestRecordingValidationResult ValidateCompletedBundle(
            string folderPath,
            float observedDurationSeconds,
            bool decodeClip)
        {
            if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
            {
                return CombatPlaytestRecordingValidationResult.Failed("Recording bundle folder is missing.");
            }

            string beatName = Path.GetFileName(folderPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            string action;
            int ordinal;
            if (!CombatPlaytestRecordingBundle.TryParseBeatName(beatName, out action, out ordinal))
            {
                return CombatPlaytestRecordingValidationResult.Failed("Recording bundle folder name is not combat-<action>-<n>.");
            }

            IReadOnlyList<string> required = CombatPlaytestRecordingBundle.RequiredFileNames(beatName);
            string[] files = Directory.GetFiles(folderPath);
            if (files.Length != required.Count)
            {
                return CombatPlaytestRecordingValidationResult.Failed("Recording bundle must contain exactly five files.");
            }

            for (int i = 0; i < required.Count; i++)
            {
                if (!File.Exists(Path.Combine(folderPath, required[i])))
                {
                    return CombatPlaytestRecordingValidationResult.Failed("Recording bundle is missing " + required[i] + ".");
                }
            }

            string bundleJson = File.ReadAllText(Path.Combine(folderPath, beatName + CombatPlaytestRecordingBundle.BundleSuffix));
            if (string.IsNullOrEmpty(bundleJson) || bundleJson.IndexOf("\"complete\":true", StringComparison.Ordinal) < 0)
            {
                return CombatPlaytestRecordingValidationResult.Failed("Recording bundle JSON is unparsable or incomplete.");
            }

            string startJson = File.ReadAllText(Path.Combine(folderPath, beatName + CombatPlaytestRecordingBundle.StartSnapshotSuffix));
            string settledJson = File.ReadAllText(Path.Combine(folderPath, beatName + CombatPlaytestRecordingBundle.SettledSnapshotSuffix));
            if (!HasSnapshotFields(startJson) || !HasSnapshotFields(settledJson))
            {
                return CombatPlaytestRecordingValidationResult.Failed("Recording snapshots are missing TAC-103 fields.");
            }

            try
            {
                CombatPlaytestCommandLogFile.FromJson(
                    File.ReadAllText(Path.Combine(folderPath, beatName + CombatPlaytestRecordingBundle.CommandLogSuffix)));
            }
            catch (Exception)
            {
                return CombatPlaytestRecordingValidationResult.Failed("Recording Command log JSON is unparsable.");
            }

            string clipPath = Path.Combine(folderPath, beatName + CombatPlaytestRecordingBundle.ClipExtension);
            FileInfo clip = new FileInfo(clipPath);
            if (!clip.Exists)
            {
                return CombatPlaytestRecordingValidationResult.Failed("Recording clip is missing.");
            }

            if (clip.Length <= 0)
            {
                return CombatPlaytestRecordingValidationResult.Failed("Recording clip is empty.");
            }

            string docType = ReadEbmlDocType(clipPath);
            if (!string.Equals(docType, CombatPlaytestRecordingBundle.ContainerDocType, StringComparison.Ordinal))
            {
                return CombatPlaytestRecordingValidationResult.Failed("Recording clip container is not WebM.");
            }

            if (!decodeClip)
            {
                return CombatPlaytestRecordingValidationResult.Passed(0);
            }

            return DecodeAndCheckFrames(clipPath, observedDurationSeconds);
        }

        public static CombatPlaytestRecordingValidationResult ValidateCurrentRun(string retainRoot)
        {
            if (string.IsNullOrEmpty(retainRoot) || !Directory.Exists(retainRoot))
            {
                return CombatPlaytestRecordingValidationResult.Failed("Current-run recording folder is missing.");
            }

            string attack = FindCompleted(retainRoot, CombatPlaytestRecordingBundle.AttackAction);
            string move = FindCompleted(retainRoot, CombatPlaytestRecordingBundle.MoveAction);
            if (attack == null)
            {
                return CombatPlaytestRecordingValidationResult.Failed("Current-run Attack recording bundle is missing.");
            }

            if (move == null)
            {
                return CombatPlaytestRecordingValidationResult.Failed("Current-run Move recording bundle is missing.");
            }

            CombatPlaytestRecordingValidationResult attackResult = ValidateCompletedBundle(attack, ReadDuration(attack), true);
            if (!attackResult.IsValid)
            {
                return attackResult;
            }

            CombatPlaytestRecordingValidationResult moveResult = ValidateCompletedBundle(move, ReadDuration(move), true);
            if (!moveResult.IsValid)
            {
                return moveResult;
            }

            string[] folders = Directory.GetDirectories(retainRoot);
            int shortAttack = -1;
            int longAttack = -1;
            int shortMove = -1;
            int longMove = -1;
            for (int i = 0; i < folders.Length; i++)
            {
                string beat = Path.GetFileName(folders[i]);
                string action;
                int ordinal;
                if (!CombatPlaytestRecordingBundle.TryParseBeatName(beat, out action, out ordinal))
                {
                    continue;
                }

                CombatPlaytestRecordingValidationResult decoded = ValidateCompletedBundle(folders[i], ReadDuration(folders[i]), true);
                if (!decoded.IsValid)
                {
                    return decoded;
                }

                if (action == CombatPlaytestRecordingBundle.AttackAction)
                {
                    if (shortAttack < 0 || decoded.DecodedFrames < shortAttack)
                    {
                        shortAttack = decoded.DecodedFrames;
                    }

                    if (decoded.DecodedFrames > longAttack)
                    {
                        longAttack = decoded.DecodedFrames;
                    }
                }
                else
                {
                    if (shortMove < 0 || decoded.DecodedFrames < shortMove)
                    {
                        shortMove = decoded.DecodedFrames;
                    }

                    if (decoded.DecodedFrames > longMove)
                    {
                        longMove = decoded.DecodedFrames;
                    }
                }
            }

            if (longAttack <= shortAttack)
            {
                return CombatPlaytestRecordingValidationResult.Failed("Longer Attack recordings must decode more frames than shorter ones.");
            }

            if (longMove <= shortMove)
            {
                return CombatPlaytestRecordingValidationResult.Failed("Longer Move recordings must decode more frames than shorter ones.");
            }

            return CombatPlaytestRecordingValidationResult.Passed(attackResult.DecodedFrames + moveResult.DecodedFrames);
        }

        public static string ReadEbmlDocType(string clipPath)
        {
            byte[] bytes = File.ReadAllBytes(clipPath);
            if (bytes.Length < 8 || bytes[0] != 0x1A || bytes[1] != 0x45 || bytes[2] != 0xDF || bytes[3] != 0xA3)
            {
                return string.Empty;
            }

            byte[] marker = Encoding.ASCII.GetBytes("webm");
            byte[] matroska = Encoding.ASCII.GetBytes("matroska");
            if (Contains(bytes, marker))
            {
                return "webm";
            }

            if (Contains(bytes, matroska))
            {
                return "matroska";
            }

            return string.Empty;
        }

        private static CombatPlaytestRecordingValidationResult DecodeAndCheckFrames(string clipPath, float observedDurationSeconds)
        {
            string probe = RunProcess(
                "ffprobe",
                "-v error -count_frames -select_streams v:0 -show_entries stream=codec_name,nb_read_frames -of json \"" + clipPath + "\"");
            if (probe == null)
            {
                return CombatPlaytestRecordingValidationResult.Failed("ffprobe could not decode the recording clip.");
            }

            if (probe.IndexOf("\"codec_name\": \"vp8\"", StringComparison.Ordinal) < 0
                && probe.IndexOf("\"codec_name\":\"vp8\"", StringComparison.Ordinal) < 0)
            {
                return CombatPlaytestRecordingValidationResult.Failed("Recording clip codec is not VP8.");
            }

            int frames = ReadNbReadFrames(probe);
            if (frames <= 0)
            {
                return CombatPlaytestRecordingValidationResult.Failed("Recording clip decoded no frames.");
            }

            string decode = RunProcess("ffmpeg", "-v error -xerror -i \"" + clipPath + "\" -f null -");
            if (decode == null)
            {
                return CombatPlaytestRecordingValidationResult.Failed("ffmpeg could not fully decode the recording clip.");
            }

            int expected = (int)Math.Round(observedDurationSeconds * CombatPlaytestRecordingBundle.StubFrameRate);
            if (expected < 1)
            {
                expected = 1;
            }

            if (Math.Abs(frames - expected) > 1)
            {
                return CombatPlaytestRecordingValidationResult.Failed(
                    "Decoded frame count " + frames + " is not consistent with recorded duration.");
            }

            return CombatPlaytestRecordingValidationResult.Passed(frames);
        }

        private static int ReadNbReadFrames(string probe)
        {
            const string key = "nb_read_frames";
            int at = probe.IndexOf(key, StringComparison.Ordinal);
            if (at < 0)
            {
                return 0;
            }

            int colon = probe.IndexOf(':', at);
            if (colon < 0)
            {
                return 0;
            }

            int start = colon + 1;
            while (start < probe.Length && (probe[start] == ' ' || probe[start] == '"'))
            {
                start++;
            }

            int end = start;
            while (end < probe.Length && char.IsDigit(probe[end]))
            {
                end++;
            }

            int frames;
            if (!int.TryParse(probe.Substring(start, end - start), out frames))
            {
                return 0;
            }

            return frames;
        }

        private static string RunProcess(string fileName, string arguments)
        {
            try
            {
                ProcessStartInfo start = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (Process process = Process.Start(start))
                {
                    if (process == null)
                    {
                        return null;
                    }

                    string output = process.StandardOutput.ReadToEnd();
                    string error = process.StandardError.ReadToEnd();
                    process.WaitForExit();
                    if (process.ExitCode != 0)
                    {
                        return null;
                    }

                    return output;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static bool HasSnapshotFields(string json)
        {
            return json.IndexOf("\"beat\":", StringComparison.Ordinal) >= 0
                && json.IndexOf("\"seed\":", StringComparison.Ordinal) >= 0
                && json.IndexOf("\"isBusy\":", StringComparison.Ordinal) >= 0
                && json.IndexOf("\"currentSide\":", StringComparison.Ordinal) >= 0
                && json.IndexOf("\"round\":", StringComparison.Ordinal) >= 0
                && json.IndexOf("\"outcome\":", StringComparison.Ordinal) >= 0
                && json.IndexOf("\"uid\":", StringComparison.Ordinal) >= 0
                && json.IndexOf("\"side\":", StringComparison.Ordinal) >= 0
                && json.IndexOf("\"cell\":", StringComparison.Ordinal) >= 0
                && json.IndexOf("\"health\":", StringComparison.Ordinal) >= 0
                && json.IndexOf("\"actionPoints\":", StringComparison.Ordinal) >= 0
                && json.IndexOf("\"isKilled\":", StringComparison.Ordinal) >= 0;
        }

        private static string FindCompleted(string retainRoot, string action)
        {
            string[] folders = Directory.GetDirectories(retainRoot);
            for (int i = 0; i < folders.Length; i++)
            {
                string beat = Path.GetFileName(folders[i]);
                string parsedAction;
                int ordinal;
                if (CombatPlaytestRecordingBundle.TryParseBeatName(beat, out parsedAction, out ordinal)
                    && parsedAction == action
                    && File.Exists(Path.Combine(folders[i], beat + CombatPlaytestRecordingBundle.BundleSuffix)))
                {
                    return folders[i];
                }
            }

            return null;
        }

        private static float ReadDuration(string folder)
        {
            string beat = Path.GetFileName(folder);
            string json = File.ReadAllText(Path.Combine(folder, beat + CombatPlaytestRecordingBundle.BundleSuffix));
            const string key = "\"durationSeconds\":";
            int at = json.IndexOf(key, StringComparison.Ordinal);
            if (at < 0)
            {
                return 0f;
            }

            int start = at + key.Length;
            int end = start;
            while (end < json.Length && (char.IsDigit(json[end]) || json[end] == '.'))
            {
                end++;
            }

            float duration;
            if (!float.TryParse(json.Substring(start, end - start), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out duration))
            {
                return 0f;
            }

            return duration;
        }

        private static bool Contains(byte[] haystack, byte[] needle)
        {
            for (int i = 0; i <= haystack.Length - needle.Length; i++)
            {
                bool match = true;
                for (int j = 0; j < needle.Length; j++)
                {
                    if (haystack[i + j] != needle[j])
                    {
                        match = false;
                        break;
                    }
                }

                if (match)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
