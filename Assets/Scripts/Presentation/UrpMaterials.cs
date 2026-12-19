using UnityEngine;

namespace Tactics.Presentation
{
    public static class UrpMaterials
    {
        static Shader lit;

        static Shader Lit
        {
            get
            {
                if (lit == null)
                    lit = Shader.Find("Universal Render Pipeline/Lit")
                          ?? Shader.Find("Universal Render Pipeline/Unlit")
                          ?? Shader.Find("Sprites/Default");
                return lit;
            }
        }

        public static Material Make(Color color)
        {
            var mat = new Material(Lit);
            Tint(mat, color);
            return mat;
        }

        public static void Tint(Renderer renderer, Color color)
        {
            if (renderer == null) return;
            Tint(renderer.material, color);
        }

        public static void Tint(Material mat, Color color)
        {
            if (mat == null) return;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            mat.color = color;
        }
    }
}
