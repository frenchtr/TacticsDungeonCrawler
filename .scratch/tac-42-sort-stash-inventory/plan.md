# Plan: TAC-42 Sort Stash and Inventory Action Slots

Cloud Agent: https://cursor.com/agents/bc-6a5b5f58-81ad-5f87-b6aa-f8797cefa1a7

Parent: TAC-40 Browse Stash and Inventory

Ticket: TAC-42 Sort Stash and Inventory Action Slots

Plan written Wednesday 23 Dec 2026, after live Jira, git, and GitHub checks. Recheck those before Implement.

## Live verification

Checked Wednesday 23 Dec 2026:

* TAC-42 is Implement, unflagged, and unassigned. Travis moved To Do → Implement at 2026-12-22T20:30-0800. There was no posted TAC-42 Plan, so that move is not Plan approval.
* TAC-38 is Done. TAC-38 PR #90 merged. Follow-up PR #97, Give Inventory and Stash real Action Slots, also merged to `main`.
* Live `main` is `d6a4c76f772a542bb75f9cd87d39f3f73890f0cf`.
* On live `main`, `Inventory` and `Stash` own growable positional `Container` Action Slots that hold Item instances. Empty Action Slots stay empty. Party panel Stash and Inventory tiles carry Action Slot indices. Dropping an Item onto an empty Inventory or Stash Action Slot leaves it there.
* Party panel Stash and Inventory have no sort dropdowns yet. `CombatHud.uxml` shows the Stash and Inventory columns with titles and Action Slot grids only.
* No TAC-42 core branch or pull request existed before this Plan. This core branch is `cursor/tac-42-sort-stash-inventory-5559`, created from live `main`.
* Open PRs #99 and #100 are unrelated docs/naming work. Neither is TAC-42.
* TAC-41 is Plan. TAC-43 is To Do and blocked by TAC-41. Those tickets own search and kind chips. TAC-42 does not implement them.

TAC-38 positional Inventory and Stash Action Slots are on live `main`. This Plan can proceed. Implement still waits for Plan approval.

## Spec

### Problem Statement

As a player arranging Items, the Stash and Inventory keep positional Action Slots and gaps, but there is no way to put those Action Slots into a chosen Name or Kind order. Finding Equipment, or scanning names A to Z, means reading every Action Slot. After TAC-38, an Item stays where it was dropped, so a mixed Container stays mixed until the player rearranges it by hand.

### Solution

Each of the Stash and the Inventory gets a Name or Kind dropdown and an Ascending or Descending dropdown on the Party panel above that Container's Action Slots.

The Container opens on Kind, Ascending. Opening the Party panel sets those dropdowns. It does not rearrange Action Slots until the player chooses a sort.

Kind order is Equipment, Consumable, Ability Orb, Support Orb, Passive Orb. Name order is A to Z, ignoring case. Ties use Name, then item id. Descending reverses the full order, including ties.

Choosing a sort rearranges that Container's Action Slots. Occupied Action Slots pack to the front in the chosen order. Empty Action Slots follow. Sorting the Stash does not change Inventory order, and sorting the Inventory does not change Stash order.

After a sort, the player can still drag Items to new Action Slots. Taking or moving Items does not re-run the sort. Each Container keeps its own sort key and direction while the Party panel stays open. Closing the Party panel resets both Containers' dropdowns to Kind, Ascending, without rearranging Action Slots.

### User Stories

1. As a player arranging Stash Items, I want a Name or Kind dropdown and an Ascending or Descending dropdown on the Stash, so that I can choose that Container's order.
2. As a player arranging Inventory Items, I want a Name or Kind dropdown and an Ascending or Descending dropdown on the Inventory, so that I can choose that Container's order.
3. As a player opening the Party panel, I want each Container to open on Kind, Ascending, so that the default sort choice is visible.
4. As a player opening the Party panel, I want Action Slots to keep their current arrangement until I choose a sort, so that positional placement from TAC-38 survives opening the panel.
5. As a player choosing Kind, Ascending, I want Equipment Action Slots first, then Consumable, Ability Orb, Support Orb, and Passive Orb, so that I can scan by kind.
6. As a player choosing Name, Ascending, I want Action Slots ordered A to Z, ignoring case, so that I can scan by name.
7. As a player sorting by Kind, I want ties to use Name, then item id, so that two Items of the same kind still have a stable order.
8. As a player sorting by Name, I want remaining ties to use item id, so that two Items with the same name still have a stable order.
9. As a player choosing Descending, I want the current Name or Kind order reversed, including ties, so that I can scan from the other end.
10. As a player sorting a Container, I want occupied Action Slots packed to the front in that order, with empty Action Slots after them, so that the chosen order is readable.
11. As a player sorting the Stash, I want Inventory order left alone, so that each Container keeps its own arrangement.
12. As a player sorting the Inventory, I want Stash order left alone, so that each Container keeps its own arrangement.
13. As a player who has sorted a Container, I want to drop an Item onto an empty Action Slot and leave it there, so that sort does not undo positional placement.
14. As a player who has sorted a Container, I want later takes, drops, and moves to keep the new arrangement until I sort again, so that browse state does not keep rewriting Action Slots.
15. As a player changing Stash sort, I want Inventory sort key and direction left alone, so that each Container keeps its own sort choice.
16. As a player taking or moving Items while the Party panel stays open, I want the current sort key and direction to stay, so that browse state survives those actions.
17. As a player switching the selected Character while the Party panel stays open, I want both Containers' sort key and direction to stay.
18. As a player closing the Party panel, I want both Containers' dropdowns reset to Kind, Ascending, so that the next open starts from the default choice.
19. As a player sorting an Ability Orb, I want its linked Support Orbs to stay with that Ability Orb, so that sort does not break Support links.
20. As a player sorting a Consumable stack, I want that stack to stay one Action Slot, so that sort does not split stacks.
21. As a later search or kind-chip ticket, I want sort to rearrange Action Slots, while search and chips hide Items without moving them.

