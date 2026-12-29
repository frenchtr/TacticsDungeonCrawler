using System.Collections.Generic;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Party;

namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Read-only Combat Encounter state for HUD chrome and views.
    /// Banner and FlashText are HUD facts owned by CombatSession.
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
        public int HoverOccupant { get; }
        public bool CanActSelected { get; }
        public IReadOnlyList<int> ReadyUids { get; }
        public IReadOnlyList<CombatLegalAction> LegalActions { get; }
        public IReadOnlyList<CombatLegalItem> LegalItems { get; }
        public IReadOnlyList<ActionBarShortcut> ActionBarSlots { get; }
        public int PreviewSpend { get; }
        public int PreviewManaSpend { get; }
        public IReadOnlyDictionary<int, CombatForecast> Forecasts { get; }
        public string InspectForecastLine { get; }
        public CombatRejectedMark RejectedMark { get; }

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
            CombatOutcome outcome,
            int hoverOccupant,
            bool canActSelected,
            IReadOnlyList<int> readyUids,
            IReadOnlyList<CombatLegalAction> legalActions,
            IReadOnlyList<CombatLegalItem> legalItems,
            int previewSpend,
            IReadOnlyDictionary<int, CombatForecast> forecasts,
            string inspectForecastLine,
            IReadOnlyList<ActionBarShortcut> actionBarSlots = null,
            int previewManaSpend = 0,
            CombatRejectedMark rejectedMark = null)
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
            this.HoverOccupant = hoverOccupant;
            this.CanActSelected = canActSelected;
            this.ReadyUids = readyUids;
            this.LegalActions = legalActions;
            this.LegalItems = legalItems;
            this.ActionBarSlots = actionBarSlots ?? System.Array.Empty<ActionBarShortcut>();
            this.PreviewSpend = previewSpend;
            this.PreviewManaSpend = previewManaSpend < 0 ? 0 : previewManaSpend;
            this.Forecasts = forecasts;
            this.InspectForecastLine = inspectForecastLine ?? string.Empty;
            this.RejectedMark = rejectedMark ?? CombatRejectedMark.None;
        }

        public CharacterSnapshot Character(int uid)
        {
            if (this.Characters == null)
            {
                return null;
            }

            for (int i = 0; i < this.Characters.Count; i++)
            {
                CharacterSnapshot snapshot = this.Characters[i];
                if (snapshot != null && snapshot.Uid == uid)
                {
                    return snapshot;
                }
            }

            return null;
        }

        public bool CanAct(int uid)
        {
            if (this.ReadyUids == null)
            {
                return false;
            }

            for (int i = 0; i < this.ReadyUids.Count; i++)
            {
                if (this.ReadyUids[i] == uid)
                {
                    return true;
                }
            }

            return false;
        }

        public CombatForecast ForecastFor(int uid)
        {
            if (this.Forecasts != null && this.Forecasts.TryGetValue(uid, out CombatForecast forecast))
            {
                return forecast;
            }

            return CombatForecast.None;
        }
    }
}
