# Plan: TAC-43 Filter Stash and Inventory by kind

Cloud Agent: https://cursor.com/agents/bc-c439b0ae-c011-5eb4-b7ea-df1fc0496167

Parent: TAC-40 Browse Stash and Inventory

Ticket: TAC-43 Filter Stash and Inventory by kind

Plan written Thursday 24 Dec 2026, after live Jira, git, and GitHub checks. Recheck those before Implement.

## Live verification

Checked Thursday 24 Dec 2026, 23:10 UTC:

- TAC-43 is Plan, unflagged, and unassigned. Story. Parent Epic TAC-40. Blockers TAC-38 and TAC-41 are Done.
- TAC-38, TAC-41 search, and TAC-42 sort are Done.
- TAC-41 search landed as PR #106, merge `afb888572a66123120e6c138e854b004951d7f5a`.
- TAC-42 sort landed as PR #105, merge `351213481af9637716b39193e8929237767d4516`.
- Live `main` is `f73d6c6cc86926420ef413654ea658884f20b4b3` (`TAC-45: Show Character Mana (#104)`).
- This core branch `cursor/tac-43-filter-stash-inventory-kind-6167` is at that same `main` SHA. The branch exists locally and has not been pushed.
- On live `main`, Party panel Stash and Inventory columns already have `Search` boxes and Name/Kind plus Ascending/Descending sort dropdowns. There are no kind chips yet.
- Search hides non-matching Items in a compact view and does not move Action Slots. Clearing search restores positional Action Slots and gaps. A miss shows `No matching Items`.
- Sort rearranges that Container's Action Slots. Search and sort already work together: search still hides, sort still rearranges the underlying slots.
- Compact view currently starts only when the search query is non-empty. Padding empty placement Action Slots currently skips only when that query is non-empty.
- Closing the Party panel resets both search queries and both sort dropdowns. Chip state must join that reset.
- No open GitHub PRs.
- TAC-50 and TAC-51 are other tickets in Plan. Stay inside TAC-43. Do not work TAC-40.

TAC-38 positional Inventory and Stash Action Slots, TAC-41 search, and TAC-42 sort are on live `main`. This Plan can proceed. Implement still waits for Plan approval.

## Implement gate

Implement starts only after Plan approval. Moving TAC-43 from Plan to Implement is that approval.

Before Implement, recheck live `main`. If search compact view, positional Action Slots, or sort rearrange are missing, stop. Do not invent a missing layout. Kind chips must AND with landed search and must leave landed sort able to rearrange Action Slots.

## Spec

### Problem Statement

As a player browsing Items, the Stash and Inventory already have search and sort, but there is no way to show only Equipment, only Consumables, or only Orbs. Finding a kind still means scanning every Action Slot, even after a search. Those Containers keep positional Action Slots and gaps, so a mixed list is harder to scan by eye. The player needs kind chips on each Container, and those chips need to work with the query already typed and the order already chosen.

### Solution

Each of the Stash and the Inventory gets single-select kind chips: `All`, `Equipment`, `Consumables`, and `Orbs`. Those chips sit on the Party panel above that Container's Action Slots, with the existing search box and sort dropdowns.

The Container opens on `All`. `Orbs` shows Ability Orbs, Support Orbs, and Passive Orbs. Clicking `All`, or clicking the active kind chip again, returns to `All`.

The selected chip and the search query both apply. An Item must match the query and the chip. While a chip other than `All` is selected, or while search is active, that Container shows matching Items in a compact view with no empty placement Action Slots. Kind chips hide non-matching Items. They do not move Items. Sort still rearranges that Container's Action Slots.

A Container that has Items, but whose filter hides all of them, shows `No matching Items`. Clearing the chip back to `All`, with empty search, restores that Container's positional Action Slot layout, including gaps. Stash chips do not change Inventory chips, and Inventory chips do not change Stash chips.

### User Stories