### Implementation Decisions

* Sort is a Party-panel browse control on the Stash and on the Inventory. Loadout Containers, the Action Bar, Ability Orb Support Containers, and later Shop screens do not get these dropdowns.
* Each Container owns its own sort key and direction. Changing Stash sort does not change Inventory sort.
* Dropdown copy is `Name` or `Kind`, and `Ascending` or `Descending`.
* The Container opens on Kind, Ascending. Opening sets the dropdowns. Opening does not rearrange Action Slots.
* Sort applies when the player chooses a sort key or direction on that Container. Choosing Kind, Ascending while those values are already shown still applies Kind, Ascending.
* Kind order is Equipment, Consumable, Ability Orb, Support Orb, Passive Orb. That is the live `ItemKind` order.
* Name order is A to Z, ignoring case.
* Ties use Name, then item id. Item id is the authored template id. Two copies of the same Equipment share a name and item id. Remaining ties keep a stable order from the Action Slot index before that sort, so identical copies stay deterministic.
* Descending reverses the full ascending order for the current key, including ties.
* Sort rearranges that Container's Action Slots. Occupied Items and stacks pack to Action Slot 0 onward in the chosen order. Empty Action Slots follow. Sort does not keep earlier gaps.
* A Consumable stack stays one Action Slot. Sort does not split stacks.
* An Ability Orb Action Slot keeps the live Ability Orb Item and its Support Container. Linked Support Orbs stay with that Ability Orb.
* Sort does not change holdings counts, Container ownership, or which Items belong to the Container.
* After a sort, TAC-38 drop, move, swap, merge, and gap rules still apply. Dropping an Item onto an empty Action Slot leaves it in that Action Slot.
* Taking, dropping, or moving Items after a sort does not re-run the sort. The dropdowns keep showing the last chosen key and direction.
* Browse sort state stays while the Party panel is open, including after taking or moving Items and after switching the selected Character. Closing the Party panel resets both Containers' dropdowns to Kind, Ascending. Closing does not rearrange Action Slots.
* Inventory stays usable during Combat. Inventory sort stays available whenever the Inventory is shown. Stash sort is available only while the Stash is reachable.
* Search stays TAC-41. Kind chips stay TAC-43. Until those land, sort rearranges the unfiltered positional Container. If a later compact filter is active, sort still rearranges the underlying Action Slots. Search and chips still do not move Items.
* Domain Inventory and Stash stay the Item owners. Sort writes a new Action Slot arrangement on that Container. Party panel dropdowns own the browse choice and call that rearrange.

### Testing Decisions

* Test observable player behavior: dropdown defaults, which Action Slot holds which Item after a sort, independent Stash and Inventory order, Descending reverse including ties, and a drop onto an empty Action Slot after a sort.
* Prefer existing PartyLoadoutView seams used by Action Slot tests: construct the Party panel view, drive the player sort, then read Stash and Inventory Action Slot contents after refresh.
* Keep a domain seam for Inventory and Stash rearrange rules: Kind order, Name order, case, ties, Descending, packing, and Ability Orb Support ownership.
* Keep tests in EditMode. Sort order and Party panel dropdowns can be asserted without Play Mode when the view seam is enough.
* Re-assess these cases at Implement. Write and run automated tests only then.
* Do not write tests that treat search compact view or kind chips as TAC-42 work.

### Out of Scope

