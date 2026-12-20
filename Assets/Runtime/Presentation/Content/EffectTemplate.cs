using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Effects;
using UnityEngine;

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
        [SerializeField] private string statusId;

        public string Id => this.id;
        public EffectDefinition Definition => this.CreateDefinition();

        public EffectDefinition CreateDefinition()
        {
            return new EffectDefinition(this.id, this.kind, this.min, this.max, this.duration, this.amount, this.stat, this.statusId);
        }

        public void SetData(EffectDefinition definition)
        {
            this.id = definition.Id;
            this.kind = definition.Kind;
            this.min = definition.Min;
            this.max = definition.Max;
            this.duration = definition.Duration;
            this.amount = definition.Amount;
            this.stat = definition.Stat;
            this.statusId = definition.StatusId;
        }
    }
}
