using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Grid;
using Grid = Tactics.Runtime.Domain.Grid.Grid;

namespace Tactics.Runtime.Domain.Effects
{
    /// <summary>
    /// Combat services an effect strategy needs while resolving. EffectResolver owns these.
    /// </summary>
    public interface IEffectRuntime
    {
        Tactics.Runtime.Domain.Encounters.IEncounterTemplate Encounter { get; }
        GameCatalog Catalog { get; }
        CombatRandom Random { get; }
        GrantedConditionResolver GrantedConditions { get; }
        Tactics.Runtime.Domain.Grid.Grid Grid { get; }

        void ApplyDamage(IEffectTemplate definition, EffectContext context);
        void ApplyHeal(IEffectTemplate definition, EffectContext context);
        void ApplyRestoreMana(IEffectTemplate definition, EffectContext context);
        void ApplyCondition(IEffectTemplate definition, EffectContext context);
        void ApplyTeleport(IEffectTemplate definition, EffectContext context);
        void ApplyGainAP(IEffectTemplate definition, EffectContext context);
    }
}
