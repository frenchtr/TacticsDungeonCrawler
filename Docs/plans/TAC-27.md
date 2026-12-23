# TAC-27 Plan: Keep each Item in one Container

Cloud Agent: https://cursor.com/agents/bc-9c049cb6-df14-5350-a372-517e098aa301

Ticket branch: `cursor/tac-27-ticket-agent-255a`  
Plan base: `main` at `9e7531b136ebaebec91e3eb73ac78a2f9a4b6455`  
PR target: **`main`**

This is a fresh factory Plan pass. Travis moved TAC-27 from Done back to Plan at 2026-12-22T20:08-0800. There is no product-rejection comment.

## Current main vs the ticket

Live git and GitHub, verified at Plan time:

- Previous TAC-27 PR #76 merged to `cursor/tac-23-action-slots-8ca0` at `1729e46f0e51034eed849d5cd55a51646a66ed16`. That merge commit is **not** an ancestor of current `main`, because PR #86 squash-merged the integration branch.
- Combined TAC-23 PR #86 squash-merged to `main` at `9e7531b136ebaebec91e3eb73ac78a2f9a4b6455`.
- Current `main` already contains the TAC-27 ownership change, `Assets/Tests/EditMode/Items/ContainerOwnershipTests.cs`, and later TAC-23 children through TAC-33.
- The old TAC-27 branch `cursor/tac-27-item-containers-b198` still exists.
- The old integration branch `cursor/tac-23-action-slots-8ca0` still exists at `7fd28796`. It is stale after the squash merge and is **not** the PR target.
- Remaining open TAC-23 children include TAC-34 through TAC-39. Those tickets can land on `main` after their own Plans. They do not need the old integration branch for TAC-27.

Plan inspection of current `main`:

- Equipping an Inventory Item removes it from the Inventory and places it in that Character's Loadout.
- Inventory membership, available counts, and the Prepare Inventory listing use unequipped Items only.
- `Party.HasItem` looks across the Inventory, Party Loadouts, and linked Support Orbs, including Support Orbs that stay linked to an unequipped Ability Orb.
- Defeat clears Inventory and Party Loadouts. The Stash remains.
- A successful return sends remaining Inventory Items and Party Loadout Items to the Stash, including Ability Orb instances and their Support Containers.
- `Container` is currently a named lockable group used by Presentation. Item membership lives on Inventory, Stash, Character Loadout parts, and Ability Orb Support Containers.

Plan verification run on current `main`:

- EditMode filter `ContainerOwnershipTests|GlossaryAlignmentTests.GivenAnEquippedItem|SupportOrbLinkOwnershipTests`
- Result: **11 passed, 0 failed**
- The four original TAC-27 cases all passed on current `main`.

## Implement instruction

**Verify existing behavior, then fill remaining gaps. Do not rewrite.**

Implement must:

1. Re-assess the BDD cases below against current `main`.
2. Re-run the existing TAC-27 tests.
3. Keep the current ownership model: an Item lives in the Inventory or in one Loadout part, never both.
4. Preserve later TAC-29 positional Loadout slots and TAC-30 Support Orb persistence.
5. Add or tighten tests for the remaining gaps.
6. Change production code only if a remaining gap actually fails.

Do **not** rewrite `Container` so that it becomes the Item store. That would be a larger architectural change than this ticket needs, and TAC-38 still owns positional Inventory and Stash Action Slots.

Do **not** re-implement TAC-27 from scratch on the old integration branch.

If verification finds an Item listed in two Containers, fix that gap. Do not expand into TAC-34 Stash-to-Loadout drag, TAC-38 positional Inventory/Stash slots, or TAC-35 Default Action.

## Sequencing

TAC-27 is blocked by TAC-24. TAC-24 is in Plan, not Done. TAC-24's earlier Action Button work is already on `main` through PR #86, but the factory still treats TAC-24 as not Done. Implement for TAC-27 waits until TAC-24 is Done.

TAC-27 still blocks TAC-34 and TAC-38. TAC-29 and TAC-30 are Done.

## Spec

### Problem Statement

As a player outfitting the Party, equipped Items must leave the Inventory while the Party still has them. Defeat must lose Adventure Items. A successful return must send remaining Adventure Items back to the Stash.

### Solution

