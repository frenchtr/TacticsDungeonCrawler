using System;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Hud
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

        [SerializeField] private PortraitEntry[] portraits;
        [SerializeField] private IconEntry[] abilityIcons;
        [SerializeField] private Sprite endTurnIcon;
        [SerializeField] private Sprite logIcon;

        public Texture2D Portrait(string defId)
        {
            if (this.portraits == null || string.IsNullOrEmpty(defId))
            {
                return null;
            }

            for (int i = 0; i < this.portraits.Length; i++)
            {
                var entry = this.portraits[i];
                if (entry != null && entry.defId == defId)
                {
                    return entry.texture;
                }
            }

            return null;
        }

        public Sprite AbilityIcon(string abilityId)
        {
            if (this.abilityIcons == null || string.IsNullOrEmpty(abilityId))
            {
                return null;
            }

            for (int i = 0; i < this.abilityIcons.Length; i++)
            {
                var entry = this.abilityIcons[i];
                if (entry != null && entry.abilityId == abilityId)
                {
                    return entry.sprite;
                }
            }

            return null;
        }
    }
}