* TAC-38 positional Inventory and Stash Action Slots, gaps, stacks, and placement. TAC-42 consumes that layout, which is already on `main`.
* TAC-41 search, including compact filtered view and `No matching Items`.
* TAC-43 kind chips, including the rule that search and the selected chip both apply.
* Loadout, Action Bar, Ability Library, Support Container, and Shop sort.
* Stack splitting.
* Ration content. Rations are named and undesigned. Live `ItemKind` has no Ration value.
* Shop buy and sell.
* Persistence of browse state across Party panel close.
* Auto-sorting when the Party panel opens, or re-sorting after every later Item move.

### Further Notes

Current live `main` behavior this ticket sits on:

* Inventory and Stash own growable positional Containers. Empty Action Slots stay empty. Refresh does not compact gaps until the player sorts.
* PartyLoadoutView rebuilds Stash and Inventory from Action Slot indices, including empty placement tiles.
* Item instances expose Name, Kind, and TemplateId. They do not have a separate runtime instance id. Tie-break item id is TemplateId.
* Starting Stash fill and unnamed entry still use first matching stack, otherwise first empty Action Slot. That placement order is the arrangement until the player sorts or drags.

## Tech decisions

### PR target branch

**`main`**

Do not target `cursor/tac-23-action-slots-8ca0`.

Why:

* Factory default PR target is `main`.
* Combined TAC-23 PR #86 already merged that integration branch into `main`.
* TAC-38 PR #90 and follow-up PR #97 landed positional Inventory and Stash Action Slots on `main`.
* Live `main` is `d6a4c76f772a542bb75f9cd87d39f3f73890f0cf`.
* `factory-config.tac.md` names an integration branch only when related tickets must be tested together. TAC-42 can land on `main`.
* Pull requests into `main` run CI.

### Ticket core branch name

**`cursor/tac-42-sort-stash-inventory-5559`**

Created from live `main` at `d6a4c76f772a542bb75f9cd87d39f3f73890f0cf`.

### Test seams

Plan approval covers these seams. Implement does not ask again.

1. **PartyLoadoutView sort and refresh.** Highest player seam, already used by `PositionalInventoryStashActionSlotTests` and other Party panel EditMode tests. Drive Stash and Inventory sort through the Party panel dropdowns, then read Action Slot contents after `Refresh`. Also drive a drop onto an empty Action Slot after a sort.
2. **Inventory and Stash Action Slot rearrange.** Domain seam for Kind order, Name order, case, ties, Descending, packing occupied Action Slots, independent Containers, stack identity, and Ability Orb Support ownership.

Use both. The view seam proves the player can choose a sort and still drop afterward. The domain seam proves Container order without relying on dropdown wiring alone.

### Other tech decisions

* Add Stash and Inventory sort dropdowns to the Party panel above that Container's Action Slots. Keep authored HUD in `CombatHud.uxml` / `CombatHud.uss`.
* Keep browse sort key and direction on the Party panel for the Stash and Inventory separately. Domain Inventory and Stash perform the rearrange.
* Reuse existing Inventory and Stash Action Slot queries (`ItemAt`, `SlotCount`, `TryMove`, `TrySwap`) rather than inventing a second occupancy store.
* Ability Orb Support Containers travel with the Ability Orb Item already stored in the Stash or Inventory Action Slot.
* TAC-41 and TAC-43 stay separate. TAC-42 must not add search boxes or kind chips.
* No ADR. Name and Kind sort, independent Container browse state, and rearranging Action Slots are already written in `browse.md`.
* No ticket split.

## BDD Given-When-Then test cases

Keep the ticket cases. Added cases cover browse.md sort rules: dropdown defaults, Kind order, Name case, ties, Descending including ties, packing, independent Containers, post-sort drag, and browse-state lifetime.

Ticket cases:

1. Given a Stash with mixed Item kinds, when the player sorts by Kind, Ascending, then Equipment Action Slots come before Consumable, Ability Orb, Support Orb, and Passive Orb Action Slots.
2. Given an Inventory with Items named Iron Sword and Health Potion, when the player sorts by Name, Ascending, then Health Potion comes before Iron Sword.
3. Given a Container sorted by Name, Ascending, when the player chooses Descending, then the Name order reverses.
4. Given a sorted Stash, when the player sorts the Inventory, then the Stash order stays the same.
5. Given a sorted Inventory, when the player drops an Item onto an empty Inventory Action Slot, then the Item stays in that Action Slot.

Added browse.md cases:

