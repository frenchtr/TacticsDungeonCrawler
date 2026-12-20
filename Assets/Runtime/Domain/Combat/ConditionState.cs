using System;
using Tactics.Runtime.Domain.Conditions;

namespace Tactics.Runtime.Domain.Combat
{
    /// <summary>
    /// Play-path adapter over a runtime Condition entity. Existing combat code reads duration, stacks, amount, and source.
    /// </summary>
    public class ConditionState
    {
        public Condition Runtime { get; }

        public int dur
        {
            get => this.Runtime.Duration;
            set => this.Runtime.SetDuration(value);
        }

        public int stacks
        {
            get => this.Runtime.Stacks;
            set => this.Runtime.SetStacks(value);
        }

        public int amount
        {
            get => this.Runtime.Amount;
            set => this.Runtime.SetAmount(value);
        }

        public int source
        {
            get => this.Runtime.SourceUid;
            set => this.Runtime.SetSourceUid(value);
        }

        public ConditionState(Condition runtime)
        {
            this.Runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
        }
    }
}
