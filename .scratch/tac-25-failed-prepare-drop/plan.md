# TAC-25 Plan: Failed Prepare drop leaves Item in Inventory

Cloud Agent: https://cursor.com/agents/bc-d5ea6a7b-a83f-56fb-a6c6-2013e519c4f2

Plan approval: TAC-25 moved from Plan to Implement at 2026-12-22T20:20-0800, before this Plan was posted. That move is Plan approval. Implement uses this Plan.

## Live re-check

Checked Wednesday 23 Dec 2026, 04:20 UTC.

- Jira TAC-25 moved from Plan to Implement at 2026-12-22T20:20-0800. It is not Flagged. Assignee remains Travis French. There is still no written rejection comment after the return from Done at 2026-12-22T20:08-0800.
- `origin/main` is `9e7531b136ebaebec91e3eb73ac78a2f9a4b6455` (`Improve Action Slot experience (#86)`).
- Ticket branch `cursor/tac-25-ticket-agent-e2fc` started from that `main` commit.
- PR #72 merged to `cursor/tac-23-action-slots-8ca0` at `86b8079492db55934fa9aa5ed8dac0ac2c905c55`.
- PR #86 squash-merged that integration branch into `main` at `9e7531b136ebaebec91e3eb73ac78a2f9a4b6455`. Combined TAC-23 review is no longer pending.
- TAC-34 is Done in Jira, but no TAC-34 pull request landed. Current `main` still uses take-then-equip. TAC-25 does not absorb one-drag Stash-to-Loadout equip. TAC-35 through TAC-39 remain open.

## Current-main finding

**The original bug is not present on current `main`.** The previous TAC-25 fix already satisfies this ticket.

Evidence:

1. Before TAC-23 landed on `main`, Prepare `CanDrop` accepted any Stash Item onto a Loadout Action Slot of a matching kind. `ApplyStashDrop` then took the Item into the Inventory. If the later Loadout drop could not keep it, the Item stayed in the Inventory.
2. Current `main` rejects that illegal Stash drop before the take. `PartyLoadoutView.CanDrop` sends a Stash payload through `CanDropTakenStashItem`, which uses the same Loadout rules as a taken Inventory Item. A War Hammer from the Stash cannot drop onto an Armor Action Slot.
3. Current `main` still keeps the TAC-25 return path. After a Stash take, `ApplyStashDrop` calls `ReturnFailedLoadoutDropToStash`. If the Loadout drop leaves the taken Item in the Inventory, that Item goes back to the Stash.
4. `Assets/Tests/EditMode/Items/PrepareFailedDropTests.cs` is on `main`. Plan verification on this checkout:
   - `PrepareFailedDropTests`: 2 passed, 0 failed.
   - `LoadoutPickupCanDropTests`: 10 passed, 0 failed, including `GivenStashWarHammer_WhenPickedUp_ThenArmorActionSlotRejectsTheDrop`.
5. PR #86 CI on the integration head `7fd287961731be3d60a01f168cfe17576df0bae4` was green for Lint, EditMode, PlayMode, and Build.

The ticket acceptance is already true on `main`: a failed Prepare drop onto a Loadout Action Slot leaves the Item in the Stash, and the Inventory does not gain that Item.

## Implement after Plan approval

Do not invent extra work.

1. Re-verify the existing `PrepareFailedDropTests` on current `main`.
2. Keep the current Stash `CanDrop` legality check and the `ReturnFailedLoadoutDropToStash` path.
3. Change gameplay code only if that verification fails. If it fails, apply the smallest restore of the return-to-Stash outcome.
4. Do not replace take-then-equip with one-drag Stash-to-Loadout equip. That is TAC-34.
5. If verification still passes, do not add new mechanics, HUD work, or extra tests beyond the approved cases.

## Spec

### Problem Statement

During Prepare, a player can drop a Stash Item onto a Loadout Action Slot that cannot keep that Item. The failed drop must leave the Item in the Stash. The Inventory must not gain that Item.

### Solution

A failed Prepare drop onto a Loadout Action Slot fails. The Item stays in the Stash. The Inventory does not receive that Item from the failed drop.

Current `main` already does this: illegal Stash-to-Loadout drops are rejected before the take, and a taken Item that the Loadout cannot keep returns to the Stash.

### User Stories

