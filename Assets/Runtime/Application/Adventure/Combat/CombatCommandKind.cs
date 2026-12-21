namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Player intent submitted to a Combat Encounter.
    /// </summary>
    public enum CombatCommandKind
    {
        Select = 0,
        Confirm = 1,
        UseItem = 2,
        Cancel = 3,
        EndTurn = 4,
        ChooseAbility = 5,
        NextPartyMember = 6,
        PartyClicked = 7,
        Hover = 8,
        HoverAction = 9
    }
}