1. As a player browsing the Stash, I want kind chips `All`, `Equipment`, `Consumables`, and `Orbs`, so that I can show one kind of Stash Item.
2. As a player browsing the Inventory, I want the same kind chips, so that I can show one kind of Inventory Item.
3. As a player opening the Party panel, I want each Container to open on `All`, so that every Item is shown until I choose a kind.
4. As a player selecting Equipment, I want only Equipment to remain visible in that Container.
5. As a player selecting Consumables, I want only Consumables to remain visible in that Container.
6. As a player selecting Orbs, I want Ability Orbs, Support Orbs, and Passive Orbs to remain visible in that Container.
7. As a player selecting Orbs, I want Equipment and Consumables hidden, so that the Orbs chip is a kind filter rather than a name match.
8. As a player with Orbs selected and the query `fire`, I want only Orbs whose displayed properties match `fire` to remain visible, so that search and the chip both apply.
9. As a player with Equipment selected and a search that matches a Consumable, I want that Consumable hidden, so that a search match still needs the selected chip.
10. As a player with a search that matches an Equipment Item, I want that Equipment hidden when Consumables is selected, so that a chip match still needs the query.
11. As a player clicking `All`, I want every Item that still matches the search to show, so that `All` clears the kind filter without clearing search.
12. As a player clicking the active kind chip again, I want the Container to return to `All`, so that I can leave the kind filter without hunting for `All`.
13. As a player clicking `All` while `All` is already selected, I want the Container to stay on `All`.
14. As a player switching from Equipment to Consumables, I want only Consumables shown, so that the chips stay single-select.
15. As a player selecting a chip other than `All`, I want matching Items shown in a compact view with no empty placement Action Slots, so that matches are easy to scan.
16. As a player with an active chip, I want non-matching Items hidden without moving any Item, so that my arrangement is unchanged underneath.
17. As a player whose chip and search hide every Item in a Container that has Items, I want that Container to show `No matching Items`, so that a miss is readable.
18. As a player looking at an empty Container with empty search and `All` selected, I want the usual empty Action Slots to remain, so that an empty Container is not a filter miss.
19. As a player returning the chip to `All` with empty search, I want that Container to restore its positional Action Slots and gaps, so that my arrangement returns.
20. As a player returning the chip to `All` while a search is still active, I want search compact view to stay, so that clearing the chip does not clear the query.
21. As a player filtering the Stash, I want the Inventory chip left on its current choice, so that each Container keeps its own chip.
22. As a player filtering the Inventory, I want the Stash chip left on its current choice, so that each Container keeps its own chip.
23. As a player who sorted a Container, I want a later chip to hide Items in that sorted order without rearranging Action Slots again.
24. As a player with a chip selected, I want choosing a sort to rearrange that Container's Action Slots, while the chip still hides non-matching Items.
25. As a player with a chip and a search both active, I want sort to rearrange the underlying Action Slots and the compact view to keep showing only Items that match both.
26. As a player clearing a chip after a sort, I want the sorted positional Action Slots restored, including any later gaps from dragging.
27. As a player acting on a visible match, I want drag, tooltip, Default Action, context menu, and other current Item actions to keep working.
28. As a player taking or moving Items while the Party panel stays open, I want the current chips to stay, so that browse state survives those actions.
29. As a player switching the selected Character while the Party panel stays open, I want both chips to stay.
30. As a player closing the Party panel, I want both Containers' chips reset to `All`, so that the next open starts clean.
31. As a player using Inventory during Combat, I want Inventory chips available whenever the Inventory is shown.
32. As a player in Town, I want Stash chips available while the Stash is reachable.

### Implementation Decisions

