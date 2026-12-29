using System;
using System.Collections;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Infrastructure.Rendering;
using UnityEngine;
using Tactics.Runtime.Domain.Grid;

namespace Tactics.Runtime.Presentation.Combat
{
    public class CharacterView : MonoBehaviour
    {
        [SerializeField] private Renderer ringRenderer;
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private Renderer headRenderer;
        public int CharacterId { get; private set; }
        public CharacterSnapshot Snapshot => this.readSnapshot != null ? this.readSnapshot() : null;
        public event Action WalkStepStarted;
        public event Action PunchStarted;
        public event Action ShrinkStarted;
        public event Action TeleportArrived;
        public bool IsHitOrKillMotionPlaying => this.isPunching || (this.isDying && this.gameObject.activeSelf);
        private Func<CharacterSnapshot> readSnapshot;
        private ICombatPresentationClock clock;
        private float bodyScale = 1f;
        private Vector3 baseScale = Vector3.one;
        private int lastHp;
        private bool isDying;
        private bool isPunching;

        public void Bind(int characterId, float scale, Func<CharacterSnapshot> snapshotReader)
        {
            if (snapshotReader == null)
            {
                throw new ArgumentNullException(nameof(snapshotReader));
            }

            this.CharacterId = characterId;
            this.bodyScale = scale > 0f ? scale : 1f;
            this.readSnapshot = snapshotReader;
            CharacterSnapshot snapshot = this.Snapshot;
            this.lastHp = snapshot != null ? snapshot.Health : 0;
            this.ApplyColors();
            this.baseScale = Vector3.one * this.bodyScale;
            this.transform.localScale = this.baseScale;
            if (snapshot != null)
            {
                this.transform.position = GridWorld.ToWorld(snapshot.Cell);
            }
        }

        public void SetClock(ICombatPresentationClock presentationClock)
        {
            if (presentationClock == null)
            {
                throw new ArgumentNullException(nameof(presentationClock));
            }

            this.clock = presentationClock;
        }

        private ICombatPresentationClock Clock
        {
            get
            {
                if (this.clock == null)
                {
                    throw new InvalidOperationException("CharacterView requires a presentation clock.");
                }

                return this.clock;
            }
        }

        private void ApplyColors()
        {
            if (this.ringRenderer == null || this.bodyRenderer == null || this.headRenderer == null)
            {
                throw new InvalidOperationException("CharacterView prefab is missing required renderers.");
            }

            CharacterSnapshot snapshot = this.Snapshot;
            Color body = snapshot != null ? ColorUtil.ToUnity(snapshot.Color) : Color.white;
            UrpMaterials.Tint(this.ringRenderer, Color.white);
            UrpMaterials.Tint(this.bodyRenderer, body);
            UrpMaterials.Tint(this.headRenderer, Color.Lerp(body, Color.white, 0.2f));
        }

        public void SetRing(Color c, bool emphasis = false)
        {
            if (!this.ringRenderer)
            {
                return;
            }

            UrpMaterials.Tint(this.ringRenderer, c);
            float s = emphasis ? 1.2f : 0.9f;
            this.ringRenderer.transform.localScale = new Vector3(s, 0.02f, s);
        }

        public void SyncFromState()
        {
            CharacterSnapshot snapshot = this.Snapshot;
            if (snapshot == null)
            {
                return;
            }

            if (!this.isDying && snapshot.Health < this.lastHp && snapshot.IsAlive)
            {
                this.StartCoroutine(this.Punch());
            }

            this.lastHp = snapshot.Health;
            if (!snapshot.IsAlive && !this.isDying)
            {
                this.isDying = true;
                this.StartCoroutine(this.Shrink());
            }
        }

        public IEnumerator Walk(List<CellCoord> path)
        {
            foreach (var p in path)
            {
                this.WalkStepStarted?.Invoke();
                Vector3 a = this.transform.position;
                Vector3 b = GridWorld.ToWorld(p);
                for (float t = 0; t < 0.12f; t += this.Clock.DeltaTime)
                {
                    this.transform.position = Vector3.Lerp(a, b, t / 0.12f);
                    yield return this.Clock.WaitForStep();
                }

                this.transform.position = b;
            }
        }

        public void SnapToCell()
        {
            CharacterSnapshot snapshot = this.Snapshot;
            if (snapshot != null)
            {
                this.transform.position = GridWorld.ToWorld(snapshot.Cell);
            }

            this.TeleportArrived?.Invoke();
        }

        private IEnumerator Shrink()
        {
            this.ShrinkStarted?.Invoke();
            var s0 = this.transform.localScale;
            for (float t = 0; t < 0.35f; t += this.Clock.DeltaTime)
            {
                this.transform.localScale = Vector3.Lerp(s0, Vector3.one * 0.01f, t / 0.35f);
                yield return this.Clock.WaitForStep();
            }

            yield return this.Clock.WaitForSeconds(0.05f);
            this.gameObject.SetActive(false);
        }

        private IEnumerator Punch()
        {
            this.isPunching = true;
            this.PunchStarted?.Invoke();
            try
            {
                for (float t = 0; t < 0.2f; t += this.Clock.DeltaTime)
                {
                    CharacterSnapshot snapshot = this.Snapshot;
                    if (snapshot != null && snapshot.IsAlive)
                    {
                        this.transform.localScale = this.baseScale * (1f + 0.18f * Mathf.Sin(t / 0.2f * Mathf.PI));
                    }

                    yield return this.Clock.WaitForStep();
                }

                CharacterSnapshot live = this.Snapshot;
                if (live != null && live.IsAlive)
                {
                    this.transform.localScale = this.baseScale;
                }
            }
            finally
            {
                this.isPunching = false;
            }
        }
    }
}
