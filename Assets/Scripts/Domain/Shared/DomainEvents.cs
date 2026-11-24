using TacticsDungeonCrawler.Domain.Catalog;
using TacticsDungeonCrawler.Domain.Run;

namespace TacticsDungeonCrawler.Domain.Shared
{
    // --- Home / Run ---
    public sealed class RunStarted : DomainEvent { }
    public sealed class PartyAssembled : DomainEvent { }
    public sealed class PathRevealed : DomainEvent { }
    public sealed class RoomChoicesOffered : DomainEvent
    {
        public string[] RoomIds { get; }
        public RoomChoicesOffered(string[] roomIds) => RoomIds = roomIds;
    }
    public sealed class RoomSelected : DomainEvent
    {
        public string RoomId { get; }
        public RoomSelected(string roomId) => RoomId = roomId;
    }
    public sealed class RoomEntered : DomainEvent
    {
        public string RoomId { get; }
        public RoomKind Kind { get; }
        public RoomEntered(string roomId, RoomKind kind)
        {
            RoomId = roomId;
            Kind = kind;
        }
    }
    public sealed class RoomResolved : DomainEvent
    {
        public string RoomId { get; }
        public RoomResolved(string roomId) => RoomId = roomId;
    }
    public sealed class RunWon : DomainEvent { }
    public sealed class RunFailed : DomainEvent { }
    public sealed class ReturnedHome : DomainEvent { }
    public sealed class BossDefeated : DomainEvent { }

    // --- Encounter ---
    public sealed class EncounterStarted : DomainEvent
    {
        public string EncounterId { get; }
        public EncounterStarted(string encounterId) => EncounterId = encounterId;
    }
    public sealed class InitiativeOrdered : DomainEvent
    {
        public string[] UnitIdsInOrder { get; }
        public InitiativeOrdered(string[] unitIdsInOrder) => UnitIdsInOrder = unitIdsInOrder;
    }
    public sealed class TurnStarted : DomainEvent
    {
        public string UnitId { get; }
        public int ApGranted { get; }
        public TurnStarted(string unitId, int apGranted)
        {
            UnitId = unitId;
            ApGranted = apGranted;
        }
    }
    public sealed class TurnEnded : DomainEvent
    {
        public string UnitId { get; }
        public TurnEnded(string unitId) => UnitId = unitId;
    }
    public sealed class HeroMoved : DomainEvent
    {
        public string HeroId { get; }
        public CellCoord From { get; }
        public CellCoord To { get; }
        public HeroMoved(string heroId, CellCoord from, CellCoord to)
        {
            HeroId = heroId;
            From = from;
            To = to;
        }
    }
    public sealed class EnemyMoved : DomainEvent
    {
        public string EnemyId { get; }
        public CellCoord From { get; }
        public CellCoord To { get; }
        public EnemyMoved(string enemyId, CellCoord from, CellCoord to)
        {
            EnemyId = enemyId;
            From = from;
            To = to;
        }
    }
    public sealed class ActionPointsSpent : DomainEvent
    {
        public string UnitId { get; }
        public int Amount { get; }
        public int Remaining { get; }
        public ActionPointsSpent(string unitId, int amount, int remaining)
        {
            UnitId = unitId;
            Amount = amount;
            Remaining = remaining;
        }
    }
    public sealed class BasicAttackResolved : DomainEvent
    {
        public string AttackerId { get; }
        public string TargetId { get; }
        public int Damage { get; }
        public BasicAttackResolved(string attackerId, string targetId, int damage)
        {
            AttackerId = attackerId;
            TargetId = targetId;
            Damage = damage;
        }
    }
    public sealed class AbilityResolved : DomainEvent
    {
        public string CasterId { get; }
        public string AbilityId { get; }
        public string[] TargetIds { get; }
        public OrbKind? SocketedOrb { get; }
        public AbilityResolved(string casterId, string abilityId, string[] targetIds, OrbKind? socketedOrb)
        {
            CasterId = casterId;
            AbilityId = abilityId;
            TargetIds = targetIds;
            SocketedOrb = socketedOrb;
        }
    }
    public sealed class DamageApplied : DomainEvent
    {
        public string TargetId { get; }
        public int Amount { get; }
        public int HpAfter { get; }
        public DamageApplied(string targetId, int amount, int hpAfter)
        {
            TargetId = targetId;
            Amount = amount;
            HpAfter = hpAfter;
        }
    }
    public sealed class HealingApplied : DomainEvent
    {
        public string TargetId { get; }
        public int Amount { get; }
        public int HpAfter { get; }
        public HealingApplied(string targetId, int amount, int hpAfter)
        {
            TargetId = targetId;
            Amount = amount;
            HpAfter = hpAfter;
        }
    }
    public sealed class StatusApplied : DomainEvent
    {
        public string TargetId { get; }
        public string StatusId { get; }
        public int DurationTurns { get; }
        public StatusApplied(string targetId, string statusId, int durationTurns)
        {
            TargetId = targetId;
            StatusId = statusId;
            DurationTurns = durationTurns;
        }
    }
    public sealed class StatusExpired : DomainEvent
    {
        public string TargetId { get; }
        public string StatusId { get; }
        public StatusExpired(string targetId, string statusId)
        {
            TargetId = targetId;
            StatusId = statusId;
        }
    }
    public sealed class HeroDowned : DomainEvent
    {
        public string HeroId { get; }
        public HeroDowned(string heroId) => HeroId = heroId;
    }
    public sealed class EnemyDefeated : DomainEvent
    {
        public string EnemyId { get; }
        public EnemyDefeated(string enemyId) => EnemyId = enemyId;
    }
    public sealed class EncounterWon : DomainEvent
    {
        public string EncounterId { get; }
        public EncounterWon(string encounterId) => EncounterId = encounterId;
    }
    public sealed class EncounterLost : DomainEvent
    {
        public string EncounterId { get; }
        public EncounterLost(string encounterId) => EncounterId = encounterId;
    }

