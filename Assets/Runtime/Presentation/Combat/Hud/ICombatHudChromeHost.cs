using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Items;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat.Hud
{
    /// <summary>
    /// Presentation adapters Combat HUD chrome needs besides EncounterSnapshot.
    /// </summary>
    public interface ICombatHudChromeHost
    {
        void NotifyUiClicked();

        void Submit(CombatCommand command);

        Texture2D PortraitFor(int uid);

        Sprite AbilitySprite(string templateId);

        IAbilityTemplate AbilityTemplate(string templateId);

        Sprite ItemSprite(IItemTemplate item);

        ICharacterTemplate ActionBarCharacter();
    }
}
