# Plan: TAC-58 Outfit Consumable use is an explicit Adventure Effect path

Ticket: [TAC-58](https://frenchtr.atlassian.net/browse/TAC-58)
Cloud Agent: https://cursor.com/agents/bc-549738a4-dede-5a39-90d8-87d24148f7bd
Parent coordinator: https://cursor.com/agents/bc-fd550b5e-446a-4bf8-92c3-c3039de74f64
Status at Plan time: Plan
Blocked by: none
Blocks: none

This Plan is the Implement contract. Automated tests are written in Implement, not here.

## Spec

### Problem Statement

Using a **Consumable** on the outfit beat still spends the **Item** and updates carried **Health**. That use currently runs by copying the **Combat Encounter** Effect construction: `Adventure.TryUseOutfitConsumable` builds an `EffectResolver` the same way Combat does, passes leftover `CurrentEncounter` after **Victory**, and applies `UseEffects` on a temporary **Character**. After **Victory**, `BeginOutfitBeat` clears `CurrentCombat` and leaves `CurrentEncounter` set. At a **Campsite**, `CurrentEncounter` is already null. Outfit use already passes a null **Grid**. The player-facing restore works, but the **Adventure** path is a silent Combat copy, and it still looks as if outfit use belongs to a live **Combat Encounter**.

The ticket asks for an explicit **Adventure** Effect path. Outfit **Consumable** use must stay an **Adventure** operation. It must not depend on a live **Combat Encounter** **Grid**. Current **Prepare**, **Campsite**, **Combat**, and outfit behaviour stay as they are.

### Solution

Keep the current player-facing outfit and **Campsite** **Consumable** rules. Move the Effect run onto an explicit **Adventure**-owned path.

On the outfit beat after a non-final **Skirmish** **Victory**, and at a **Campsite**, using a **Consumable** on the selected **Party** member still:

- spends one **Inventory** copy
- applies the **Item** `UseEffects`
- records carried **Health** after those Effects
- spends no **Action Points**
- rejects a missing **Character**, a non-**Consumable**, a missing **Inventory** copy, and a **Killed** **Character**
- refuses use in **Prepare** and **Town**
- leaves **Combat** **Consumable** use on the **Combat Encounter**

The **Adventure** path does not start a **Combat Encounter**, does not read **Grid** occupancy, and does not pass leftover `CurrentEncounter` as if a fight were still live. **Campsite** keeps sharing that **Adventure** path. Outfit readability stays the outfit **Health** bar after refresh, plus the existing "Used {name}." feedback.

### User Stories

1. As a player on the outfit beat, I want using a **Consumable** to spend the **Item**, so that a used **Health Potion** leaves the **Inventory**.
2. As a player on the outfit beat, I want that use to update carried **Health**, so that a wounded **Party** member can recover between **Skirmishes**.
3. As a player on the outfit beat, I want that restore to clamp to maximum **Health**, so that overflow is lost the way it is today.
4. As a player on the outfit beat, I want use at full **Health** to stay legal, so that a wasted drink remains a player choice.
5. As a player on the outfit beat, I want that use to spend no **Action Points**, so that outfit recovery stays free of **Combat** budget.
6. As a player on the outfit beat, I want the selected **Party** member to receive the use, so that I choose who drinks.
7. As a player on the outfit beat, I want the outfit **Health** bar to show the restored carried **Health**, so that the result is readable without a Combat board.
8. As a player at a **Campsite**, I want the same **Consumable** use as the outfit beat, so that **Campsite** setup can still recover **Health**.
9. As a player in **Prepare**, I want **Consumable** use refused, so that **Town** packing does not spend **Items**.
10. As a player in **Combat**, I want **Consumable** use to stay the **Combat Encounter** path, so that **Action Point** cost, board readout, and **Turn** rules stay unchanged.
11. As a player, I want a **Killed** **Character** to stay **Killed**, so that outfit **Consumable** use cannot revive them.
12. As a developer, I want outfit **Consumable** Effects to run through an explicit **Adventure** path, so that the owner of that beat is the **Adventure**.
13. As a developer, I want outfit use to succeed with no live **Combat Encounter** **Grid**, so that the outfit beat does not borrow Combat occupancy.
14. As a developer, I want EditMode tests at the **Adventure** owner, so that later Combat runner work cannot silently recapture outfit use.

### Implementation Decisions

Current build facts, read from live `main` at `4a6f6e16`:

- Presentation outfit and **Campsite** Default Action is `PartyLoadoutView.PerformConsumableDefault`. When `UsesAdventureConsumable` is true (`IsAwaitingOutfit` or `IsAtCampsite`), it calls `GameSession.TryUseOutfitConsumable`. **Prepare** and **Town** refuse with "Consumables are used during the Adventure."
- `GameSession.TryUseOutfitConsumable` forwards to `Adventure.TryUseOutfitConsumable`.
- `Adventure.TryUseOutfitConsumable` rejects use outside the outfit beat and **Campsite**, rejects a missing **Character**, a non-**Consumable**, a missing **Inventory** copy, and carried **Health** at or below 0. It then spawns a temporary **Character**, applies **Loadout**, applies carried **Health**, builds `EffectResolver(CurrentEncounter, catalog, random, GrantedConditionResolver, grid: null)`, applies `item.UseEffects` with `EffectTrigger.OnItemUse`, records carried **Health**, and spends the **Item** through `Party.TryUseItem`.
- After **Victory**, `BeginOutfitBeat` sets `CurrentCombat` to null and leaves `CurrentEncounter` as the finished **Skirmish**. Outfit spawn currently passes that leftover Encounter into `CharacterSpawn`. At a **Campsite**, `EnterOutset` has already cleared `CurrentEncounter`.
- `Party.TryUseItem` only spends one **Inventory** copy and clears missing **Action Bar** shortcuts. It does not restore **Health**.
- Combat use is `CombatSession.TryUseConsumable`. It requires the acting **Character**'s **Turn**, spends **Action Points**, applies `UseEffects` with the live Encounter **Grid**, spends the **Item**, drains floats, and logs the use. TAC-57 owns making Combat **Consumables** share the Encounter Effect runner. TAC-58 does not take that work.
- Catalog **Health Potion** restore is 6, **Greater Health Potion** 12, **Bandage** 4. Those Heal Effects use `StatKind.None`. **Guard Tonic**, **Barrier Draught**, and **Stamina Tonic** apply Condition or **Action Point** Effects on the temporary **Character**. Current outfit use records only carried **Health**. Those Condition and **Action Point** results are discarded with the temporary **Character**. Next **Combat** spawn still uses carried **Health** and carried **Mana**, not leftover outfit Conditions.
- Current outfit use applies carried **Health** and does not apply or record carried **Mana**. TAC-48 is still Implement and is not on this `main`. If TAC-48 lands before TAC-58 Implement, preserve whatever carried **Mana** apply and record TAC-48 added.
- `Party.Rest` currently restores full **Health** and full **Mana**. TAC-50 is still Implement. Preserve current **Rest** unless TAC-50 has landed.
- There is no EditMode test that drives outfit-beat **Health Potion** use through `GameSession` or `Adventure`. `CampsiteSetupTests.GivenCampsite_WhenPlayerUsesConsumableOnSelectedCharacter_ThenUseEffectsApplyAndItemIsSpent` covers **Campsite** view use. Combat tests cover Combat spend.

TAC-58 decisions:

- **Adventure** owns outfit and **Campsite** **Consumable** use. Keep `Adventure.TryUseOutfitConsumable` as the public **Adventure** operation. `GameSession` remains the Presentation entry. `Party` still owns **Inventory** spend and carried **Health**.
- Make the Effect run an explicit **Adventure** path. The path applies authored `UseEffects` to carried **Party** **Character** state for that beat. It does not construct the Combat Encounter runner as a silent copy of `CombatSession.TryUseConsumable`.
- The **Adventure** path does not require `CurrentCombat`, a live **Grid**, or leftover `CurrentEncounter`. Spawn the temporary Effect host with a null Encounter. Construct Effect application with a null **Grid** and a null Encounter.
- Keep the temporary **Character** host if that preserves current `UseEffects` application, **Loadout** maximum **Health**, and carried **Health** recording. Do not start persisting outfit Conditions or **Action Points** onto the **Party**. That would change current behaviour.
- After Effects, record carried **Health** from the host **Character**, then spend the **Inventory** copy. Clamp carried **Health** to the host maximum **Health** the way current `SetHealth` and Heal already do.
- Keep current rejection reasons and **Prepare** refusal text.
- Keep **Campsite** on this same **Adventure** path. The ticket says outfit; current play and design already share **Campsite** **Consumable** use with that beat. Preserve that share.
- Leave Combat **Consumable** use, Combat HUD, **Action Bar** Combat shortcuts, floating numbers, and combat log on `CombatSession`. Do not implement TAC-57 here.
- Leave **Prepare**, **Town**, **Rest**, **Embark**, carry-over capture, and **Loadout** mutation unchanged except where they already call the outfit **Consumable** path.
- A focused Application owner under Adventure is allowed if it keeps `Adventure` from growing. Tests still observe `GameSession` / `Adventure` / **Party** **Loadout** view behaviour, not that helper.
- Domain Effect verbs may still run through the existing Effect types. The ownership change is who starts the run and which Combat Encounter state is supplied. Outfit supplies none.
- Recheck live `main` at Implement. Preserve TAC-48 carried **Mana** outfit restore if that work has landed. Preserve TAC-50 **Rest** if that work has landed. Do not implement those tickets from TAC-58.

### Testing Decisions

- Test observable behaviour through public contracts. Do not couple tests to private resolver construction.
- Plan approval covers these seams. Implement does not ask again.
  1. **Adventure and GameSession.** Highest rules seam for outfit-beat use, **Campsite** use, **Item** spend, carried **Health** restore, clamp, full-**Health** legality, **Killed** rejection, missing **Inventory** rejection, no **Action Point** cost, use with no live **Combat Encounter**, and use with no **Grid**.
  2. **Party Loadout view.** Highest player seam for selected-**Party**-member Default Action on the outfit beat and at a **Campsite**, outfit **Health** readout after restore, and **Prepare** refusal.
  3. **Combat Encounter session.** Regression seam only: Combat **Consumable** use still spends the **Item** and still follows Combat **Turn** and **Action Point** rules.
- Prefer existing **Campsite** **Consumable** view tests, Combat **Health Potion** use tests, and **Mana** carry-over fixtures that already finish a **Skirmish** into the outfit beat.
- Re-assess these cases at Implement. Write and run automated tests only then.
- Ticket acceptance requires EditMode tests for outfit **Consumable** use on the **Adventure** path. Put those tests with Adventure / CarryOver / Campsite EditMode coverage, not only on the view.

### Out of Scope

- TAC-57 Combat **Consumables** and Encounter-end grants sharing the Encounter Effect runner.
- TAC-61 Condition ticks using the Encounter Effect runner.
- TAC-48 **Mana Potion**, unless it has already landed and TAC-58 must preserve its outfit **Mana** restore.
- TAC-50 half missing **Health** after **Campsite** **Rest**, unless it has already landed.
- TAC-56 **Party** owning every **Loadout** **Item** mutation.
- TAC-60 **Prepare** and **Campsite** **Item** drops going through `GameSession`.
- Shared **Inventory** / **Stash** implementation, a single Equipment occupancy store, catalog spawn / `IGameCatalog` honesty, dead PositionalActionSlots, and empty Adventure Stop types.
- Persisting outfit Condition or **Action Point** **Consumable** results onto the next **Skirmish**.
- Changing **Health Potion**, **Greater Health Potion**, **Bandage**, or other catalog **Consumable** amounts.
- New HUD, floating outfit numbers, or an outfit combat log.
- Reviving a **Killed** **Character** with a **Consumable**.

### Further Notes

Outfit is design language for the post-**Victory** setup beat after a non-final **Skirmish**. Glossary terms stay **Adventure**, **Campsite**, **Prepare**, **Consumable**, **Health**, **Inventory**, **Party**, **Character**, **Combat Encounter**, and **Grid**.

World of Warcraft remains the default interaction model except where these rules differ. This game uses **Consumables** on the outfit beat and at a **Campsite** with no **Action Point** cost, and in **Combat** for 1 **Action Point**.

## Tech decisions

### PR target branch

**`main`**

No integration branch. TAC-58 is unblocked. Pull requests into `main` run CI.

### Ticket core branch name

**`cursor/tac-58-outfit-consumable-adventure-path-f7bd`**

Created from current `main` at `4a6f6e16` (TAC-48 Plan commit; TAC-48 Implement is not on `main`).

### Test seams

Plan approval covers these seams. Implement does not ask again.

1. **Adventure and GameSession** for outfit and **Campsite** **Consumable** rules, carried **Health**, **Item** spend, and independence from a live **Combat Encounter** **Grid**.
2. **Party Loadout view** for selected-**Party**-member Default Action, outfit **Health** readout, **Campsite** use, and **Prepare** refusal.
3. **Combat Encounter session** as a regression seam for unchanged Combat **Consumable** use.

Use all three. The **Adventure** seam proves the owner and the no-**Grid** rule. The Loadout view seam proves the player path. The Combat seam proves TAC-58 did not move Combat use.

### Other tech decisions

- Keep `Adventure.TryUseOutfitConsumable` as the **Adventure** operation.
- Make the Effect run explicit and **Adventure**-owned. Do not copy `CombatSession.TryUseConsumable` construction, including leftover `CurrentEncounter` and a Combat **Grid**.
- Pass a null Encounter and a null **Grid** into outfit Effect application.
- Keep temporary **Character** hosting if needed to preserve current `UseEffects` and carried **Health** recording.
- Record only carried **Health** after current catalog outfit use, matching `main`. Preserve carried **Mana** recording if TAC-48 has landed.
- Keep **Campsite** on the same path.
- Leave Combat use on `CombatSession`.
- No ADR. ADR-0006 already says the **Adventure** owns outing state and the **Combat Encounter**. TAC-58 applies that ownership to outfit **Consumable** Effects. Choosing a helper type name is reversible implementation.
- No ticket split. TAC-57, TAC-48, TAC-50, TAC-56, and TAC-60 already exist.

## BDD Given-When-Then test cases

Keep the ticket cases. Added cases cover current outfit, **Campsite**, **Prepare**, **Combat**, clamp, **Killed**, and no-**Grid** behaviour.

1. Given the outfit beat and a selected **Party** member below maximum **Health**, when **Health Potion** is used, then the **Item** is spent and carried **Health** rises.
2. Given the outfit beat, when **Health Potion** is used, then outfit **Consumable** Effects run through the **Adventure** path.
3. Given the outfit beat and no live **Combat Encounter** **Grid**, when **Health Potion** is used, then the use still spends the **Item** and updates carried **Health**.
4. Given the outfit beat, when outfit **Consumable** use is covered by EditMode tests, then those tests drive the **Adventure** path.
5. Given the outfit beat and carried **Health** that would overflow maximum **Health**, when **Health Potion** is used, then carried **Health** clamps to maximum **Health**.
6. Given the outfit beat and a selected **Party** member already at maximum **Health**, when **Health Potion** is used, then the use is legal, carried **Health** stays at maximum **Health**, and the **Item** is spent.
7. Given the outfit beat, when **Health Potion** is used, then no **Action Point** is spent.
8. Given the outfit beat, when **Health Potion** is used on the selected **Party** member, then another **Party** member's carried **Health** stays unchanged.
9. Given the outfit beat and restored carried **Health**, when the outfit **Health** bar refreshes, then it shows that carried **Health**.
10. Given the outfit beat and restored carried **Health**, when the next **Skirmish** on the same **Adventure** starts, then that **Party** member starts **Combat** at the restored carried **Health**.
11. Given a **Campsite** and a selected **Party** member below maximum **Health**, when **Health Potion** is used, then carried **Health** rises, the **Item** is spent, and no **Action Point** is spent.
12. Given **Prepare** in **Town**, when the player tries to use **Health Potion**, then the use is refused and the **Item** stays.
13. Given a **Killed** **Character**, when outfit **Consumable** use is attempted, then the use is rejected and that **Character** stays **Killed**.
14. Given the outfit beat and no remaining copy of that **Consumable**, when use is attempted, then the use is rejected and carried **Health** stays unchanged.
15. Given a **Combat Encounter** and an acting **Character** with enough **Action Points**, when **Health Potion** is used, then Combat use still spends the **Item** and 1 **Action Point**.
16. Given the outfit beat after **Victory**, when **Health Potion** is used, then the use does not start a **Combat Encounter**.
17. Given **Greater Health Potion** or **Bandage** on the outfit beat, when that **Consumable** is used, then carried **Health** still restores by that **Item**'s current amount, clamped to maximum **Health**.

## Design links

- [Docs/design/combat/carry-over.md](Docs/design/combat/carry-over.md)
- [Docs/design/combat/mana.md](Docs/design/combat/mana.md)
- [Docs/design/combat/action-bar.md](Docs/design/combat/action-bar.md)
- [Docs/design/combat/README.md](Docs/design/combat/README.md)
- [Docs/design/items/inventory.md](Docs/design/items/inventory.md)
- [Docs/design/items/loadout.md](Docs/design/items/loadout.md)
- [Docs/design/items/prepare.md](Docs/design/items/prepare.md)
- [Docs/design/adventure/campsite.md](Docs/design/adventure/campsite.md)
- [Docs/design/prepare-party.md](Docs/design/prepare-party.md)
- [Docs/design/encounters/skirmish.md](Docs/design/encounters/skirmish.md)
- [GLOSSARY.md](GLOSSARY.md) — Character, Party, Item, Consumable, Inventory, Action Bar, Health, Action Points, Combat, Combat Encounter, Grid, Adventure, Skirmish, Campsite, Prepare, Loadout, Town. Outfit is design language for the post-Victory setup beat.
- [Docs/adr/0006-module-ownership.md](Docs/adr/0006-module-ownership.md) — **Adventure** owns outing state and the **Combat Encounter**; **Party** owns **Inventory** and carried **Health**
- [Docs/adr/0007-runtime-content-authoring.md](Docs/adr/0007-runtime-content-authoring.md)
- [Docs/adr/0010-mana-carries-like-health.md](Docs/adr/0010-mana-carries-like-health.md) — current **Mana** carries like **Health**; TAC-58 preserves current outfit **Health** recording and any TAC-48 **Mana** recording that has landed
- [Docs/adr/0005-armor-as-resource.md](Docs/adr/0005-armor-as-resource.md)

## Glossary and ADR proposals

Propose text only. Do not edit `GLOSSARY.md` or `Docs/adr/` in Plan. The serialized writer puts accepted updates on this ticket's core branch.

### Glossary

No glossary change. **Consumable**, **Adventure**, **Campsite**, **Prepare**, **Health**, **Inventory**, **Combat Encounter**, and **Grid** already cover this work. Outfit stays design language for the post-**Victory** setup beat.

### ADR

No new ADR. ADR-0006 already records that the **Adventure** owns outing state and the **Combat Encounter**. TAC-58 makes outfit **Consumable** Effect use follow that ownership. Do not re-litigate ADR-0006, ADR-0007, or ADR-0010.

## Ticket split and out-of-scope tickets

No split. TAC-58 stays in Plan with the scope above.

Already separate:

- TAC-57 Combat Consumables and Encounter end share the Encounter Effect runner — Plan; sibling Combat runner work
- TAC-61 Condition ticks use the Encounter Effect runner — To Do; blocked by TAC-57
- TAC-48 Restore Mana with a Consumable — Implement; not on this `main`
- TAC-50 Leave missing Health after Campsite Rest — Implement; not on this `main`
- TAC-56 Party owns every Loadout Item mutation — To Do
- TAC-60 Prepare and Campsite Item drops go through GameSession — To Do

Do not start those tickets from this Plan.

Also out of scope, with no new tickets:

- Shared **Inventory** / **Stash** implementation
- Single Equipment occupancy store
- Catalog spawn / `IGameCatalog` honesty
- Dead PositionalActionSlots
- Empty Adventure Stop types

## Impediment

None. Acceptance criteria, planned tests, design links, and domain terms are clear enough to Plan without grilling. Live `main` at Plan time is `4a6f6e16`. Outfit **Consumable** use already exists on `Adventure.TryUseOutfitConsumable` and currently copies Combat Effect construction.

## Implement notes

- Work test-first from the BDD cases above after Plan approval.
- Recheck live `main`, TAC-48, and TAC-50 before writing tests.
- Keep current **Prepare**, **Campsite**, **Combat**, and outfit player-facing behaviour.
- Put EditMode tests on the **Adventure** owner. Keep the existing **Campsite** view **Consumable** test passing.
- Do not write `GLOSSARY.md` or `Docs/adr/` unless Plan approval accepts a glossary or ADR proposal. This Plan proposes neither.
- Moving TAC-58 from Plan to Implement is Plan approval.
