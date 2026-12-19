using System.Collections;
using System.Collections.Generic;
using Tactics.Combat;
using Tactics.Data;
using UnityEngine;

namespace Tactics.Presentation
{
    public class UnitView : MonoBehaviour
    {
        public UnitState State { get; private set; }
        Renderer ringR;
        Vector3 baseScale = Vector3.one;
        int lastHp;
        bool dying;

        public void Bind(UnitState state)
        {
            State = state;
            lastHp = state.hp;
            BuildBody();
            baseScale = Vector3.one * state.bodyScale;
            transform.localScale = baseScale;
            transform.position = new Vector3(state.cell.x, 0, state.cell.y);
        }

        void BuildBody()
        {
            ringR = Part(PrimitiveType.Cylinder, new Vector3(0, 0.02f, 0), new Vector3(0.9f, 0.02f, 0.9f), Color.white, false);
            Part(PrimitiveType.Cylinder, new Vector3(0, 0.06f, 0), new Vector3(0.7f, 0.04f, 0.7f), GameCatalog.Hex("3A3631"), false);
            Part(PrimitiveType.Capsule, new Vector3(0, 0.55f, 0), new Vector3(0.5f, 0.45f, 0.5f), State.color, true);
            Part(PrimitiveType.Sphere, new Vector3(0, 1.15f, 0), Vector3.one * 0.38f, Color.Lerp(State.color, Color.white, 0.2f), false);
        }

        Renderer Part(PrimitiveType t, Vector3 pos, Vector3 scale, Color col, bool keepCollider)
        {
            var g = GameObject.CreatePrimitive(t);
            g.transform.SetParent(transform, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            if (!keepCollider) Destroy(g.GetComponent<Collider>());
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = UrpMaterials.Make(col);
            return r;
        }

        public void SetRing(Color c, bool emphasis = false)
        {
            if (!ringR) return;
            UrpMaterials.Tint(ringR, c);
            float s = emphasis ? 1.2f : 0.9f;
            ringR.transform.localScale = new Vector3(s, 0.02f, s);
        }

        public void SyncFromState()
        {
            if (State == null) return;
            if (!dying && State.hp < lastHp) StartCoroutine(Punch());
            lastHp = State.hp;
            if (!State.alive && !dying)
            {
                dying = true;
                StartCoroutine(Shrink());
            }
        }

        public IEnumerator Walk(List<Vector2Int> path)
        {
            foreach (var p in path)
            {
                Vector3 a = transform.position, b = new Vector3(p.x, 0, p.y);
                for (float t = 0; t < 0.12f; t += Time.deltaTime)
                {
                    transform.position = Vector3.Lerp(a, b, t / 0.12f);
                    yield return null;
                }
                transform.position = b;
            }
        }

        public void SnapToCell()
        {
            if (State != null) transform.position = new Vector3(State.cell.x, 0, State.cell.y);
        }

        IEnumerator Shrink()
        {
            var s0 = transform.localScale;
            for (float t = 0; t < 0.35f; t += Time.deltaTime)
            {
                transform.localScale = Vector3.Lerp(s0, Vector3.one * 0.01f, t / 0.35f);
                yield return null;
            }
            yield return new WaitForSeconds(0.05f);
            gameObject.SetActive(false);
        }

        IEnumerator Punch()
        {
            for (float t = 0; t < 0.2f; t += Time.deltaTime)
            {
                if (State != null && State.alive)
                    transform.localScale = baseScale * (1f + 0.18f * Mathf.Sin(t / 0.2f * Mathf.PI));
                yield return null;
            }
            if (State != null && State.alive) transform.localScale = baseScale;
        }
    }
}