- Kind chips are Party-panel browse controls on the Stash and on the Inventory. Loadout Containers, the Action Bar, Ability Orb Support Containers, and later Shop screens do not get these chips.
- Each Container owns its own chip. Changing the Stash chip does not change the Inventory chip.
- Chip copy is `All`, `Equipment`, `Consumables`, and `Orbs`.
- Chips are single-select. One chip is active on a Container at a time.
- The Container opens on `All`.
- `All` shows every Item that still matches the search.
- `Equipment` shows Equipment only.
- `Consumables` shows Consumables only.
- `Orbs` shows Ability Orbs, Support Orbs, and Passive Orbs.
- Clicking `All`, or clicking the active kind chip again, returns to `All`.
- Search and the selected chip both apply. An Item stays visible only when it matches the query and the chip. Empty search matches every Item. `All` matches every kind.
- A filter is active when search is non-empty or the chip is other than `All`. While a filter is active, that Container shows matching Items in a compact view. Compact view has no empty placement Action Slots.
- Kind chips hide. They do not rearrange Container Action Slots. Hidden Items stay in their original Action Slots underneath the compact view.
- Sort still rearranges that Container's Action Slots, including Items the current chip or query is hiding. After a sort, compact view shows the still-matching Items in the new Action Slot order.
- Clearing the chip back to `All` restores positional Action Slots only when search is also empty. If search is still active, compact view stays for the query.
- Clearing search restores positional Action Slots only when the chip is also `All`. If a chip other than `All` is still selected, compact view stays for the chip.
- A Container with no Items, empty search, and `All` selected keeps its usual empty Action Slots. A Container that has Items, but whose filter hides all of them, shows `No matching Items`. An empty Container with a chip other than `All` uses compact view and does not show `No matching Items`.
- Drag, tooltip, Default Action, context menu, and other current Item actions still work on visible Items.
- Browse chip state stays while the Party panel is open, including after taking or moving Items and after switching the selected Character. Closing the Party panel resets both Containers' chips to `All`, along with the existing search and sort reset.
- Inventory stays usable during Combat. Inventory chips stay available whenever the Inventory is shown. Stash chips are available only while the Stash is reachable.
- Kind chips do not change holdings counts, Container ownership, or Action Slot contents.
- Live `ItemKind` values are Equipment, Consumable, Ability Orb, Support Orb, and Passive Orb. The Orbs chip covers the three Orb kinds. There is no Ration chip. Rations are named in the glossary and are not designed yet.
- Current live compact rebuild already walks Action Slots, skips empty slots, and keeps original slot indices on visible tiles. TAC-43 extends that path so a chip other than `All` also starts compact view, and so a visible Item must match both the query and the chip.
- Current live padding of empty placement Action Slots runs only when search is empty. TAC-43 must also skip that padding while a chip other than `All` is selected.
- Browse chip choice stays on the Party panel. Domain Inventory and Stash stay the Item owners. Chips do not write Container occupancy.

### Testing Decisions

- Test observable player behavior: which Items stay visible for each chip, whether search and the chip both apply, whether compact view hides gaps, whether `No matching Items` appears, whether returning to `All` restores positional Action Slots and gaps, whether Stash and Inventory chips stay independent, and whether sort still rearranges Action Slots while a chip hides Items.
- Prefer existing PartyLoadoutView seams used by search, sort, and Action Slot tests: construct the Party panel view, drive the player chip, then read visible Stash and Inventory contents after refresh.
- Keep a kind-match seam for All, Equipment, Consumables, and Orbs covering Ability Orb, Support Orb, and Passive Orb, so Orb grouping can be asserted without relying on compact layout alone.
- Keep tests in EditMode. Chip matching and Party panel visibility can be asserted without Play Mode when the view seam is enough.
- Re-assess these cases at Implement. Write and run automated tests only then.
- Restore tests must use the live positional Inventory and Stash Action Slots, including gaps. Do not treat compacted template-count lists as that layout.
- Combined cases must use landed search and sort. Do not reimplement search matching or sort rearrange as TAC-43 work.

### Out of Scope

