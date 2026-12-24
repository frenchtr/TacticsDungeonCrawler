# Plan: TAC-41 Search Stash and Inventory Items

Cloud Agent: https://cursor.com/agents/bc-8b60d5b9-33b3-5456-a309-165c28faf10f

Parent: TAC-40 Browse Stash and Inventory

Ticket: TAC-41 Search Stash and Inventory Items

Plan revised Wednesday 23 Dec 2026, after live Jira, git, and GitHub checks. Recheck those before Implement.

Previous Plan: comments 10396 and 10397, commit `a3f85ca9d5c6fbcdcc5472a789621fdfae5d7a15`. This revision keeps the same spec, seams, BDD cases, PR target, and no-split decision. It updates live facts after TAC-38 landed and after later occupancy and Mana design changes on `main`.

## Live verification

Checked Wednesday 23 Dec 2026, 23:30 PT:

- TAC-41 is Plan, unflagged, and unassigned. It is blocked by TAC-38 and blocks TAC-43.
- TAC-38 is Done. TAC-38 PR #90 merged as `508266d1`. Later `main` commits `#96` and `#97` deepened occupancy so Inventory and Stash own growable positional `Container` Action Slots.
- Live `main` is at `d6a4c76f772a542bb75f9cd87d39f3f73890f0cf` (`Document Mana as a carrying Combat Resource. (#102)`).
- This core branch `cursor/tac-41-ticket-agent-474e` has been merged with that live `main`.
- On live `main`, `Inventory` and `Stash` own growable positional Action Slots. Empty slots stay empty. `Inventory.ItemAt`, `Stash.ItemAt`, `SlotCount`, and gap restore after refresh are covered by `PositionalInventoryStashActionSlotTests` and `PositionalInventoryStashContainerTests`.
- `PartyLoadoutView.RebuildStash` and `RebuildInventory` walk those positional Action Slots, including empty placement slots. There is still no Stash or Inventory search box.
- Party panel Stash and Inventory columns live in `CombatHud.uxml` as `build-stash-column` and `build-inventory-column`. Search boxes belong above those Containers' Action Slots.
- Item hover text still comes from `LoadoutInspector`. Equipment and Consumable tooltips can include `Compared with` lines. Ability Orb tooltips show granted Ability name, description, Range, AoE, Cooldown, and Support Orb link count. Current tooltips do not show Ability Tags, Support Orb Requires or forbidden Tags, or Mana costs.
- `Docs/design/items/browse.md` now names Mana costs as not searchable, alongside stat values, Action Point costs, and Support Orb link count.
- Glossary already records that Inventory and Stash Action Slots are positional.
- PR target remains `main`. Combined TAC-23 work is already on `main`. No TAC-41 pull request exists.
- Open PRs #99 and #100 are Hidden Condition rename and Orb authoring docs. Neither is TAC-41.
- TAC-42 is Implement. TAC-43 remains To Do and blocked by TAC-41. Do not start TAC-43.

## Implement gate

TAC-38 positional Inventory and Stash Action Slots are on live `main`. The earlier layout gate is open.

Implement still starts only after Plan approval. Moving TAC-41 from Plan to Implement is that approval.

Before Implement, recheck live `main`. If Inventory and Stash no longer keep positional Action Slots and gaps, stop. Do not invent a missing layout. Do not implement search against compacted template-count lists.

## Spec

### Problem Statement

As a player browsing Items, the Stash and Inventory have no search. Finding a named Item, a Slot, a Description, or a tooltip stat name such as Speed means scanning every Action Slot. Those Containers keep positional Action Slots and gaps, so a long list is harder to scan by eye. The player needs to type a query and see matching Items as they type, then clear the query and get the same arrangement back.

### Solution

Each of the Stash and the Inventory gets its own search box with the placeholder `Search`, sitting on the Party panel above that Container's Action Slots. Search is live. It ignores case and leading or trailing spaces. The whole typed string is one query. A blank or whitespace-only box is an empty search.