Each Item lives in exactly one Container. The Stash, the Inventory, each part of a Loadout, and each Ability Orb's Support Container are separate Containers. Equipping moves the Item out of the Inventory into that Character's Loadout. A Party holdings check looks across the Inventory and Party Loadouts. Defeat loses Inventory and Party Loadouts. A successful return sends both back to the Stash.

### User Stories

1. As a player outfitting the Party, I want equipping an Item to move it out of the Inventory into that Character's Loadout, so that the Inventory lists only unequipped Items.
2. As a player, I want a Party holdings check such as "the Party has a sword" to find an equipped Item, so that equipped gear still counts as held.
3. As a player, I want Defeat to lose every Item in the Inventory and in Party Loadouts, so that Adventure risk is real and the Stash remains.
4. As a player, I want a successful return to send remaining Inventory Items and Party Loadout Items to the Stash, so that the next Prepare starts from Town holdings.

### Acceptance criteria

- Equipping an Item moves it out of the Inventory into that Character's Loadout.
- The Inventory no longer lists an equipped Item.
- A Party holdings check still finds an equipped Item.
- Defeat loses every Item in the Inventory and in Party Loadouts.
- A successful return sends remaining Inventory Items and Party Loadout Items to the Stash.

### Implementation Decisions

- Party owns Inventory and Loadouts. Town owns the Stash. This matches ADR-0006.
- Inventory membership is unequipped Items only. Equipped Items are not described as being in the Inventory.
- `HasItem` is the Party holdings check across Inventory and Party Loadouts, including linked Support Orbs.
- Equipping Equipment, Ability Orbs, and Passive Orbs, and linking a Support Orb, moves that Item out of the Inventory.
- Unequipping Equipment or a Passive Orb returns it to the Inventory. Unequipping an Ability Orb returns the Ability Orb to the Inventory and keeps linked Support Orbs in that Ability Orb's Support Container.
- The Action Bar does not hold Items. A shortcut leaves the Item in its Container.
- Defeat clears Inventory and Party Loadouts, including Ability Orbs, Passive Orbs, and linked Support Orbs. The Stash remains.
- A successful return collects remaining Inventory Items and Party Loadout Items, including Ability Orb instances with their Support Containers, then places them in the Stash.
- Prepare still takes a Stash Item into the Inventory before a later Loadout move, except where TAC-34 later equips from the Stash in one drag. TAC-27 does not change that Prepare path.
- Keep distributed Container membership. Do not make `Container` the Item store in this ticket.
- Highest test seam: Party and GameSession domain/application APIs. Presentation listing is covered by Inventory pools that already exclude equipped Items. Prefer existing EditMode seams over new PlayMode seams.

### Testing Decisions

- Test observable Container membership, holdings, Defeat, and return.
- Prefer EditMode tests on Party and GameSession.
- Reuse `ContainerOwnershipTests`, `GlossaryAlignmentTests`, and `SupportOrbLinkOwnershipTests`.
- Tighten the successful-return case so leftover Stash copies cannot hide a missed return.
- Cover Loadout parts named by the ticket: Equipment, Ability Orbs, Passive Orbs, and Support Containers.

### Out of Scope

- TAC-24 shared Action Button controls
- TAC-34 equip from the Stash in one drag
- TAC-35 Default Action and context menu
- TAC-36 moving Loadout Items between Characters
- TAC-38 positional Inventory and Stash Action Slots
- TAC-39 Campsite setup
- Search, filter, and sort
- Stack splitting
- Rations and Shop
- Reserve Character Loadouts
- Making `Container` the Item store
- Rewriting later TAC-29 or TAC-30 behavior

## Tech decisions

1. PR target is `main`. Related TAC-23 work is already on `main`. Do not target `cursor/tac-23-action-slots-8ca0`.
2. Implement verifies current `main`, fills remaining gaps, and rewrites only if verification fails.
3. Inventory, Stash, each Loadout part, and each Ability Orb Support Container stay separate Containers.
4. Holdings use `HasItem`. Inventory listing uses unequipped membership.
5. Successful return must preserve Ability Orb Support Containers, matching TAC-30.
6. No ticket split.

## BDD Given-When-Then test cases

Keep the original four cases. Add the remaining cases so Loadout parts and exact return counts are covered.

