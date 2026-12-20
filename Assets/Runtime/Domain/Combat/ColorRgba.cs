namespace Tactics.Runtime.Domain.Combat
{
    [System.Serializable]
    public struct ColorRgba
    {
        public float r;
        public float g;
        public float b;
        public float a;

        public ColorRgba(float r, float g, float b, float a)
        {
            this.r = r;
            this.g = g;
            this.b = b;
            this.a = a;
        }

        public static ColorRgba White => new ColorRgba(1f, 1f, 1f, 1f);

        public static ColorRgba Lerp(ColorRgba from, ColorRgba to, float t)
        {
            return new ColorRgba(
                from.r + (to.r - from.r) * t,
                from.g + (to.g - from.g) * t,
                from.b + (to.b - from.b) * t,
                from.a + (to.a - from.a) * t);
        }

        public string ToHtmlRgb()
        {
            int ri = ClampByte(this.r);
            int gi = ClampByte(this.g);
            int bi = ClampByte(this.b);
            return ri.ToString("X2") + gi.ToString("X2") + bi.ToString("X2");
        }

        private static int ClampByte(float channel)
        {
            int value = (int)System.Math.Round(channel * 255f);
            if (value < 0)
            {
                return 0;
            }

            if (value > 255)
            {
                return 255;
            }

            return value;
        }
    }
}