Search matches the hovered Item's displayed tooltip properties: Name, Slot, Description, stat names the tooltip shows, granted Ability name and description, current Ability Tags the tooltip shows, Support Orb Requires and forbidden Tags the tooltip shows, Passive Orb trigger and effect names, and other tooltip stat names such as Range, AoE, or Cooldown. Stat values, Action Point costs, Mana costs, and Support Orb link count are not searchable. A number that is part of a name or description can still match. Comparison text, and any other tooltip line that describes something other than the hovered Item, stays out of search.

While search is active, that Container shows matching Items in a compact view with no empty placement Action Slots. Search hides non-matching Items. It does not move Items. A Container that has Items, but whose search hides all of them, shows `No matching Items`. Clearing search restores that Container's positional Action Slot layout, including gaps. Stash search does not change Inventory search, and Inventory search does not change Stash search.

### User Stories

1. As a player browsing the Stash, I want a search box with the placeholder `Search`, so that I can type a query for Stash Items.
2. As a player browsing the Inventory, I want a search box with the placeholder `Search`, so that I can type a query for Inventory Items.
3. As a player typing in the Stash search box, I want matching Stash Items to appear as I type, so that I do not have to submit the query.
4. As a player typing in the Inventory search box, I want matching Inventory Items to appear as I type, so that I do not have to submit the query.
5. As a player searching, I want case and surrounding spaces ignored, so that `Sword` and ` sword ` find Iron Sword.
6. As a player searching, I want the whole typed string treated as one query, so that spaces inside the query stay part of that query.
7. As a player clearing the box, or typing only spaces, I want that Container to treat the search as empty, so that every Item is shown again.
8. As a player searching `sword`, I want Iron Sword to remain visible when its Name matches, so that name search works.
9. As a player searching a Slot name, I want Items whose tooltip shows that Slot to remain visible, so that I can find weapons or armor by Slot.
10. As a player searching a Description word, I want Items whose tooltip Description contains that word to remain visible.
11. As a player searching `Speed`, I want Items whose tooltip shows a Speed property to remain visible, so that I can find Items by stat name.
12. As a player searching a granted Ability name or description, I want the Ability Orb that grants it to remain visible.
13. As a player searching a current Ability Tag the tooltip shows, I want matching Ability Orbs to remain visible.
14. As a player searching a Support Orb Requires or forbidden Tag the tooltip shows, I want that Support Orb to remain visible.
15. As a player searching a Passive Orb trigger or effect name, I want that Passive Orb to remain visible.
16. As a player searching Range, AoE, or Cooldown, I want Items whose tooltip shows that stat name to remain visible.
17. As a player searching a stat value such as `2`, I want an Item hidden when `2` is only a stat value, so that values are not search keys.
18. As a player searching a number that is part of a Name or Description, I want that Item to remain visible, so that name and description numbers still match.
19. As a player searching an Action Point cost, a Mana cost, or a Support Orb link count, I want those numbers not to keep an Item visible by themselves.
20. As a player comparing Equipment, I want comparison text and other tooltip lines about a different Item kept out of search, so that the hovered Item is what matches.
21. As a player with an active search, I want matching Items shown in a compact view with no empty placement Action Slots, so that matches are easy to scan.
22. As a player with an active search, I want non-matching Items hidden without moving any Item, so that my arrangement is unchanged underneath.
23. As a player whose search matches no Items in a Container that has Items, I want that Container to show `No matching Items`, so that a miss is readable.
24. As a player looking at an empty Container with empty search, I want the usual empty Action Slots to remain, so that an empty Container is not a search miss.
25. As a player clearing search, I want that Container to restore its positional Action Slots and gaps, so that my arrangement returns.
26. As a player searching the Stash, I want Inventory search left alone, so that each Container keeps its own query.
27. As a player searching the Inventory, I want Stash search left alone, so that each Container keeps its own query.
28. As a player acting on a visible match, I want drag, tooltip, Default Action, context menu, and other current Item actions to keep working.
29. As a player taking or moving Items while the Party panel stays open, I want the current queries to stay, so that browse state survives those actions.
30. As a player switching the selected Character while the Party panel stays open, I want both queries to stay.
31. As a player closing the Party panel, I want both Containers' search reset, so that the next open starts clean.
32. As a player opening the Party panel, I want both search boxes unfocused, so that the keyboard is not captured by search.
33. As a player with a focused search box, I want that box to own the keyboard, so that typing goes into the query.
34. As a player pressing Escape in a focused search box, I want the first Escape to clear that query, the next to leave the box, and the next to close the Party panel.
35. As a later kind-chip ticket, I want search to remain an independent query, so that TAC-43 can require an Item to match both the query and the chip.

