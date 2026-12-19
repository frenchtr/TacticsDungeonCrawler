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

        [Serializable]
        public class SupportIconEntry
        {
            public string supportId;
            public Sprite sprite;
        }

        [SerializeField] private PortraitEntry[] portraits;
        [SerializeField] private IconEntry[] abilityIcons;
        [SerializeField] private SupportIconEntry[] supportIcons;
        [SerializeField] private Sprite endTurnIcon;
        [SerializeField] private Sprite logIcon;

        public Texture2D Portrait(string defId)
        {
            if (this.portraits == null || string.IsNullOrEmpty(defId))
            {
                return null;
            }

            var exact = this.FindPortrait(defId);
            if (exact != null)
            {
                return exact;
            }

            string fallback = defId.Replace("_s4", "_s3").Replace("_s3", "_s2");
            exact = this.FindPortrait(fallback);
            if (exact != null)
            {
                return exact;
            }

            int suffix = defId.LastIndexOf("_s", StringComparison.Ordinal);
            if (suffix > 0)
            {
                return this.FindPortrait(defId.Substring(0, suffix));
            }

            return null;
        }

        private Texture2D FindPortrait(string defId)
        {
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

        public Sprite SupportIcon(string supportId)
        {
            if (this.supportIcons == null || string.IsNullOrEmpty(supportId))
            {
                return null;
            }

            for (int i = 0; i < this.supportIcons.Length; i++)
            {
                var entry = this.supportIcons[i];
                if (entry != null && entry.supportId == supportId)
                {
                    return entry.sprite;
                }
            }

            return null;
        }
    }
}
