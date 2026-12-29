using System;
using System.Collections;
using System.Collections.Generic;
using PrimeTween;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Infrastructure.Rendering;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    public class CharacterView : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private Renderer ringRenderer;
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private Renderer headRenderer;
        [SerializeField] private CombatMotionSettings motionSettings;

        public int CharacterId { get; private set; }
        public CharacterSnapshot Snapshot => this.readSnapshot != null ? this.readSnapshot() : null;
        public event Action<CharacterWalkStep> WalkStepStarted;
        public event Action PunchStarted;
        public event Action ShrinkStarted;
        public event Action TeleportArrived;
        public bool IsHitOrKillMotionPlaying => this.isPunching || (this.isDying && this.gameObject.activeSelf);
        public CombatMotionSettings MotionSettings => this.motionSettings;
        public bool HasWalkTween => this.hasWalkTween && this.walkTween.isAlive;

        private Func<CharacterSnapshot> readSnapshot;
        private ICombatPresentationClock clock;
        private float bodyScale = 1f;
        private Vector3 baseScale = Vector3.one;
        private int lastHp;
        private bool isDying;
        private bool isPunching;
        private Tween walkTween;
        private bool hasWalkTween;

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

        public void SetMotionSettings(CombatMotionSettings settings)
        {
            this.motionSettings = settings;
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

        private void OnDisable()
        {
            this.StopWalkTween();
        }

        private void OnDestroy()
        {
            this.StopWalkTween();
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
            if (path == null || path.Count == 0)
            {
                yield break;
            }

            float duration = this.ResolveWalkStepSeconds();
            Ease ease = this.ResolveWalkEase();
            CellCoord fromCell = GridWorld.FromWorld(this.transform.position);
            float leftover = 0f;
            for (int stepIndex = 0; stepIndex < path.Count; stepIndex++)
            {
                CellCoord toCell = path[stepIndex];
                this.WalkStepStarted?.Invoke(
                    new CharacterWalkStep(this.CharacterId, stepIndex, path.Count, fromCell, toCell));
                Vector3 from = this.transform.position;
                Vector3 to = GridWorld.ToWorld(toCell);
                this.StartPausedWalkTween(from, to, duration, ease);
                float elapsed = leftover;
                leftover = 0f;
                this.ApplyWalkProgress(elapsed, duration);
                while (elapsed < duration)
                {
                    yield return this.Clock.WaitForStep();
                    elapsed += this.Clock.DeltaTime;
                    this.ApplyWalkProgress(elapsed, duration);
                }

                leftover = elapsed - duration;
                this.transform.position = to;
                this.StopWalkTween();
                fromCell = toCell;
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

        private float ResolveWalkStepSeconds()
        {
            if (this.motionSettings == null)
            {
                return CombatMotionSettings.DefaultWalkStepSeconds;
            }

            if (this.motionSettings.WalkStepSeconds <= 0f)
            {
                Debug.LogWarning("CharacterView walk duration must be greater than zero. Using 0.12 seconds.");
                return CombatMotionSettings.DefaultWalkStepSeconds;
            }

            return this.motionSettings.WalkStepSeconds;
        }

        private Ease ResolveWalkEase()
        {
            if (this.motionSettings == null)
            {
                return CombatMotionSettings.DefaultWalkEase;
            }

            if (!CombatMotionSettings.IsAllowedWalkEase(this.motionSettings.WalkEase))
            {
                Debug.LogWarning("CharacterView rejected a Back or Elastic walk ease. Using Linear.");
                return CombatMotionSettings.DefaultWalkEase;
            }

            return this.motionSettings.WalkEase;
        }

        private void StartPausedWalkTween(Vector3 from, Vector3 to, float duration, Ease ease)
        {
            this.StopWalkTween();
            this.walkTween = Tween.Position(this.transform, from, to, duration, ease);
            this.walkTween.isPaused = true;
            this.hasWalkTween = this.walkTween.isAlive;
            this.transform.position = from;
        }

        private void ApplyWalkProgress(float elapsed, float duration)
        {
            if (!this.hasWalkTween || !this.walkTween.isAlive)
            {
                return;
            }

            float normalized = duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
            if (normalized >= 1f)
            {
                normalized = 0.9999f;
            }

            this.walkTween.progress = normalized;
        }

        private void StopWalkTween()
        {
            if (this.hasWalkTween && this.walkTween.isAlive)
            {
                this.walkTween.Stop();
            }

            this.hasWalkTween = false;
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