### Implementation Decisions

- Search is a Party-panel browse control on the Stash and on the Inventory. Loadout Containers, the Action Bar, Ability Orb Support Containers, and later Shop screens do not get these search boxes.
- Each Container owns its own query. Changing Stash search does not change Inventory search.
- Search boxes use the placeholder `Search`.
- Search is live: the visible Items update as the query changes.
- Matching ignores case. Leading and trailing spaces are ignored. Internal spaces stay. The whole typed string is one query, not a list of separate words.
- A blank or whitespace-only query is an empty search. Empty search shows every Item in that Container, subject to later TAC-43 chips. Until TAC-43 lands, the kind chip is All.
- Search matches displayed tooltip properties of the hovered Item. The searchable set is the browse.md list, using the lines the Item tooltip actually shows. Later tooltip properties join search when they appear on the Item.
- Searchable displayed properties include Name, Slot, Description, stat names the tooltip shows, granted Ability name and description, current Ability Tags the tooltip shows, Support Orb Requires and forbidden Tags the tooltip shows, Passive Orb trigger and effect names, and other tooltip stat names such as Range, AoE, or Cooldown.
- Stat values, Action Point costs, Mana costs, and Support Orb link count are not searchable. A number that is part of a Name or Description can still match.
- Comparison text, including `Compared with` lines and equipped-Item comparison lines, stays out of search. Any other tooltip line that describes something other than the hovered Item also stays out.
- Passive Orb Tags for browse and search can wait, as the Orb design docs already say.
- An Item matches when the normalized query is a substring of any searchable displayed property.
- Search and chips both apply once TAC-43 exists. TAC-41 implements search. TAC-43 implements chips and the AND with search.
- While search is active, the Container shows matching Items in a compact view. Compact view has no empty placement Action Slots. Search hides; it does not rearrange Container Action Slots.
- Clearing search restores the positional Action Slot layout already on live `main`, including gaps. TAC-41 does not create that layout.
- A Container with no Items and empty search keeps its usual empty Action Slots. A Container that has Items, but whose search hides all of them, shows `No matching Items`.
- Drag, tooltip, Default Action, context menu, and other current Item actions still work on visible Items.
- Browse query state stays while the Party panel is open, including after taking or moving Items and after switching the selected Character. Closing the Party panel resets both Containers.
- Opening the Party panel leaves both search boxes unfocused. A focused search box owns the keyboard. Escape clears that query, then leaves the box, then closes the Party panel.
- Inventory stays usable during Combat. Inventory search stays available whenever the Inventory is shown. Stash search is available only while the Stash is reachable.
- Search does not change holdings counts, Container ownership, or Action Slot contents.
- Current live `main` tooltip text is the starting displayed-property source. Implement must keep search aligned with the tooltip the player actually sees, including comparison lines that must stay excluded.

### Testing Decisions

