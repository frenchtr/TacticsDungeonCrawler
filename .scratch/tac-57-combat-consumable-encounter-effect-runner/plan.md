# Plan: TAC-57 Combat Consumables and Encounter end share the Encounter Effect runner

Ticket: [TAC-57](https://frenchtr.atlassian.net/browse/TAC-57)
Cloud Agent: https://cursor.com/agents/bc-23ba6c33-9a22-5129-b907-8a06e47a5b6f
Status at Plan time: Plan
Blocked by: none
Blocks: TAC-61

This Plan is the Implement contract. Automated tests are written in Implement, not here.

## Spec

### Problem Statement

**Abilities** in a **Combat Encounter** already apply **Effects** through one runner bound to that **Encounter**'s **Grid** and granted-**Condition** state. Using a **Consumable** in **Combat**, and resolving **Encounter**-end granted **Conditions**, currently build a private runner for that one call. Combat **Consumable** use already passes the live **Grid**, but it constructs a new granted-**Condition** resolver. **Encounter**-end grants construct a runner with no **Grid** and a new granted-**Condition** resolver. Those private paths can miss occupancy and shared granted-**Condition** state that **Abilities** already see. The **Combat Encounter** must still spend the **Consumable**, show the result, and end in **Victory** or **Defeat**.

### Solution

The **Combat Encounter** owns one **Effect** runner for the live fight. That runner is bound to the **Encounter** **Grid** and the same granted-**Condition** resolver **Abilities** already use. Combat **Consumable** use submits the **Consumable**'s **Effects** to that runner. **Encounter**-end granted **Conditions** resolve through that same runner. Player-facing Prepare, Campsite, Combat, and outfit **Consumable** behaviour stays the same: Combat use still spends **Action Points** and one **Inventory** copy, still restores or applies the current catalog **Consumable** result, and a **Combat Encounter** still ends in **Victory** or **Defeat** after **Encounter**-end grants.

### User Stories

1. As a player in **Combat**, I want a **Consumable** to apply its **Effects** through the same **Combat Encounter** runner as **Abilities**, so that **Item** use and **Ability** use share one fight state.
2. As a player using a **Consumable** in **Combat**, I want that use to see **Grid** occupancy, so that an **Effect** that needs the **Grid** can read who occupies a **Cell**.
3. As a player using a **Consumable** in **Combat**, I want that use to see shared granted-**Condition** state, so that granted **Conditions** that already affect **Ability** **Effects** are available to **Item** **Effects**.
4. As a player drinking **Health Potion** in **Combat**, I want **Health** to restore and 1 **Action Point** to be spent, so that current Combat **Consumable** use stays readable.
5. As a player using **Greater Health Potion**, **Bandage**, **Guard Tonic**, **Barrier Draught**, or **Stamina Tonic** in **Combat**, I want those **Items** to keep their current restore, **Condition**, or **Action Point** result, so that this ticket does not retune **Consumables**.
6. As a player using a **Consumable** in **Combat**, I want one copy to leave the **Inventory**, so that stacks still spend.
7. As a player whose **Character** lacks **Action Points**, I want Combat **Consumable** use rejected and the **Item** kept, so that a failed use stays recoverable.
8. As a player using a **Consumable** from the **Action Bar** in **Combat**, I want that shortcut to keep using the **Consumable**, so that Combat **Action Bar** use stays the same.
9. As a player whose **Party** member has Renewal or Second Wind, I want **Encounter**-end granted **Conditions** to resolve through the **Combat Encounter** runner, so that those grants share the fight's **Effect** path.
10. As a player winning a **Skirmish** with Renewal, I want the living **Party** member to regain **Health** after the fight, so that the granted **Condition** still pays out.
11. As a player finishing a **Combat Encounter**, I want the fight still to end in **Victory** or **Defeat** after those grants, so that **Encounter** outcome stays readable.
12. As a player on the outfit beat, I want outfit **Consumable** use unchanged, so that carried **Health** still updates without a live **Combat Encounter** **Grid**.
13. As a player at a **Campsite**, I want **Consumable** use unchanged, so that **Campsite** setup still follows the outfit path.
14. As a player in **Prepare**, I want **Consumable** use still refused, so that **Prepare** still packs **Consumables** without spending them.
15. As a developer, I want the **Combat Encounter** to own the shared runner, so that Combat **Consumable** use and **Encounter**-end grants have one owner to edit.
16. As a developer, I want EditMode tests at that **Combat Encounter** owner, so that the shared path stays covered without reading private construction.

### Implementation Decisions

Current main facts, re-read at `4a6f6e16`:

- **Abilities** apply through `ActionSystem`'s `EffectResolver`, constructed with the **Encounter**, catalog, **Combat** random, one `GrantedConditionResolver`, and the live **Grid**.
- Combat **Consumable** use is `CombatSession.TryUseConsumable`. It checks the acting **Character**'s **Turn**, **Inventory**, and **Action Points**, spends **Action Points**, constructs a new `EffectResolver` with a new `GrantedConditionResolver` and the live **Grid**, applies `item.UseEffects` with `EffectTrigger.OnItemUse` on the acting **Character**, spends one **Inventory** copy through `Party.TryUseItem`, drains floats, logs the use, and continues the **Turn**.
- **Encounter** end is `CombatSession.CheckEnd`. When one **Side** has no living **Characters**, it constructs a new `GrantedConditionResolver` and a new `EffectResolver` with no **Grid**, runs `OnEncounterEnd` for each **Party** member, drains floats, then writes **Victory** or **Defeat**.
- `GrantedConditionResolver.OnEncounterEnd` heals a living **Character** whose `RenewalHeal` is above 0. Renewal restores 6. Second Wind restores 4. Starting Sera is outfitted with Renewal. The existing Slice4 test expects Renewal **Health** restore when the **Encounter** ends.
- Outfit and **Campsite** **Consumable** use is `Adventure.TryUseOutfitConsumable`. It builds a temporary **Character**, applies carried **Health**, applies `UseEffects` with a null **Grid**, records carried **Health**, and spends the **Item**. TAC-58 owns making that an explicit **Adventure** path. TAC-57 leaves it unchanged.
- **Prepare** and **Town** still refuse **Consumable** use.
- Catalog Combat **Consumables** are self-targeted: **Health Potion** Heal 6, **Greater Health Potion** Heal 12, **Bandage** Heal 4, **Guard Tonic** applies Guard, **Barrier Draught** applies Shield, **Stamina Tonic** GainAP 2. Every catalog **Consumable** authors 1 **Action Point** in **Combat**.
- `Character` still builds a private `EffectResolver` for turn-start heal and **Condition** ticks. TAC-61 owns moving those ticks onto the **Encounter** runner. TAC-57 leaves that private path unchanged.
- TAC-48 Restore **Mana** with a **Consumable** is in Implement and is not on this `main`. If TAC-48 lands before Implement, Combat **Mana Potion** use must keep its approved restore, float, and log behaviour while submitting **Effects** through the shared runner.

TAC-57 decisions:

- The **Combat Encounter** owns one **Effect** runner and one granted-**Condition** resolver for the live fight, bound to that **Encounter**'s **Grid**. `CombatSession` is the Application **Combat Encounter**. `ActionSystem` remains the **Ability** mechanism and uses that same runner.
- Prefer constructing the runner once when the **Combat Encounter** is built, then giving `ActionSystem` that runner. Exposing the runner `ActionSystem` already builds is acceptable only when Abilities, Combat **Consumable** use, and **Encounter**-end grants all use that one instance.
- Combat **Consumable** use stays on `CombatSession.TryUseConsumable`. Keep current checks, **Action Point** spend, self-target, `OnItemUse`, **Inventory** spend, float drain, use log, and **Turn** continuation. Submit `UseEffects` to the **Combat Encounter** runner. Do not construct a private runner for that call.
- Combat **Consumable** use stays self-targeted. Do not add **Consumable** destination targeting or new Combat HUD targeting.
- The Combat **Consumable** **Effect** context binds the live **Grid**. A test **Consumable** whose **UseEffects** include Teleport may supply a destination on that context so occupancy can be observed. That test seam does not add player-facing teleport **Consumables**.
- **Encounter**-end granted **Conditions** stay on `CombatSession.CheckEnd` and `GrantedConditionResolver.OnEncounterEnd`. Submit those grants through the **Combat Encounter** runner, with the live **Grid** and shared granted-**Condition** resolver. Keep applying grants to living **Party** members before writing **Victory** or **Defeat**. Keep draining floats after those grants.
- Renewal and Second Wind keep current restore amounts and living-**Character** rules. A **Killed** **Character** still receives no **Encounter**-end heal.
- Preserve current Combat **Consumable** results for every catalog **Consumable**. Do not retune amounts, **Action Point** costs, targeting, or **Inventory** spend.
- Preserve current Prepare, Campsite, Combat, and outfit behaviour. Do not change `Adventure.TryUseOutfitConsumable`, **Campsite** **Consumable** use, or **Prepare** refusal.
- Do not move turn-start heal or **Condition** tick **Effects** onto the shared runner. TAC-61 owns that.
- Do not pull Worth-exploring work: shared **Inventory**/**Stash** implementation, single **Equipment** occupancy store, catalog spawn/`IGameCatalog` honesty, dead PositionalActionSlots, empty **Adventure** **Stop** types.
- Keep glossary terms. Do not re-litigate ADR-0006, ADR-0007, or ADR-0010. ADR-0006 already places the **Combat Encounter** and **Grid** occupancy with their current owners.
- Domain rules stay independent of Unity presentation. Tests observe **Combat Encounter** outcomes: **Health**, **Conditions**, **Action Points**, **Inventory** count, **Grid** occupancy, and **Victory** or **Defeat**.

### Testing Decisions

- Test observable behaviour through public contracts. Do not couple tests to private runner fields.
- Plan approval covers these seams. Implement does not ask again.
  1. **Combat Encounter session.** Highest rules seam for Combat **Consumable** use, **Action Point** spend, **Inventory** spend, **Grid** occupancy after a **Consumable** **Effect** that needs the **Grid**, **Encounter**-end granted-**Condition** restore, and **Victory** or **Defeat** after those grants.
  2. **Adventure outfit and Campsite Consumable use.** Highest seam proving Prepare, Campsite, and outfit **Consumable** behaviour stay unchanged.
- Prefer existing Combat **Health Potion** tests, Combat **Loadout** lock **Consumable** spend, Slice4 Renewal **Encounter**-end restore, and **Victory**/**Defeat** end tests as prior art.
- A test **Consumable** may be added to a test catalog so Combat use can apply a Teleport **Effect** and assert **Grid** occupancy. Do not add that **Item** to the play catalog, starting **Stash**, or **Reward** tables.
- Re-assess these cases at Implement. Write and run automated tests only then.

### Out of Scope

- TAC-58 Outfit **Consumable** use is an explicit **Adventure** **Effect** path.
- TAC-61 **Condition** ticks use the **Encounter** **Effect** runner, including turn-start heal and tick damage.
- TAC-48 **Mana Potion** content, except preserving Combat **Mana** restore if that ticket has already landed.
- New catalog **Consumables**, retuned restore amounts, **Consumable** targeting, or Combat HUD changes.
- Outfit, **Campsite**, **Prepare**, and **Town** **Consumable** rule changes.
- Shared **Inventory**/**Stash** implementation, single **Equipment** occupancy store, catalog spawn/`IGameCatalog` honesty, dead PositionalActionSlots, empty **Adventure** **Stop** types.

### Further Notes

World of Warcraft remains the default interaction model except where these rules differ. Combat **Consumable** use stays a self-targeted **Action Point** spend from the **Inventory** or **Action Bar**.

## Tech decisions

### PR target branch

**`main`**

No integration branch. TAC-57 is unblocked. Pull requests into `main` run CI.

### Ticket core branch name

**`cursor/tac-57-combat-consumable-encounter-effect-runner-5b6f`**

Created from current `main` at `4a6f6e16`.

### Test seams

Plan approval covers these seams. Implement does not ask again.

1. **Combat Encounter session** for Combat **Consumable** use, shared-runner **Grid** occupancy, **Encounter**-end grants, and **Victory** or **Defeat**.
2. **Adventure outfit and Campsite Consumable use** for unchanged Prepare, Campsite, and outfit behaviour.

Use both. The **Combat Encounter** seam proves the shared runner. The **Adventure** seam proves this ticket does not move outfit **Consumable** use onto the **Combat Encounter** runner.

### Other tech decisions

- One **Effect** runner per live **Combat Encounter**, bound to that **Encounter** **Grid** and granted-**Condition** resolver.
- Combat **Consumable** use and **Encounter**-end grants submit to that runner.
- Keep Combat **Consumable** checks, spend, targeting, floats, and log as they are on live `main` at Implement.
- Keep outfit **Consumable** use on `Adventure`.
- Leave `Character` tick and turn-start private runners for TAC-61.
- No ADR. Sharing the **Combat Encounter** runner follows ADR-0006 ownership. Holding the runner on `CombatSession` versus exposing `ActionSystem`'s runner is reversible implementation, as long as one instance serves Abilities, Combat **Consumables**, and **Encounter**-end grants.
- No ticket split. TAC-58 and TAC-61 already exist.

## BDD Given-When-Then test cases

Keep the ticket cases. Added cases cover current catalog **Consumables**, rejected use, **Action Bar** use, Renewal restore amounts, **Victory** and **Defeat**, **Grid** occupancy, and unchanged Prepare, Campsite, and outfit use.

1. Given a **Combat Encounter**, when a **Consumable** is used in **Combat**, then its **Effects** apply through the same **Encounter** **Effect** runner as **Abilities**.
2. Given a **Combat Encounter**, when that **Consumable** use applies an **Effect** that reads **Grid** occupancy, then the use can see who occupies the **Cell**.
3. Given a **Combat Encounter**, when that **Consumable** use applies its **Effects**, then the use can see shared granted-**Condition** state.
4. Given living **Party** members with **Encounter**-end granted **Conditions**, when the **Combat Encounter** ends, then those grants resolve through that same runner.
5. Given those **Encounter**-end grants, when they finish, then the **Combat Encounter** still ends in **Victory** or **Defeat**.
6. Given an acting **Character** in **Combat** below maximum **Health** with enough **Action Points**, when **Health Potion** is used, then **Health** restores, 1 **Action Point** is spent, and one copy leaves the **Inventory**.
7. Given an acting **Character** in **Combat**, when **Greater Health Potion**, **Bandage**, **Guard Tonic**, **Barrier Draught**, or **Stamina Tonic** is used, then that **Item** keeps its current restore, **Condition**, or **Action Point** result.
8. Given an acting **Character** in **Combat** with 0 **Action Points**, when **Health Potion** is used, then the use is rejected and the **Item** stays in the **Inventory**.
9. Given a **Health Potion** shortcut on the acting **Character**'s **Action Bar**, when that shortcut is used in **Combat**, then **Health** restores and the **Consumable** is spent.
10. Given a **Party** member with Renewal below maximum **Health**, when the **Combat Encounter** ends in **Victory**, then that member regains **Health** and the result is **Victory**.
11. Given every **Party** member **Killed**, when the **Combat Encounter** ends, then the result is **Defeat**.
12. Given the Adventure outfit beat, when a **Consumable** is used on the selected **Party** member, then carried **Health** still updates and the **Item** is spent.
13. Given a **Campsite**, when a **Consumable** is used on the selected **Party** member, then carried **Health** still updates with no **Action Point** cost.
14. Given **Prepare** in **Town**, when the player tries to use a **Consumable**, then the use is refused and the **Item** stays.

## Design links

- [Docs/design/combat/README.md](Docs/design/combat/README.md)
- [Docs/design/combat/action-bar.md](Docs/design/combat/action-bar.md)
- [Docs/design/combat/carry-over.md](Docs/design/combat/carry-over.md)
- [Docs/design/items/inventory.md](Docs/design/items/inventory.md)
- [Docs/design/items/loadout.md](Docs/design/items/loadout.md)
- [Docs/design/items/prepare.md](Docs/design/items/prepare.md)
- [Docs/design/adventure/campsite.md](Docs/design/adventure/campsite.md)
- [Docs/design/encounters/skirmish.md](Docs/design/encounters/skirmish.md)
- [Docs/design/grid/square-combat.md](Docs/design/grid/square-combat.md)
- [GLOSSARY.md](GLOSSARY.md) — Character, Party, Item, Consumable, Inventory, Action Bar, Condition, Combat, Combat Encounter, Grid, Cell, Victory, Defeat, Adventure, Campsite, Prepare, Loadout, Health, Action Points. Outfit is design language for the post-Victory setup beat. Granted Condition is the current Loadout Condition grant.
- [Docs/adr/0006-module-ownership.md](Docs/adr/0006-module-ownership.md) — the **Adventure** owns the **Combat Encounter**; the **Grid** owns occupancy
- [Docs/adr/0007-runtime-content-authoring.md](Docs/adr/0007-runtime-content-authoring.md)
- [Docs/adr/0008-square-grid-combat.md](Docs/adr/0008-square-grid-combat.md)
- [Docs/adr/0010-mana-carries-like-health.md](Docs/adr/0010-mana-carries-like-health.md)

## Glossary and ADR proposals

Propose text only. Do not edit `GLOSSARY.md` or `Docs/adr/` in Plan. The serialized writer puts accepted updates on this ticket's core branch.

### Glossary

No glossary change. **Consumable**, **Combat Encounter**, **Grid**, **Condition**, **Victory**, and **Defeat** already cover this work. **Encounter Effect runner** is implementation language for the **Combat Encounter**'s shared **Effect** path, not a player-facing glossary term.

### ADR

No new ADR. ADR-0006 already records that the **Adventure** owns the **Combat Encounter** and the **Grid** owns occupancy. TAC-57 puts Combat **Consumable** use and **Encounter**-end grants on that **Encounter**'s existing **Effect** runner.

## Ticket split and out-of-scope tickets

No split. TAC-57 stays in Plan with the scope above.

Already separate:

- TAC-58 Outfit Consumable use is an explicit Adventure Effect path — in Plan; do not fold outfit work into TAC-57
- TAC-61 Condition ticks use the Encounter Effect runner — blocked by TAC-57; stays in To Do until TAC-57 is Done

Do not start those tickets from this Plan.

Also out of scope, with no new tickets:

- Shared Inventory/Stash implementation
- Single Equipment occupancy store
- Catalog spawn/IGameCatalog honesty
- Dead PositionalActionSlots
- Empty Adventure Stop types

## Impediment

None. Acceptance criteria, planned tests, design links, and domain terms are clear enough to Plan without grilling. Current `main` at `4a6f6e16` already has Combat **Consumable** use and **Encounter**-end Renewal; those paths construct private runners instead of using the **Ability** runner.

## Implement notes

- Work test-first from the BDD cases above after Plan approval.
- Recheck live `main` before writing tests. If TAC-48 has landed, keep Combat **Mana Potion** restore, float, and log while routing that Combat use through the shared runner.
- Keep existing **Health Potion** Combat tests, Slice4 Renewal **Encounter**-end restore, Combat **Loadout** lock **Consumable** spend, and **Victory**/**Defeat** tests passing.
- Do not change outfit, **Campsite**, or **Prepare** **Consumable** paths.
- Do not write `GLOSSARY.md` or `Docs/adr/` unless Plan approval accepts a glossary or ADR proposal. This Plan proposes neither.
- Moving TAC-57 from Plan to Implement is Plan approval.
