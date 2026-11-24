# Architecture — Run / Path / Rest / Shop

Maps the Run-flow MVP slice to folders and ports. Sibling branches own Encounter presentation and shared Catalog defs.

## Contexts → folders

| Context | Path | Notes |
| --- | --- | --- |
| Run | `Assets/Scripts/Domain/Run` | `RunAggregate`, `Path`, `Room`, events, `IEncounterLauncher`, `RunSession` |
| Party (thin) | `Assets/Scripts/Domain/Party` | `Party`, `Hero`, `Stash`, `Item`, `Orb`, equip/socket |
| Commerce | `Assets/Scripts/Domain/Commerce` | `Shop`, `RestSite`, loot grant + read-model |
| Presentation Run | `Assets/Scripts/Presentation/Run` | Home / Path / combat stub / victory IMGUI shell |
| Presentation Commerce | `Assets/Scripts/Presentation/Commerce` | Rest, Shop, Stash panels |

## Commands / events

| Command (API on `RunSession` / aggregate) | Events |
| --- | --- |
| `StartRun` | `RunStarted`, `RoomEntered` |
| `SelectRoom` | `RoomEntered` |
| Resolve room (combat/rest/shop/boss) | `RoomResolved` |
| Boss win | `RunWon` |
| Wipe | `RunFailed` |
| `ReturnHome` | `ReturnedHome` |
| Shop buy | `PurchaseCompleted` / `PurchaseRejected` |
| Rest heal/revive | `RestHealApplied` / `RestReviveApplied` / `HeroRevived` |
| Socket | `OrbSocketed` / `OrbUnsocketed` |
| Loot | `LootGranted`, `GoldGained`, `ItemLooted`, `OrbLooted` |

## Encounter port

```csharp
IEncounterLauncher.Launch(EncounterLaunchRequest)
IEncounterResultHandler.OnEncounterResolved(EncounterResult)
```

MVP ships `StubEncounterLauncher` + “Win encounter” / “Lose encounter” buttons.
Encounter team: implement `IEncounterLauncher`, call `ResultHandler.OnEncounterResolved` on win/lose.

## MVP spine

`Home → Combat1 → (Combat2a | Combat2b) → Rest → Shop → Boss → Victory → Home`

## Play Mode

Open any scene (e.g. `SampleScene`) and press Play. `RunFlowBootstrap` auto-spawns and draws the IMGUI shell. `RunFlowSmokeTest` logs PASS/FAIL once.
