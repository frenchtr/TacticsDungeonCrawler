using System;
using Tactics.Runtime.Domain.Catalog;

namespace Tactics.Runtime.Domain.Abilities
{
    /// <summary>
    /// Derives the Mana Tag from the current Mana cost.
    /// </summary>
    public static class AbilityMana
    {
        public const string Tag = "mana";

        /// <summary>
        /// The Mana Tag is present when the current Mana cost is above 0.
        /// Other Tags still read the authored Tag list.
        /// </summary>
        public static bool HasTag(string[] tags, int manaCost, string tag)
        {
            if (string.Equals(tag, Tag, StringComparison.Ordinal))
            {
                return manaCost > 0;
            }

            return tags != null && Array.IndexOf(tags, tag) >= 0;
        }

        public static string[] WithDerivedTag(string[] tags, int manaCost)
        {
            string[] copy = TemplateLists.Copy(tags);
            bool hasManaTag = copy != null && Array.IndexOf(copy, Tag) >= 0;
            if (manaCost > 0)
            {
                if (hasManaTag)
                {
                    return copy;
                }

                int length = copy == null ? 0 : copy.Length;
                var next = new string[length + 1];
                if (length > 0)
                {
                    Array.Copy(copy, next, length);
                }

                next[length] = Tag;
                return next;
            }

            if (!hasManaTag)
            {
                return copy;
            }

            int kept = 0;
            for (int i = 0; i < copy.Length; i++)
            {
                if (!string.Equals(copy[i], Tag, StringComparison.Ordinal))
                {
                    kept++;
                }
            }

            var stripped = new string[kept];
            int write = 0;
            for (int i = 0; i < copy.Length; i++)
            {
                if (string.Equals(copy[i], Tag, StringComparison.Ordinal))
                {
                    continue;
                }

                stripped[write] = copy[i];
                write++;
            }

            return stripped;
        }
    }
}
