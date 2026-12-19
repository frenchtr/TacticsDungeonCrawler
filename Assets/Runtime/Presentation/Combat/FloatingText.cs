using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    public class FloatingText : MonoBehaviour
    {
        [SerializeField] private TextMesh textMesh;
        private float elapsed;
        private Color startColor;
        private Camera billboardCamera;

        public void Show(string text, Color color, Camera camera)
        {
            if (this.textMesh == null)
            {
                throw new System.InvalidOperationException("FloatingText requires a TextMesh.");
            }

            this.billboardCamera = camera;
            this.textMesh.text = text;
            this.textMesh.color = color;
            this.startColor = color;
            this.elapsed = 0f;
        }

        private void Update()
        {
            if (this.textMesh == null)
            {
                return;
            }

            this.elapsed += Time.deltaTime;
            this.transform.position += Vector3.up * Time.deltaTime * 0.9f;
            if (this.billboardCamera)
            {
                this.transform.rotation = this.billboardCamera.transform.rotation;
            }

            this.textMesh.color = new Color(this.startColor.r, this.startColor.g, this.startColor.b, 1f - Mathf.Clamp01((this.elapsed - 0.5f) / 0.5f));
            if (this.elapsed > 1f)
            {
                Destroy(this.gameObject);
            }
        }
    }
}
