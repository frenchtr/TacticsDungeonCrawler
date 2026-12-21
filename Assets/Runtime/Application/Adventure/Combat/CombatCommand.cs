using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Items;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// One Combat Encounter command from keyboard, mouse, or HUD.
    /// </summary>
    public sealed class CombatCommand
    {
        public CombatCommandKind Kind { get; }
        public int Uid { get; }
        public int Index { get; }
        public CellCoord Cell { get; }
        public IItemTemplate Item { get; }

        private CombatCommand(CombatCommandKind kind, int uid, int index, CellCoord cell, IItemTemplate item)
        {
            this.Kind = kind;
            this.Uid = uid;
            this.Index = index;
            this.Cell = cell;
            this.Item = item;
        }

        public static CombatCommand Select(int uid)
        {
            return new CombatCommand(CombatCommandKind.Select, uid, -1, CellCoord.None, null);
        }

        public static CombatCommand Confirm()
        {
            return new CombatCommand(CombatCommandKind.Confirm, 0, -1, CellCoord.None, null);
        }

        public static CombatCommand UseItem(int uid, IItemTemplate item)
        {
            return new CombatCommand(CombatCommandKind.UseItem, uid, -1, CellCoord.None, item);
        }

        public static CombatCommand Cancel()
        {
            return new CombatCommand(CombatCommandKind.Cancel, 0, -1, CellCoord.None, null);
        }

        public static CombatCommand EndTurn()
        {
            return new CombatCommand(CombatCommandKind.EndTurn, 0, -1, CellCoord.None, null);
        }

        public static CombatCommand ChooseAbility(int index)
        {
            return new CombatCommand(CombatCommandKind.ChooseAbility, 0, index, CellCoord.None, null);
        }

        public static CombatCommand NextPartyMember()
        {
            return new CombatCommand(CombatCommandKind.NextPartyMember, 0, -1, CellCoord.None, null);
        }

        public static CombatCommand PartyClicked(int index)
        {
            return new CombatCommand(CombatCommandKind.PartyClicked, 0, index, CellCoord.None, null);
        }

        public static CombatCommand Hover(CellCoord cell)
        {
            return new CombatCommand(CombatCommandKind.Hover, 0, -1, cell, null);
        }

        public static CombatCommand HoverAction(int index)
        {
            return new CombatCommand(CombatCommandKind.HoverAction, 0, index, CellCoord.None, null);
        }
    }
}
