using UnityEngine;

namespace Tactics.Runtime.Infrastructure.Rendering
{
    public static class UrpMaterials
    {
        private static Shader lit;

        private static Shader Lit
        {
            get
            {
                if (lit == null)
                {
                    lit = Shader.Find("Universal Render Pipeline/Lit")
                          ?? Shader.Find("Universal Render Pipeline/Unlit")
                          ?? Shader.Find("Sprites/Default");
                }

                return lit;
            }
        }

        public static Material Make(Color color)
        {
            var mat = new Material(Lit);
            Tint(mat, color);
            return mat;
        }

        public static Material MakeOverlay(Color color)
        {
            var mat = Make(color);
            MakeTransparent(mat);
            return mat;
        }

        public static void MakeTransparent(Material mat)
        {
            if (mat == null)
            {
                return;
            }

            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
            }

            if (mat.HasProperty("_Blend"))
            {
                mat.SetFloat("_Blend", 0f);
            }

            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
        }

        public static void Tint(Renderer renderer, Color color)
        {
            if (renderer == null)
            {
                return;
            }

            Tint(renderer.material, color);
        }

        public static void Tint(Material mat, Color color)
        {
            if (mat == null)
            {
                return;
            }

            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }

            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }

            mat.color = color;
        }
    }
}
