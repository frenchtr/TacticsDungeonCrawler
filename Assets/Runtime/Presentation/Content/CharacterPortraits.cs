using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Content
{
    /// <summary>
    /// Resolves a Character portrait from presentation data or the HUD art catalog.
    /// </summary>
    public static class CharacterPortraits
    {
        public static Texture2D Resolve(ICharacterTemplate character, HudArtCatalog art)
        {
            if (character is ICharacterPresentation presentation && presentation.Portrait != null)
            {
                return presentation.Portrait;
            }

            if (art == null || character == null)
            {
                return null;
            }

            return art.Portrait(Key(character));
        }

        public static string Key(ICharacterTemplate character)
        {
            if (character is CatalogCharacterTemplate catalogCharacter
                && !string.IsNullOrEmpty(catalogCharacter.PortraitKey))
            {
                return catalogCharacter.PortraitKey;
            }

            return character != null ? character.Id : null;
        }
    }
}
