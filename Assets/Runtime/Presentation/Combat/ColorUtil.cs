using Tactics.Runtime.Domain.Data;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    public static class ColorUtil
    {
        public static Color ToUnity(ColorRgba color)
        {
            return new Color(color.r, color.g, color.b, color.a);
        }

        public static Color Hex(string h)
        {
            return ToUnity(GameCatalog.Hex(h));
        }
    }
}
