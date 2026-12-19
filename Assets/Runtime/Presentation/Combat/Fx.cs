using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    public sealed class Fx
    {
        private readonly GameObject floatingTextPrefab;
        private readonly Camera billboardCamera;

        public Fx(GameObject floatingTextPrefab, Camera billboardCamera)
        {
            this.floatingTextPrefab = floatingTextPrefab ?? throw new System.ArgumentNullException(nameof(floatingTextPrefab));
            this.billboardCamera = billboardCamera ?? throw new System.ArgumentNullException(nameof(billboardCamera));
        }

        public void FloatText(Vector3 pos, string text, Color color)
        {
            var instance = Object.Instantiate(this.floatingTextPrefab, pos, Quaternion.identity);
            instance.name = "FloatText";
            var floating = instance.GetComponent<FloatingText>();
            if (floating == null)
            {
                throw new System.InvalidOperationException("Floating text prefab is missing FloatingText.");
            }

            floating.Show(text, color, this.billboardCamera);
        }
    }
}
