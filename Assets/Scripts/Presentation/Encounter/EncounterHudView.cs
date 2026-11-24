using System;
using System.Collections.Generic;
using TacticsDungeonCrawler.Domain.Encounter;
using UnityEngine;
using UnityEngine.UI;

namespace TacticsDungeonCrawler.Presentation.Encounter
{
    public sealed class EncounterHudView : MonoBehaviour
    {
        Text _status;
        Text _log;
        readonly List<Button> _abilityButtons = new();
        Transform _abilityRow;
        Button _moveButton;
        Button _basicButton;
        Button _endTurnButton;

        public event Action MoveClicked;
        public event Action BasicAttackClicked;
        public event Action EndTurnClicked;
        public event Action<AbilityDefinition> AbilityClicked;

        public void Build(Transform canvas)
        {
            BuildStatus(canvas);
            BuildLog(canvas);
            BuildActionBar(canvas);
        }

        public void SetStatus(string text)
        {
            if (_status != null)
                _status.text = text;
        }

        public void AppendLog(string line)
        {
            if (_log == null)
                return;
            _log.text = string.IsNullOrEmpty(_log.text)
                ? line
                : line + "\n" + TruncateLines(_log.text, 8);
        }

        public void RefreshActions(Domain.Encounter.Encounter encounter, bool playerTurn)
        {
            var unit = encounter?.ActiveUnit;
            var interactable = playerTurn
                               && encounter != null
                               && encounter.Outcome == EncounterOutcome.InProgress
                               && unit != null
                               && !unit.IsDowned;

            if (_moveButton != null)
                _moveButton.interactable = interactable && unit.Ap > 0;
            if (_basicButton != null)
                _basicButton.interactable = interactable && unit.Ap > 0 && unit.BasicAttack != null;
            if (_endTurnButton != null)
                _endTurnButton.interactable = interactable
                                              || (encounter != null
                                                  && encounter.Outcome == EncounterOutcome.InProgress
                                                  && unit != null
                                                  && unit.Team == Team.Hero);

            RebuildAbilityButtons(unit, interactable);
        }

        void RebuildAbilityButtons(Unit unit, bool interactable)
        {
            foreach (var b in _abilityButtons)
            {
                if (b != null)
                    Destroy(b.gameObject);
            }

            _abilityButtons.Clear();
            if (unit == null || _abilityRow == null)
                return;

            foreach (var ability in unit.Abilities)
            {
                if (ability.IsBasicAttack)
                    continue;

                var orbTag = ability.OrbSocket == OrbKind.None
                    ? ""
                    : $" [{ability.OrbSocket}]";
                var label = $"{ability.Name} ({ability.ApCost} AP){orbTag}";
                var btn = CreateButton(_abilityRow, label, new Vector2(180f, 40f));
                var captured = ability;
                btn.onClick.AddListener(() => AbilityClicked?.Invoke(captured));
                btn.interactable = interactable && unit.Ap >= ability.ApCost;
                _abilityButtons.Add(btn);
            }
        }

        void BuildStatus(Transform canvas)
        {
            var go = CreatePanel(canvas, "Status", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(12f, -70f), new Vector2(420f, 90f));
            _status = CreateText(go.transform, "StatusText", 16, TextAnchor.UpperLeft);
        }

        void BuildLog(Transform canvas)
        {
            var go = CreatePanel(canvas, "Log", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-12f, 12f), new Vector2(360f, 180f));
            var rt = go.GetComponent<RectTransform>();
            rt.pivot = new Vector2(1f, 0f);
            _log = CreateText(go.transform, "LogText", 14, TextAnchor.LowerLeft);
            _log.text = "Encounter sandbox ready.";
        }

        void BuildActionBar(Transform canvas)
        {
            var bar = CreatePanel(canvas, "ActionBar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 16f), new Vector2(920f, 110f));
            var rt = bar.GetComponent<RectTransform>();
            rt.pivot = new Vector2(0.5f, 0f);

            var row = new GameObject("PrimaryRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(bar.transform, false);
            var rowRt = row.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0f, 0.5f);
            rowRt.anchorMax = new Vector2(1f, 1f);
            rowRt.offsetMin = new Vector2(8f, 4f);
            rowRt.offsetMax = new Vector2(-8f, -4f);
            var h = row.GetComponent<HorizontalLayoutGroup>();
            h.spacing = 8f;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = false;
            h.childControlHeight = false;

            _moveButton = CreateButton(row.transform, "Move", new Vector2(120f, 40f));
            _moveButton.onClick.AddListener(() => MoveClicked?.Invoke());

            _basicButton = CreateButton(row.transform, "Basic Attack", new Vector2(140f, 40f));
            _basicButton.onClick.AddListener(() => BasicAttackClicked?.Invoke());

            _endTurnButton = CreateButton(row.transform, "End Turn", new Vector2(120f, 40f));
            _endTurnButton.onClick.AddListener(() => EndTurnClicked?.Invoke());

            _abilityRow = new GameObject("AbilityRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            _abilityRow.SetParent(bar.transform, false);
            var aRt = _abilityRow.GetComponent<RectTransform>();
            aRt.anchorMin = new Vector2(0f, 0f);
            aRt.anchorMax = new Vector2(1f, 0.5f);
            aRt.offsetMin = new Vector2(8f, 4f);
            aRt.offsetMax = new Vector2(-8f, -4f);
            var ah = _abilityRow.GetComponent<HorizontalLayoutGroup>();
            ah.spacing = 8f;
            ah.childAlignment = TextAnchor.MiddleCenter;
            ah.childControlWidth = false;
            ah.childControlHeight = false;
        }

        static GameObject CreatePanel(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPos,
            Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = new Color(0.07f, 0.08f, 0.09f, 0.8f);
            return go;
        }

        static Text CreateText(Transform parent, string name, int size, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(10f, 8f);
            rt.offsetMax = new Vector2(-10f, -8f);
            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null)
                text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = size;
            text.alignment = anchor;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        static Button CreateButton(Transform parent, string label, Vector2 size)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = new Color(0.22f, 0.28f, 0.32f, 0.95f);

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            var trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var text = textGo.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null)
                text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = 14;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = label;

            return go.GetComponent<Button>();
        }

        static string TruncateLines(string text, int maxLines)
        {
            var lines = text.Split('\n');
            if (lines.Length <= maxLines)
                return text;
            return string.Join("\n", lines, 0, maxLines);
        }
    }
}