- Test observable player behavior: which Items stay visible, whether the compact view hides gaps, whether `No matching Items` appears, whether clearing search restores positional Action Slots and gaps, and whether Stash and Inventory queries stay independent.
- Prefer existing PartyLoadoutView seams used by Action Slot tests: construct the Party panel view, drive the player action, then read visible Stash and Inventory contents after refresh.
- Keep a domain or inspector seam for searchable versus non-searchable displayed properties, so stat values, Action Point costs, Mana costs, Support Orb link count, and comparison text can be asserted without relying on compact layout alone.
- Keep tests in EditMode. Search matching and Party panel visibility can be asserted without Play Mode when the view seam is enough.
- Re-assess these cases at Implement. Write and run automated tests only then.
- Restore tests must use the live positional Inventory and Stash Action Slots, including gaps. Do not treat compacted template-count lists as that layout.

### Out of Scope

- TAC-38 positional Inventory and Stash Action Slots, gaps, stacks, and placement. TAC-41 consumes that landed layout.
- TAC-42 sort. Sort rearranges Action Slots. Search does not.
- TAC-43 kind chips, including the rule that search and the selected chip both apply.
- Loadout, Action Bar, Ability Library, Support Container, and Shop browse controls.
- Changing tooltip content except where search must ignore comparison text and other lines about a different Item.
- Passive Orb Tags for browse and search.
- Stack splitting, Rations, Shop buy and sell, and persistence of browse state across Party panel close.
- Implementing Mana, Mana Items, or Mana tooltip lines. Search only ignores Mana costs if a tooltip later shows them.

### Further Notes

Current live `main` behavior this ticket sits on:

- Inventory and Stash own growable positional `Container` Action Slots. Empty slots stay empty after refresh.
- PartyLoadoutView rebuilds Stash and Inventory by walking `SlotCount` and `ItemAt`, then padding visible empty Action Slots.
- Item tooltips currently come from LoadoutInspector. Equipment and Consumable tooltips can include comparison lines when a worn Item is present. Those comparison lines must stay out of search.
- Ability Orb tooltips currently show granted Ability name, description, Range, AoE, Cooldown, and Support Orb link count. Support Orb link count is not searchable. Ability Tags, Support Orb Requires / forbidden Tags, and Mana costs join the match or exclusion rules when the tooltip shows them.
- Search boxes sit on the Party panel above each Container's Action Slots, in `build-stash-column` and `build-inventory-column`.

## Tech decisions

### PR target branch

`main`

Do not target `cursor/tac-23-action-slots-8ca0`.

Why:

- Factory default PR target is `main`.
- Combined TAC-23 PR #86 already merged that integration branch into `main`.
- TAC-38 PR #90 and later occupancy work `#96` and `#97` are on live `main`.
- `factory-config.tac.md` names an integration branch only when related tickets must be tested together. Remaining browse work can land on `main`.
- Pull requests into `main` run CI. Pull requests into an integration branch do not.

If a later named integration branch appears and has not merged to `main`, Implement must reconfirm the TAC-41 PR target before opening the PR. As of this Plan, no such branch exists.

### Ticket core branch name

`cursor/tac-41-ticket-agent-474e`

Originally created from `main` at `9e7531b136ebaebec91e3eb73ac78a2f9a4b6455`. This revision merged live `main` at `d6a4c76f772a542bb75f9cd87d39f3f73890f0cf`. Recheck `main` again before Implement.

### Test seams

Plan approval covers these seams. Implement does not ask again.

1. **PartyLoadoutView search and refresh.** Highest player seam, already used by `PositionalInventoryStashActionSlotTests`, `PositionalLoadoutActionSlotTests`, `OccupiedActionSlotSwapTests`, and other Party panel EditMode tests. Drive Stash and Inventory search through the Party panel, then read visible Items, compact view, `No matching Items`, and restored positional Action Slots after refresh.
2. **Displayed-property search match.** Seam for live matching rules: case, surrounding spaces, whole-string query, searchable tooltip fields, and non-searchable stat values, Action Point costs, Mana costs, Support Orb link count, and comparison text. Prefer the same displayed tooltip properties the Party panel hover uses.

