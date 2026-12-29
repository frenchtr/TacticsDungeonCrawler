using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Writes and reads the seed and ordered playtest commands saved with a recording bundle.
    /// </summary>
    public static class CombatPlaytestCommandLogFile
    {
        public static string ToJson(int seed, CombatPlaytestTranscript transcript)
        {
            if (transcript == null)
            {
                throw new ArgumentNullException(nameof(transcript));
            }

            StringBuilder json = new StringBuilder();
            json.Append("{\"seed\":");
            json.Append(seed.ToString(CultureInfo.InvariantCulture));
            json.Append(",\"commands\":[");
            IReadOnlyList<CombatPlaytestTranscriptEntry> entries = transcript.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                CombatPlaytestTranscriptEntry entry = entries[i];
                if (i > 0)
                {
                    json.Append(',');
                }

                json.Append("{\"kind\":\"");
                json.Append(entry.Kind.ToString());
                json.Append("\",\"uid\":");
                json.Append(entry.Uid.ToString(CultureInfo.InvariantCulture));
                json.Append(",\"index\":");
                json.Append(entry.Index.ToString(CultureInfo.InvariantCulture));
                json.Append(",\"cell\":{\"x\":");
                json.Append(entry.Cell.x.ToString(CultureInfo.InvariantCulture));
                json.Append(",\"z\":");
                json.Append(entry.Cell.z.ToString(CultureInfo.InvariantCulture));
                json.Append("},\"itemId\":\"");
                json.Append(Escape(entry.ItemId));
                json.Append("\",\"isOk\":");
                json.Append(entry.IsOk ? "true" : "false");
                json.Append('}');
            }

            json.Append("]}");
            return json.ToString();
        }

        public static CombatPlaytestRecordedCommandLog FromJson(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                throw new ArgumentException("Command log JSON is required.", nameof(json));
            }

            int seed = ReadInt(json, "\"seed\":");
            List<CombatPlaytestRecordedCommand> commands = new List<CombatPlaytestRecordedCommand>();
            int commandsAt = json.IndexOf("\"commands\":[", StringComparison.Ordinal);
            if (commandsAt < 0)
            {
                throw new InvalidOperationException("Command log JSON is missing commands.");
            }

            int cursor = commandsAt + "\"commands\":[".Length;
            while (cursor < json.Length)
            {
                int objectStart = json.IndexOf('{', cursor);
                if (objectStart < 0)
                {
                    break;
                }

                int objectEnd = FindObjectEnd(json, objectStart);
                if (objectEnd < 0)
                {
                    throw new InvalidOperationException("Command log JSON has an incomplete command.");
                }

                string item = json.Substring(objectStart, objectEnd - objectStart + 1);
                commands.Add(ReadCommand(item));
                cursor = objectEnd + 1;
                if (cursor < json.Length && json[cursor] == ']')
                {
                    break;
                }
            }

            return new CombatPlaytestRecordedCommandLog(seed, commands);
        }

        private static int FindObjectEnd(string json, int objectStart)
        {
            int depth = 0;
            for (int i = objectStart; i < json.Length; i++)
            {
                if (json[i] == '{')
                {
                    depth++;
                }
                else if (json[i] == '}')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return i;
                    }
                }
            }

            return -1;
        }

        private static CombatPlaytestRecordedCommand ReadCommand(string item)
        {
            string kindName = ReadString(item, "\"kind\":\"");
            CombatCommandKind kind = (CombatCommandKind)Enum.Parse(typeof(CombatCommandKind), kindName);
            int uid = ReadInt(item, "\"uid\":");
            int index = ReadInt(item, "\"index\":");
            int x = ReadInt(item, "\"x\":");
            int z = ReadInt(item, "\"z\":");
            string itemId = ReadString(item, "\"itemId\":\"");
            bool isOk = item.IndexOf("\"isOk\":true", StringComparison.Ordinal) >= 0;
            return new CombatPlaytestRecordedCommand(kind, uid, index, new CellCoord(x, z), itemId, isOk);
        }

        private static int ReadInt(string json, string key)
        {
            int at = json.IndexOf(key, StringComparison.Ordinal);
            if (at < 0)
            {
                throw new InvalidOperationException("Command log JSON is missing " + key);
            }

            int start = at + key.Length;
            int end = start;
            if (end < json.Length && json[end] == '-')
            {
                end++;
            }

            while (end < json.Length && char.IsDigit(json[end]))
            {
                end++;
            }

            return int.Parse(json.Substring(start, end - start), CultureInfo.InvariantCulture);
        }

        private static string ReadString(string json, string key)
        {
            int at = json.IndexOf(key, StringComparison.Ordinal);
            if (at < 0)
            {
                throw new InvalidOperationException("Command log JSON is missing " + key);
            }

            int start = at + key.Length;
            int end = json.IndexOf('"', start);
            if (end < 0)
            {
                throw new InvalidOperationException("Command log JSON has an unterminated string.");
            }

            return json.Substring(start, end - start);
        }

        private static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}
