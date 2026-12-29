using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Presentation.Combat;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tactics.Runtime.Presentation.Combat.Hud
{
    /// <summary>
    /// UI Toolkit overlay for a rejected Action Slot or the whole Action Bar.
    /// </summary>
    public sealed class RejectedActionBarMark
    {
        public const string SlotMarkName = "rejected-slot-mark";
        public const string BarMarkName = "rejected-bar-mark";
        public const string BarOctagonName = "rejected-bar-octagon";

        private readonly CombatFeedbackVisuals visuals;

        public RejectedActionBarMark(CombatFeedbackVisuals visuals)
        {
            this.visuals = visuals != null ? visuals : CombatFeedbackVisuals.CreateDefault();
        }

        public void Refresh(VisualElement root, CombatEncounterSnapshot snapshot)
        {
            if (root == null)
            {
                return;
            }

            VisualElement bar = root.Q("action-bar");
            VisualElement abilities = root.Q("abilities");
            this.Clear(bar, abilities);

            if (snapshot == null || snapshot.RejectedMark == null || !snapshot.RejectedMark.HasMark)
            {
                return;
            }

            if (snapshot.RejectedMark.Kind == CombatRejectedMarkKind.ActionBar && bar != null)
            {
                this.AddBarMark(bar);
                return;
            }

            if (snapshot.RejectedMark.Kind == CombatRejectedMarkKind.ActionSlot && abilities != null)
            {
                int slotIndex = snapshot.RejectedMark.SlotIndex;
                if (slotIndex >= 0 && slotIndex < abilities.childCount)
                {
                    this.AddSlotMark(abilities[slotIndex]);
                }
            }
        }

        public int CountVisible(VisualElement root)
        {
            if (root == null)
            {
                return 0;
            }

            int count = 0;
            VisualElement barMark = root.Q(BarMarkName);
            if (barMark != null && barMark.style.display != DisplayStyle.None)
            {
                count++;
            }

            VisualElement abilities = root.Q("abilities");
            if (abilities == null)
            {
                return count;
            }

            for (int i = 0; i < abilities.childCount; i++)
            {
                VisualElement slotMark = abilities[i].Q(SlotMarkName);
                if (slotMark != null && slotMark.style.display != DisplayStyle.None)
                {
                    count++;
                }
            }

            return count;
        }

        private void Clear(VisualElement bar, VisualElement abilities)
        {
            if (bar != null)
            {
                VisualElement existing = bar.Q(BarMarkName);
                existing?.RemoveFromHierarchy();
                VisualElement octagon = bar.Q(BarOctagonName);
                octagon?.RemoveFromHierarchy();
            }

            if (abilities == null)
            {
                return;
            }

            for (int i = 0; i < abilities.childCount; i++)
            {
                VisualElement existing = abilities[i].Q(SlotMarkName);
                existing?.RemoveFromHierarchy();
            }
        }

        private void AddSlotMark(VisualElement slot)
        {
            var mark = new VisualElement { name = SlotMarkName, pickingMode = PickingMode.Ignore };
            mark.AddToClassList("rejected-slot-mark");
            mark.style.position = Position.Absolute;
            mark.style.left = 2;
            mark.style.right = 2;
            mark.style.top = 2;
            mark.style.bottom = 2;
            this.ApplyBorder(mark);
            var octagon = this.MakeOctagon();
            octagon.style.position = Position.Absolute;
            octagon.style.top = 2;
            octagon.style.right = 2;
            mark.Add(octagon);
            slot.Add(mark);
        }

        private void AddBarMark(VisualElement bar)
        {
            var mark = new VisualElement { name = BarMarkName, pickingMode = PickingMode.Ignore };
            mark.AddToClassList("rejected-bar-mark");
            mark.style.position = Position.Absolute;
            mark.style.left = 4;
            mark.style.right = 4;
            mark.style.top = 4;
            mark.style.bottom = 4;
            this.ApplyBorder(mark);
            var octagon = this.MakeOctagon();
            octagon.name = BarOctagonName;
            octagon.style.position = Position.Absolute;
            octagon.style.left = 8;
            octagon.style.top = Length.Percent(50);
            octagon.style.translate = new Translate(0, Length.Percent(-50));
            bar.Add(mark);
            bar.Add(octagon);
        }

        private VisualElement MakeOctagon()
        {
            var octagon = new VisualElement { name = "rejected-octagon", pickingMode = PickingMode.Ignore };
            octagon.AddToClassList("rejected-octagon");
            octagon.style.width = this.visuals.OctagonPixels;
            octagon.style.height = this.visuals.OctagonPixels;
            octagon.style.backgroundColor = this.visuals.MarkColor;
            octagon.style.borderTopLeftRadius = 4;
            octagon.style.borderTopRightRadius = 4;
            octagon.style.borderBottomLeftRadius = 4;
            octagon.style.borderBottomRightRadius = 4;
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.style.height = 3;
            bar.style.marginTop = this.visuals.OctagonPixels * 0.5f - 1.5f;
            bar.style.marginLeft = 4;
            bar.style.marginRight = 4;
            bar.style.backgroundColor = this.visuals.BackingColor;
            octagon.Add(bar);
            return octagon;
        }

        private void ApplyBorder(VisualElement mark)
        {
            Color ivory = this.visuals.MarkColor;
            mark.style.borderTopWidth = 2;
            mark.style.borderBottomWidth = 2;
            mark.style.borderLeftWidth = 2;
            mark.style.borderRightWidth = 2;
            mark.style.borderTopColor = ivory;
            mark.style.borderBottomColor = ivory;
            mark.style.borderLeftColor = ivory;
            mark.style.borderRightColor = ivory;
            mark.style.backgroundColor = Color.clear;
        }
    }
}
