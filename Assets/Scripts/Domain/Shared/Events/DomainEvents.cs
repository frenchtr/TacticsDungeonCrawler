using TacticsDungeon.Domain.Shared;

namespace TacticsDungeon.Domain.Shared.Events
{
    public sealed class RunStarted : DomainEventBase
    {
        public EntityId RunId { get; }
        public RunStarted(EntityId runId) => RunId = runId;
    }

    public sealed class RoomEntered : DomainEventBase
    {
        public EntityId RunId { get; }
        public EntityId RoomId { get; }
        public string RoomKind { get; }

        public RoomEntered(EntityId runId, EntityId roomId, string roomKind)
        {
            RunId = runId;
            RoomId = roomId;
            RoomKind = roomKind;
        }
    }

    public sealed class EncounterStarted : DomainEventBase
    {
        public EntityId EncounterId { get; }
        public EntityId RoomId { get; }

        public EncounterStarted(EntityId encounterId, EntityId roomId)
        {
            EncounterId = encounterId;
            RoomId = roomId;
        }
    }

    public sealed class TurnStarted : DomainEventBase
    {
        public EntityId EncounterId { get; }
        public EntityId UnitId { get; }
        public int ActionPoints { get; }

        public TurnStarted(EntityId encounterId, EntityId unitId, int actionPoints)
        {
            EncounterId = encounterId;
            UnitId = unitId;
            ActionPoints = actionPoints;
        }
    }

    public sealed class TurnEnded : DomainEventBase
    {
        public EntityId EncounterId { get; }
        public EntityId UnitId { get; }

        public TurnEnded(EntityId encounterId, EntityId unitId)
        {
            EncounterId = encounterId;
            UnitId = unitId;
        }
    }

    public sealed class AbilityResolved : DomainEventBase
    {
        public EntityId EncounterId { get; }
        public EntityId ActorId { get; }
        public string AbilityId { get; }
        public EntityId TargetId { get; }
        public int DamageDealt { get; }
        public int ActionPointsSpent { get; }

        public AbilityResolved(
            EntityId encounterId,
            EntityId actorId,
            string abilityId,
            EntityId targetId,
            int damageDealt,
            int actionPointsSpent)
        {
            EncounterId = encounterId;
            ActorId = actorId;
            AbilityId = abilityId;
            TargetId = targetId;
            DamageDealt = damageDealt;
            ActionPointsSpent = actionPointsSpent;
        }
    }

    public sealed class OrbSocketed : DomainEventBase
    {
        public EntityId HeroId { get; }
        public string AbilityId { get; }
        public string OrbId { get; }

        public OrbSocketed(EntityId heroId, string abilityId, string orbId)
        {
            HeroId = heroId;
            AbilityId = abilityId;
            OrbId = orbId;
        }
    }

    public sealed class OrbUnsocketed : DomainEventBase
    {
        public EntityId HeroId { get; }
        public string AbilityId { get; }
        public string OrbId { get; }

        public OrbUnsocketed(EntityId heroId, string abilityId, string orbId)
        {
            HeroId = heroId;
            AbilityId = abilityId;
            OrbId = orbId;
        }
    }

    public sealed class UnitDowned : DomainEventBase
    {
        public EntityId EncounterId { get; }
        public EntityId UnitId { get; }

        public UnitDowned(EntityId encounterId, EntityId unitId)
        {
            EncounterId = encounterId;
            UnitId = unitId;
        }
    }

    public sealed class EncounterWon : DomainEventBase
    {
        public EntityId EncounterId { get; }
        public EntityId RunId { get; }

        public EncounterWon(EntityId encounterId, EntityId runId)
        {
            EncounterId = encounterId;
            RunId = runId;
        }
    }

    public sealed class Wipe : DomainEventBase
    {
        public EntityId EncounterId { get; }
        public EntityId RunId { get; }

        public Wipe(EntityId encounterId, EntityId runId)
        {
            EncounterId = encounterId;
            RunId = runId;
        }
    }

    public sealed class RunFailed : DomainEventBase
    {
        public EntityId RunId { get; }
        public string Reason { get; }

        public RunFailed(EntityId runId, string reason)
        {
            RunId = runId;
            Reason = reason;
        }
    }

    public sealed class RunCompleted : DomainEventBase
    {
        public EntityId RunId { get; }
        public RunCompleted(EntityId runId) => RunId = runId;
    }

    public sealed class GoldGained : DomainEventBase
    {
        public EntityId RunId { get; }
        public int Amount { get; }
        public int NewTotal { get; }

        public GoldGained(EntityId runId, int amount, int newTotal)
        {
            RunId = runId;
            Amount = amount;
            NewTotal = newTotal;
        }
    }

    public sealed class ItemLooted : DomainEventBase
    {
        public EntityId RunId { get; }
        public string ItemId { get; }
        public string ItemName { get; }

        public ItemLooted(EntityId runId, string itemId, string itemName)
        {
            RunId = runId;
            ItemId = itemId;
            ItemName = itemName;
        }
    }

    public sealed class LootCollected : DomainEventBase
    {
        public EntityId RunId { get; }
        public EntityId RoomId { get; }

        public LootCollected(EntityId runId, EntityId roomId)
        {
            RunId = runId;
            RoomId = roomId;
        }
    }

    public sealed class ShopOpened : DomainEventBase
    {
        public EntityId RunId { get; }
        public EntityId RoomId { get; }

        public ShopOpened(EntityId runId, EntityId roomId)
        {
            RunId = runId;
            RoomId = roomId;
        }
    }

    public sealed class RestTaken : DomainEventBase
    {
        public EntityId RunId { get; }
        public EntityId RoomId { get; }
        public int TotalHealed { get; }

        public RestTaken(EntityId runId, EntityId roomId, int totalHealed)
        {
            RunId = runId;
            RoomId = roomId;
            TotalHealed = totalHealed;
        }
    }

    public sealed class LevelOfferingPresented : DomainEventBase
    {
        public EntityId RunId { get; }
        public EntityId HeroId { get; }
        public int ChoiceCount { get; }

        public LevelOfferingPresented(EntityId runId, EntityId heroId, int choiceCount)
        {
            RunId = runId;
            HeroId = heroId;
            ChoiceCount = choiceCount;
        }
    }
}
