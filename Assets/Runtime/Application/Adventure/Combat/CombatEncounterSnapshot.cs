using System.Collections.Generic;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Read-only Combat Encounter state for HUD chrome and views.
    /// </summary>
    public sealed class CombatEncounterSnapshot
    {
        public bool IsReady { get; }
        public bool IsOver { get; }
        public bool IsBusy { get; }
        public bool IsPlayerLocked { get; }
        public int Selected { get; }
        public int Pending { get; }
        public int HoverAction { get; }
        public CellCoord Hover { get; }
        public int ActingUid { get; }
        public string CurrentSide { get; }
        public int Round { get; }
        public string Banner { get; }
        public string FlashText { get; }
        public float FlashUntil { get; }
        public IReadOnlyList<string> LogLines { get; }
        public IReadOnlyList<int> PartyMemberUids { get; }
        public IReadOnlyList<int> PresentUids { get; }
        public IReadOnlyList<CharacterSnapshot> Characters { get; }
        public CombatOutcome Outcome { get; }

        public CombatEncounterSnapshot(
            bool isReady,
            bool isOver,
            bool isBusy,
            bool isPlayerLocked,
            int selected,
            int pending,
            int hoverAction,
            CellCoord hover,
            int actingUid,
            string currentSide,
            int round,
            string banner,
            string flashText,
            float flashUntil,
            IReadOnlyList<string> logLines,
            IReadOnlyList<int> partyMemberUids,
            IReadOnlyList<int> presentUids,
            IReadOnlyList<CharacterSnapshot> characters,
            CombatOutcome outcome)
        {
            this.IsReady = isReady;
            this.IsOver = isOver;
            this.IsBusy = isBusy;
            this.IsPlayerLocked = isPlayerLocked;
            this.Selected = selected;
            this.Pending = pending;
            this.HoverAction = hoverAction;
            this.Hover = hover;
            this.ActingUid = actingUid;
            this.CurrentSide = currentSide ?? string.Empty;
            this.Round = round;
            this.Banner = banner ?? string.Empty;
            this.FlashText = flashText ?? string.Empty;
            this.FlashUntil = flashUntil;
            this.LogLines = logLines;
            this.PartyMemberUids = partyMemberUids;
            this.PresentUids = presentUids;
            this.Characters = characters;
            this.Outcome = outcome;
        }
    }
}
