# Architecture — MVP DDD mapping

Maps event-storm aggregates to code. Scope is the playable MVP slice only.

## Bounded contexts → folders

| Context | Path | Responsibility |
| --- | --- | --- |
| **Catalog** | `Assets/Scripts/Domain/Catalog` (+ SO wrappers in `Assets/Scripts/Catalog`) | Read-only defs: Abilities, Orbs, Items, Enemies, Heroes (`MvpCatalog`) |
| **Party** | `Assets/Scripts/Domain/Party` | Party, Hero, AbilityInstance, Stash, ItemInstance |
| **Encounter** | `Assets/Scripts/Domain/Encounter` | Encounter aggregate, Board, Cell, combat units, AbilityResolver |
| **Run** | `Assets/Scripts/Domain/Run` | Run aggregate, Path, Room, room flow |
| **Commerce** | `Assets/Scripts/Domain/Commerce` | Shop, RestSite |
| **Shared** | `Assets/Scripts/Domain/Shared` | DomainEvent types + EventBus, CellCoord |
| **Presentation** | `Assets/Scripts/Presentation` | Greybox `GameSession` / OnGUI driver |

Assemblies: `TacticsDungeonCrawler.Domain` (no UnityEngine), `TacticsDungeonCrawler.Catalog`, `TacticsDungeonCrawler.Presentation`.

## Aggregates

| Aggregate | Type | Notes |
| --- | --- | --- |
| **Run** | `Run.Run` | Owns Path + active Room; references Party; starts Encounter / Rest / Shop |
| **Encounter** | `Encounter.Encounter` | Separate from Run (hotspot §9.8). Hot write model during combat |
| **Party** | `Party.Party` | 3 Heroes + shared Stash |
| **Shop** | `Commerce.Shop` | Transient while Shop room active |
| **RestSite** | `Commerce.RestSite` | Heal / revive / socket |

## Hotspot defaults (locked in code)

1. **Loot** — auto-applied into Stash via `Stash.ApplyLoot`; still emits `LootGranted`, `ItemLooted`, `GoldGained`.
2. **Downed Heroes** — remain on Board (`Board` does not remove them); `SkipsTurns` until Rest revive.
3. **Encounter ≠ Run** — Encounter is its own aggregate; Run reacts to Won/Lost.

## Play entry

Open any scene → Play. `GameBootstrap` spawns `GameSession` if missing.

- **Enter** Start Run / leave Rest or Shop / restart after Won|Failed  
- **1–2** choose Path rooms  
- Combat: **WASD** move, **F** basic attack, **1–3** ability, **Q** use, **Space** end turn  
- Rest: **B** socket Bloodprice on Vanguard Strike, **L** level offering  

## Tests

Pure C# smoke tests live in `tools/Domain.Tests` (no Unity Editor required).
