# TAC-34 Plan: Equip from the Stash in one drag

- Ticket: [TAC-34](https://frenchtr.atlassian.net/browse/TAC-34)
- Parent: TAC-23 Improve Action Slot experience
- Status at Plan time: Plan
- Blockers: TAC-27 Keep each Item in one Container (Done), TAC-31 Swap Items between legal Action Slots (Done)
- Cloud Agent: https://cursor.com/agents/bc-4956db19-6944-5683-8458-a26ea31d4428
- Plan subagent: https://cursor.com/agents/bc-5cd47e70-d589-5cd0-b272-d8dc8bfd80ee

Plan approval covers the to-spec seam quiz and the to-tickets split quiz. This Plan does not split TAC-34.

## PR target

**Target branch: `cursor/tac-23-action-slots-8ca0`.**

Related TAC-23 work has not merged to `main`. The integration branch is at `7fd287961731be3d60a01f168cfe17576df0bae4`. Parent TAC-23 comments record that child work lands on that branch for combined review. TAC-27 PR #76 and TAC-31 PR #81 both targeted `cursor/tac-23-action-slots-8ca0`. TAC-34 must do the same.

Implement should:

1. Create the ticket core branch from `cursor/tac-23-action-slots-8ca0`.
2. Open the pull request against `cursor/tac-23-action-slots-8ca0`.
3. Leave combined TAC-23 review on that integration branch until a later human merge to `main`.

Pull requests into this integration branch do not run CI. Local lint, EditMode, and PlayMode still need to pass before Review.

Do not target `main`. Gameplay for Prepare, Stash, Loadout, and Action Slots lives on the integration branch.

## Spec

### Problem Statement

During Prepare, the player can already drag a Stash Item toward a Loadout Action Slot. The current path first takes that Item into the Inventory, then equips from the Inventory. A failed Loadout drop is repaired by returning the Item to the Stash. A successful equip can end with the Item in the Loadout, but the Item still entered the Inventory on the way.

The player wants one drag: Stash Item straight into a legal Loadout Action Slot, equipped, without taking it into the Inventory first.

### Solution

In Prepare, dragging a Stash Item onto a legal Loadout Action Slot equips that Item from the Stash into that Character's Loadout. The Item leaves the Stash and does not enter the Inventory.

Taking a Stash Item without equipping it still moves it into the Inventory.

A failed Prepare drop leaves the Item in the Stash. The Inventory does not gain that Item.

If the destination Loadout Action Slot is occupied and the drop is a legal swap or Equipment replace, the displaced Loadout Item goes to the Inventory, not the Stash.

### User Stories

1. As a player in Prepare, I want to drag a Stash Item onto an empty legal Loadout Action Slot, so that I can equip it without taking it into the Inventory first.
2. As a player in Prepare, I want that equipped Item to leave the Stash, so that Town no longer holds an Item the Party is taking.
3. As a player in Prepare, I want that equipped Item to stay out of the Inventory, so that equipped Items are not listed as unequipped Party Items.
4. As a player in Prepare, I want dropping a Stash Item onto the Inventory to take it without equipping it, so that I can carry it unequipped on the Adventure.
5. As a player in Prepare, I want a failed drop onto a Loadout Action Slot to leave the Item in the Stash, so that a miss does not silently take the Item.
6. As a player in Prepare, I want a legal drop onto an occupied Loadout Action Slot to put the displaced Loadout Item in the Inventory, so that the replaced Item stays with the Party.
7. As a player in Prepare, I want an illegal occupied-slot drop to leave both Items where they were, so that a bad swap does not move the Stash Item or the Loadout Item.
8. As a player in Prepare, I want an Ability Orb dragged from the Stash to keep its linked Support Orbs, so that Support links survive the Stash-to-Loadout move.

### Acceptance criteria

- Dragging a Stash Item onto a legal Loadout Action Slot equips it from the Stash.
- That equipped Item does not enter the Inventory.
- Taking a Stash Item without equipping it still moves it into the Inventory.
- A failed Prepare drop leaves the Item in the Stash.
- A displaced Loadout Item goes to the Inventory.

### Current state on the integration branch

Prepare drop handling already accepts a Stash payload, checks Loadout legality, and can finish with the Item equipped. The Loadout drop path still calls the take-from-Stash operation first, which places the Item in the Inventory, then applies the Loadout drop as if the Item came from the Inventory. TAC-25 returns the Item to the Stash when that Loadout drop fails.

Party equip and occupied-slot swap operations currently require the incoming Item to be in the Inventory. Town owns the Stash. Party owns the Inventory and Loadouts. GameSession already mediates Stash-to-Inventory takes.

TAC-34 replaces the take-then-equip path for a Loadout drop. Take without equipping stays on the current Stash-to-Inventory path.

### Out of scope

- Default Action and context menu behavior, including left-click Take on a Stash Item. That is TAC-35.
- Moving Loadout Items between Characters. That is TAC-36.
- Positional Inventory and Stash Action Slots, stacking, and gaps. That is TAC-38.
- Action Bar shortcut placement. That is TAC-37.
- Campsite setup. The Stash stays unreachable after Embark. That is TAC-39.
- Stack splitting, Rations, Shop, lock UI, and persistence.
- Changing Defeat, successful return, or Party holdings rules from TAC-27.
- Merging the TAC-23 integration branch to `main`.

## Tech decisions

### Seam

Use one existing Prepare seam: the Prepare Action Button drop path, with GameSession present so the Stash is reachable.

Tests drive a Stash Action Button payload onto a Loadout or Inventory drop target, then read Stash counts, Loadout occupancy, and Inventory counts. This is the same seam as the existing failed Prepare drop tests and Loadout pickup drop tests.

Do not add a second UI seam. Domain helpers may exist under GameSession, but the approved cases observe Prepare drop outcomes.

### Direct Stash-to-Loadout move

A successful Prepare drop of a Stash Item onto a Loadout Action Slot moves that Item from the Stash into that Character's Loadout. The Item is not added to the Inventory as a step of that equip.

GameSession mediates the move, matching ADR-0006: Town owns the Stash, Party owns Loadouts and the Inventory. Party equip and swap operations used by this path must accept an incoming Item that is not already in the Inventory. They must not require a take-into-Inventory first.

If the Loadout Action Slot cannot keep the Item, GameSession leaves the Stash, Inventory, and Loadout unchanged.

### Take without equipping

Dropping a Stash Item onto the Inventory, or otherwise taking it without equipping it, still uses the existing Stash-to-Inventory take. That Item enters the Inventory and leaves the Stash.

### Exact Action Slot, swap, and displace

The Item goes to the exact Loadout Action Slot it is dropped on, using the same legality, positional placement, and occupied-slot swap rules as Inventory-to-Loadout drops from TAC-29 and TAC-31.

An empty legal Action Slot receives the Stash Item.

An occupied legal Action Slot swaps when each Item can land legally. Equipment still replaces by Equipment Action Slot kind. The displaced Loadout Item enters the Inventory. The incoming Stash Item does not enter the Inventory.

An illegal occupied-slot drop cancels. The Stash Item stays in the Stash. The Loadout occupant stays equipped.

### Ability Orb Support links

An Ability Orb in the Stash keeps its Support Container. Equipping that Ability Orb from the Stash keeps linked Support Orbs with it, matching TAC-30. Those Support Orbs do not enter the Inventory.

### Failed drop

Keep the TAC-25 outcome: a failed Prepare Loadout drop leaves the Item in the Stash, and the Inventory does not contain that Item. After this ticket, that outcome comes from not moving the Item until the Loadout drop can succeed, rather than from taking first and returning later.

### Existing highlight and dim

Pickup highlight and dim already treat a Stash Item as a Loadout drop candidate. This ticket keeps that legality. It changes where a successful Loadout drop places the Item.

### Testing

Automated tests are written and run in Implement, from the approved BDD cases. Tests use glossary names, Given-When-Then names, and observable Container outcomes. Prefer EditMode tests at the Prepare drop seam. Do not assert private take-then-equip internals.

## BDD Given-When-Then test cases

Keep the ticket's planned tests. The extra cases cover acceptance criteria and design rules the planned tests imply.

1. Given a Stash Item and an empty legal Loadout Action Slot, when the player drops the Item onto that Action Slot, then the Item enters the Loadout and leaves the Stash.
2. Given that equip, when Prepare refreshes, then the Inventory does not contain that Item.
3. Given a Stash Item, when the player takes it without equipping it, then it enters the Inventory.
4. Given a Stash Item and a Loadout Action Slot that cannot keep it, when the player drops, then the Item stays in the Stash.
5. Given an occupied Loadout Action Slot, when the player equips a Stash Item there by swap, then the displaced Item enters the Inventory.
6. Given that occupied-slot equip, when Prepare refreshes, then the Stash Item is in that Loadout Action Slot and is not in the Inventory.
7. Given that failed Prepare drop, when Prepare refreshes, then the Inventory does not contain that Item.
8. Given an occupied Loadout Action Slot and a Stash Item that cannot complete the swap, when the player drops, then the Stash Item stays in the Stash and the Loadout Item stays equipped.
9. Given a Stash Ability Orb with linked Support Orbs and an empty legal Ability Orb Action Slot, when the player drops that Ability Orb onto that Action Slot, then the Ability Orb enters the Loadout with those Support Orbs still linked, and neither the Ability Orb nor those Support Orbs enter the Inventory.

Implement re-assesses these cases before writing tests. Drop case 9 only if the starting Stash cannot present an Ability Orb with linked Support Orbs and the test cannot arrange that Stash state through public Prepare or Town operations.

## Design links

- [Prepare](Docs/design/items/prepare.md): taking without equipping moves a Stash Item into the Inventory; equipping a Stash Item moves it into that Character's Loadout.
- [Stash](Docs/design/items/stash.md): during Prepare, taking without equipping puts the Item in the Inventory; equipping puts it in that Character's Loadout.
- [Containers and Action Slots](Docs/design/items/containers.md): exact Action Slot drops, occupied-slot swap, cancelled drops restore the original Action Slot, and a displaced Loadout Item goes to the Inventory during Prepare.
- [Loadout](Docs/design/items/loadout.md): during Prepare, equipping moves the Item from the Stash into that Character's Loadout; after Embark, Loadout changes use the Inventory only.
- [Inventory](Docs/design/items/inventory.md): Items enter the Inventory when taken from the Stash during Prepare without equipping; equipped Items are not in the Inventory.

Glossary: [GLOSSARY.md](GLOSSARY.md), especially Prepare, Stash, Inventory, Loadout, Item, Container, Action Slot, Action Button, Equipment, Ability Orb, Support Orb, and Passive Orb.

ADR: [0006 Modules own their runtime state](Docs/adr/0006-module-ownership.md). Town owns the Stash. Party owns Loadout and Inventory.

## Glossary proposals

No glossary updates.

Existing terms already cover this work. Prepare is the Town stage before Embark. The Stash holds unequipped Items kept in Town. The Inventory holds unequipped Items the Party carries. A Loadout holds one Character's equipped Items. An Item lives in exactly one Container. Equipping from the Stash is Prepare behavior already named in the design docs.

## ADR proposals

No new ADR.

The Stash-to-Loadout move follows ADR-0006. GameSession already mediates Town and Party for Stash takes. Skipping the Inventory on a Prepare equip is the design rule in Prepare, Stash, and Loadout, not a new architectural trade-off.

## Ticket split

No split. TAC-34 stays one Story with the scope above.

No new Backlog tickets. Out-of-scope work already has TAC-35, TAC-36, TAC-37, TAC-38, and TAC-39.

## Grill

Acceptance criteria, planned tests, design links, and glossary terms were already clear. No grill round and no interview.

Resolved from the ticket, design docs, parent comments, and the integration branch:

- PR target is `cursor/tac-23-action-slots-8ca0`.
- "Does not enter the Inventory" means the equipped Item moves Stash to Loadout. The current take-then-equip path is the behavior this ticket replaces.
- Displaced Loadout Items go to the Inventory, including Equipment replace and legal Orb swaps.
- Default Action and context menu stay on TAC-35.
