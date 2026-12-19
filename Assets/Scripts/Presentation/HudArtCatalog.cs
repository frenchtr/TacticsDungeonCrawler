using System;
using UnityEngine;

namespace Tactics.Presentation
{
    [CreateAssetMenu(menuName = "Tactics/HUD Art Catalog")]
    public class HudArtCatalog : ScriptableObject
    {
        [Serializable]
        public class PortraitEntry
        {
            public string defId;
            public Texture2D texture;
        }

        [Serializable]
        public class IconEntry
        {
            public string abilityId;
            public Sprite sprite;
        }

        public PortraitEntry[] portraits;
        public IconEntry[] abilityIcons;
        public Sprite endTurnIcon;
        public Sprite logIcon;

        public Texture2D Portrait(string defId)
        {
            if (portraits == null || string.IsNullOrEmpty(defId)) return null;
            for (int i = 0; i < portraits.Length; i++)
            {
                var entry = portraits[i];
                if (entry != null && entry.defId == defId) return entry.texture;
            }
            return null;
        }

        public Sprite AbilityIcon(string abilityId)
        {
            if (abilityIcons == null || string.IsNullOrEmpty(abilityId)) return null;
            for (int i = 0; i < abilityIcons.Length; i++)
            {
                var entry = abilityIcons[i];
                if (entry != null && entry.abilityId == abilityId) return entry.sprite;
            }
            return null;
        }
    }
}