- TAC-38 positional Inventory and Stash Action Slots, gaps, stacks, and placement. TAC-43 consumes that landed layout.
- TAC-41 search matching, query lifetime, and search-box keyboard ownership. TAC-43 consumes landed search and adds the AND with the selected chip.
- TAC-42 sort rearrange, dropdown defaults, and post-sort drag. TAC-43 consumes landed sort and keeps chips from moving Items.
- Loadout, Action Bar, Ability Library, Support Container, and Shop kind chips.
- Multi-select chips, extra chips for Ability Orb versus Support Orb versus Passive Orb, and a Ration chip.
- Changing tooltip content or search match rules.
- Passive Orb Tags for browse and search.
- Stack splitting, Rations, Shop buy and sell, and persistence of browse state across Party panel close.
- TAC-40 Epic work, TAC-50, TAC-51, and any other ticket.

### Further Notes

Current live `main` behavior this ticket sits on:

- Inventory and Stash own growable positional Container Action Slots. Empty slots stay empty after refresh.
- PartyLoadoutView rebuilds Stash and Inventory by walking SlotCount and ItemAt. A non-empty query switches that rebuild to compact matches. Empty query restores positional tiles, including empty placement slots.
- Search matching lives in ItemDisplayedSearch and uses displayed tooltip properties. Kind chips do not change those match rules.
- Sort dropdowns call Inventory.Sort or Stash.Sort, which pack occupied Action Slots. Search already leaves that rearrange intact.
- Combined search-and-sort tests already prove that search hides without undoing a sort, and that a sort during search still rearranges underlying Action Slots.
- Kind chips belong on the Party panel above each Container's Action Slots, in the Stash and Inventory columns, with the existing Search boxes and sort dropdowns. browse.md lists Search, then kind chips, then sort.
- Closing the Party panel currently resets search and sort. Chip reset to `All` belongs on that same close path.

## Tech decisions

### PR target branch

`main`

Do not target an integration branch.

Why:

- Factory default PR target is `main`.
- TAC-38 positional layout, TAC-42 sort PR #105, and TAC-41 search PR #106 are already on live `main`.
- `factory-config.tac.md` names an integration branch only when related tickets must be tested together. Remaining kind-chip work can land on `main`.
- Pull requests into `main` run CI. Pull requests into an integration branch do not.
- No open GitHub PRs exist at Plan time.

If a later named integration branch appears and has not merged to `main`, Implement must reconfirm the TAC-43 PR target before opening the PR. As of this Plan, no such branch exists.

### Ticket core branch name

`cursor/tac-43-filter-stash-inventory-kind-6167`

Created from live `main` at `f73d6c6cc86926420ef413654ea658884f20b4b3`. Recheck `main` again before Implement. If `main` has moved, merge live `main` before Implement.

### Test seams

Plan approval covers these seams. Implement does not ask again.

1. **PartyLoadoutView kind chips and refresh.** Highest player seam, already used by `SearchStashInventoryTests`, `InventoryStashSortViewTests`, `SearchAndSortStashInventoryTests`, and `PositionalInventoryStashActionSlotTests`. Drive Stash and Inventory chips through the Party panel, then read visible Items, compact view, `No matching Items`, independent chips, restored positional Action Slots after returning to `All`, search AND chip, and sort interaction after refresh.
2. **Kind-chip match.** Seam for All, Equipment, Consumables, and Orbs covering Ability Orb, Support Orb, and Passive Orb. Prefer the live Item kind already stored on each Item. This seam proves Orbs grouping without relying on compact layout alone.

Use both. The view seam proves the player sees chips, compact results, miss text, independent chips, search AND chip, sort interaction, and restored gaps. The kind-match seam proves which kinds each chip keeps.

### Other tech decisions

