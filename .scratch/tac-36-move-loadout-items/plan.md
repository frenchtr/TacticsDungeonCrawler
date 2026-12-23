# TAC-36 Plan: Move Loadout Items between Characters

- Ticket: [TAC-36](https://frenchtr.atlassian.net/browse/TAC-36)
- Parent: TAC-23 Improve Action Slot experience
- Status at Plan time: Plan
- Blockers: TAC-31 Swap Items between legal Action Slots (Done)
- Cloud Agent: https://cursor.com/agents/bc-23eb9aab-48bf-5663-97d2-acf88ef3612f
- Plan subagent: https://cursor.com/agents/bc-ed111dcb-9264-5dc8-b419-dedb87177dde

Plan approval covers the to-spec seam quiz and the to-tickets split quiz. This Plan does not split TAC-36.

## PR target

**Target branch: `main`.**

Revised Wednesday 23 Dec 2026, 04:20 UTC. Human merge landed TAC-23 integration branch `cursor/tac-23-action-slots-8ca0` on `main` through PR #86 at `9e7531b136ebaebec91e3eb73ac78a2f9a4b6455`. That squash merge brought TAC-24 through TAC-33, including TAC-29, TAC-30, and TAC-31, onto `main`. TAC-36 was not in that PR. The integration-merge comment on this ticket says later Plans should confirm the PR target from live `main`.

The current ticket branch `cursor/tac-36-move-loadout-items-between-characters` was created from the old integration branch and still carries that pre-squash history plus the Plan commit `d7ccd004`. Implement should not open a PR from that history onto `main`.

Implement should:

1. Recreate or rebase the ticket core branch from live `main` at `9e7531b136ebaebec91e3eb73ac78a2f9a4b6455` or later, keeping the Plan file.
2. Open the pull request against `main`.
3. Wait for green CI before Review, because a pull request that targets `main` runs CI.

Gameplay for Loadout, Action Slots, swap, and Support Orb ownership now lives on `main`.

## Grilling

Grilling was not needed. Acceptance criteria, planned tests, design links, and glossary terms are already clear. Remaining choices are tech decisions from the current Party sheet, TAC-31 swap rules, and TAC-30 Support Orb ownership.

## Spec

As a player arranging the Party, drag a Loadout Item onto another Character's matching Action Slot to reassign Equipment and Orbs, including swaps.

A Loadout Item is Equipment, an Ability Orb, a Support Orb, or a Passive Orb currently equipped on a Party Character. A matching Action Slot is:

- Equipment: the same Equipment Action Slot kind (Weapon, Armor, or Accessory)
- Ability Orb: an Ability Orb Action Slot
- Passive Orb: a Passive Orb Action Slot
- Support Orb: a Support Orb Action Slot on an equipped Ability Orb whose Ability the Support Orb can modify

The Item goes to the exact Action Slot it is dropped on. Empty gaps stay empty.

If the destination Action Slot is empty and the Item can legally occupy it, the Item moves there and leaves the source Character's Loadout. The source Action Slot stays empty.

If the destination Action Slot is occupied, the two Items swap only when each Item can legally occupy the Action Slot it would land in. Otherwise the drop cancels and both Items return home.

An illegal cross-Character drop cancels and both Items return home. Neither Item enters the Inventory from a cancelled Loadout-to-Loadout drop.

Linked Support Orbs stay with their Ability Orb when that Ability Orb moves or swaps to another Character. Support links still change only while that Ability Orb is equipped.

Loadout Containers stay locked during every Combat Encounter. A locked Loadout Action Slot cannot be picked up, dropped on, or swapped.

The Party sheet still shows one selected Character's Loadout. During a Loadout Item drag, the player can select another Party member so that Character's Loadout Action Slots become drop destinations. Selecting that Character does not cancel the drag.

This Story applies whenever Loadout changes are allowed: Prepare, the outfit beat after a Skirmish Victory that does not complete the Quest, and later a Campsite. It does not add Campsite UI.

## Tech decisions

1. **Reuse TAC-31 drop and swap seams.** Keep `PartyLoadoutView.CanDrop` / `ApplyDrop` as the player-facing seam. Occupied Ability Orb, Passive Orb, and Support Orb drops already call `CanSwapOccupied*` / `TrySwapOccupied*`. Those APIs currently reject a different source Character with messages such as "Ability Orbs can swap Action Slots on the same Character." TAC-36 extends those legality checks and swaps to two Characters.

2. **Cross-Character Loadout drag already partially exists.** TAC-30 proved that an Ability Orb can move to another Character and keep linked Support Orbs, using Party unequip then equip. `PartyLoadoutView.ApplyDrop` already sends an equipped Ability Orb, Passive Orb, or Support Orb from one Character to another empty matching Action Slot by unequipping to the Inventory and equipping on the destination. Equipment `ApplyDrop` unequips then `TryEquip`. That empty-slot path is incomplete for this ticket:
   - Occupied Orb swaps refuse a different Character.
   - Occupied Equipment drop does not swap. `TryEquip` sends the displaced Equipment to the Inventory. `TryTransferEquipment` does the same and leaves the source Character empty.
   - Empty-slot `CanDrop` for another Character checks that the destination has any empty Action Slot, not that the exact dropped-on Action Slot can take the Item.
   - A failed destination equip after unequip can leave the Item in the Inventory.

3. **Move and swap Loadout to Loadout without parking Items in the Inventory.** A successful cross-Character move or swap keeps each Item in exactly one Loadout Container. Do not use the current unequip-to-Inventory then equip path as the success path. An illegal or cancelled drop restores both original Loadout Action Slots.

4. **Matching means Action Slot kind, destination Character legality, and exact Action Slot.** Weapon Equipment can land on another Character's Weapon Action Slot. It cannot land on Armor or Accessory. An Ability Orb lands on the dropped-on Ability Orb Action Slot index. A Character still cannot equip the same Ability Orb twice. A Support Orb can land on another Character's Support Action Slot only when that Ability Orb's Ability can take it, including unique-per-Ability rules. Occupied Support Orb swap checks both directions.

5. **Ability Orb Support Container travels with the Ability Orb.** Keep TAC-30 ownership: linked Support Orbs stay in that Ability Orb's Support Container. Cross-Character Ability Orb swap moves each Ability Orb with its own Support Orbs. Do not relink those Support Orbs onto the other Ability Orb.

6. **Keep the one-Character Party sheet.** Do not add a four-Loadout layout. Party member picks are already on the sheet. During a Loadout drag, selecting another Party member rebuilds that Character's Loadout Action Slots as drop targets and keeps the active drag. `PartyLoadoutView.Refresh` currently calls `HudInteractionHost.BeginSurface`, which clears drag visuals and drop targets, so Implement must preserve the drag across that Character switch. Pickup highlight then uses the destination Character's Action Slots.

7. **Portrait drop stays existing auto-place.** Dropping onto a Party member portrait is already a drop target. TAC-36 acceptance is the matching Action Slot drop. Do not redesign portrait auto-place in this ticket, except that a Loadout drag must still be able to reach the other Character's Action Slots.

8. **Combat lock stays TAC-33.** Cross-Character Loadout drops use the same Loadout lock. After a Skirmish Victory outfit beat, Loadout changes work again.

9. **Ability Library follows the moved Ability Orb.** After a cross-Character Ability Orb move or swap, each Character's Ability Library lists that Character's remaining Ability Orbs in Action Slot order. Action Bar shortcut clearing for a lost Ability stays TAC-32 behavior. TAC-36 does not rearrange Action Bar shortcuts.

10. **No new persistence.** Loadout ownership stays on the Party, per ADR 0006.

## Current code facts Implement should use

Live `main` after PR #86 squash `9e7531b1` contains the same Loadout drop code that was on integration branch `cursor/tac-23-action-slots-8ca0` at `7fd28796`:

- `PartyLoadoutView` shows only `SelectedPartyMember` Loadout Action Slots. Party picks register `HudDropTarget("party", ...)`.
- Same-Character empty Ability Orb, Passive Orb, and Support Orb drops use `TryMove*ToActionSlot`.
- Cross-Character empty Orb drops unequip, then `TryEquip*At` the destination Action Slot index.
- `CanSwapOccupiedAbilityOrb`, `CanSwapOccupiedPassiveOrb`, and `CanSwapOccupiedSupportOrb` require the same source and destination Character.
- Equipment drop has no occupied-slot swap API.
- TAC-30 `SupportOrbLinkOwnershipTests.GivenEquippedAbilityOrbWithLinkedSupportOrbs_WhenMovedToAnotherCharacter_ThenThoseSupportOrbsStayLinked` uses Party unequip/equip, not a Loadout Action Slot drop.
- Existing EditMode drop tests construct `PartyLoadoutView`, `HudIconPayload`, and `HudDropTarget` with an explicit destination `PartyMember`. That remains the primary seam.

## BDD Given-When-Then test cases

Keep the ticket's four planned tests, refined to name Action Slots and Characters. Add the edge cases this ticket needs.

### Ticket planned tests

1. Given a Loadout Item equipped on one Character and another Character's empty matching Action Slot, when the player drops the Item onto that Action Slot, then the destination Character equips it in that Action Slot and the source Action Slot stays empty.

2. Given two Characters with matching occupied Action Slots whose Items can each occupy the Action Slot they would land in, when the player drops one Item onto the other, then the Items swap.

3. Given a cross-Character drop that either Item cannot complete, when the player drops, then both Items return home.

4. Given an Ability Orb with linked Support Orbs, when the player moves it to another Character's empty Ability Orb Action Slot, then those Support Orbs stay linked to it.

### Empty matching Action Slot

5. Given Weapon Equipment on one Character and another Character's empty Weapon Action Slot, when the player drops the Equipment there, then the destination Character equips it and the source Weapon Action Slot is empty.

6. Given a Passive Orb on one Character and another Character's empty Passive Orb Action Slot at a chosen index, when the player drops the Passive Orb there, then it stays in that Action Slot and empty gaps on both Characters stay empty.

7. Given an Ability Orb on one Character and another Character's empty Ability Orb Action Slot at a chosen index, when the player drops the Ability Orb there, then it stays in that Action Slot.

8. Given a Support Orb linked on one Character and another Character's empty compatible Support Orb Action Slot, when the player drops the Support Orb there, then it links to the destination Ability Orb in that Action Slot.

### Occupied matching Action Slot swap

9. Given Weapon Equipment on two Characters, when the player drops one Weapon onto the other's occupied Weapon Action Slot, then the Weapons swap and neither Weapon enters the Inventory.

10. Given Ability Orbs on two Characters, each with linked Support Orbs, when the player drops one Ability Orb onto the other's occupied Ability Orb Action Slot, then the Ability Orbs swap and each keeps its own linked Support Orbs.

11. Given Passive Orbs on two Characters, when the player drops one Passive Orb onto the other's occupied Passive Orb Action Slot, then the Passive Orbs swap.

12. Given compatible Support Orbs on two Characters, when the player drops one Support Orb onto the other's occupied compatible Support Orb Action Slot, then the Support Orbs swap.

### Illegal cross-Character drop

13. Given Weapon Equipment, when the player drops it onto another Character's Armor Action Slot, then the drop cancels and the Weapon stays on the source Character.

14. Given a Passive Orb, when the player drops it onto another Character's Ability Orb Action Slot, then the drop cancels and both Loadouts stay unchanged.

15. Given a Support Orb that cannot modify the destination Ability Orb, when the player drops it onto that Ability Orb's Support Action Slot, then the drop cancels and both Support Orbs return home.

16. Given an occupied Support Orb swap where either Support Orb cannot modify the Ability Orb it would land on, when the player drops, then both Support Orbs return home.

17. Given an Ability Orb already equipped on the destination Character, when the player drops another copy of that Ability Orb onto an empty Ability Orb Action Slot on that Character, then the drop cancels and the incoming Ability Orb stays on the source Character.

### Combat lock

18. Given a Combat Encounter in progress, when the player tries to drop a Loadout Item onto another Character's matching Action Slot, then the Item stays on the source Character.

19. Given a Skirmish Victory that does not complete the Quest, when the player drops a Loadout Item onto another Character's empty matching Action Slot, then that Character equips it.

### Pickup legality and Party sheet

20. Given a Loadout Item picked up from one Character, when `CanDrop` is asked about another Character's empty matching Action Slot, then the drop is legal.

21. Given a Loadout Item picked up from one Character, when `CanDrop` is asked about another Character's illegal Action Slot, then the drop is illegal.

22. Given a Loadout Item drag from the selected Character, when the player selects another Party member, then that Character's Loadout Action Slots become drop destinations and the drag stays active.

### Ability Library consequence

23. Given an Ability Orb equipped on one Character, when the player moves it to another Character, then the source Ability Library no longer lists that Ability and the destination Ability Library lists it in Ability Orb Action Slot order.

## Design links

- `Docs/design/items/loadout.md`
- `Docs/design/items/containers.md`
- `Docs/design/items/prepare.md`
- `Docs/design/combat/ability-library.md`
- `Docs/design/combat/action-bar.md`
- `Docs/design/combat/README.md`
- `Docs/design/adventure/campsite.md`
- `GLOSSARY.md`
- `Docs/adr/0006-module-ownership.md`

## Glossary proposals

None. Existing terms already cover this Story: Character, Party, Loadout, Item, Container, Action Slot, Action Button, Equipment, Orb, Ability Orb, Support Orb, Passive Orb, Inventory, Combat Encounter.

## ADR proposals

None. Cross-Character Loadout move applies existing Container drop and swap rules. Party ownership of Loadout is already ADR 0006. This is not a hard-to-reverse trade-off.

## Ticket split / out of scope

No split. TAC-36 stays one Story.

Out of scope:

- TAC-34 Equip from the Stash in one drag
- TAC-35 Use Default Action and context menu
- TAC-37 Rearrange Action Bar shortcuts
- TAC-38 Arrange Inventory and Stash Action Slots
- TAC-39 Change setup at a Campsite
- Four-Character Loadout layout
- Portrait auto-place redesign
- Lock UI
- New persistence
- Stack splitting

Sibling overlap: TAC-34, TAC-35, TAC-37, and TAC-38 touch nearby Party sheet and Action Slot code. TAC-36 should only change Loadout-to-Loadout drag, swap, legality, and the Character-switch-during-drag path. Do not implement Stash one-drag equip, Default Action, Action Bar rearrangement, or Inventory/Stash positional placement here. TAC-32 already clears a lost Ability's Action Bar shortcuts; TAC-36 only needs Ability Library order to follow the moved Ability Orb.

## Test seams

Primary seam: EditMode tests on `PartyLoadoutView.CanDrop` and `PartyLoadoutView.ApplyDrop`, with `HudIconPayload.PartyMember` as the source Character and `HudDropTarget.PartyMember` as the destination Character. This is the same seam as `OccupiedActionSlotSwapTests`, `OccupiedAbilityOrbActionSlotDropTests`, `PositionalLoadoutActionSlotTests`, and `LoadoutPickupCanDropTests`.

Supporting seams:

- Party / Loadout domain: occupied swap and Loadout-to-Loadout move APIs after they accept two Characters
- Support ownership: `Party.LinkedSupportOrbs` and `CharacterOrbs(...).FindAbility(...).SupportOrbs`
- Combat lock: `PartyLoadoutView.SetCombatEncounterActive` and the TAC-33 Combat Encounter fixture
- Ability Library: `Party.Evaluate` Ability order after the move
- Character switch during drag: Party sheet selection plus drag preservation; `CanDrop` against the newly selected Character's Action Slots

Do not require PlayMode for the core move and swap rules. Human playtest on the Party sheet covers the live drag.

Use `Party.CreateStartingParty`, then add and equip the Items under test. Starting Loadouts are empty.

## Implement notes

- Write and run the remaining automated tests during Implement, after re-assessing these cases.
- Prefer extending existing swap APIs over a second drop pipeline.
- Keep glossary vocabulary in test names and feedback.
- Open the PR against `main`. Recreate the ticket branch from live `main` first so the PR does not replay the pre-squash TAC-23 history.
