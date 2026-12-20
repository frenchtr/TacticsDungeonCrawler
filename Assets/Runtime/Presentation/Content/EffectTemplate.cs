using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Conditions;
using UnityEngine;
using UnityEngine.Serialization;

namespace Tactics.Runtime.Presentation.Content
{
    [CreateAssetMenu(menuName = "Tactics/Effect Template")]
    public sealed class EffectTemplate : ScriptableObject, IEffectTemplate
    {
        [SerializeField] private string id;
        [SerializeField] private EffectKind kind;
        [SerializeField] private int min;
        [SerializeField] private int max;
        [SerializeField] private int duration;
        [SerializeField] private int amount;
        [SerializeField] private StatKind stat;
        [FormerlySerializedAs("status")]
        [SerializeField] private ConditionTemplate condition;

        public string Id => this.id;
        public EffectKind Kind => this.kind;
        public int Min => this.min;
        public int Max => this.max;
        public int Duration => this.duration;
        public int Amount => this.amount;
        public StatKind Stat => this.stat;
        public IConditionTemplate Condition => this.condition;

        public void SetData(IEffectTemplate template)
        {
            this.id = template.Id;
            this.kind = template.Kind;
            this.min = template.Min;
            this.max = template.Max;
            this.duration = template.Duration;
            this.amount = template.Amount;
            this.stat = template.Stat;
        }

        public void SetCondition(ConditionTemplate statusTemplate)
        {
            this.condition = statusTemplate;
        }
    }
}
