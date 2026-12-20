using System;
using System.Collections.Generic;

namespace Tactics.Runtime.Domain.Templates
{
    internal static class TemplateLists
    {
        public static string[] Copy(string[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<string>();
            }

            var copy = new string[source.Length];
            Array.Copy(source, copy, source.Length);
            return copy;
        }

        public static T[] Copy<T>(T[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<T>();
            }

            var copy = new T[source.Length];
            Array.Copy(source, copy, source.Length);
            return copy;
        }

        public static IReadOnlyList<T> CopyList<T>(IReadOnlyList<T> source)
        {
            if (source == null || source.Count == 0)
            {
                return Array.Empty<T>();
            }

            var copy = new T[source.Count];
            for (int i = 0; i < source.Count; i++)
            {
                copy[i] = source[i];
            }

            return copy;
        }
    }
}
