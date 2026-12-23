# TAC-26 Plan: Occupied Ability Orb Action Slot rejects a drop

Cloud Agent: https://cursor.com/agents/bc-a525ff96-c26e-5687-8c31-752d6e6ee6f5

Ticket: [TAC-26](https://frenchtr.atlassian.net/browse/TAC-26)
Parent: TAC-23 Improve Action Slot experience
Status at Plan time: Plan
Ticket branch: `cursor/tac-26-ticket-agent-bd91`
PR target branch: `main`

## Remaining work

**Verification-only.** The original bug does not exist on current `main` (`9e7531b136ebaebec91e3eb73ac78a2f9a4b6455`).

Travis moved TAC-26 from Done to Plan at 2026-12-22T20:08-0800. No Jira comment records a product rejection.

Live history:

- PR #75 merged the original TAC-26 fix to `cursor/tac-23-action-slots-8ca0`.
- TAC-31 later added general Item swaps on that integration branch.
- Combined TAC-23 PR #86 merged to `main` at `9e7531b136ebaebec91e3eb73ac78a2f9a4b6455`.
- `main` also has later Orb uniqueness, Support matching, and Tag design from #87.

On this ticket branch, dropping an Ability Orb onto an occupied Ability Orb Action Slot swaps when both Ability Orbs can land legally. An illegal swap cancels and both Ability Orbs return home. Linked Support Orbs stay with their Ability Orb. A Character still cannot equip a second copy of the same Ability Orb.

Plan-time verification on `cursor/tac-26-ticket-agent-bd91` at `9e7531b1`:

```text
unity test . --mode EditMode --filter "OccupiedAbilityOrbActionSlotDropTests|OccupiedActionSlotSwapTests|LoadoutPickupCanDropTests|SupportOrbLinkOwnershipTests"
Passed: 25  Failed: 0
```

The three TAC-26 cases in `OccupiedAbilityOrbActionSlotDropTests` passed.

Do not invent extra product scope. After Plan approval, Implement re-assesses the BDD cases below, re-runs the existing tests, and changes product code only if a remaining case fails.

## Problem Statement

A player rearranging a Character Loadout wants to drop one Ability Orb onto an occupied Ability Orb Action Slot and have the two Ability Orbs swap. The original bug rejected that drop. Current `main` already performs the legal swap and cancels an illegal swap.

## Solution

Keep the current occupied Ability Orb Action Slot drop behavior:

- A legal drop swaps the two Ability Orbs into the exact Action Slots they land in.
- An illegal drop cancels, and both Ability Orbs return home.
- Linked Support Orbs stay with their Ability Orb.
- A Character can equip one copy of a given Ability Orb, so a swap that would put a second copy on that Character is illegal.

## User Stories

1. As a player rearranging a Loadout, I want to drop an equipped Ability Orb onto another occupied Ability Orb Action Slot on the same Character, so that the two Ability Orbs swap without unequipping first.
2. As a player, I want linked Support Orbs to stay with their Ability Orb during that swap, so that I do not have to relink Support.
3. As a player, I want to drop an Inventory Ability Orb onto an occupied Loadout Ability Orb Action Slot, so that the incoming Ability Orb takes that Action Slot and the occupant returns to the Inventory.
4. As a player, I want an illegal occupied-slot drop to cancel, so that both Ability Orbs stay in their original Action Slots.
5. As a player, I want a Character to keep only one copy of a given Ability Orb, so that dropping a duplicate copy onto another occupied Ability Orb Action Slot fails and both Ability Orbs return home.
6. As a developer, I want the existing EditMode drop tests to keep covering this behavior, so that a later Action Slot change cannot silently restore the original rejection.

## Implementation Decisions

- Remaining work is verification of behavior that already exists on `main`. Do not rewrite the swap path unless a planned test fails.
- Occupied Ability Orb Action Slot drops go through the Loadout view drop seam, then Party Ability Orb swap rules.
- A legal same-Character swap exchanges the two equipped Ability Orbs in their positional Action Slots. Linked Support Orbs stay on the Ability Orb Item.
- A legal Inventory-to-Loadout swap puts the incoming Ability Orb in the occupied Action Slot and returns the occupant to the Inventory.
- Swap legality checks both directions. Incoming uniqueness is part of that check: a Character cannot occupy two Ability Orb Action Slots with the same Ability Orb.
- Same-Character Ability Orb swaps stay in TAC-26. Moving Loadout Items between Characters stays in TAC-36. Stash-to-Loadout one-drag equip stays in TAC-34. Pickup highlighting stays in TAC-28. General Item swaps stay in TAC-31, which is Done.
- PR target is `main`. Combined TAC-23 work already merged in #86, so this ticket does not need a new integration branch.
- After Plan approval, if the existing tests still pass, Implement does not change product code. The ticket branch may carry only this Plan artifact.

## Testing Decisions

Test observable Loadout drop behavior through the existing Party Loadout view and Party seams. Prefer the current EditMode tests over new seams.

Prior art:

- `Assets/Tests/EditMode/Party/OccupiedAbilityOrbActionSlotDropTests.cs`
- `Assets/Tests/EditMode/Party/OccupiedActionSlotSwapTests.cs`
- `Assets/Tests/EditMode/Party/LoadoutPickupCanDropTests.cs`
- `Assets/Tests/EditMode/Party/SupportOrbLinkOwnershipTests.cs`

Implement writes a new automated test only if a remaining planned case is not already covered.

## BDD Given-When-Then test cases

1. Given two Ability Orbs that can occupy each other's Action Slots, when the player drops one onto the other's occupied Action Slot, then the Ability Orbs swap.
2. Given an Inventory Ability Orb and an occupied Loadout Ability Orb Action Slot, when the player drops the Inventory Ability Orb, then the Ability Orbs swap and the occupant returns to the Inventory.
3. Given a swap where the incoming Ability Orb cannot occupy the destination Action Slot, when the player drops, then both Ability Orbs return home.
4. Given an equipped Ability Orb with linked Support Orbs, when the player swaps that Ability Orb with another Ability Orb on the same Character, then those Support Orbs stay linked to it.
5. Given a Character who already has one copy of an Ability Orb equipped, when the player drops a second copy from the Inventory onto another occupied Ability Orb Action Slot, then the drop cancels and both Ability Orbs return home.

Cases 1, 2, 3, and 5 are already in `OccupiedAbilityOrbActionSlotDropTests`. Case 4 is already asserted by the first TAC-26 swap test and by `SupportOrbLinkOwnershipTests.GivenEquippedAbilityOrbWithLinkedSupportOrbs_WhenMovedToAnotherActionSlot_ThenThoseSupportOrbsStayLinked`.

## Design links

- `Docs/design/items/containers.md`
- `Docs/design/items/loadout.md`
- `Docs/design/items/ability-orbs.md`
- `Docs/design/items/orbs.md`
- `Docs/design/items/support-orbs.md`
- `GLOSSARY.md`

## Glossary proposals

No glossary change. Existing terms already name this work: Character, Party, Loadout, Ability Orb, Support Orb, Action Slot, Action Button, Container, Inventory, Stash.

## ADR proposals

No ADR. Occupied Action Slot swap is already a design rule in `Docs/design/items/containers.md`. The current swap path is a local Loadout behavior, not a hard-to-reverse architecture choice.

## Ticket split and out of scope

No split. TAC-26 stays in Plan with verification-only scope.

Out of scope, already owned elsewhere:

- TAC-28 Light legal Action Slots on pickup
- TAC-31 Swap Items between legal Action Slots (Done)
- TAC-34 Equip from the Stash in one drag
- TAC-36 Move Loadout Items between Characters
- TAC-30 Keep Support Orbs with their Ability Orb (Done), except that TAC-26 swap must keep linked Support Orbs with their Ability Orb

## Out of Scope

- New Action Slot UI, Default Action, or context-menu work
- Cross-Character Ability Orb moves and swaps
- Stash one-drag equip
- Pickup highlight and dim rules
- Glossary or ADR file edits in this Plan

## Further Notes

Plan approval is the move from Plan to Implement. This Plan does not move TAC-26.

If Implement finds that the existing tests still pass, remaining implementation work is none. Review can then confirm the current `main` behavior and this Plan artifact.
