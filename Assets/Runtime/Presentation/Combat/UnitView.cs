using System.Collections;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Infrastructure.Rendering;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    public class UnitView : MonoBehaviour
    {
        [SerializeField] private Renderer ringRenderer;
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private Renderer headRenderer;
        public UnitState State { get; private set; }
        private Vector3 baseScale = Vector3.one;
        private int lastHp;
        private bool isDying;

        public void Bind(UnitState state)
        {
            this.State = state;
            this.lastHp = state.hp;
            this.ApplyColors();
            this.baseScale = Vector3.one * state.bodyScale;
            this.transform.localScale = this.baseScale;
            this.transform.position = HexWorld.ToWorld(state.cell);
        }

        private void ApplyColors()
        {
            if (this.ringRenderer == null || this.bodyRenderer == null || this.headRenderer == null)
            {
                throw new System.InvalidOperationException("UnitView prefab is missing required renderers.");
            }

            UrpMaterials.Tint(this.ringRenderer, Color.white);
            UrpMaterials.Tint(this.bodyRenderer, ColorUtil.ToUnity(this.State.color));
            UrpMaterials.Tint(this.headRenderer, Color.Lerp(ColorUtil.ToUnity(this.State.color), Color.white, 0.2f));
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
            if (this.State == null)
            {
                return;
            }

            if (!this.isDying && this.State.hp < this.lastHp)
            {
                this.StartCoroutine(this.Punch());
            }

            this.lastHp = this.State.hp;
            if (!this.State.isAlive && !this.isDying)
            {
                this.isDying = true;
                this.StartCoroutine(this.Shrink());
            }
        }

        public IEnumerator Walk(List<HexCoord> path)
        {
            foreach (var p in path)
            {
                Vector3 a = this.transform.position;
                Vector3 b = HexWorld.ToWorld(p);
                for (float t = 0; t < 0.12f; t += Time.deltaTime)
                {
                    this.transform.position = Vector3.Lerp(a, b, t / 0.12f);
                    yield return null;
                }

                this.transform.position = b;
            }
        }

        public void SnapToCell()
        {
            if (this.State != null)
            {
                this.transform.position = HexWorld.ToWorld(this.State.cell);
            }
        }

        private IEnumerator Shrink()
        {
            var s0 = this.transform.localScale;
            for (float t = 0; t < 0.35f; t += Time.deltaTime)
            {
                this.transform.localScale = Vector3.Lerp(s0, Vector3.one * 0.01f, t / 0.35f);
                yield return null;
            }

            yield return new WaitForSeconds(0.05f);
            this.gameObject.SetActive(false);
        }

        private IEnumerator Punch()
        {
            for (float t = 0; t < 0.2f; t += Time.deltaTime)
            {
                if (this.State != null && this.State.isAlive)
                {
                    this.transform.localScale = this.baseScale * (1f + 0.18f * Mathf.Sin(t / 0.2f * Mathf.PI));
                }

                yield return null;
            }

            if (this.State != null && this.State.isAlive)
            {
                this.transform.localScale = this.baseScale;
            }
        }
    }
}