6. Given the Party panel, when it opens, then the Stash sort dropdowns show Kind and Ascending.
7. Given the Party panel, when it opens, then the Inventory sort dropdowns show Kind and Ascending.
8. Given a Stash with Items in a non-Kind order and a gap, when the Party panel opens, then the Stash Action Slots keep that arrangement until the player chooses a sort.
9. Given a Stash with mixed Item kinds, when the player sorts by Kind, Ascending, then occupied Action Slots pack to the front in Equipment, Consumable, Ability Orb, Support Orb, Passive Orb order.
10. Given two Equipment Items whose names differ only by case, when the player sorts by Name, Ascending, then those names order A to Z ignoring case.
11. Given two Items of the same Kind with different Names, when the player sorts by Kind, Ascending, then the tie uses Name order.
12. Given two Items with the same Name and different item ids, when the player sorts by Name, Ascending, then the tie uses item id order.
13. Given a Container sorted by Kind, Ascending, when the player chooses Descending, then the Kind order reverses, including ties.
14. Given a sorted Inventory, when the player sorts the Stash, then the Inventory order stays the same.
15. Given a sorted Stash, when the player drops an Item onto an empty Stash Action Slot, then the Item stays in that Action Slot.
16. Given a sorted Inventory, when the player later moves an Item to another Inventory Action Slot, then that move stays and the Inventory does not re-sort.
17. Given a Stash sort of Name, Descending, when the player sorts the Inventory by Kind, Ascending, then the Stash dropdowns stay Name, Descending.
18. Given a chosen Stash sort, when the player takes a Stash Item while the Party panel stays open, then the Stash sort key and direction stay.
19. Given a chosen Inventory sort, when the player switches the selected Character while the Party panel stays open, then the Inventory sort key and direction stay.
20. Given chosen Stash and Inventory sorts, when the player closes the Party panel and opens it again, then both Containers' dropdowns show Kind, Ascending, and Action Slots keep the last arrangement.
21. Given an Ability Orb with a linked Support Orb in the Stash, when the player sorts the Stash, then that Support Orb stays linked to that Ability Orb.
22. Given a Health Potion stack of 2, when the player sorts that Container, then the stack stays one Action Slot with count 2.
23. Given Kind, Ascending already shown, when the player chooses Kind, Ascending, then that Container rearranges to Kind, Ascending.

## Design links

* [Docs/design/items/browse.md](Docs/design/items/browse.md)
* [Docs/design/items/inventory.md](Docs/design/items/inventory.md)
* [Docs/design/items/stash.md](Docs/design/items/stash.md)
* [Docs/design/items/containers.md](Docs/design/items/containers.md)
* [Docs/design/items/prepare.md](Docs/design/items/prepare.md)
* [Docs/design/items/loadout.md](Docs/design/items/loadout.md)
* [Docs/design/items/README.md](Docs/design/items/README.md)
* [Docs/design/combat/action-bar.md](Docs/design/combat/action-bar.md) — Action Bar does not use Stash and Inventory sort
* [GLOSSARY.md](GLOSSARY.md) — Inventory, Stash, Container, Action Slot, Action Button, Item, Equipment, Consumable, Orb, Ability Orb, Support Orb, Passive Orb, Prepare
* [Docs/adr/0006-module-ownership.md](Docs/adr/0006-module-ownership.md) — Party owns Inventory; Town owns Stash
* [Docs/adr/0007-runtime-content-authoring.md](Docs/adr/0007-runtime-content-authoring.md) — authored Item content stays in Runtime/Content

## Glossary and ADR proposals

Propose text only. Do not edit `GLOSSARY.md` or `Docs/adr/` in Plan. The serialized writer puts accepted updates on this ticket's core branch.

### Glossary

No new glossary terms. Sort, Name, Kind, Ascending, and Descending stay ordinary language or UI copy.

Keep the current Inventory, Stash, Container, and Action Slot definitions. Those already say Inventory and Stash Action Slots are positional.

### ADR

No ADR proposal. Name and Kind sort, independent Stash and Inventory browse state, and rearranging Action Slots are the design already written in `browse.md`. Those choices are not a hard-to-reverse surprising trade-off beyond the design doc.

## Ticket split and out-of-scope tickets

No split. Stash sort and Inventory sort share one key, direction, tie, pack, and rearrange rule set. Splitting them would duplicate the same browse work.

TAC-42 stays in Plan with the scope above.

Already separate:

* TAC-38 Arrange Inventory and Stash Action Slots — blocker, Done, positional layout is on `main`
* TAC-41 Search Stash and Inventory Items
* TAC-43 Filter Stash and Inventory by kind — blocked by TAC-38 and TAC-41

Also out of scope, with no new tickets:

* Loadout, Action Bar, Ability Library, Support Container, and Shop sort
* Stack splitting
* Ration content
* Shop buy and sell

## Impediment

None. Acceptance criteria, design links, blockers, and PR target are clear enough to Plan without grilling. TAC-38 positional Inventory and Stash Action Slots are on live `main`.
