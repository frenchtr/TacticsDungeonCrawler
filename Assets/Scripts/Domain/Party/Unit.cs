using System;
using TacticsDungeon.Domain.Shared;

namespace TacticsDungeon.Domain.Party
{
    /// <summary>
    /// Combatant base shared by Hero and Enemy. Downed at 0 HP: still occupies Cell, skips Turns.
    /// </summary>
    public abstract class Unit
    {
        public EntityId Id { get; }
        public string CatalogId { get; }
        public string DisplayName { get; }
        public int MaxHitPoints { get; }
        public int HitPoints { get; private set; }
        public int MaxActionPoints { get; }
        public int Initiative { get; }
        public bool IsDowned => HitPoints <= 0;
        public bool IsAlive => !IsDowned;

        protected Unit(
            EntityId id,
            string catalogId,
            string displayName,
            int maxHitPoints,
            int maxActionPoints,
            int initiative)
        {
            if (maxHitPoints <= 0) throw new ArgumentOutOfRangeException(nameof(maxHitPoints));
            if (maxActionPoints < 0) throw new ArgumentOutOfRangeException(nameof(maxActionPoints));

            Id = id;
            CatalogId = catalogId ?? throw new ArgumentNullException(nameof(catalogId));
            DisplayName = displayName ?? catalogId;
            MaxHitPoints = maxHitPoints;
            HitPoints = maxHitPoints;
            MaxActionPoints = maxActionPoints;
            Initiative = initiative;
        }

        public int ApplyDamage(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (IsDowned) return 0;

            var dealt = Math.Min(amount, HitPoints);
            HitPoints -= dealt;
            return dealt;
        }

        public int Heal(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (IsDowned) return 0;

            var before = HitPoints;
            HitPoints = Math.Min(MaxHitPoints, HitPoints + amount);
            return HitPoints - before;
        }

        /// <summary>Rest / revive path: restores HP even from Downed.</summary>
        public int Restore(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            var before = HitPoints;
            HitPoints = Math.Min(MaxHitPoints, Math.Max(0, HitPoints) + amount);
            return HitPoints - before;
        }
    }
}
