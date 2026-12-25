using UnityEngine;
using UnityEngine.UIElements;
using Tactics.Runtime.Domain.Party.Inventory;
using Inventory = Tactics.Runtime.Domain.Party.Inventory.Inventory;

namespace Tactics.Runtime.Presentation.Shell
{
    /// <summary>
    /// Reusable icon tile for Items, Orbs, Abilities, Inventory, equipment, and Rewards.
    /// </summary>
    public sealed class HudIconTile : VisualElement
    {
        public string Caption { get; }

        public HudIconTile(string caption, Sprite sprite, int count, bool selected, bool empty, bool labeled)
        {
            this.Caption = caption ?? "";
            this.AddToClassList("icon-slot");
            this.EnableInClassList("selected", selected);
            this.EnableInClassList("empty", empty);
            this.EnableInClassList("labeled", labeled && !string.IsNullOrEmpty(caption));
            var artElement = new VisualElement();
            artElement.AddToClassList("icon-slot-art");
            artElement.pickingMode = PickingMode.Ignore;
            if (sprite != null)
            {
                artElement.style.backgroundImage = new StyleBackground(sprite);
            }

            this.Add(artElement);
            if (labeled && !string.IsNullOrEmpty(caption))
            {
                var label = new Label(caption);
                label.AddToClassList("icon-slot-caption");
                label.pickingMode = PickingMode.Ignore;
                this.Add(label);
            }

            if (count > 1)
            {
                var stack = new Label(count.ToString());
                stack.AddToClassList("icon-slot-count");
                stack.pickingMode = PickingMode.Ignore;
                this.Add(stack);
            }
        }
    }
}