1. As a player in Prepare, I want a failed drop of a Stash Item onto a Loadout Action Slot to leave that Item in the Stash, so that a rejected equip does not take the Item for the Adventure.
2. As a player in Prepare, I want the Inventory to stay unchanged after that failed drop, so that I can still see which Items I actually took.
3. As a player in Prepare, I want a cancelled or illegal drop to restore the original Action Slot, so that I can try a legal destination next.
4. As a developer, I want the failed-drop outcome covered by EditMode tests, so that a later Prepare change cannot put the Item back into the Inventory.

### Implementation Decisions

- Keep the current Prepare drop seam on the party loadout view. Do not add a new drop pipeline.
- Keep Stash `CanDrop` aligned with Loadout legality, so an illegal Loadout destination is rejected before the Item leaves the Stash.
- Keep take-then-equip for a legal Stash-to-Loadout drop. One-drag Stash equip is TAC-34.
- Keep the return-to-Stash safety path for a taken Item that the Loadout drop does not keep.
- A successful take without equipping still moves the Item from the Stash into the Inventory.
- Town owns the Stash. Party owns the Inventory and Loadout. ADR-0006 stays in force.
- Do not change Default Action, context menu, Campsite setup, or Action Bar rearrangement.

### Testing Decisions

- Test observable Prepare outcomes: where the Item lives after the drop, and after Prepare refreshes.
- Use the existing EditMode party-loadout drop seam. That is the highest existing seam for this bug.
- Keep the two ticket cases already present in `PrepareFailedDropTests`.
- Implement re-assesses those cases. Keep them if they still describe the approved behavior.
- Do not add Play Mode coverage for this bug unless EditMode verification cannot observe the Stash and Inventory outcome.

### Out of Scope

- TAC-34 Equip from the Stash in one drag.
- TAC-35 Use Default Action and context menu.
- TAC-36 Move Loadout Items between Characters.
- TAC-37 Rearrange Action Bar shortcuts.
- TAC-38 Arrange Inventory and Stash Action Slots.
- TAC-39 Change setup at a Campsite.
- Replacing take-then-equip.
- New glossary or ADR files.

## Tech decisions

- PR target: **`main`**. The old TAC-23 integration branch already merged through #86. Remaining TAC-23 children are separate open tickets and do not need a new combined integration branch for this bug.
- Ticket branch: `cursor/tac-25-ticket-agent-e2fc`.
- No ticket split.
- No Flag. The repro is known, the previous fix is on `main`, and the planned tests pass.

## BDD Given-When-Then test cases

1. Given a Stash Item and a Loadout Action Slot that cannot keep it, when the player drops the Item onto that Action Slot, then the Item stays in the Stash.
2. Given that failed drop, when Prepare refreshes, then the Inventory does not contain that Item.

These are the ticket cases. They already exist as:

- `GivenStashItemAndLoadoutActionSlotThatCannotKeepIt_WhenDropped_ThenItemStaysInStash`
- `GivenFailedPrepareLoadoutDrop_WhenPrepareRefreshes_ThenInventoryDoesNotContainItem`

## Design links

- `Docs/design/items/prepare.md`
- `Docs/design/items/containers.md`
- `Docs/design/items/stash.md`
- `Docs/design/items/inventory.md`
- `Docs/design/items/loadout.md`

Design already says: during Prepare, taking a Stash Item without equipping it moves it into the Inventory; equipping it moves it into that Character's Loadout; a cancelled or illegal drop restores the original Action Slot.

## Glossary proposals

None. Prepare, Stash, Inventory, Loadout, Item, Container, and Action Slot already have the needed meanings.

## ADR proposals

None. ADR-0006 already assigns Stash ownership to Town and Inventory/Loadout ownership to Party.

## Ticket split

None. TAC-25 keeps its current scope.

## Out-of-scope tickets

- TAC-34 Equip from the Stash in one drag
- TAC-35 Use Default Action and context menu
- TAC-36 Move Loadout Items between Characters
- TAC-37 Rearrange Action Bar shortcuts
- TAC-38 Arrange Inventory and Stash Action Slots
- TAC-39 Change setup at a Campsite

## PR target branch

`main`

The previous TAC-25 PR targeted `cursor/tac-23-action-slots-8ca0` because TAC-23 children needed combined review. That combined review finished when #86 merged to `main`. A new TAC-25 change, if verification later requires one, should target `main`.
