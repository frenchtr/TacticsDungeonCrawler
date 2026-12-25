# Plan: TAC-53 Show the BH1 paperdoll and side-by-side Stash and Inventory

Ticket: [TAC-53](https://frenchtr.atlassian.net/browse/TAC-53)
Cloud Agent: https://cursor.com/agents/bc-9bd1dfa7-84e3-5624-a515-68bb1cc694ff
Status at Plan time: Plan
Blocked by: none
Blocks: TAC-54, TAC-55

This Plan is the Implement contract. Automated tests are written in Implement, not here.

Plan written Thursday 24 Dec 2026, 5:25 PM PT, after live Jira, git, and GitHub checks. Recheck those before Implement.

## Live verification

Checked Thursday 24 Dec 2026, 5:25 PM PT:

- TAC-53 is Plan, unflagged, and unassigned. Story. Blocks TAC-54 and TAC-55.
- TAC-54 Finish Prepare seats, short Party, and Embark is To Do and blocked by TAC-53.
- TAC-55 Apply Party overlay rules at Outset, Campsite, and Combat is To Do and blocked by TAC-53.
- Live `main` is `4a6f6e16da768015a0b5cbaae2fad1d6cd2b1f38` (`TAC-48: Plan Restore Mana with a Consumable (#112)`). Prepare and Party IA landed as PR #113, merge `b6fc10f9`.
- This core branch `cursor/tac-53-bh1-paperdoll-stash-inventory-94ff` is at that same `main` SHA.
- Open GitHub PRs: #115 TAC-48 Restore Mana with a Consumable, and #114 TAC-50 Leave missing Health after Campsite Rest. Neither is TAC-53. Recheck `main` before Implement.
- BH1 does not appear in the repository. The IA commit says layout options stay outside the repository. The ticket description plus `Docs/design/prepare-party.md` are the approved BH1 layout.
- Where `Docs/design/items/browse.md` still describes two sort dropdowns, Prepare and Party IA is the source of truth: one sort control that opens Name or Kind and Ascending or Descending.
- Current `PartyLoadoutView` still has separate sort key and direction dropdowns.

TAC-53 can proceed. Implement still waits for Plan approval.

## Implement gate

Implement starts only after Plan approval. Moving TAC-53 from Plan to Implement is that approval.

Before Implement, recheck live `main`. If TAC-48 or TAC-50 has merged, merge live `main` onto the core branch before writing tests. Do not start TAC-54 or TAC-55.

## Spec

### Problem Statement

On **Prepare** and **Party**, the selected **Character** still reads as a stacked sheet: identity and **Health** / **Mana** at the top, unlabeled **Equipment** tiles, **Ability Orbs** with Support **Action Slots**, **Passive Orbs**, then a separate **Ability Library** column. **Prepare** stacks **Stash** above **Inventory**. Each bag still has two sort dropdowns. The player cannot yet read the selected **Character** as the approved BH1 paperdoll, or pack from **Stash** and **Inventory** side by side, while the current **Action Button** rules keep working.

### Solution

Selecting a **Character** on **Prepare** or **Party** shows the BH1 paperdoll **Loadout**. The paperdoll reads top to bottom: name, a **Character**-model placeholder, named Weapon, Armor, and Accessory frames, **Ability Orbs** with up to 4 Support **Action Slots** only under an equipped **Ability Orb**, **Passive Orbs** in their own row, **Health** and **Mana** at the bottom, **Stats**, and an **Abilities** row whose empty **Action Slots** span the paperdoll width. Empty **Ability Orb** **Action Slots** have no Support sockets.

**Prepare** shows **Stash** and **Inventory** side by side. **Party** shows **Inventory** only. Each bag keeps icon-sized **Action Slots**, search, kind chips, and one sort control that opens Name or Kind and Ascending or Descending. Empty **Action Slots** grow when the player needs more places to put **Items**. **Item**, **Ability**, and **Support Orb** detail stays in tooltips.

The **Action Bar** stays on the HUD below these screens and is not repeated on them. Equip, unequip, drag, Default Action, tooltip, search, filter, sort, and **Combat** **Loadout** lock keep working.

### User Stories

1. As a player on **Prepare**, I want the selected **Character** to read as a paperdoll **Loadout**, so that equipped **Items** sit on the **Character** rather than in another bag.
2. As a player on **Party**, I want the same paperdoll **Loadout**, so that review and outfit use one selected-**Character** sheet.
3. As a player looking at the paperdoll, I want the **Character** name at the top, so that I know whose **Loadout** I am changing.
4. As a player looking at the paperdoll, I want a **Character**-model placeholder, so that the **Loadout** reads as a paperdoll before a finished model exists.
5. As a player looking at **Equipment**, I want named Weapon, Armor, and Accessory frames, with the **Action Slot** inside each frame, so that **Equipment** reads as a **Loadout**.
6. As a player with an equipped **Ability Orb**, I want up to 4 Support **Action Slots** under that **Orb**, so that I can link **Support Orbs** on the paperdoll.
7. As a player looking at an empty **Ability Orb** **Action Slot**, I want no Support sockets, so that Support **Action Slots** appear only for an equipped **Ability Orb**.
8. As a player looking at **Passive Orbs**, I want them in their own row, so that Passives stay distinct from **Ability Orbs**.
9. As a player looking at the paperdoll, I want **Health** and **Mana** at the bottom, so that **Resources** sit with the rest of the selected **Character** sheet.
10. As a player looking at the paperdoll, I want **Stats** on that sheet, so that Power, Toughness, Speed, and the other shown **Stats** stay readable.
11. As a player looking at the paperdoll, I want an **Abilities** row of icon-sized **Action Slots** across the paperdoll width, so that the **Ability Library** sits on the selected **Character** sheet.
12. As a player on **Prepare**, I want **Stash** and **Inventory** side by side, so that I can pack without stacking one bag under the other.
13. As a player on **Party**, I want **Inventory** only, so that the **Stash** stays in **Town**.
14. As a player browsing a bag, I want icon-sized **Action Slots**, so that names and other detail wait for a tooltip.
15. As a player browsing a bag, I want search and kind chips to keep working, so that TAC-41 and TAC-43 browse stays available.
16. As a player browsing a bag, I want one sort control that opens Name or Kind and Ascending or Descending, so that sort matches the Prepare and Party IA.
17. As a player placing **Items**, I want empty **Inventory** and **Stash** **Action Slots** to grow when I need more placement space, so that a bag with no **Item** cap still has empty places to drop.
18. As a player inspecting an **Item**, **Ability**, or **Support Orb**, I want detail in a tooltip, so that the paperdoll and bags stay icon-sized.
19. As a player outfitting, I want equip, unequip, drag, Default Action, tooltip, search, filter, and sort to keep working, so that the layout change does not break current **Action Button** rules.
20. As a player in **Combat**, I want **Loadout** lock to keep preventing **Loadout** changes, so that the paperdoll stays readable and locked.
21. As a player on **Prepare** or **Party**, I want the **Action Bar** to stay on the HUD below those screens, so that shortcuts are not repeated on the paperdoll.
22. As a player opening **Prepare**, I want the current **Character** picker to stay usable, so that I can select a **Character** before TAC-54 finishes **Party** seats.
23. As a player on **Prepare**, I want the current Embark and Return to Title chrome to stay, so that TAC-54 can finish **Prepare** seats, short-**Party** warning, and Embark later.
24. As a player who sorts a bag, I want that sort to keep rearranging that bag's **Action Slots**, so that the one sort control still does TAC-42 work.
25. As a player who searches or filters a bag, I want compact view, `No matching Items`, and restored positional **Action Slots** to keep working, so that browse hide rules stay intact.
26. As a player who closes **Party**, I want search, chips, and sort to reset, so that the next open starts clean.
27. As a player at a **Campsite** or on the post-**Victory** outfit beat, I want the same paperdoll and **Inventory**-only bags, so that the shared **Party** surface stays one layout.
28. As a developer, I want authored HUD in `CombatHud.uxml` and `CombatHud.uss`, so that the BH1 layout can be inspected and tuned without hunting generated chrome.

### Implementation Decisions

BH1 source of truth:

- BH1 is not in the repository. Layout options stayed outside the repository. The approved BH1 layout is the TAC-53 description plus `Docs/design/prepare-party.md`.
- World of Warcraft is the default interaction model except where this game's rules differ. The paperdoll is that **Loadout** readout: named **Equipment** frames around a **Character** placeholder, with bags beside it.
- Where `browse.md` still describes two sort dropdowns, Prepare and Party IA wins.

Current-build facts this ticket changes, read from live `main` at `4a6f6e16`:

- **Prepare** and **Party** share `party-build` in `CombatHud.uxml` and `PartyLoadoutView`. `Application.ShowPrepare` opens that panel. `CombatHud.ShowParty` opens the same panel on the **Adventure**.
- The current sheet is a left identity column plus a right side column. Identity shows portrait, name, **Preset**, **Role**, **Health**, **Mana**, **Armor**, AP, and **Stats**. **Equipment** is a row of labeled tiles captioned Weapon, Armor, and Accessory when empty. Those tiles are not named frames.
- **Ability Orbs** already show up to 4 Support **Action Slots** under an equipped **Ability Orb**. An empty **Ability Orb** **Action Slot** already has no Support sockets. Keep that rule. Support sockets currently sit beside the **Ability Orb** in a horizontal orb row.
- **Passive Orbs** already sit in their own row of 4 positional **Action Slots**.
- The **Ability Library** currently sits in the right column under the heading `Ability Library`. Library tiles are labeled, so they are 74×84 rather than icon-sized 58×58. Empty library **Action Slots** are not shown. Library order stays Attack, Defend, then granted **Abilities** in **Ability Orb** **Action Slot** order, skipping empty **Ability Orb** **Action Slots**.
- **Prepare** currently stacks **Stash** above **Inventory** in the right column. **Party**, **Campsite**, outfit, and **Combat** hide the **Stash** when `GameSession` is not passed or `CanReachStash` is false. `CanReachStash` is true only while the **Adventure** has not started.
- Each bag already has search, kind chips `All` / `Equipment` / `Consumables` / `Orbs`, and two `BrowseSortDropdownField` controls: sort key and sort direction. Defaults are Kind, Ascending. Opening the panel does not rearrange **Action Slots** until the player chooses a sort.
- Empty **Stash** and **Inventory** **Action Slots** already pad to fill the visible grid, with a minimum of 40 visible slots, and grow with the bag's `SlotCount`. Compact filter view skips that padding.
- `.party-build` already sits above the HUD **Action Bar** (`bottom: 100px`). **Prepare** chrome currently shows the **Action Bar**. **Combat** keeps the **Action Bar** while **Party** is open.
- **Combat** **Loadout** lock is `PartyLoadoutView.SetCombatEncounterActive`, which locks **Loadout Containers**. **Inventory**, **Ability Library**, and **Action Bar** stay unlocked. **Consumable** use stays available.
- Current **Prepare** chrome is thin: accepted **Quest**, Embark, and Return to Title. **Party** seats, short-**Party** warning, and Return to **Town** are TAC-54.
- The current **Character** picker is the left `build-partyMember-row`. Keep it. TAC-54 owns **Prepare** seats.

TAC-53 decisions:

- Rebuild the selected-**Character** sheet as the BH1 paperdoll on the shared `party-build` surface used by **Prepare** and **Party**.
- Paperdoll order, top to bottom: **Character** name; **Character**-model placeholder; named Weapon, Armor, and Accessory frames; **Ability Orbs** with Support **Action Slots** only under an equipped **Ability Orb**; **Passive Orbs** row; **Stats**; **Health** and **Mana** at the bottom of the paperdoll; **Abilities** row spanning the paperdoll width. **Health** and **Mana** stay at the bottom of the paperdoll figure. The **Abilities** row sits under that figure and spans its width.
- Keep current **Preset** and **Role** readout on the selected **Character** sheet. TAC-54 owns seat **Preset** and **Role**. Do not drop current identity the ticket did not remove.
- Keep current **Armor** and AP bars with the **Health** and **Mana** group at the bottom, in the current Health, **Mana**, **Armor**, AP order. TAC-53 moves that group to the bottom. It does not remove **Armor** or AP readout.
- Named **Equipment** frames show the frame name Weapon, Armor, or Accessory. The **Action Slot** sits inside the frame. An occupied frame still shows the **Item** icon. Detail stays in the tooltip.
- The **Character**-model placeholder may keep the current portrait art as placeholder fill. Do not add a new 3D model, paperdoll rig, or generated **Character** mesh.
- An equipped **Ability Orb** shows `min(4, MaxLinkedSupportOrbs)` Support **Action Slots** under that **Orb**. Catalog **Ability Orbs** currently author 4. An empty **Ability Orb** **Action Slot** shows no Support sockets.
- Support **Action Slots** stay positional. Empty Support gaps stay empty. Linking, unlinking, swap, uniqueness, and **Requires** stay current **Support Orb** rules.
- The **Abilities** row is the **Ability Library** on the paperdoll. It uses icon-sized **Action Slots**. Names, costs, **Tags**, and other detail wait for a tooltip. Empty visual **Action Slots** may fill the remaining paperdoll width. Those empty visual slots are layout fill. They do not add **Abilities**, and empty **Ability Orb** **Action Slots** still do not appear in the library.
- Keep **Ability Library** drag onto the **Action Bar**. Keep library order. Keep **Combat** library-to-bar drag.
- **Prepare** lays **Stash** and **Inventory** side by side. Each bag keeps its own search, kind chips, and sort control above that bag's **Action Slots**.
- **Party** never shows the **Stash**. Keep the current hide path: **Stash** is reachable only while `CanReachStash` is true. **Campsite**, outfit beat, **Outset**, and **Combat** **Party** keep **Inventory** only.
- Each bag keeps icon-sized **Action Slots**. Occupied bag tiles already omit captions. Keep that. Stack counts stay on the tile.
- Replace the two sort dropdowns on each bag with one sort control. The control opens Name or Kind and Ascending or Descending. The closed control shows the current key and direction. Defaults stay Kind, Ascending. Choosing a sort still rearranges that bag's **Action Slots**. Sort key, direction, Name order, Kind order, ties, and post-sort drag stay TAC-42 rules.
- Search, kind chips, compact view, `No matching Items`, independent bag browse state, and close-reset stay TAC-41 and TAC-43 rules. Browse control order stays search, kind chips, then sort.
- Empty **Stash** and **Inventory** **Action Slots** keep growing when the player needs more placement space. Keep positional gaps. Keep compact view hiding empty placement **Action Slots** while a filter is active.
- **Item**, **Ability**, and **Support Orb** detail stays in tooltips. Do not add an inspect pane.
- Keep current **Action Button** rules: left-click Default Action, right-click context menu, drag, drop, swap, highlight, dim, failed-drop restore, and **Prepare** displaced **Loadout Items** going to the **Inventory**.
- Keep **Combat** **Loadout** lock. The paperdoll stays readable. **Loadout** **Action Slots** stay locked. **Inventory** **Consumable** use and **Action Bar** shortcuts stay usable.
- Keep the **Action Bar** on the HUD below **Prepare** and **Party**. Do not repeat the **Action Bar** on the paperdoll or bags. Keep `.party-build` above the HUD **Action Bar**.
- Keep the current **Character** picker so a **Character** can still be selected. Do not add four **Prepare** seats, empty seats, or a short-**Party** warning.
- Keep current **Prepare** Embark and Return to Title chrome. Do not add Return to **Town**, packed **Inventory** versus remaining **Stash**, or Embark-rule changes.
- Keep current **Party** Close. Do not add **Loadout locked** labels, **Outset** review-only rules, **Campsite** Rest placement, or **Combat** Pause situation chrome. TAC-55 owns those. The shared paperdoll may appear on the existing post-**Victory** outfit beat. Do not add a **Reward** frame.
- Update `Docs/design/items/browse.md` sort section to the one sort control, so the design doc matches Prepare and Party IA. Leave search, chips, compact view, and lifetime rules unchanged.
- Author the new layout in `CombatHud.uxml` and `CombatHud.uss`. `PartyLoadoutView` binds those authored nodes. Keep domain **Loadout**, **Stash**, **Inventory**, sort, search, and lock rules in Domain and Application.
- Keep existing named nodes that tests query where the seam still needs them: `build-equipment-slots`, `build-ability-orb-slots`, `build-passive-slots`, `build-ability-slots`, `build-stash-column`, `build-inventory-column`, `build-resource-bars`, search fields, and kind chips. Sort tests that query `build-stash-sort-key` and `build-stash-sort-direction` must move to the one sort control.
- Tests that read **Ability Library** names from `icon-slot-caption` must keep a readable name seam after library tiles become icon-sized. Prefer tooltip text, payload caption, or another public readout. Do not put captions back on library tiles to keep the old test helper.
- `ActionButtonControlTests` currently looks for the UXML text `Ability Library`. After the **Abilities** row lands, that markup check must still prove the **Ability Library** is present, using the authored **Abilities** row.
- `PartyLoadoutManaViewTests` currently assert **Mana** sits under **Health**, then **Armor** and AP. Keep that order inside the bottom **Resource** group. Add a layout assertion that the group sits at the bottom of the paperdoll.

### Testing Decisions

- Test observable player behavior: paperdoll contents and order, named **Equipment** frames, Support sockets only under an equipped **Ability Orb**, **Passive Orb** row, **Abilities** row, **Prepare** side-by-side bags, **Party** **Inventory** only, one sort control, growing empty **Action Slots**, keep-working **Action Button** and browse rules, **Combat** **Loadout** lock, and HUD **Action Bar**.
- Prefer existing EditMode seams: clone `CombatHud.uxml`, construct `PartyLoadoutView`, drive selection and bag controls, then read visible layout and **Loadout** results after refresh.
- Keep Domain sort, search match, kind-chip match, positional **Action Slot**, Default Action, Support link, and **Combat** lock tests passing. TAC-53 consumes those rules.
- Plan approval covers these seams. Implement does not ask again.
  1. **PartyLoadoutView and CombatHud markup.** Highest player seam for paperdoll layout, named frames, Support sockets, **Passive Orb** row, **Abilities** row, **Prepare** side-by-side bags, **Party** **Inventory** only, one sort control, growing empty **Action Slots**, tooltips, and HUD **Action Bar** remaining below the panel.
  2. **PartyLoadoutView Action Button and browse.** Highest keep-working seam, already used by Default Action, drag, search, kind-chip, sort, positional **Action Slot**, and **Combat** **Loadout** lock tests.
  3. **CombatHud chrome.** Highest HUD seam for the **Action Bar** staying visible below **Prepare** and **Party**, and for **Prepare** / **Party** not repeating the **Action Bar**.
- Keep tests in EditMode when the view and markup seams are enough. Use Play Mode only if a layout fact cannot be read from cloned UXML and the view.
- Re-assess these cases at Implement. Write and run automated tests only then.
- Layout tests must clone the live `CombatHud.uxml`. Stub trees used by older fixtures do not prove BH1 placement.

### Out of Scope

- TAC-54 **Prepare** seats, short-**Party** warning, and Embark chrome, including four seats, empty seats, packed **Inventory** versus remaining **Stash**, Return to **Town**, and Embark-rule changes.
- TAC-55 **Outset**, **Campsite**, and **Combat** **Party** situation rules, including **Loadout locked** labels, **Outset** review-only, **Campsite** Rest placement, and **Combat** Pause Turn rules.
- **Outset** doors, **Reward** frames, **Rations**, **Skills**, **Reserve**, **Party** membership at **Prepare**, and **Shop**.
- Changing settled **Combat**, **Loadout** lock, or **Adventure** rules.
- Changing search match rules, kind-chip match rules, or TAC-42 sort order rules, except replacing the two dropdowns with one sort control.
- A finished **Character** model, paperdoll animation, or new portrait pipeline.
- Repeating the **Action Bar** on **Prepare** or **Party**.
- TAC-48 **Mana Potion**, TAC-50 **Campsite** Rest Health, and any other open ticket.

### Further Notes

Current live `main` behavior this ticket sits on:

- Search, kind chips, positional **Stash** and **Inventory** **Action Slots**, compact filter view, and two sort dropdowns are already on the Party panel.
- Support sockets already appear only under an equipped **Ability Orb**.
- **Party** already hides the **Stash** when the **Adventure** has started.
- **Combat** **Loadout** lock already prevents **Loadout** changes while **Inventory** and the **Action Bar** stay usable.
- The HUD **Action Bar** already stays visible on **Prepare** and during **Combat** **Party**.

World of Warcraft remains the default interaction model except where these rules differ. This game reads **Equipment** as named **Loadout** frames, keeps **Orbs** on the same paperdoll, and uses **Stash** only on **Prepare**.

## Tech decisions

### PR target branch

**`main`**

No integration branch. TAC-53 is unblocked, Prepare and Party IA is on `main`, and TAC-54 and TAC-55 wait on this ticket. Pull requests into `main` run CI.

If TAC-48 or TAC-50 merges before Implement, merge live `main` first. Do not target those ticket branches.

### Ticket core branch name

**`cursor/tac-53-bh1-paperdoll-stash-inventory-94ff`**

Created from current `main` at `4a6f6e16`. Recheck `main` again before Implement.

### Test seams

Plan approval covers these seams. Implement does not ask again.

1. **PartyLoadoutView and CombatHud markup** for paperdoll layout, named frames, Support sockets, bags, one sort control, growing empty **Action Slots**, and tooltips.
2. **PartyLoadoutView Action Button and browse** for equip, unequip, drag, Default Action, search, filter, sort, and **Combat** **Loadout** lock.
3. **CombatHud chrome** for the HUD **Action Bar** below **Prepare** and **Party**.

Use all three. The markup seam proves the player sees BH1. The view seam proves current **Action Button** and browse rules still work. The chrome seam proves the **Action Bar** stays on the HUD.

### Other tech decisions

- Author the BH1 layout in `CombatHud.uxml` and `CombatHud.uss`. Bind it from `PartyLoadoutView`.
- Keep one shared `party-build` surface for **Prepare** and **Party**.
- Keep **Stash** visibility on `CanReachStash`.
- Replace two sort dropdowns with one sort control per bag. Keep `ChooseStashSort` / `ChooseInventorySort` as the view sort API if that stays the cleanest seam.
- Keep Domain **Container** sort, search, chips, occupancy, and lock unchanged.
- Update `browse.md` sort copy to the one sort control.
- Update tests that query the old sort dropdown names, labeled **Ability Library** captions, and the `Ability Library` UXML string.
- No ADR. BH1 layout, named **Equipment** frames, side-by-side bags, and one sort control are already written in the ticket and Prepare and Party IA.
- No ticket split. TAC-54 and TAC-55 already exist.

## BDD Given-When-Then test cases

Keep the ticket cases. Added cases cover paperdoll order, placeholder, **Preset** / **Role** keep, **Armor** / AP keep, icon-sized slots, tooltip detail, growing empty slots, one-sort-control defaults and rearrange, **Party** **Stash** hide on **Campsite** / outfit / **Combat**, browse keep-working, picker keep, current **Prepare** chrome keep, and **Action Bar** not repeated.

Ticket cases:

1. Given **Prepare**, when the player selects a **Character**, then that **Character** shows the BH1 paperdoll **Loadout**, including named Weapon, Armor, and Accessory frames.
2. Given **Party**, when the player selects a **Character**, then that **Character** shows the same BH1 paperdoll **Loadout**, including named Weapon, Armor, and Accessory frames.
3. Given an equipped **Ability Orb**, when the paperdoll refreshes, then that **Ability Orb** shows up to 4 Support **Action Slots**.
4. Given an empty **Ability Orb** **Action Slot**, when the paperdoll refreshes, then that empty **Action Slot** shows no Support sockets.
5. Given a selected **Character**, when the paperdoll refreshes, then **Passive Orbs** sit in their own row.
6. Given a selected **Character**, when the paperdoll refreshes, then the **Abilities** row shows icon-sized **Action Slots** across the paperdoll width.
7. Given **Prepare**, when the bags are shown, then **Stash** and **Inventory** sit side by side.
8. Given **Party**, when the bags are shown, then **Inventory** is shown and the **Stash** is not shown.
9. Given **Prepare**, when a bag is shown, then that bag has search, kind chips, and one sort control for Name or Kind and Ascending or Descending.
10. Given **Party**, when **Inventory** is shown, then **Inventory** has search, kind chips, and one sort control for Name or Kind and Ascending or Descending.
11. Given an **Inventory** that needs more placement space, when the **Inventory** refreshes, then empty **Inventory** **Action Slots** grow.
12. Given a **Stash** that needs more placement space, when the **Stash** refreshes, then empty **Stash** **Action Slots** grow.
13. Given a legal **Loadout** change on **Prepare**, when the player equips, unequips, drags, uses Default Action, opens a tooltip, searches, filters, or sorts, then that action still works.
14. Given a **Combat Encounter**, when the player tries to change **Loadout**, then **Combat** **Loadout** lock still prevents the change.
15. Given **Prepare**, when the screen is shown, then the **Action Bar** remains on the HUD below **Prepare**.
16. Given **Party**, when the overlay is shown, then the **Action Bar** remains on the HUD below **Party**.

Added BH1 and keep-working cases:

17. Given a selected **Character**, when the paperdoll refreshes, then the **Character** name sits at the top.
18. Given a selected **Character**, when the paperdoll refreshes, then a **Character**-model placeholder is shown.
19. Given a selected **Character**, when the paperdoll refreshes, then **Health** and **Mana** sit at the bottom of the paperdoll.
20. Given a selected **Character**, when the paperdoll refreshes, then **Stats** are shown on that sheet.
21. Given a selected **Character**, when the paperdoll refreshes, then current **Preset** and **Role** stay readable on that sheet.
22. Given a selected **Character**, when the paperdoll refreshes, then **Armor** and AP stay with the bottom **Health** and **Mana** group, in Health, **Mana**, **Armor**, AP order.
23. Given a **Character** with maximum **Mana** 0, when the paperdoll refreshes, then **Mana** stays hidden and **Health** stays shown.
24. Given named Weapon, Armor, and Accessory frames, when a frame is empty, then the frame name stays visible and the **Action Slot** sits inside the frame.
25. Given an occupied Weapon frame, when the player hovers that **Action Slot**, then the tooltip shows the **Item** detail.
26. Given an equipped **Ability Orb** with a linked **Support Orb**, when the player hovers that Support **Action Slot**, then the tooltip shows the **Support Orb** detail.
27. Given an **Ability** in the **Abilities** row, when the player hovers that **Action Slot**, then the tooltip shows the **Ability** detail.
28. Given **Ability Orbs** in the first and fourth **Action Slots**, when the **Abilities** row is shown, then Attack, Defend, and the granted **Abilities** appear in that library order, and empty **Ability Orb** **Action Slots** do not add library **Abilities**.
29. Given a selected **Character**, when the paperdoll refreshes, then **Stash** and **Inventory** **Action Slots** are icon-sized.
30. Given **Prepare**, when a bag opens, then that bag's sort control shows Kind and Ascending, and **Action Slots** stay in their current arrangement until the player chooses a sort.
31. Given a bag with mixed **Item** kinds, when the player chooses Kind, Ascending from the one sort control, then that bag's **Action Slots** rearrange in Kind order.
32. Given a bag, when the player chooses Name, Descending from the one sort control, then that bag's **Action Slots** rearrange in Name descending order.
33. Given a **Stash** sort choice, when the player sorts **Inventory**, then the **Stash** sort choice stays unchanged.
34. Given kind chips on a bag, when the player selects Equipment, then only Equipment remains visible in that bag.
35. Given a search that hides every **Item** in a bag that has **Items**, when that search is active, then the bag shows `No matching Items`.
36. Given a filtered bag, when the player clears search and returns chips to `All`, then that bag restores positional **Action Slots** and gaps.
37. Given **Prepare**, when the player takes a **Stash Item** without equipping it, then that **Item** moves into the **Inventory**.
38. Given **Prepare**, when the player equips a **Stash Item**, then that **Item** moves into the selected **Character**'s **Loadout**.
39. Given **Party** on a **Campsite**, when the bags are shown, then the **Stash** is not shown.
40. Given the post-**Victory** outfit beat, when **Party** is shown, then the paperdoll and **Inventory** are shown and the **Stash** is not shown.
41. Given **Combat**, when **Party** is open, then **Loadout** stays readable, **Inventory** **Consumable** use still works, and **Loadout** changes stay locked.
42. Given **Prepare** or **Party**, when those screens are shown, then the **Action Bar** is not repeated on the paperdoll or bags.
43. Given **Prepare**, when the screen is shown, then the current **Character** picker can still select a **Character**.
44. Given **Prepare**, when the screen is shown, then current Embark and Return to Title chrome stay, and TAC-54 seats and short-**Party** warning are not required.
45. Given **Party** browse state other than the defaults, when the player closes **Party** and opens it again, then search, chips, and sort reset.
46. Given a legal Support link on an equipped **Ability Orb**, when the player drops a matching **Support Orb** onto an empty Support **Action Slot**, then that **Support Orb** stays in that **Action Slot**.
47. Given **Combat**, when the player uses an **Action Bar** shortcut, then that shortcut still works.

## Design links

- [Docs/design/prepare-party.md](Docs/design/prepare-party.md)
- [Docs/design/items/loadout.md](Docs/design/items/loadout.md)
- [Docs/design/items/browse.md](Docs/design/items/browse.md) — sort copy still shows two dropdowns; Prepare and Party IA wins
- [Docs/design/items/prepare.md](Docs/design/items/prepare.md)
- [Docs/design/items/containers.md](Docs/design/items/containers.md)
- [Docs/design/items/stash.md](Docs/design/items/stash.md)
- [Docs/design/items/inventory.md](Docs/design/items/inventory.md)
- [Docs/design/items/orbs.md](Docs/design/items/orbs.md)
- [Docs/design/items/ability-orbs.md](Docs/design/items/ability-orbs.md)
- [Docs/design/items/support-orbs.md](Docs/design/items/support-orbs.md)
- [Docs/design/items/passive-orbs.md](Docs/design/items/passive-orbs.md)
- [Docs/design/items/README.md](Docs/design/items/README.md)
- [Docs/design/combat/ability-library.md](Docs/design/combat/ability-library.md)
- [Docs/design/combat/action-bar.md](Docs/design/combat/action-bar.md)
- [Docs/design/combat/carry-over.md](Docs/design/combat/carry-over.md)
- [Docs/design/adventure/campsite.md](Docs/design/adventure/campsite.md)
- [Docs/design/adventure/outset.md](Docs/design/adventure/outset.md)
- [GLOSSARY.md](GLOSSARY.md) — Character, Party, Preset, Role, Stat, Inventory, Stash, Item, Container, Action Slot, Action Button, Default Action, Equipment, Consumable, Orb, Ability Orb, Support Orb, Passive Orb, Ability, Ability Library, Health, Mana, Armor, Action Bar, Prepare, Loadout, Town, Adventure, Campsite, Combat, Embark
- [Docs/adr/0006-module-ownership.md](Docs/adr/0006-module-ownership.md) — **Party** owns **Loadout** and **Inventory**; **Town** owns the **Stash**
- [Docs/adr/0007-runtime-content-authoring.md](Docs/adr/0007-runtime-content-authoring.md) — authored HUD stays in Runtime presentation assets

## Glossary and ADR proposals

Propose text only. Do not edit `GLOSSARY.md` or `Docs/adr/` in Plan. The serialized writer puts accepted updates on this ticket's core branch.

### Glossary

No glossary change. **Prepare**, **Party**, **Loadout**, **Equipment**, **Ability Orb**, **Support Orb**, **Passive Orb**, **Ability Library**, **Stash**, **Inventory**, **Action Slot**, **Action Button**, **Action Bar**, **Health**, **Mana**, and **Stat** already cover this work.

Paperdoll, BH1, named frame, **Character**-model placeholder, and sort control stay layout and UI language. Keep Travis's glossary terms. Treat "run" as **Adventure** if it appears.

### ADR

No new ADR. Named **Equipment** frames, paperdoll readout, side-by-side **Prepare** bags, **Party** **Inventory** only, and one sort control are the approved BH1 layout and Prepare and Party IA. Those choices are design and presentation, not a hard-to-reverse surprising engineering trade-off.

## Ticket split and out-of-scope tickets

No split. The paperdoll, side-by-side bags, and one sort control are one selected-**Character** and bag surface. Splitting them would leave **Prepare** and **Party** half-migrated.

TAC-53 stays in Plan with the scope above.

Already separate:

- TAC-54 Finish Prepare seats, short Party, and Embark — To Do, blocked by TAC-53. Do not start it.
- TAC-55 Apply Party overlay rules at Outset, Campsite, and Combat — To Do, blocked by TAC-53. Do not start it.

Do not start those tickets from this Plan.

Also out of scope, with no new tickets:

- **Prepare** seats, short-**Party** warning, and Embark chrome
- **Outset**, **Campsite**, and **Combat** **Party** situation rules
- **Outset** doors, **Reward** frames, **Rations**, **Skills**, **Reserve**, **Party** membership at **Prepare**, **Shop**
- Changing settled **Combat**, **Loadout** lock, or **Adventure** rules

## Impediment

None. Acceptance criteria, planned tests, design links, and domain terms are clear enough to Plan without grilling. BH1 is absent from the repository, and the ticket plus `Docs/design/prepare-party.md` already name the approved layout. TAC-54 and TAC-55 stay out of scope.

## Implement notes

- Work test-first from the BDD cases above after Plan approval.
- Recheck live `main`, TAC-48 PR #115, and TAC-50 PR #114 before writing tests. Merge live `main` if either PR has landed.
- Keep TAC-41 search, TAC-42 sort rearrange, TAC-43 kind chips, positional **Stash** / **Inventory** / **Loadout** **Action Slots**, Default Action, Support link, **Ability Library**, **Action Bar**, and **Combat** **Loadout** lock tests passing.
- Update sort view tests from two dropdowns to the one sort control. Keep Kind, Ascending defaults and rearrange-on-choice.
- Update **Ability Library** tests so they still read library order after library tiles become icon-sized.
- Update `ActionButtonControlTests` markup check if the UXML no longer contains the exact text `Ability Library`.
- Keep `PartyLoadoutManaViewTests` Health then **Mana** then **Armor** then AP order, and assert that group sits at the bottom of the paperdoll.
- Layout tests should clone `CombatHud.uxml`. Older stub trees do not prove side-by-side bags or paperdoll order.
- Keep the current **Character** picker and current **Prepare** Embark / Return to Title chrome. TAC-54 owns seats and Embark finish.
- Shared `party-build` means **Campsite**, outfit beat, and **Combat** **Party** pick up the paperdoll and **Inventory**-only bags. Do not add TAC-55 situation labels or rules.
- Update `browse.md` sort copy to the one sort control.
- Do not write `GLOSSARY.md` or `Docs/adr/` unless Plan approval accepts a glossary or ADR proposal. This Plan proposes neither.
- Do not start TAC-54 or TAC-55.
- Moving TAC-53 from Plan to Implement is Plan approval.