Use both. The view seam proves the player sees search, compact results, miss text, independent queries, and restored gaps. The displayed-property seam proves what a query is allowed to match.

### Other tech decisions

- Search restore tests use the live positional Inventory and Stash Action Slot indices and gaps.
- Keep browse query state on the Party panel for the Stash and Inventory separately. Domain Inventory and Stash stay the Item owners. Search does not move Items.
- Compact filtered view is a display of matching Items. Clearing search returns to the positional Action Slot layout, including empty placement slots and gaps.
- Kind chips stay TAC-43. Until then, search behaves as if All is selected.
- Sort stays TAC-42. Search must not rearrange Action Slots.
- No ADR. Matching displayed tooltip properties, compact filtered view, and independent Container queries are already written in `browse.md`.
- No ticket split.

## BDD Given-When-Then test cases

Keep the ticket cases. Added cases cover browse.md search rules: live search, case and surrounding spaces, whole-string query, searchable versus non-searchable tooltip fields, compact filtered view, `No matching Items`, independent Stash versus Inventory queries, and clearing search restoring positional Action Slots and gaps.

Ticket cases:

1. Given a Stash with Iron Sword, when the player types sword, then Iron Sword remains visible.
2. Given an Inventory Item whose tooltip shows Speed, when the player types Speed, then that Item remains visible.
3. Given an Item whose only match would be a stat value of 2, when the player types 2, then that Item is hidden unless 2 appears in its name or description.
4. Given a search that matches no Stash Items, when the query is entered, then the Stash shows No matching Items.
5. Given a filtered Inventory, when the player clears the search, then the Inventory restores its positional Action Slots and gaps.

Added browse.md cases:

6. Given a Stash search box, when the Party panel is shown, then the box placeholder is Search.
7. Given an Inventory search box, when the Party panel is shown, then the box placeholder is Search.
8. Given a Stash with Iron Sword, when the player types sword without submitting, then Iron Sword remains visible as the query changes.
9. Given a Stash with Iron Sword, when the player types SWORD, then Iron Sword remains visible.
10. Given a Stash with Iron Sword, when the player types ` sword `, then Iron Sword remains visible.
11. Given a Stash with Iron Sword, when the player types iron sword, then Iron Sword remains visible as one whole-string query.
12. Given a Stash with Iron Sword, when the player types sword iron, then Iron Sword is hidden because the whole typed string is one query.
13. Given an active Stash search, when the player clears the box or types only spaces, then the Stash search is empty and every Stash Item is shown.
14. Given an Inventory Item whose tooltip shows Slot weapon, when the player types weapon, then that Item remains visible.
15. Given an Item whose Description contains Bleed, when the player types Bleed, then that Item remains visible.
16. Given an Ability Orb whose tooltip shows granted Ability Fireball, when the player types Fireball, then that Ability Orb remains visible.
17. Given a Passive Orb whose tooltip shows a trigger or effect name, when the player types that name, then that Passive Orb remains visible.
18. Given an Item whose tooltip shows Range, when the player types Range, then that Item remains visible.
19. Given a Consumable whose tooltip shows an Action Point cost of 1, when the player types 1 and 1 is not in its name or description, then that Consumable is hidden.
20. Given an Ability Orb whose tooltip shows Support Orb link count, when the player searches that count and the count is not in its name or description, then that Ability Orb is hidden.
21. Given a hovered Equipment tooltip that includes comparison text naming another Item, when the player searches a word that appears only in the comparison text, then the hovered Item is hidden.
22. Given a Stash with matching and non-matching Items and empty Action Slots, when search is active, then the Stash shows matching Items in a compact view with no empty placement Action Slots.
23. Given an active search, when matching Items are shown, then those Items stay in their original Action Slots underneath the compact view.
24. Given an Inventory search that matches no Inventory Items, when the query is entered, then the Inventory shows No matching Items.
25. Given an empty Stash and empty search, when the Stash is shown, then the Stash keeps its usual empty Action Slots.
26. Given a Stash with Items in the first and fourth Action Slots, when the player searches and then clears the search, then the Stash restores its positional Action Slots and gaps.
27. Given a Stash search for sword, when the player types potion in the Inventory search, then the Stash query stays sword.
28. Given an Inventory search for potion, when the player types sword in the Stash search, then the Inventory query stays potion.
29. Given a visible matching Item, when the player hovers or drags it, then tooltip and drag still work.
30. Given an active Stash search, when the player takes a matching Stash Item while the Party panel stays open, then the Stash query stays.
31. Given an active Inventory search, when the player switches the selected Character while the Party panel stays open, then the Inventory query stays.
32. Given active Stash and Inventory searches, when the player closes the Party panel and opens it again, then both queries are reset.
33. Given the Party panel opening, when it is shown, then both search boxes are unfocused.
34. Given a focused Stash search with a query, when the player presses Escape, then that query is cleared.
35. Given a focused empty Stash search, when the player presses Escape, then the box loses focus.
36. Given the Party panel open and no search box focused, when the player presses Escape, then the Party panel closes.

