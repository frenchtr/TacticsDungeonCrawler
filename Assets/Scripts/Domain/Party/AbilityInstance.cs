using System;
using TacticsDungeonCrawler.Domain.Catalog;

namespace TacticsDungeonCrawler.Domain.Party
{
    /// <summary>Ability on a Hero with at most one Socket (MVP).</summary>
    public sealed class AbilityInstance
    {
        public string AbilityId { get; }
        public OrbKind? SocketedOrb { get; private set; }

        public AbilityInstance(string abilityId)
        {
            AbilityId = abilityId ?? throw new ArgumentNullException(nameof(abilityId));
        }

        public bool HasSocket => SocketedOrb.HasValue;

        public void Socket(OrbKind orb)
        {
            if (SocketedOrb.HasValue)
                throw new InvalidOperationException($"Ability {AbilityId} already has a socketed Orb.");
            SocketedOrb = orb;
        }

        public OrbKind Unsocket()
        {
            if (!SocketedOrb.HasValue)
                throw new InvalidOperationException($"Ability {AbilityId} has no Orb to unsocket.");
            var orb = SocketedOrb.Value;
            SocketedOrb = null;
            return orb;
        }

        public int EffectiveApCost(AbilityDefinition def)
        {
            var cost = def.ApCost;
            if (SocketedOrb == OrbKind.Bloodprice)
                cost = Math.Max(1, cost - 1);
            return cost;
        }
    }
}
