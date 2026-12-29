using System;
using System.Globalization;
using System.Text;
using Tactics.Runtime.Domain.Characters;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Writes the readable Encounter snapshot facts paired with a Game View still.
    /// </summary>
    public static class CombatPlaytestSnapshotFile
    {
        public static string ToJson(string beatName, int seed, CombatEncounterSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new System.ArgumentNullException(nameof(snapshot));
            }

            StringBuilder json = new StringBuilder();
            json.Append('{');
            AppendString(json, "beat", beatName, true);
            AppendNumber(json, "seed", seed);
            AppendBool(json, "isReady", snapshot.IsReady);
            AppendBool(json, "isOver", snapshot.IsOver);
            AppendBool(json, "isBusy", snapshot.IsBusy);
            AppendNumber(json, "selected", snapshot.Selected);
            AppendNumber(json, "pending", snapshot.Pending);
            AppendString(json, "pendingAbility", PendingAbilityId(snapshot), false);
            json.Append(",\"hover\":{\"x\":");
            json.Append(snapshot.Hover.x.ToString(CultureInfo.InvariantCulture));
            json.Append(",\"z\":");
            json.Append(snapshot.Hover.z.ToString(CultureInfo.InvariantCulture));
            json.Append('}');
            AppendString(json, "currentSide", snapshot.CurrentSide, false);
            AppendNumber(json, "round", snapshot.Round);
            json.Append(",\"outcome\":{\"isOver\":");
            json.Append(snapshot.Outcome != null && snapshot.Outcome.IsOver ? "true" : "false");
            json.Append(",\"isVictory\":");
            json.Append(snapshot.Outcome != null && snapshot.Outcome.IsVictory ? "true" : "false");
            json.Append('}');
            json.Append(",\"characters\":[");
            if (snapshot.Characters != null)
            {
                for (int i = 0; i < snapshot.Characters.Count; i++)
                {
                    CharacterSnapshot character = snapshot.Characters[i];
                    if (character == null)
                    {
                        continue;
                    }

                    if (i > 0)
                    {
                        json.Append(',');
                    }

                    json.Append("{\"uid\":");
                    json.Append(character.Uid.ToString(CultureInfo.InvariantCulture));
                    json.Append(",\"side\":\"");
                    json.Append(Escape(character.Side));
                    json.Append("\",\"cell\":{\"x\":");
                    json.Append(character.Cell.x.ToString(CultureInfo.InvariantCulture));
                    json.Append(",\"z\":");
                    json.Append(character.Cell.z.ToString(CultureInfo.InvariantCulture));
                    json.Append("},\"health\":");
                    json.Append(character.Health.ToString(CultureInfo.InvariantCulture));
                    json.Append(",\"actionPoints\":");
                    json.Append(character.Ap.ToString(CultureInfo.InvariantCulture));
                    json.Append(",\"isKilled\":");
                    json.Append(character.IsKilled ? "true" : "false");
                    json.Append('}');
                }
            }

            json.Append("]}");
            return json.ToString();
        }

        private static string PendingAbilityId(CombatEncounterSnapshot snapshot)
        {
            if (snapshot.Pending < 0 || snapshot.LegalActions == null)
            {
                return string.Empty;
            }

            for (int i = 0; i < snapshot.LegalActions.Count; i++)
            {
                CombatLegalAction action = snapshot.LegalActions[i];
                if (action != null && action.Index == snapshot.Pending)
                {
                    return action.TemplateId;
                }
            }

            return string.Empty;
        }

        private static void AppendString(StringBuilder json, string name, string value, bool first)
        {
            if (!first)
            {
                json.Append(',');
            }

            json.Append('"');
            json.Append(name);
            json.Append("\":\"");
            json.Append(Escape(value));
            json.Append('"');
        }

        private static void AppendNumber(StringBuilder json, string name, int value)
        {
            json.Append(",\"");
            json.Append(name);
            json.Append("\":");
            json.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        private static void AppendBool(StringBuilder json, string name, bool value)
        {
            json.Append(",\"");
            json.Append(name);
            json.Append("\":");
            json.Append(value ? "true" : "false");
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
