using System.Text;
using TacticsDungeonCrawler.Domain.Encounter;
using UnityEngine;
using UnityEngine.UI;

namespace TacticsDungeonCrawler.Presentation.Encounter
{
    /// <summary>Turn-order read-model strip (Initiative bar).</summary>
    public sealed class InitiativeBarView : MonoBehaviour
    {
        Text _label;

        public void Build(Transform parent)
        {
            var root = new GameObject("InitiativeBar", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -12f);
            rt.sizeDelta = new Vector2(900f, 48f);

            var bg = root.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.09f, 0.1f, 0.75f);

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(root.transform, false);
            var trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(12f, 4f);
            trt.offsetMax = new Vector2(-12f, -4f);

            _label = textGo.AddComponent<Text>();
            _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_label.font == null)
                _label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            _label.fontSize = 18;
            _label.alignment = TextAnchor.MiddleCenter;
            _label.color = Color.white;
            _label.horizontalOverflow = HorizontalWrapMode.Overflow;
            _label.verticalOverflow = VerticalWrapMode.Overflow;
        }

        public void Refresh(Domain.Encounter.Encounter encounter)
        {
            if (_label == null || encounter == null)
                return;

            var sb = new StringBuilder();
            sb.Append($"Round {encounter.Turn.Round}  |  Initiative: ");
            var order = encounter.Initiative.Order;
            for (var i = 0; i < order.Count; i++)
            {
                var u = order[i];
                var active = ReferenceEquals(u, encounter.ActiveUnit);
                if (i > 0)
                    sb.Append("  →  ");
                sb.Append(active ? $"[{u.DisplayName}]" : u.DisplayName);
            }

            _label.text = sb.ToString();
        }
    }
}