- Add Stash and Inventory kind chips to the Party panel above that Container's Action Slots. Keep authored HUD in the Party panel layout and styles. Place chips with the existing Search and sort controls, in browse.md order: Search, kind chips, sort.
- Keep browse chip state on the Party panel for the Stash and Inventory separately. Domain Inventory and Stash stay the Item owners. Chips do not move Items.
- Treat a chip other than `All` as an active filter, the same way a non-empty search is an active filter. Compact view, miss text, and skipped empty-slot padding all follow that combined filter.
- An Item is visible when it matches the current query and the current chip.
- Compact filtered view is a display of matching Items. Returning to `All` with empty search returns to the positional Action Slot layout, including empty placement slots and gaps.
- Sort continues to rearrange the whole Container, including hidden Items. Compact view then shows the remaining matches in Action Slot order.
- Reset chips to `All` when the Party panel closes, beside the existing search and sort reset.
- Search stays TAC-41. Sort stays TAC-42. TAC-43 must not change search match rules or sort order rules.
- No ADR. Single-select kind chips, Orbs covering the three Orb kinds, compact filtered view, and independent Container chips are already written in `browse.md`.
- No ticket split.

## BDD Given-When-Then test cases

Keep the ticket cases. Added cases cover browse.md chip rules: compact view, restore positional layout, search AND chip, independent Stash versus Inventory chips, clicking `All` or clicking the active chip again, Orbs covering Ability Orb, Support Orb, and Passive Orb, and interaction with sort.

Ticket cases:

1. Given a Stash with Equipment and Orbs, when the player selects Equipment, then only Equipment remains visible in the Stash.
2. Given an Inventory with Consumables and Equipment, when the player selects Consumables, then only Consumables remain visible in the Inventory.
3. Given a Stash with Ability Orbs, Support Orbs, and Passive Orbs, when the player selects Orbs, then all three Orb kinds remain visible.
4. Given Orbs selected and the query fire, when both are active, then only Orbs whose displayed properties match fire remain visible.
5. Given Equipment selected, when the player clicks Equipment again, then the Container returns to All.
6. Given a Stash filtered to Equipment, when the player opens Inventory, then the Inventory chip stays All.

Added browse.md cases:

7. Given the Party panel, when it opens, then the Stash chips show All, Equipment, Consumables, and Orbs, with All selected.
8. Given the Party panel, when it opens, then the Inventory chips show All, Equipment, Consumables, and Orbs, with All selected.
9. Given a Stash with Equipment, Consumables, and Orbs, when the player selects Orbs, then Equipment and Consumables are hidden.
10. Given Equipment selected and a search that matches a Consumable, when both are active, then that Consumable is hidden.
11. Given a search that matches an Equipment Item, when the player selects Consumables, then that Equipment Item is hidden.
12. Given Equipment selected and a search that still matches some Equipment, when the player clicks All, then every Item that still matches the search remains visible.
13. Given All already selected, when the player clicks All, then the Container stays on All.
14. Given Equipment selected, when the player selects Consumables, then only Consumables remain visible.
15. Given a Stash with matching and non-matching Items and empty Action Slots, when Equipment is selected, then the Stash shows matching Items in a compact view with no empty placement Action Slots.
16. Given an active chip, when matching Items are shown, then those Items stay in their original Action Slots underneath the compact view.
17. Given a chip that hides every Item in a Container that has Items, when that chip is selected, then the Container shows No matching Items.
18. Given an empty Stash, empty search, and All selected, when the Stash is shown, then the Stash keeps its usual empty Action Slots.
19. Given a filtered Inventory with a chip other than All and empty search, when the player returns the chip to All, then the Inventory restores its positional Action Slots and gaps.
20. Given a Stash with Items in the first and fourth Action Slots, when the player selects Equipment and then returns to All, then the Stash restores its positional Action Slots and gaps.
21. Given Equipment selected and an active search, when the player returns the chip to All, then the search compact view stays and the query stays.
22. Given an active search and All selected, when the player selects Equipment, then compact view stays and only Equipment that matches the query remains visible.
23. Given a Stash chip of Equipment, when the player selects Consumables on the Inventory, then the Stash chip stays Equipment.
24. Given an Inventory chip of Orbs, when the player selects Equipment on the Stash, then the Inventory chip stays Orbs.
25. Given a Stash sorted by Name, when the player selects Equipment, then matching Equipment stays in its sorted Action Slot and non-Equipment is hidden.
26. Given Equipment selected, when the player sorts by Name, then Action Slots rearrange and Equipment remains the only visible kind.
27. Given Orbs selected and the query fire, when the player sorts that Container, then Action Slots rearrange and only Orbs whose displayed properties match fire remain visible.
28. Given a sorted and chip-filtered Inventory, when the player returns the chip to All with empty search, then the Inventory restores the sorted positional Action Slots.
29. Given a visible matching Item, when the player hovers or drags it, then tooltip and drag still work.
30. Given Equipment selected on the Stash, when the player takes a matching Stash Item while the Party panel stays open, then the Stash chip stays Equipment.
31. Given Consumables selected on the Inventory, when the player switches the selected Character while the Party panel stays open, then the Inventory chip stays Consumables.
32. Given Stash and Inventory chips other than All, when the player closes the Party panel and opens it again, then both chips are reset to All.

