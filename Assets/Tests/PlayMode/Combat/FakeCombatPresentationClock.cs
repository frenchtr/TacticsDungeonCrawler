using System.Collections.Generic;
using Tactics.Runtime.Presentation.Combat;
using UnityEngine;

namespace Tactics.Tests.PlayMode.Combat
{
    /// <summary>
    /// Test clock for Combat presentation. Advance moves time; waits complete only then.
    /// </summary>
    public sealed class FakeCombatPresentationClock : ICombatPresentationClock
    {
        private readonly List<FakeWait> waits = new List<FakeWait>();
        private float pendingDelta;

        public float Time { get; private set; }

        public bool IsHeld { get; private set; }

        public float DeltaTime => this.IsHeld ? 0f : this.pendingDelta;

        public void Hold()
        {
            this.IsHeld = true;
            this.pendingDelta = 0f;
        }

        public void Release()
        {
            this.IsHeld = false;
        }

        public void Advance(float seconds)
        {
            if (this.IsHeld)
            {
                this.pendingDelta = 0f;
                return;
            }

            this.pendingDelta = seconds;
            this.Time += seconds;
            this.CompleteDueWaits();
        }

        public object WaitForSeconds(float seconds)
        {
            var wait = new FakeWait(this, this.Time + seconds, false);
            this.waits.Add(wait);
            return wait;
        }

        public object WaitForStep()
        {
            var wait = new FakeWait(this, this.Time, true);
            this.waits.Add(wait);
            return wait;
        }

        private void CompleteDueWaits()
        {
            for (int i = this.waits.Count - 1; i >= 0; i--)
            {
                FakeWait wait = this.waits[i];
                if (wait.IsDue())
                {
                    wait.Complete();
                    this.waits.RemoveAt(i);
                }
            }
        }

        private sealed class FakeWait : CustomYieldInstruction
        {
            private readonly FakeCombatPresentationClock clock;
            private readonly float dueTime;
            private readonly bool waitForStep;
            private bool isComplete;

            public FakeWait(FakeCombatPresentationClock clock, float dueTime, bool waitForStep)
            {
                this.clock = clock;
                this.dueTime = dueTime;
                this.waitForStep = waitForStep;
            }

            public override bool keepWaiting => !this.isComplete && !this.IsDue();

            public bool IsDue()
            {
                if (this.clock.IsHeld)
                {
                    return false;
                }

                if (this.waitForStep)
                {
                    return this.clock.Time > this.dueTime;
                }

                return this.clock.Time + 0.0001f >= this.dueTime;
            }

            public void Complete()
            {
                this.isComplete = true;
            }
        }
    }
}
