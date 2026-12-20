using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Encounters;

namespace Tactics.Runtime.Domain.Effects
{
    /// <summary>
    /// Combat services an effect strategy needs while resolving. EffectResolver owns these.
    /// </summary>
    public interface IEffectRuntime
    {
        EncounterDef Encounter { get; }
        GameCatalog Catalog { get; }
        CombatRandom Random { get; }
        PassiveResolver Passives { get; }
        GridBoard Board { get; }

        void ApplyDamage(EffectDefinition definition, EffectContext context);
        void ApplyHeal(EffectDefinition definition, EffectContext context);
        void ApplyStatus(EffectDefinition definition, EffectContext context);
        void ApplyTeleport(EffectDefinition definition, EffectContext context);
        void ApplyGainAP(EffectDefinition definition, EffectContext context);
    }
}