    // --- Loot / inventory ---
    public sealed class GoldGained : DomainEvent
    {
        public int Amount { get; }
        public int Total { get; }
        public GoldGained(int amount, int total)
        {
            Amount = amount;
            Total = total;
        }
    }
    public sealed class ItemDropped : DomainEvent
    {
        public string ItemDefId { get; }
        public ItemDropped(string itemDefId) => ItemDefId = itemDefId;
    }
    public sealed class ItemLooted : DomainEvent
    {
        public string ItemInstanceId { get; }
        public string ItemDefId { get; }
        public ItemLooted(string itemInstanceId, string itemDefId)
        {
            ItemInstanceId = itemInstanceId;
            ItemDefId = itemDefId;
        }
    }
    public sealed class ItemEquipped : DomainEvent
    {
        public string HeroId { get; }
        public string ItemInstanceId { get; }
        public ItemSlot Slot { get; }
        public ItemEquipped(string heroId, string itemInstanceId, ItemSlot slot)
        {
            HeroId = heroId;
            ItemInstanceId = itemInstanceId;
            Slot = slot;
        }
    }
    public sealed class ItemUnequipped : DomainEvent
    {
        public string HeroId { get; }
        public string ItemInstanceId { get; }
        public ItemUnequipped(string heroId, string itemInstanceId)
        {
            HeroId = heroId;
            ItemInstanceId = itemInstanceId;
        }
    }
    public sealed class ConsumableUsed : DomainEvent
    {
        public string ConsumableId { get; }
        public string TargetId { get; }
        public ConsumableUsed(string consumableId, string targetId)
        {
            ConsumableId = consumableId;
            TargetId = targetId;
        }
    }
    public sealed class LootGranted : DomainEvent
    {
        public int Gold { get; }
        public string[] ItemDefIds { get; }
        public OrbKind[] Orbs { get; }
        public LootGranted(int gold, string[] itemDefIds, OrbKind[] orbs)
        {
            Gold = gold;
            ItemDefIds = itemDefIds;
            Orbs = orbs;
        }
    }

    // --- Orbs ---
    public sealed class OrbAcquired : DomainEvent
    {
        public OrbKind Kind { get; }
        public OrbAcquired(OrbKind kind) => Kind = kind;
    }
    public sealed class OrbSocketed : DomainEvent
    {
        public string HeroId { get; }
        public string AbilityId { get; }
        public OrbKind Orb { get; }
        public OrbSocketed(string heroId, string abilityId, OrbKind orb)
        {
            HeroId = heroId;
            AbilityId = abilityId;
            Orb = orb;
        }
    }
    public sealed class OrbUnsocketed : DomainEvent
    {
        public string HeroId { get; }
        public string AbilityId { get; }
        public OrbKind Orb { get; }
        public OrbUnsocketed(string heroId, string abilityId, OrbKind orb)
        {
            HeroId = heroId;
            AbilityId = abilityId;
            Orb = orb;
        }
    }
    public sealed class AbilityModified : DomainEvent
    {
        public string HeroId { get; }
        public string AbilityId { get; }
        public OrbKind? Orb { get; }
        public AbilityModified(string heroId, string abilityId, OrbKind? orb)
        {
            HeroId = heroId;
            AbilityId = abilityId;
            Orb = orb;
        }
    }

    // --- Rest / Shop ---
    public sealed class RestOpened : DomainEvent { }
    public sealed class PartyHealed : DomainEvent { }
    public sealed class HeroRevived : DomainEvent
    {
        public string HeroId { get; }
        public HeroRevived(string heroId) => HeroId = heroId;
    }
    public sealed class RestCompleted : DomainEvent { }
    public sealed class ShopOpened : DomainEvent { }
    public sealed class ItemPurchased : DomainEvent
    {
        public string StockId { get; }
        public int Price { get; }
        public ItemPurchased(string stockId, int price)
        {
            StockId = stockId;
            Price = price;
        }
    }
    public sealed class PurchaseRejected : DomainEvent
    {
        public string StockId { get; }
        public string Reason { get; }
        public PurchaseRejected(string stockId, string reason)
        {
            StockId = stockId;
            Reason = reason;
        }
    }
    public sealed class ShopClosed : DomainEvent { }

    // --- Progression (thin) ---
    public sealed class LevelOfferingPresented : DomainEvent
    {
        public string[] ChoiceIds { get; }
        public LevelOfferingPresented(string[] choiceIds) => ChoiceIds = choiceIds;
    }
    public sealed class LevelChoiceAccepted : DomainEvent
    {
        public string ChoiceId { get; }
        public string HeroId { get; }
        public LevelChoiceAccepted(string choiceId, string heroId)
        {
            ChoiceId = choiceId;
            HeroId = heroId;
        }
    }
}