1. Given an Item in the Inventory, when the player equips it, then it leaves the Inventory and enters that Character's Loadout.
2. Given an equipped sword, when the Party holdings check looks for a sword, then the Party has that sword.
3. Given Items in the Inventory and Party Loadouts, when the Adventure ends in Defeat, then those Items are lost and the Stash remains.
4. Given remaining Inventory Items and Party Loadout Items, when the Adventure succeeds, then those Items return to the Stash.
5. Given an equipped Item, when the Inventory is listed, then that Item is not listed.
6. Given an Ability Orb, Passive Orb, or Support Orb in the Inventory, when the player equips or links it, then it leaves the Inventory and enters that Loadout part or Support Container.
7. Given an equipped Ability Orb, Passive Orb, or linked Support Orb, when the Party holdings check looks for that Item, then the Party has it and the Inventory does not list it.
8. Given two copies of the same Equipment in the Inventory, when the player equips one, then one copy remains in the Inventory and the Party still has that Equipment.
9. Given an equipped Item, when the player unequips it, then it returns to the Inventory.
10. Given an equipped Ability Orb with linked Support Orbs, when the Ability Orb is unequipped, then the Ability Orb returns to the Inventory and the Support Orbs stay in that Ability Orb's Support Container.
11. Given a Consumable in the Inventory, when it is placed on the Action Bar, then the Item stays in the Inventory.
12. Given Equipment, Ability Orbs, Passive Orbs, linked Support Orbs, and Inventory Items, when the Adventure ends in Defeat, then those Items are lost and leftover Stash Items remain.
13. Given remaining Inventory Items and Party Loadout Items, including an Ability Orb with linked Support Orbs, when the Adventure succeeds, then those Items return to the Stash, the Support Orbs stay linked, and Stash counts increase by the returned copies.

Implement re-assesses these cases. Existing passing tests can stand. Missing or weak cases must be written and run in Implement.

## Design links

- `Docs/design/items/containers.md`
- `Docs/design/items/inventory.md`
- `Docs/design/items/loadout.md`
- `Docs/design/town/return.md`
- `Docs/design/items/prepare.md`
- `Docs/design/items/stash.md`
- `Docs/design/items/support-orbs.md`
- `GLOSSARY.md`
- `Docs/adr/0006-module-ownership.md`

## Glossary proposals

No change is required for Container, Inventory, Stash, Loadout, Action Bar, or Defeat. Those terms already say an Item lives in exactly one Container, equipped Items are not in the Inventory, and Defeat loses Inventory and Party Loadouts.

Optional addition, if Plan approval wants the ticket language in the glossary:

**Holdings check**:
A Party-wide question such as "the Party has a sword" that looks across the Inventory and Party Loadouts. An equipped Item is not described as being in the Inventory.
_Avoid_: Inventory check, bag check

Recommended default: add **Holdings check**. The design docs already use that phrase.

## ADR proposals

Propose ADR-0010. This is hard to reverse, surprising without the earlier Inventory model, and the result of a real trade-off.

```md
# An Item lives in exactly one Container

The Party used to treat Inventory membership as including equipped Items, then hide those Items from available pools. We now keep each Item in exactly one Container: the Stash, the Inventory, one Loadout part, or an Ability Orb's Support Container. Equipping moves the Item out of the Inventory. A holdings check looks across the Inventory and Party Loadouts. Defeat loses Inventory and Party Loadouts. A successful return sends both back to the Stash. We chose exclusive membership so equipped Items leave the Inventory listing while the Party still has them.

## Considered Options

- Keep equipped Items in the Inventory and hide them from available pools
- Store every Item on a single shared bag and treat Loadout as a view
```

The serialized writer puts accepted glossary and ADR updates on this ticket's core branch. This Plan does not write `GLOSSARY.md` or `Docs/adr/`.

## Ticket split

No split. TAC-27 is one ownership story. Prepare Stash-to-Loadout, positional Inventory/Stash slots, and later Action Slot tickets stay on their existing issues.

## Open questions and recommended defaults

No live grill was required. If Plan approval wants a different call:

1. Should Implement rewrite `Container` so it stores Items? Recommended default: no. Verify exclusive membership on the current owners.
2. Should TAC-27 include Prepare equip from the Stash? Recommended default: no. TAC-34 owns that.
3. Should the PR target the old TAC-23 integration branch? Recommended default: no. Target `main`.

## PR target

**`main`**
