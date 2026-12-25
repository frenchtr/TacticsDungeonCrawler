# Plan: TAC-59 Combat HUD talks to the Encounter through commands and snapshots

Ticket: [TAC-59](https://frenchtr.atlassian.net/browse/TAC-59)
Cloud Agent: https://cursor.com/agents/bc-453aafab-4025-56c1-9c87-e76e8604614e
Status at Plan time: Plan
Blocked by: none
Blocks: TAC-62, TAC-63

This Plan is the Implement contract. Automated tests are written in Implement, not here.

Plan written Thursday 24 Dec 2026, 5:47 PM PT, after live Jira, git, and GitHub checks. Recheck those before Implement.

## Live verification

Checked Thursday 24 Dec 2026, 5:47 PM PT:

- TAC-59 is Plan, unflagged, and unassigned. Task. Labels: enhancement, ready-for-agent. Blocks TAC-62 and TAC-63.
- TAC-62 Combat tests drive the Encounter through commands and snapshots is To Do and blocked by TAC-59.
- TAC-63 A Combat action stays busy until presentation settles is To Do and blocked by TAC-59.
- Live `main` is `83dfba549c7b1d9417b683c6a148fb27a1ef7fe3` (`Plan TAC-53 Show the BH1 paperdoll and side-by-side Stash and Inventory. (#116)`).
- This core branch `cursor/tac-59-combat-hud-commands-614e` is at that same `main` SHA.
- Open GitHub PR: #118 TAC-57 Combat Consumables and Encounter end share the Encounter Effect runner. It is not TAC-59. Recheck `main` before Implement.
- Other live factory work: TAC-53 Implement, TAC-49 Implement, TAC-57 Implement, TAC-58 Implement, TAC-52 Plan. None of those block TAC-59.

Current paint-writes-hover behavior, read from live `main` at `83dfba54`:

- `CombatSession` owns `Hover` and `HoverAction`. `Submit` handles `CombatCommandKind.Hover` and `HoverAction`. `EncounterSnapshot()` copies both onto `CombatEncounterSnapshot`. `Board()` copies both onto `CombatBoardSnapshot`.
- `CombatFight.UpdateHover` submits `CombatCommand.Hover` for the **Cell** under the pointer. That is player **Grid** intent. Keep it.
- `CombatHudChrome` keeps a local `hoverAbility`. **Action Bar** `PointerEnterEvent` sets that local value. `PointerLeaveEvent` clears it. Those pointer events do not submit `HoverAction`.
- `CombatHudChrome.Refresh` submits `CombatCommand.HoverAction(this.hoverAbility)` before painting. `RefreshActionBar` submits `HoverAction(-1)` when the **Action Bar** cannot show, and submits `HoverAction(this.hoverAbility)` after painting the bar. Painting the **Combat** HUD therefore writes hover back into the **Combat Encounter**.
- `CombatHud.Refresh` and `UpdatePlates` already pass `EncounterSnapshot()` into chrome. `CombatHud.Submit` forwards chrome commands to `CombatSession`.
- Chrome tooltip paint prefers local `hoverAbility`, then falls back to `snapshot.HoverAction`. Selected **Character** **Action Point** and **Mana** spend preview already read `snapshot.PreviewSpend` and `snapshot.PreviewManaSpend`. Those preview values themselves come from Encounter `Pending` or `HoverAction`.
- `CombatHudChromeTests` use `RecordingChromeHost`, which records commands and does not write them into `CombatSession`. Those tests can `Submit HoverAction`, take a snapshot, refresh chrome, and still see tooltip and **Mana** preview from the captured snapshot, while play would have overwritten live `HoverAction` with local `hoverAbility` (often `-1`).
- `SkirmishCombatContactTests` and `SquareArenaTests` submit `HoverAction` and read `Board()`. They do not paint HUD chrome.
- Confirm is `CombatCommand.Confirm` → `ConfirmWorld`. If `Pending` is set, confirm uses that chosen **Ability** and the current `Hover` **Cell**. Hover preview alone does not resolve an **Ability**. Cancel clears `Pending` and spends nothing.
- In-**Combat** **Action Bar**, party strip, inspect, plates, and chrome tooltips already read `CombatEncounterSnapshot` for most drawing. The hover write on paint is the command/snapshot break.
- **Party** overlay (`PartyLoadoutView`) during **Combat** does not read the **Encounter** snapshot. `ShownHealth` and `ShownMana` return **Loadout** maximum **Health** and **Mana** unless the outfit beat or **Campsite** is active. Prepare and Party design requires current **Health** and **Mana** on **Party** review, including **Combat**.

TAC-59 can proceed. Implement still waits for Plan approval.

## Implement gate

Implement starts only after Plan approval. Moving TAC-59 from Plan to Implement is that approval.

Before Implement, recheck live `main`. If TAC-57 PR #118, TAC-53, TAC-49, or TAC-58 has merged, merge live `main` onto the core branch before writing tests. Do not start TAC-62 or TAC-63.

## Spec

### Problem Statement

In **Combat**, hovering an **Ability** should preview range, area, cost, and who will be affected. The **Combat Encounter** already stores that hover, and the HUD already reads an **Encounter** snapshot for most drawing. Painting or refreshing the **Combat** HUD still writes hover back into the **Encounter**. A developer debugging HUD paint can silently change hover. A later frame can then lose the preview the player was looking at. In-**Combat** **Party** overlay also does not read live **Encounter** **Health** and **Mana**, so review during the fight does not match the board.

### Solution

Hovering an **Ability** still previews it. Pointer enter and leave submit hover commands. Painting or refreshing the **Combat** HUD reads the **Encounter** snapshot and does not submit a hover command. In-**Combat** **Action Bar**, tooltips, party strip, and **Party** overlay read **Encounter** snapshot state. Confirm still resolves the chosen **Ability** and the **Cell** the player chose. Cancel still returns control without spending the action.

### User Stories

1. As a player in **Combat**, I want hovering an **Ability** to preview it, so that I can see range, area, cost, and who will be affected before I confirm.
2. As a player hovering an **Ability**, I want the **Action Bar** tooltip to show that **Ability**, so that cost and detail stay readable.
3. As a player hovering a **Mana** **Ability**, I want the selected **Character** HUD to preview the **Mana** spend, so that I can see the pool after the cost.
4. As a player hovering an **Ability** and a **Cell**, I want the board to show range, valid **Cells**, and Area, so that targeting stays readable.
5. As a player hovering an **Ability** over a legal target, I want affected **Characters** to show the forecast, so that I can see who will be hit or healed.
6. As a player who leaves an **Ability** button, I want the hover preview to clear, so that the board returns to Movement or the chosen **Ability**.
7. As a player who chose an **Ability**, I want confirm to resolve that **Ability** on the **Cell** I chose, so that the action matches what I aimed.
8. As a player targeting, I want cancel to return control without spending the action, so that a mistaken choice is recoverable.
9. As a player whose **Turn** cannot show the **Action Bar**, I want hover preview to clear, so that a stale **Ability** does not stay painted.
10. As a player who selects another **Party** member, I want the previous **Ability** hover to clear, so that preview follows the acting **Character**.
11. As a player in **Combat**, I want the **Action Bar** to keep showing legal **Abilities**, costs, and pending selection from the fight, so that I can choose the next action.
12. As a player in **Combat**, I want the party strip to keep showing **Health**, **Mana**, and **Action Points** from the fight, so that **Party** state stays readable.
13. As a player who opens **Party** during **Combat**, I want current **Health** and **Mana** to match the fight, so that review matches the board.
14. As a player who opens **Party** during **Combat**, I want **Loadout** to stay locked and **Consumable** use to stay available, so that TAC-59 does not change **Combat** **Party** rules.
15. As a player who rebuilds or refreshes the **Combat** HUD while still hovering an **Ability**, I want the preview to stay, so that paint does not drop hover.
16. As a developer debugging HUD paint, I want refresh to leave **Encounter** hover unchanged, so that drawing the HUD cannot silently change the fight.
17. As a developer writing EditMode tests, I want hover preview and confirm to work from commands and snapshots without HUD paint writing hover, so that TAC-62 can later drive **Combat** tests the same way.

### Implementation Decisions

Experience: this is for a player in **Combat** and a developer debugging HUD paint. Afterward the player can still hover-preview, confirm, and cancel. Painting the HUD must not silently change **Encounter** hover.

World of Warcraft remains the default interaction model except where this game's rules differ. Hover previews. Click or shortcut chooses the **Ability**. Confirm uses the chosen **Ability** and the hovered **Cell**. Cancel leaves targeting without spending.

Current-build facts this ticket changes, read from live `main` at `83dfba54`:

- Hover preview already works when `HoverAction` is set on the **Encounter**. `Board()`, `PreviewSpend()`, `PreviewManaSpend()`, `Forecast()`, and inspect forecast already use `Pending` when an **Ability** is chosen, otherwise `HoverAction`.
- The missing command is the pointer path. Chrome stores hover locally and writes it during paint.
- Confirm already uses `Pending` and `Hover`. Keyboard 1-6 and **Action Bar** left-click already submit `ChooseAbility`. **Grid** click already submits `Confirm`. Escape already submits `Cancel` while `Pending` is set.
- **Party** overlay Combat readout currently shows **Loadout** maximum **Health** and **Mana**.

TAC-59 decisions:

- Keep glossary terms. Treat "run" as **Adventure**.
- **Encounter** owns hover. `CombatSession.HoverAction` is the hovered **Ability**. `CombatSession.Hover` is the hovered **Cell**. HUD paint reads those values from the snapshot.
- Hovering an **Action Bar** **Ability** submits `CombatCommand.HoverAction` with that **Ability** index. Leaving the button submits `HoverAction(-1)`. Those submits happen on pointer enter and leave, which are player intent.
- Painting or refreshing **Combat** HUD chrome does not submit `HoverAction`. Remove the paint submits in chrome `Refresh` and `RefreshActionBar`.
- Chrome tooltip, **Action Bar** highlight, spend preview, party strip, plates, and inspect read `CombatEncounterSnapshot`. Tooltip hover uses `snapshot.HoverAction`, then `snapshot.Pending` when an **Ability** is chosen and no hover is active, matching current preview ownership. Do not keep a local `hoverAbility` as a second source of truth.
- Rebuilding the **Action Bar** must not clear **Encounter** hover. If the pointer is still over the same **Ability**, the snapshot keeps the preview.
- `CombatSession.Select`, `EndTurn`, and **Combat** end clear `HoverAction`. That replaces the current paint-time `HoverAction(-1)` when the **Action Bar** hides. Clearing hover is an **Encounter** state change, not a HUD paint side effect.
- Keep `CombatFight` **Cell** hover. `UpdateHover` still submits `CombatCommand.Hover`. When the pointer is over UI, that command still sends `CellCoord.None`.
- Confirm still uses the chosen **Ability** in `Pending` and the hovered **Cell**. Hover preview alone does not confirm an **Ability**. Do not change `ConfirmWorld` to resolve `HoverAction`.
- Cancel still clears `Pending` and spends no **Action Points** and no **Mana**.
- In-**Combat** **Action Bar** keeps reading snapshot `ActionBarSlots`, `LegalActions`, `LegalItems`, `PreviewSpend`, and `PreviewManaSpend`.
- In-**Combat** **Party** overlay reads **Encounter** snapshot **Health** and **Mana** for remaining **Party** members and the selected **Character** sheet. **Loadout**, **Inventory**, **Ability Library**, **Loadout** lock, and **Consumable** use stay current **Party** overlay rules. TAC-55 still owns **Loadout locked** labels, **Outset** review-only, **Campsite** Rest placement, and Pause Turn chrome.
- While **Party** is open during **Combat**, refresh that overlay readout from the current **Encounter** snapshot so **Health** and **Mana** stay current if the fight continues.
- Keep `CombatHud` as the chrome host that forwards commands to `CombatSession`. Chrome still submits player commands such as `PartyClicked`. It does not submit hover because it painted.
- `CombatHud.TooltipFor` may keep reading **Ability** detail for **Action Button** inspect. Combat hover tooltip paint uses snapshot legal-action description.
- Domain **Combat** rules stay on `CombatSession`. Presentation submits commands and paints snapshots. Do not add a new hover service or event bus.
- Do not migrate every **Combat** test onto commands and snapshots. TAC-62 owns that. TAC-59 tests cover hover preview, paint leaving hover unchanged, snapshot readout, confirm, and cancel.
- Do not add busy-until-presentation. TAC-63 owns that.

Plan decisions recorded here, without a live grill:

- Confirm resolves the chosen **Ability** and **Cell**, matching current `Pending` plus `Hover`. Hover remains preview.
- Pointer enter and leave are the hover commands. Paint is read-only.
- **Encounter** clears stale **Ability** hover on select, end **Turn**, and **Combat** end.
- **Party** overlay in **Combat** reads snapshot **Health** and **Mana**. TAC-55 keeps situation chrome.

### Testing Decisions

- Test observable behavior: hover preview, paint leaving hover unchanged, snapshot readout, confirm, and cancel.
- Prefer existing EditMode seams: `CombatSession.Submit`, `EncounterSnapshot()`, `Board()`, `CombatHudChrome.Refresh`, and `PartyLoadoutView`.
- Chrome tests that need to prove paint does not write hover should use a host that records commands. After refresh, assert no `HoverAction` command was submitted, and assert live `HoverAction` is unchanged when the host is wired to the session.
- Hover preview tests submit `HoverAction` and `Hover`, then read snapshot tooltip, spend preview, `Board()` range and Area, and forecasts.
- Confirm tests choose an **Ability**, hover a legal **Cell**, submit `Confirm`, and assert the **Ability** resolved. Cancel tests choose an **Ability**, submit `Cancel`, and assert `Pending` is clear and **Resources** are unspent.
- Keep `SquareArenaTests` Chebyshev hover preview, `ManaSpendTests` cancel, and current chrome **Mana** tooltip tests passing. Update chrome tests if they assumed paint would submit hover.
- Plan approval covers these seams. Implement does not ask again.
  1. **Combat Encounter commands and snapshots.** Highest rules seam for `HoverAction`, `Hover`, preview spend, board range and Area, forecast, confirm, cancel, and hover clear on select or end **Turn**.
  2. **Combat HUD chrome.** Highest HUD seam for tooltip, **Action Bar**, party strip, spend preview, and refresh submitting no hover command.
  3. **Party overlay.** Highest in-**Combat** **Party** seam for current **Health** and **Mana** from the **Encounter** snapshot, with **Loadout** lock kept.
- Keep tests in EditMode. Use Play Mode only if pointer enter cannot be raised on cloned **Action Bar** buttons.
- Re-assess these cases at Implement. Write and run automated tests only then.

### Out of Scope

- TAC-62 Combat tests drive the Encounter through commands and snapshots.
- TAC-63 A Combat action stays busy until presentation settles.
- TAC-55 **Party** situation labels, **Outset** review-only, **Campsite** Rest placement, and Pause Turn chrome.
- TAC-53 BH1 paperdoll layout, except that **Party** overlay **Health** and **Mana** readout must keep working on the live **Party** surface.
- Rewriting `CombatFight` internals beyond keeping **Cell** hover commands.
- Changing confirm to fire from hover alone.
- Changing **Ability** costs, range, Area, **Mana** spend, or **Action Bar** fill.
- New HUD layout, juice, or camera work.

### Further Notes

Current live `main` behavior this ticket sits on:

- Commands and snapshots already exist. The HUD already paints from `EncounterSnapshot` after it writes hover.
- Hover preview math already lives on the **Encounter**.
- Confirm and cancel already exist as commands.
- Chrome tests currently cannot see the play bug, because `RecordingChromeHost` does not write commands back into `CombatSession`.

World of Warcraft remains the default interaction model except where these rules differ. This game stores **Combat** hover on the **Encounter**, paints from the snapshot, and confirms the chosen **Ability** on the chosen **Cell**.

## Tech decisions

### PR target branch

**`main`**

No integration branch. TAC-59 is unblocked. TAC-62 and TAC-63 wait on this ticket. Pull requests into `main` run CI.

If TAC-57, TAC-53, TAC-49, or TAC-58 merges before Implement, merge live `main` first. Do not target those ticket branches.

### Ticket core branch name

**`cursor/tac-59-combat-hud-commands-614e`**

Created from current `main` at `83dfba54`. Recheck `main` again before Implement.

### Test seams

Plan approval covers these seams. Implement does not ask again.

1. **Combat Encounter commands and snapshots** for hover preview, confirm, cancel, and hover clear.
2. **Combat HUD chrome** for snapshot readout and paint submitting no hover command.
3. **Party overlay** for in-**Combat** **Health** and **Mana** from the **Encounter** snapshot.

Use all three. The session seam proves preview, confirm, and cancel. The chrome seam proves paint is read-only and the player still sees hover. The **Party** overlay seam proves in-**Combat** review reads the fight.

### Other tech decisions

- Submit `HoverAction` from **Action Bar** pointer enter and leave.
- Stop submitting `HoverAction` from chrome `Refresh` and `RefreshActionBar`.
- Read tooltip hover from the snapshot.
- Clear `HoverAction` on `Select`, `EndTurn`, and **Combat** end.
- Keep `ConfirmWorld` on `Pending` and `Hover`.
- Keep `CombatFight` **Cell** `Hover` commands.
- Feed in-**Combat** **Party** overlay **Health** and **Mana** from `CombatEncounterSnapshot`.
- Proposed ADR 0011 records that **Combat** HUD paint reads the **Encounter** snapshot and submits commands only for player intent.
- No ticket split. TAC-62 and TAC-63 already exist.

## BDD Given-When-Then test cases

Keep the ticket cases. Added cases cover pointer hover commands, paint leaving hover unchanged, board preview, forecast, tooltip, **Mana** spend preview, **Party** overlay readout, hover clear on select, and cancel after confirm targeting.

Ticket cases:

1. Given a legal **Ability** on the acting **Character**, when the player hovers that **Ability**, then the preview shows range, area, cost, and who will be affected.
2. Given a hovered **Ability**, when the **Combat** HUD refreshes or paints, then no hover command is submitted.
3. Given a hovered **Ability**, when the **Combat** HUD refreshes, then the **Action Bar**, tooltip, and **Party** overlay read **Encounter** snapshot state.
4. Given a chosen **Ability** and a legal hovered **Cell**, when the player confirms, then that **Ability** resolves on that **Cell**.
5. Given a chosen **Ability**, when the player cancels, then control returns and the action is not spent.
6. Given EditMode hover preview and confirm, when those tests run, then HUD paint does not write hover.

Added hover, paint, confirm, and **Party** cases:

7. Given an **Action Bar** **Ability**, when the pointer enters that button, then `HoverAction` is submitted for that **Ability**.
8. Given a hovered **Action Bar** **Ability**, when the pointer leaves that button, then `HoverAction(-1)` is submitted.
9. Given `HoverAction` already set on the **Encounter**, when chrome refreshes from the snapshot, then live `HoverAction` stays the same.
10. Given a hovered **Mana** **Ability**, when chrome refreshes, then the tooltip shows that **Ability** and the selected HUD shows the **Mana** spend preview.
11. Given a hovered **Ability** with range or Area, when the board snapshot is read, then range and Area **Cells** follow that **Ability**.
12. Given a hovered **Ability** over a legal target **Cell**, when the **Encounter** snapshot is read, then the affected **Character** has a forecast.
13. Given a chosen **Ability**, when hover preview is also active, then confirm still resolves the chosen **Ability** and hovered **Cell**.
14. Given a chosen **Ability**, when the player cancels, then **Action Points** and **Mana** stay unspent.
15. Given a hovered **Ability**, when the player selects another ready **Party** member, then `HoverAction` clears.
16. Given a hovered **Ability**, when the acting **Character** ends the **Turn**, then `HoverAction` clears.
17. Given **Combat**, when **Party** overlay shows a remaining **Character**, then that **Character**'s current **Health** and **Mana** match the **Encounter** snapshot.
18. Given **Combat**, when **Party** overlay is open, then **Loadout** stays locked and **Consumable** use stays available.
19. Given the **Action Bar** rebuilds while `HoverAction` is set, when chrome refreshes, then the snapshot hover preview stays.
20. Given chrome refresh, when recorded host commands are read, then those commands contain no `HoverAction`.

## Design links

- [Docs/design/combat/README.md](Docs/design/combat/README.md)
- [Docs/design/combat/action-bar.md](Docs/design/combat/action-bar.md)
- [Docs/design/combat/ability-library.md](Docs/design/combat/ability-library.md)
- [Docs/design/combat/mana.md](Docs/design/combat/mana.md)
- [Docs/design/combat/carry-over.md](Docs/design/combat/carry-over.md)
- [Docs/design/encounters/README.md](Docs/design/encounters/README.md)
- [Docs/design/encounters/skirmish.md](Docs/design/encounters/skirmish.md)
- [Docs/design/prepare-party.md](Docs/design/prepare-party.md)
- [Docs/design/grid/README.md](Docs/design/grid/README.md)
- [Docs/design/grid/square-combat.md](Docs/design/grid/square-combat.md)
- [Docs/design/grid/cell-module.md](Docs/design/grid/cell-module.md)
- [GLOSSARY.md](GLOSSARY.md) — Character, Party, Ability, Action Bar, Action Points, Mana, Health, Grid, Cell, Turn, Combat, Encounter, Combat Encounter, Skirmish, Adventure, Loadout
- [Docs/adr/0002-initiative-groups.md](Docs/adr/0002-initiative-groups.md)
- [Docs/adr/0006-module-ownership.md](Docs/adr/0006-module-ownership.md) — the **Adventure** owns the **Combat Encounter**; Presentation does not own occupancy or hover
- [Docs/adr/0007-runtime-content-authoring.md](Docs/adr/0007-runtime-content-authoring.md)
- [Docs/adr/0008-square-grid-combat.md](Docs/adr/0008-square-grid-combat.md)
- [Docs/adr/0009-two-unit-cell-module.md](Docs/adr/0009-two-unit-cell-module.md)

## Glossary and ADR proposals

Propose text only. Do not edit `GLOSSARY.md` or `Docs/adr/` in Plan. The serialized writer puts accepted updates on this ticket's core branch.

### Glossary

No glossary change. **Combat**, **Combat Encounter**, **Encounter**, **Ability**, **Action Bar**, **Cell**, **Party**, **Health**, and **Mana** already cover this work.

Hover, snapshot, command, paint, and confirm stay implementation and Plan language. Keep Travis's glossary terms. Treat "run" as **Adventure** if it appears.

### ADR

Propose ADR 0011. Combat HUD paints from the Encounter snapshot.

```md
# Combat HUD paints from the Encounter snapshot

**Combat** presentation submits player commands to the **Combat Encounter** and paints from the **Encounter** snapshot. Hovering an **Ability** or **Cell** is a command. Refreshing or painting the **Combat** HUD reads snapshot state and does not write hover back into the **Encounter**. Confirm still resolves the chosen **Ability** and **Cell**. We chose this over letting HUD paint store or rewrite hover, so a player preview and a developer debugging paint share one **Encounter** owner.

## Considered Options

- Keep local HUD hover and write it into the **Encounter** during paint
- Let Presentation own hover and targeting, then copy results into the **Encounter** on confirm
```

This is hard to reverse once TAC-62 tests and TAC-63 busy continuation depend on the command and snapshot boundary. It is surprising because current chrome writes hover during paint. It is a real trade-off between local HUD hover and **Encounter**-owned hover.

## Ticket split and out-of-scope tickets

No split. Hover commands, snapshot paint, confirm, cancel, and in-**Combat** **Party** readout are one HUD-to-**Encounter** contract. Splitting them would leave paint writing hover or **Party** review reading the wrong pools.

TAC-59 stays in Plan with the scope above.

Already separate:

- TAC-62 Combat tests drive the Encounter through commands and snapshots — To Do, blocked by TAC-59. Do not start it. Do not create it.
- TAC-63 A Combat action stays busy until presentation settles — To Do, blocked by TAC-59. Do not start it. Do not create it.
- TAC-55 Apply Party overlay rules at Outset, Campsite, and Combat — To Do, blocked by TAC-53. Do not start it.

Do not start those tickets from this Plan.

Also out of scope, with no new tickets:

- Full Combat test migration onto commands and snapshots
- Busy-until-presentation after move or **Ability**
- **Party** situation labels and Pause Turn chrome
- BH1 paperdoll layout

## Impediment

None. Acceptance criteria, planned tests, design links, and domain terms are clear enough to Plan without grilling. Confirm versus hover, paint versus pointer commands, and **Party** overlay snapshot readout are recorded as Plan decisions. TAC-62 and TAC-63 stay out of scope.

## Implement notes

- Work test-first from the BDD cases above after Plan approval.
- Recheck live `main` and open PRs before writing tests. Merge live `main` if TAC-57, TAC-53, TAC-49, or TAC-58 has landed.
- Keep Chebyshev hover preview, **Mana** spend cancel, chrome **Mana** tooltip, **Action Bar** cost, and **Combat** **Loadout** lock tests passing.
- Update chrome tests so refresh does not submit `HoverAction`, and so tooltip reads snapshot hover.
- Chrome tests that currently `Submit HoverAction` then refresh can keep that setup. After the fix, refresh must leave that hover in place.
- Add a chrome or session test that wires HUD submit into `CombatSession` if the recording host alone cannot prove live hover stayed unchanged.
- Pointer-enter tests may send UI Toolkit pointer events on cloned **Action Bar** buttons. If that cannot be raised in EditMode, submit `HoverAction` as the command seam and still prove paint submits no hover.
- **Party** overlay Combat **Health** and **Mana** currently show **Loadout** maxima. After TAC-59 they must match the **Encounter** snapshot. If TAC-53 has rebuilt the paperdoll, bind the same snapshot readout onto the live resource bars.
- Do not write `GLOSSARY.md` or `Docs/adr/` unless Plan approval accepts a glossary or ADR proposal. This Plan proposes ADR 0011 and no glossary change.
- Do not start TAC-62 or TAC-63.
- Moving TAC-59 from Plan to Implement is Plan approval.
