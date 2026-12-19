using UnityEngine;

namespace Tactics.Presentation
{
    public static class Fx
    {
        static Font font;

        static Font GetFont()
        {
            if (font) return font;
            try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            if (!font) try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
            return font;
        }

        public static void FloatText(Vector3 pos, string text, Color color)
        {
            var g = new GameObject("FloatText");
            g.transform.position = pos;
            var tm = g.AddComponent<TextMesh>();
            tm.text = text;
            tm.color = color;
            tm.fontSize = 64;
            tm.characterSize = 0.04f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            var f = GetFont();
            var mr = g.GetComponent<MeshRenderer>();
            if (f)
            {
                tm.font = f;
                mr.material = f.material;
            }
            g.AddComponent<FloatingText>();
        }
    }

    public class FloatingText : MonoBehaviour
    {
        float t;
        TextMesh tm;
        Color c0;

        void Start()
        {
            tm = GetComponent<TextMesh>();
            c0 = tm.color;
        }

        void Update()
        {
            t += Time.deltaTime;
            transform.position += Vector3.up * Time.deltaTime * 0.9f;
            var cam = Camera.main;
            if (cam) transform.rotation = cam.transform.rotation;
            tm.color = new Color(c0.r, c0.g, c0.b, 1f - Mathf.Clamp01((t - 0.5f) / 0.5f));
            if (t > 1f) Destroy(gameObject);
        }
    }
}