When Ability Tags or Support Orb Requires and forbidden Tags are shown on the tooltip, add:

37. Given an Ability Orb whose tooltip shows Tag Projectile, when the player types Projectile, then that Ability Orb remains visible.
38. Given a Support Orb whose tooltip shows a Requires or forbidden Tag, when the player types that Tag, then that Support Orb remains visible.

When a tooltip shows a Mana cost, add:

39. Given an Item whose tooltip shows a Mana cost, when the player searches that cost and the cost is not in its name or description, then that Item is hidden.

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
- Docs/design/combat/action-bar.md — Action Bar does not use Stash and Inventory search
- Docs/design/combat/mana.md — Mana costs are not searchable when a tooltip shows them
- GLOSSARY.md — Inventory, Stash, Container, Action Slot, Action Button, Item, Equipment, Consumable, Orb, Ability Orb, Support Orb, Passive Orb, Ability, Tag, Requires, Prepare, Mana
- Docs/adr/0006-module-ownership.md — Party owns Inventory; Town owns Stash
- Docs/adr/0007-runtime-content-authoring.md — authored Item content stays in Runtime/Content
- Docs/adr/0010-mana-carries-like-health.md — Mana is a carrying Combat Resource; TAC-41 does not implement Mana

## Glossary and ADR proposals

Propose text only. Do not edit `GLOSSARY.md` or `Docs/adr/` in Plan. The serialized writer puts accepted updates on this ticket's core branch.

### Glossary

No new glossary terms. Search, query, compact view, and `No matching Items` stay ordinary language or UI copy.

Keep the current Inventory, Stash, Container, and Action Slot definitions. Glossary already records that Inventory and Stash Action Slots are positional.

### ADR

No ADR proposal. Search matching displayed tooltip properties, compact filtered view, and independent Stash and Inventory queries are the design already written in `browse.md`. Those choices are not a hard-to-reverse surprising trade-off beyond the design doc.

## Ticket split and out-of-scope tickets

No split. Stash search and Inventory search share one query, match, compact-view, and restore rule set. Splitting them would duplicate the same browse work.

TAC-41 stays in Plan with the scope above.

Already separate:

- TAC-38 Arrange Inventory and Stash Action Slots — Done. Positional layout is on live `main`.
- TAC-42 Sort Stash and Inventory Action Slots — Implement
- TAC-43 Filter Stash and Inventory by kind — blocked by TAC-38 and TAC-41

Also out of scope, with no new tickets:

- Loadout, Action Bar, Ability Library, Support Container, and Shop search
- Passive Orb Tags for browse and search
- Stack splitting
- Ration content
- Shop buy and sell
- Mana implementation

## Impediment

None. Acceptance criteria, design links, and domain terms are clear enough without grilling.

TAC-38 is Done and positional Inventory and Stash Action Slots are on live `main`. Plan approval is still required before Implement.
