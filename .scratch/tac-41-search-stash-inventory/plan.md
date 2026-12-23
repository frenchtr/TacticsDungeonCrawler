# Plan: TAC-41 Search Stash and Inventory Items

Cloud Agent: https://cursor.com/agents/bc-5e59bfbe-280a-505f-98ac-9e08b554acbf

Parent: TAC-40 Browse Stash and Inventory

Ticket: TAC-41 Search Stash and Inventory Items

Plan written Wednesday 23 Dec 2026, after live Jira, git, and GitHub checks. Recheck those before Implement.

## Live verification

Checked Wednesday 23 Dec 2026:

- TAC-41 is Plan, unflagged, and unassigned. It is blocked by TAC-38 and blocks TAC-43.
- TAC-38 is Implement, not Done. Unflagged. Unassigned.
- TAC-38 branch `cursor/tac-38-inventory-stash-slots` is still at `8dcfacd0923dcfcbe271a9626600a1a62d9f41c7`. The only unique file versus its parent `7fd28796` is `.scratch/tac-38-arrange-inventory-stash-slots/plan.md`. There is no TAC-38 pull request.
- Combined TAC-23 PR #86 merged to `main` at `9e7531b136ebaebec91e3eb73ac78a2f9a4b6455`. The PR body lists TAC-38 as not included.
- Live `main` and this core branch are at `9e7531b136ebaebec91e3eb73ac78a2f9a4b6455`.
- On live `main`, `Inventory` and `Stash` still store template counts. They do not use `PositionalActionSlots`. `PositionalActionSlots` is used by Loadout and Ability Orb Support Containers only.
- Party panel Stash and Inventory currently list unique templates with counts. Inventory pads empty tiles without Action Slot indices. Stash shows occupied tiles only. There is no Stash or Inventory search box.
- Old integration branch `cursor/tac-23-action-slots-8ca0` is still at `7fd28796` and is no longer the right PR target now that #86 merged.
- Open PRs #88 (TAC-25 Plan file) and #68 (killed Character / Recruit) both target `main`. Neither is TAC-38 or TAC-41.

## Implement gate

Plan can be approved while TAC-38 is unfinished. **Implement cannot start until TAC-38 positional Inventory and Stash Action Slots actually land.**

TAC-41 acceptance includes restoring that Container's positional Action Slots and gaps after clearing search. That layout does not exist on live `main`. Do not invent it. Do not implement TAC-38 inside TAC-41. Do not implement search against the current compacted template-count lists.

Implement starts only after all of these are true:

- TAC-38 is Done because its PR merged to the named target.
- Live code for Inventory and Stash uses positional Action Slots, including empty gaps.
- This TAC-41 core branch has been updated from the branch that contains that TAC-38 work.

If TAC-38 is still Implement, or Inventory and Stash still store template counts, stop. Do not guess the missing layout.

## Spec

### Problem Statement

As a player browsing Items, the Stash and Inventory have no search. Finding a named Item, a Slot, a Description, or a tooltip stat name such as Speed means scanning every Action Slot. After TAC-38, those Containers keep positional Action Slots and gaps, so a long list is harder to scan by eye. The player needs to type a query and see matching Items as they type, then clear the query and get the same arrangement back.

### Solution

Each of the Stash and the Inventory gets its own search box with the placeholder `Search`, sitting on the Party panel above that Container's Action Slots. Search is live. It ignores case and leading or trailing spaces. The whole typed string is one query. A blank or whitespace-only box is an empty search.