## Design links

- Docs/design/items/browse.md
- Docs/design/items/inventory.md
- Docs/design/items/stash.md
- Docs/design/items/containers.md
- Docs/design/items/prepare.md
- Docs/design/items/loadout.md
- Docs/design/items/README.md
- Docs/design/items/orbs.md
- Docs/design/items/ability-orbs.md
- Docs/design/items/support-orbs.md
- Docs/design/items/passive-orbs.md
- Docs/design/items/tags.md
- Docs/design/combat/action-bar.md — Action Bar does not use Stash and Inventory kind chips
- GLOSSARY.md — Inventory, Stash, Container, Action Slot, Action Button, Item, Equipment, Consumable, Orb, Ability Orb, Support Orb, Passive Orb, Prepare
- Docs/adr/0006-module-ownership.md — Party owns Inventory; Town owns Stash
- Docs/adr/0007-runtime-content-authoring.md — authored Item content stays in Runtime/Content

## Glossary and ADR proposals

Propose text only. Do not edit `GLOSSARY.md` or `Docs/adr/` in Plan. The serialized writer puts accepted updates on this ticket's core branch.

### Glossary

No new glossary terms. Kind chips, `All`, `Equipment`, `Consumables`, `Orbs`, compact view, and `No matching Items` stay ordinary language or UI copy.

Keep the current Item, Equipment, Consumable, Orb, Ability Orb, Support Orb, Passive Orb, Inventory, Stash, Container, and Action Slot definitions. Those already name the kinds the chips filter, and they already record that Inventory and Stash Action Slots are positional.

### ADR

No ADR proposal. Single-select kind chips, Orbs covering Ability Orbs, Support Orbs, and Passive Orbs, compact filtered view, search AND chip, and independent Stash and Inventory chips are the design already written in `browse.md`. Those choices are not a hard-to-reverse surprising trade-off beyond the design doc.

## Ticket split and out-of-scope tickets

No split. Stash chips and Inventory chips share one chip, match, compact-view, search-AND, and restore rule set. Splitting them would duplicate the same browse work.

TAC-43 stays in Plan with the scope above.

Already separate:

- TAC-38 Arrange Inventory and Stash Action Slots — Done. Positional layout is on live `main`.
- TAC-41 Search Stash and Inventory Items — Done. Search is on live `main`.
- TAC-42 Sort Stash and Inventory Action Slots — Done. Sort is on live `main`.
- TAC-40 Browse Stash and Inventory — parent Epic. Do not work TAC-40.
- TAC-50 and TAC-51 — other tickets. Do not start them.

Also out of scope, with no new tickets:

- Loadout, Action Bar, Ability Library, Support Container, and Shop kind chips
- Multi-select chips or per-Orb-kind chips
- Ration content and a Ration chip
- Stack splitting
- Shop buy and sell
- Changing search match rules or sort order rules

## Impediment

None. Acceptance criteria, planned tests, design links, and domain terms are clear enough without grilling.

TAC-38, TAC-41 search, and TAC-42 sort are Done and on live `main`. Plan approval is still required before Implement.
