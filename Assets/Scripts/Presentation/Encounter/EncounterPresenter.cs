using System.Collections;
using System.Collections.Generic;
using TacticsDungeonCrawler.Domain.Encounter;
using UnityEngine;

namespace TacticsDungeonCrawler.Presentation.Encounter
{
    /// <summary>
    /// Wires Domain Encounter commands to Board / Unit / HUD views.
    /// Active Unit: Move (AP), BasicAttack, UseAbility, EndTurn.
    /// </summary>
    public sealed class EncounterPresenter : MonoBehaviour
    {
        Domain.Encounter.Encounter _encounter;
        BoardView _board;
        EncounterHudView _hud;
        InitiativeBarView _initiative;
        RangeHighlightController _range;
        readonly Dictionary<string, UnitView> _unitViews = new();
        bool _enemyActing;

        public void Initialize(
            Domain.Encounter.Encounter encounter,
            BoardView board,
            EncounterHudView hud,
            InitiativeBarView initiative)
        {
            _encounter = encounter;
            _board = board;
            _hud = hud;
            _initiative = initiative;
            _range = new RangeHighlightController(board, encounter);

            _board.CellClicked += OnCellClicked;
            _hud.MoveClicked += () => _range.ShowMove();
            _hud.BasicAttackClicked += () => _range.ShowBasicAttack();
            _hud.EndTurnClicked += OnEndTurnClicked;
            _hud.AbilityClicked += ability => _range.ShowAbility(ability);

            var bus = encounter.Events;
            bus.DamageApplied += e =>
                _hud.AppendLog($"{e.Source.DisplayName} hits {e.Target.DisplayName} for {e.Amount} ({e.AbilityId}).");
            bus.HeroDowned += e => _hud.AppendLog($"HeroDowned: {e.Hero.DisplayName}");
            bus.EnemyDefeated += e => _hud.AppendLog($"EnemyDefeated: {e.Enemy.DisplayName}");
            bus.EncounterWon += e =>
            {
                _hud.AppendLog($"EncounterWon on round {e.Round}.");
                _range.Clear();
                RefreshAll();
            };
            bus.EncounterLost += e =>
            {
                _hud.AppendLog($"EncounterLost on round {e.Round}.");
                _range.Clear();
                RefreshAll();
            };
            bus.UnitMoved += e =>
            {
                _hud.AppendLog($"{e.Unit.DisplayName} moves {e.From} → {e.To} (−{e.ApSpent} AP).");
                SyncUnit(e.Unit);
            };
            bus.TurnStarted += e =>
            {
                _hud.AppendLog($"Turn: {e.Unit.DisplayName} (round {e.Round}).");
                _range.Clear();
                RefreshAll();
                if (e.Unit.Team == Team.Enemy)
                    StartCoroutine(EnemyTurnRoutine());
            };
            bus.OrbApplied += e => _hud.AppendLog($"Orb {e.Orb}: {e.Description}");
            bus.StateChanged += RefreshAll;
        }

        public void RegisterUnitView(UnitView view)
        {
            if (view?.Unit == null)
                return;
            _unitViews[view.Unit.Id] = view;
        }

        void OnCellClicked(CellCoord coord)
        {
            if (_encounter.Outcome != EncounterOutcome.InProgress || _enemyActing)
                return;

            var unit = _encounter.ActiveUnit;
            if (!_encounter.IsPlayerControllable(unit))
                return;

            if (_range.Mode == InputMode.None || !_range.IsLegal(coord))
                return;

            var ok = false;
            switch (_range.Mode)
            {
                case InputMode.Move:
                    ok = _encounter.TryMove(unit, coord);
                    break;
                case InputMode.BasicAttack:
                    ok = _encounter.TryBasicAttack(unit, coord);
                    break;
                case InputMode.Ability:
                    ok = _encounter.TryUseAbility(unit, _range.PendingAbility?.Id, coord);
                    break;
            }

            if (ok)
                _range.Clear();
        }

        void OnEndTurnClicked()
        {
            if (_enemyActing || _encounter.Outcome != EncounterOutcome.InProgress)
                return;
            if (_encounter.ActiveUnit == null || _encounter.ActiveUnit.Team != Team.Hero)
                return;

            _range.Clear();
            _encounter.EndTurn();
        }

        IEnumerator EnemyTurnRoutine()
        {
            _enemyActing = true;
            yield return new WaitForSeconds(0.45f);
            if (_encounter.Outcome == EncounterOutcome.InProgress
                && _encounter.ActiveUnit != null
                && _encounter.ActiveUnit.Team == Team.Enemy)
            {
                SimpleEnemyAi.TakeTurn(_encounter);
                yield return new WaitForSeconds(0.35f);
                if (_encounter.Outcome == EncounterOutcome.InProgress
                    && _encounter.ActiveUnit != null
                    && _encounter.ActiveUnit.Team == Team.Enemy)
                {
                    _encounter.EndTurn();
                }
            }

            _enemyActing = false;
        }

        void RefreshAll()
        {
            foreach (var view in _unitViews.Values)
            {
                view.SyncTransform();
                view.SyncStats();
            }

            _initiative.Refresh(_encounter);
            var playerTurn = _encounter.ActiveUnit != null
                             && _encounter.ActiveUnit.Team == Team.Hero
                             && !_enemyActing
                             && _encounter.Outcome == EncounterOutcome.InProgress;
            _hud.RefreshActions(_encounter, playerTurn);

            var active = _encounter.ActiveUnit;
            var outcome = _encounter.Outcome switch
            {
                EncounterOutcome.Won => "ENCOUNTER WON",
                EncounterOutcome.Lost => "ENCOUNTER LOST",
                _ => "In progress"
            };

            _hud.SetStatus(
                $"Outcome: {outcome}\n" +
                $"Active: {(active != null ? active.DisplayName : "—")}  " +
                $"AP {(active != null ? $"{active.Ap}/{active.MaxAp}" : "-")}\n" +
                "Select Move / Basic Attack / Ability, then click a highlighted Cell.");

            if (_range.Mode == InputMode.None)
                _range.Clear();
        }

        void SyncUnit(Unit unit)
        {
            if (unit != null && _unitViews.TryGetValue(unit.Id, out var view))
            {
                view.SyncTransform();
                view.SyncStats();
            }
        }
    }
}
