# TacticsDungeonCrawler — Domain Architecture

DDD ubiquitous language for the MVP. This document maps **bounded contexts → folders**. Presentation (combat board UI, Shop/Rest screens) lives outside these folders and is owned by sibling workstreams.

## Context map

| Context | Folder | Responsibility |
|---|---|---|
| **Catalog** | `Assets/Scripts/Domain/Catalog/` | ScriptableObject defs + pure `MvpCatalogData` for Heroes, Abilities, Orbs, Items, Enemies |
| **Run** | `Assets/Scripts/Domain/Run/` | `Run` aggregate, `Path` / `Room`, `LevelOffering`, stub `Home` |
| **Party** | `Assets/Scripts/Domain/Party/` | `Party`, `Hero`, `Unit`, `Ability`, `BasicAttack`, `Orb`, `Socket`, `Stash`, `Item`, `Gold` |
| **Encounter** | `Assets/Scripts/Domain/Encounter/` | Separate `Encounter` aggregate: `Board` / `Cell`, `Enemy` / `Boss`, `Turn`, AP, `Loot`, Downed / Wipe |
| **Commerce** | `Assets/Scripts/Domain/Commerce/` | Domain-only `Shop` and `Rest` (no UI) |
| **Shared** | `Assets/Scripts/Domain/Shared/` | `EntityId`, `ActionPoints`, `Gold`, `Rarity`, `GridPosition`, domain events |

Tests: `Assets/Tests/EditMode/` (Unity EditMode) and `tools/Domain.PureTests/` (dotnet, no Scene).

## Aggregates

- **Run** — owns Path progression, Party reference, auto-loot into Stash, fails on Wipe (`RunFailed`).
- **Encounter** — separate aggregate for combat. Run starts it and consumes its outcome; Encounter never mutates Path.
- **Party** — Heroes + Stash + Gold; lives for the whole Run.

## MVP locks (enforced in catalog / rules)

- Heroes: Vanguard, Channeler, Warden
- ≤ 9 unique hero Abilities (+ shared BasicAttack)
- Orbs: Widen, Chain, Bloodprice — **1 Socket per Ability** (not BasicAttack)
- Board default **8×8**; Turns by Initiative; AP spend on Abilities
- **Downed** at 0 HP: still occupies Cell, Turns skipped
- All Heroes Downed → **Wipe** → Run raises **RunFailed**
- Loot auto-applies to Stash; raises `GoldGained` / `ItemLooted`

## Out of MVP scope

Endless, Events, Elite, meta Home progression, Rare/Legendary, cover, reactions, combat/Shop UI.

## Domain events (representative)

`RunStarted`, `RoomEntered`, `EncounterStarted`, `TurnStarted`, `TurnEnded`, `AbilityResolved`, `OrbSocketed`, `OrbUnsocketed`, `UnitDowned`, `EncounterWon`, `Wipe`, `RunFailed`, `RunCompleted`, `GoldGained`, `ItemLooted`, `LootCollected`, `ShopOpened`, `RestTaken`, `LevelOfferingPresented`

Aggregates record events on a lightweight `DomainEventCollector` (drain/raise). No full CQRS bus.

## Catalog assets

ScriptableObject menus under **TacticsDungeon/Catalog/**. Runtime factories prefer `MvpCatalogData` so domain logic runs without Scene or asset loading.
