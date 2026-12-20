using System.Collections.Generic;

namespace Tactics.Runtime.Domain.Catalog
{
    /// <summary>
    /// Compares authored templates by object identity, including Unity asset equality.
    /// </summary>
    public sealed class TemplateIdentity<TTemplate> : IEqualityComparer<TTemplate>
        where TTemplate : class
    {
        public static readonly TemplateIdentity<TTemplate> Instance = new TemplateIdentity<TTemplate>();

        public bool Equals(TTemplate left, TTemplate right)
        {
            return Same(left, right);
        }

        public int GetHashCode(TTemplate template)
        {
            return template == null ? 0 : template.GetHashCode();
        }

        public static bool Same(TTemplate left, TTemplate right)
        {
            return ReferenceEquals(left, right) || (left != null && left.Equals(right));
        }
    }
}
