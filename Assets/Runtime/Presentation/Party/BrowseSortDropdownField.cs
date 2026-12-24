using System;
using UnityEngine.UIElements;

namespace Tactics.Runtime.Presentation.Party
{
    /// <summary>
    /// Party panel sort dropdown. Choosing the value that is already shown still
    /// counts as a player sort choice.
    /// </summary>
    [UxmlElement]
    public partial class BrowseSortDropdownField : DropdownField
    {
        public event Action Chosen;

        public override string value
        {
            get
            {
                return base.value;
            }
            set
            {
                bool unchanged = string.Equals(base.value, value, StringComparison.Ordinal);
                base.value = value;
                if (unchanged)
                {
                    this.Chosen?.Invoke();
                }
            }
        }
    }
}