Search matches the hovered Item's displayed tooltip properties: Name, Slot, Description, stat names the tooltip shows, granted Ability name and description, current Ability Tags the tooltip shows, Support Orb Requires and forbidden Tags the tooltip shows, Passive Orb trigger and effect names, and other tooltip stat names such as Range, AoE, or Cooldown. Stat values, Action Point costs, and Support Orb link count are not searchable. A number that is part of a name or description can still match. Comparison text, and any other tooltip line that describes something other than the hovered Item, stays out of search.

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
19. As a player searching an Action Point cost or Support Orb link count, I want those numbers not to keep an Item visible by themselves.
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
- Stat values, Action Point costs, and Support Orb link count are not searchable. A number that is part of a Name or Description can still match.
- Comparison text, including `Compared with` lines and equipped-Item comparison lines, stays out of search. Any other tooltip line that describes something other than the hovered Item also stays out.
- Passive Orb Tags for browse and search can wait, as the Orb design docs already say.
- An Item matches when the normalized query is a substring of any searchable displayed property.
- Search and chips both apply once TAC-43 exists. TAC-41 implements search. TAC-43 implements chips and the AND with search.
- While search is active, the Container shows matching Items in a compact view. Compact view has no empty placement Action Slots. Search hides; it does not rearrange Container Action Slots.
- Clearing search restores the positional Action Slot layout TAC-38 lands, including gaps. TAC-41 does not create that layout.
- A Container with no Items and empty search keeps its usual empty Action Slots. A Container that has Items, but whose search hides all of them, shows `No matching Items`.
- Drag, tooltip, Default Action, context menu, and other current Item actions still work on visible Items.
- Browse query state stays while the Party panel is open, including after taking or moving Items and after switching the selected Character. Closing the Party panel resets both Containers.
- Opening the Party panel leaves both search boxes unfocused. A focused search box owns the keyboard. Escape clears that query, then leaves the box, then closes the Party panel.
- Inventory stays usable during Combat. Inventory search stays available whenever the Inventory is shown. Stash search is available only while the Stash is reachable.
- Search does not change holdings counts, Container ownership, or Action Slot contents.
- Current live `main` tooltip text is the starting displayed-property source. Implement must keep search aligned with the tooltip the player actually sees after TAC-38, including comparison lines that must stay excluded.

### Testing Decisions

- Test observable player behavior: which Items stay visible, whether the compact view hides gaps, whether `No matching Items` appears, whether clearing search restores positional Action Slots and gaps, and whether Stash and Inventory queries stay independent.
- Prefer existing PartyLoadoutView seams used by Action Slot tests: construct the Party panel view, drive the player action, then read visible Stash and Inventory contents after refresh.
- Keep a domain or inspector seam for searchable versus non-searchable displayed properties, so stat values, Action Point costs, Support Orb link count, and comparison text can be asserted without relying on compact layout alone.
- Keep tests in EditMode. Search matching and Party panel visibility can be asserted without Play Mode when the view seam is enough.
- Re-assess these cases at Implement, after TAC-38 has landed. Write and run automated tests only then.
- Do not write tests that treat the current template-count Stash and Inventory lists as the positional layout search must restore.

### Out of Scope

- TAC-38 positional Inventory and Stash Action Slots, gaps, stacks, and placement. TAC-41 consumes that layout after it lands.
- TAC-42 sort. Sort rearranges Action Slots. Search does not.
- TAC-43 kind chips, including the rule that search and the selected chip both apply.
- Loadout, Action Bar, Ability Library, Support Container, and Shop browse controls.
- Changing tooltip content except where search must ignore comparison text and other lines about a different Item.
- Passive Orb Tags for browse and search.
- Stack splitting, Rations, Shop buy and sell, and persistence of browse state across Party panel close.
- Implementing search on the current compacted template-count Inventory and Stash.

### Further Notes

Current live `main` behavior this ticket will sit on after TAC-38:

- Inventory and Stash still store template counts and do not use positional Action Slots.
- PartyLoadoutView rebuilds Stash from `Stash.Items` with counts, and Inventory from unique Equipment, Consumable, Passive Orb, Ability Orb, and Support Orb pools.
- Item tooltips currently come from LoadoutInspector. Equipment and Consumable tooltips can include comparison lines when a worn Item is present. Those comparison lines must stay out of search.
- Ability Orb tooltips currently show granted Ability name, description, Range, AoE, Cooldown, and Support Orb link count. Support Orb link count is not searchable. Ability Tags and Support Orb Requires / forbidden Tags join search when the tooltip shows them.

## Tech decisions

### PR target branch

`main`

Do not target `cursor/tac-23-action-slots-8ca0`.

Why:

- Factory default PR target is `main`.
- Combined TAC-23 PR #86 already merged that integration branch into `main` at `9e7531b136ebaebec91e3eb73ac78a2f9a4b6455`.
- Live `main` now contains TAC-24 through TAC-33 Action Slot work. The old integration branch is stale at `7fd28796`.
- `factory-config.tac.md` names an integration branch only when related tickets must be tested together. After #86, remaining work can land on `main`.
- Pull requests into `main` run CI. Pull requests into an integration branch do not.
- TAC-38's posted Plan still named the old integration branch. That Plan was written before #86 merged. TAC-41 confirms the target from live `main`.

If TAC-38 later lands on a newly named integration branch that has not merged to `main`, Implement must reconfirm the TAC-41 PR target before opening the PR. As of this Plan, no such branch exists.

### Ticket core branch name

`cursor/tac-41-ticket-agent-474e`

Created from live `main` at `9e7531b136ebaebec91e3eb73ac78a2f9a4b6455`. After TAC-38 lands, update this core branch from the branch that contains TAC-38 before Implement.

### Test seams

Plan approval covers these seams. Implement does not ask again.

1. **PartyLoadoutView search and refresh.** Highest player seam, already used by `PositionalLoadoutActionSlotTests`, `OccupiedActionSlotSwapTests`, and other Party panel EditMode tests. After TAC-38, drive Stash and Inventory search through the Party panel, then read visible Items, compact view, `No matching Items`, and restored positional Action Slots after refresh.
2. **Displayed-property search match.** Seam for live matching rules: case, surrounding spaces, whole-string query, searchable tooltip fields, and non-searchable stat values, Action Point costs, Support Orb link count, and comparison text. Prefer the same displayed tooltip properties the Party panel hover uses.

Use both. The view seam proves the player sees search, compact results, miss text, independent queries, and restored gaps. The displayed-property seam proves what a query is allowed to match.

### Other tech decisions

- Implement TAC-41 only after TAC-38 positional Inventory and Stash Action Slots exist. Search restore tests need real Action Slot indices and gaps.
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
- GLOSSARY.md — Inventory, Stash, Container, Action Slot, Action Button, Item, Equipment, Consumable, Orb, Ability Orb, Support Orb, Passive Orb, Ability, Tag, Requires, Prepare
- Docs/adr/0006-module-ownership.md — Party owns Inventory; Town owns Stash
- Docs/adr/0007-runtime-content-authoring.md — authored Item content stays in Runtime/Content

## Glossary and ADR proposals

Propose text only. Do not edit `GLOSSARY.md` or `Docs/adr/` in Plan. The serialized writer puts accepted updates on this ticket's core branch.

### Glossary

No new glossary terms. Search, query, compact view, and `No matching Items` stay ordinary language or UI copy.

Keep the current Inventory, Stash, Container, and Action Slot definitions. TAC-38 already proposed adding that Inventory and Stash Action Slots are positional. TAC-41 does not repeat that proposal.

### ADR

No ADR proposal. Search matching displayed tooltip properties, compact filtered view, and independent Stash and Inventory queries are the design already written in `browse.md`. Those choices are not a hard-to-reverse surprising trade-off beyond the design doc.

## Ticket split and out-of-scope tickets

No split. Stash search and Inventory search share one query, match, compact-view, and restore rule set. Splitting them would duplicate the same browse work.

TAC-41 stays in Plan with the scope above.

Already separate:

- TAC-38 Arrange Inventory and Stash Action Slots — blocker. Implement cannot start until this lands.
- TAC-42 Sort Stash and Inventory Action Slots
- TAC-43 Filter Stash and Inventory by kind — blocked by TAC-38 and TAC-41

Also out of scope, with no new tickets:

- Loadout, Action Bar, Ability Library, Support Container, and Shop search
- Passive Orb Tags for browse and search
- Stack splitting
- Ration content
- Shop buy and sell

## Impediment

None for writing this Plan. Acceptance criteria, design links, and domain terms are clear enough without grilling.

Implement remains gated on TAC-38. That is an Implement gate, not a Plan impediment. Do not Flag TAC-41 for writing this Plan.
