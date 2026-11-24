using System;
using TacticsDungeon.Domain.Catalog;

namespace TacticsDungeon.Domain.Party
{
    public sealed class Ability
    {
        public string CatalogId { get; }
        public string DisplayName { get; }
        public int ActionPointCost { get; }
        public int Power { get; }
        public int Range { get; }
        public AbilityTargetKind TargetKind { get; }
        public bool IsBasicAttack { get; }
        public Socket Socket { get; } = new Socket();

        public Ability(
            string catalogId,
            string displayName,
            int actionPointCost,
            int power,
            int range,
            AbilityTargetKind targetKind,
            bool isBasicAttack = false)
        {
            CatalogId = catalogId ?? throw new ArgumentNullException(nameof(catalogId));
            DisplayName = displayName ?? catalogId;
            ActionPointCost = actionPointCost;
            Power = power;
            Range = range;
            TargetKind = targetKind;
            IsBasicAttack = isBasicAttack;
        }

        public static Ability FromCatalog(MvpCatalogData.AbilityData data)
            => new Ability(
                data.Id,
                data.DisplayName,
                data.ActionPointCost,
                data.Power,
                data.Range,
                data.TargetKind,
                data.IsBasicAttack);

        public static Ability FromId(string catalogId)
            => FromCatalog(MvpCatalogData.GetAbility(catalogId));

        public static Ability CreateBasicAttack()
            => FromId(CatalogIds.Abilities.BasicAttack);

        /// <summary>
        /// Effective power after Orb modifiers (Bloodprice adds magnitude).
        /// Presentation/combat siblings may expand Widen/Chain targeting.
        /// </summary>
        public int ResolvePower()
        {
            var power = Power;
            if (Socket.IsOccupied && Socket.Occupant.EffectKind == OrbEffectKind.Bloodprice)
                power += Socket.Occupant.Magnitude;
            return power;
        }

        public int ResolveRange()
        {
            var range = Range;
            if (Socket.IsOccupied && Socket.Occupant.EffectKind == OrbEffectKind.Widen)
                range += Socket.Occupant.Magnitude;
            return range;
        }
    }

    /// <summary>Marker alias matching ubiquitous language for the default attack Ability.</summary>
    public static class BasicAttack
    {
        public static Ability Create() => Ability.CreateBasicAttack();
    }
}
