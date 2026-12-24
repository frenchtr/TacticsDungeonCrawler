# TAC-39 Plan: Change setup at a Campsite

Cloud Agent: https://cursor.com/agents/bc-0007f062-dafb-5b98-ad87-d95d510c3c0c

Ticket: [TAC-39](https://frenchtr.atlassian.net/browse/TAC-39)

Parent: TAC-23 Improve Action Slot experience

Ticket branch: `cursor/tac-39-campsite-setup-5559`

This Plan is the Implement contract. Automated tests are written in Implement, not here.

## PR target

**Target branch:** `main`

Live git and GitHub at Plan time:

* `origin/main` is `d6a4c76f` (`Document Mana as a carrying Combat Resource. (#102)`).
* Combined TAC-23 PR [#86](https://github.com/frenchtr/TacticsDungeonCrawler/pull/86) squash-merged `cursor/tac-23-action-slots-8ca0` to `main` at `9e7531b136ebaebec91e3eb73ac78a2f9a4b6455`. That landing includes TAC-33 Loadout lock.
* TAC-33 PR [#83](https://github.com/frenchtr/TacticsDungeonCrawler/pull/83) first merged into the TAC-23 integration branch. `CombatLoadoutLockTests` is on live `main`.
* TAC-35 PR [#89](https://github.com/frenchtr/TacticsDungeonCrawler/pull/89) merged to `main` at `7a1daf5dbf462d6a9c1c8240240616a74db1ee9d`. `DefaultActionTests` is on live `main`.
* TAC-38 PR [#90](https://github.com/frenchtr/TacticsDungeonCrawler/pull/90) and later Inventory Action Slot work are also on live `main`.
* Old integration branch `cursor/tac-23-action-slots-8ca0` is no longer the PR target.
* No TAC-39 pull request exists.
* Open PRs #99 and #100 are docs work, not this ticket.

Plan and Implement against live `main`. The TAC-39 PR targets `main`. Pull requests that target `main` run CI.

## Current code facts (verified)

These were checked on live `main`, not assumed:

* Visiting a Campsite already calls `Party.Rest()` and shows the Campsite shell screen with Rest text, Quest progress, Continue, and Title.
* `ShowCampsite` hides the Party toggle. The player cannot open Loadout, Inventory, Ability Library, or Action Bar from that screen.
* After a Skirmish Victory that does not complete the Quest, the outfit beat already opens Prepare chrome with the Party setup surface, Stash hidden, Loadout unlocked, and Consumable use through `TryUseOutfitConsumable`.
* `GameSession.CanReachStash` is false after Embark. Party Loadout already hides the Stash column when the Stash is unreachable.
* `PartyLoadoutView.Show` receives the GameSession only for Prepare or the outfit beat. Other Party opens pass no GameSession.
* Out-of-Combat Consumable Default Action uses `TryUseOutfitConsumable` only while `IsAwaitingOutfit`. Otherwise it calls `Party.TryUseItem`, which spends the Item and does not apply use effects.
* Loadout Containers lock only while a Combat Encounter is in progress. A Campsite is not a Combat Encounter, so Loadout Containers stay unlocked there once the setup surface is shown.
* `Party.MaxActionBarItems` is `4`. Consumable Action Bar state is still Party-wide. `CharacterActionBar` is a packed Ability shortcut list that rejects duplicates and does not swap, clear, or leave gaps.
* TAC-37 Rearrange Action Bar shortcuts is still Implement. Core branch `cursor/tac-37-rearrange-action-bar` is still at Plan commit `e43b65b1`. The 12-slot rearrangeable Action Bar is not on `main`.
* Rest currently restores full Health to remaining Party members. Mana restore is design for Rest and is not this ticket's acceptance.

## Spec

### Problem Statement

A player at a Campsite can Rest and Continue, but cannot change Party setup before the next Stop. The Campsite screen hides the Party setup surface. The player cannot change Loadout, move Inventory Items, inspect the Ability Library, rearrange the Action Bar, or use a Consumable there. The ticket also requires that a Campsite offer no Party swap and keep the Stash unreachable.

### Solution

After Rest, a Campsite shows the existing Party setup surface used after a Skirmish Victory: Loadout, Inventory, Ability Library, and Action Bar. Loadout Containers stay unlocked. Inventory changes, Ability Library inspection, and Consumable use work with the same Action Button rules as other Adventure setup. The Stash stays hidden. There is no Party swap or Recruit. Continue still leaves the Campsite for the next doors.

Action Bar rearrangement uses the Action Bar that exists on `main` at Implement time. TAC-37 owns the 12-slot rearrangeable Action Bar. TAC-39 does not invent that bar. If TAC-37 has not landed when Implement reaches Campsite Action Bar rearrangement, that acceptance stays an Implement gate.

### User Stories

1. As a player at a Campsite, I want to open Party setup after Rest, so that I can change the Party before the next Stop.
2. As a player at a Campsite, I want to change a Character's Loadout, so that I can try a different kit.
3. As a player at a Campsite, I want Loadout Containers to stay unlocked, so that Combat lock does not follow me into Rest.
4. As a player at a Campsite, I want to move Inventory Items, so that I can rearrange what the Party is carrying.
5. As a player at a Campsite, I want to inspect the Ability Library, so that I can see each Character's current Abilities.
6. As a player at a Campsite, I want to rearrange Action Bar shortcuts, so that the next Combat uses the bar I want.
7. As a player at a Campsite, I want left-click on an Ability Library or Action Bar Ability to inspect it, so that setup does not spend a Combat action.
8. As a player at a Campsite, I want to use a Consumable from the Inventory, so that I can spend it on the selected Character.
9. As a player at a Campsite, I want a used Consumable to leave the Inventory, so that spent Items stay spent.
10. As a player at a Campsite, I want the Stash to stay unreachable, so that Town storage is not available on the Adventure.
11. As a player at a Campsite, I want no Party swap or Recruit, so that the remaining Party stays the Party.
12. As a player at a Campsite, I want Continue to leave setup and show the next doors, so that Rest still advances the Adventure.
13. As a player at a Campsite, I want a failed Loadout or Inventory move to leave Items where they were, so that a rejected action is recoverable.
14. As a player after leaving a Campsite, I want later Combat to keep Loadout locked, so that Campsite unlock does not leak into the next Encounter.

### Implementation Decisions

See Tech decisions below. Plan approval covers the test seams.

### Testing Decisions

See Testing Decisions and BDD cases below. Tests assert observable Campsite setup behavior through GameSession, Adventure, and Party Loadout seams. They do not assert private HUD flags.

### Out of Scope

* TAC-37 12-slot Action Bar, swap, clear, duplicate, per-Character session memory, and Combat Action Bar display.
* Restoring Mana on Rest. Current Rest restores Health. Mana restore is carry-over design, not this ticket's acceptance.
* Changing Rest, door choice, or Quest rules.
* Party swap, Recruit, and Town Stash access.
* New persistence.
* Lock UI.
* Shop, Event, and Outset setup.
* TAC-34 Stash-to-Loadout drag.
* Browse search, sort, and kind chips.

### Further Notes

The outfit beat after a Skirmish Victory is the closest existing Campsite-like setup surface. TAC-39 reuses that surface and its Adventure Consumable-use path. It does not copy Prepare's Stash.

## Tech decisions

1. **Reuse the existing Party setup surface.** Campsite setup uses the same Loadout, Inventory, Ability Library, and Action Bar view as Prepare and the post-Skirmish outfit beat. Do not build a second setup screen.
2. **Show setup on the Campsite Stop.** After Rest, the player can open that surface from the Campsite. The Party toggle or an equivalent setup control must be available. Rest text and Continue stay readable.
3. **Pass the GameSession into Party Loadout at a Campsite.** `CanReachStash` stays false because the Adventure has started. Consumable use can reach Adventure use. Stash drops stay rejected.
4. **Loadout Containers stay unlocked at a Campsite.** Combat lock from TAC-33 still applies only during a Combat Encounter. Leaving the Campsite and starting the next Skirmish locks Loadout again.
5. **Campsite Consumable use applies effects and spends the Item.** Reuse the Adventure out-of-Combat use path already used on the outfit beat, targeting the selected Character. Do not spend a Consumable with `Party.TryUseItem` alone, because that path does not apply use effects.
6. **Ability Library stays inspectable.** Outside Combat, left-click inspects. Library-to-bar drag stays available if the current Action Bar already allows it.
7. **Action Bar rearrangement is an Implement gate on TAC-37.** TAC-39 does not raise `MaxActionBarItems` to 12, does not add swap/clear/duplicate, and does not replace the packed Ability shortcut list. If TAC-37 has landed on `main` before that work starts, Campsite rearrange uses TAC-37's bar. If TAC-37 has not landed, Implement finishes the other Campsite setup, does not invent the missing Action Bar, and does not enter Review until Campsite rearrange can run on the landed bar. Recheck TAC-37 on live `main` at Implement time.
8. **No Party swap.** Campsite does not open Recruit, does not replace Party members, and does not return to Town Prepare.
9. **Stash stays unreachable.** Hide the Stash column. Reject Stash Take, Return to Stash, and Stash drops.
10. **Continue still advances the Adventure.** ContinueAfterRest still clears the Campsite and shows the next doors. Setup changes persist on the Party for the rest of the Adventure.
11. **No new ADR.** Campsite setup reuses Party-owned Loadout, Inventory, and Action Bar state already recorded in ADR 0006.

Proposed test seams for Plan approval:

1. GameSession / Adventure Campsite Stop: Rest, setup availability, Continue, Stash reachability, Party membership.
2. Party Loadout view at a Campsite: Loadout change, Inventory move, Ability Library inspection, Consumable use, Stash hidden.
3. Action Bar rearrange at a Campsite, using the Action Bar that exists after the TAC-37 Implement gate.

## Testing Decisions

* Test observable behavior: Loadout occupancy, Inventory membership, Ability Library contents, Action Bar shortcut order, Consumable counts, Stash visibility, Party membership, and Continue leaving the Campsite.
* Prefer the existing GameSession fixture used by `CombatLoadoutLockTests`, plus Party Loadout Default Action and drop seams from TAC-35.
* Highest domain seam: Adventure Campsite visit and Party setup operations.
* Highest presentation seam: Campsite HUD opening Party setup and Party Loadout Default Action / drop.
* Keep tests in EditMode unless a Play Mode scene is required to prove the Campsite screen can open setup.
* Re-assess these cases at Implement. Write and run automated tests only then.
* The Action Bar rearrange case is re-assessed against live TAC-37. If TAC-37 has not landed, keep the case and do not fake a 12-slot bar.

## BDD Given-When-Then test cases

Ticket planned tests are kept. Extra cases cover the rest of the acceptance criteria and the ticket body.

### Ticket planned tests

1. Given a Campsite, when the player changes Loadout, then the Loadout updates.
2. Given a Campsite, when the player moves an Inventory Item, then the Inventory updates.
3. Given a Campsite, when the player rearranges the Action Bar, then the shortcut moves.
4. Given a Campsite, when the player uses a Consumable, then the Consumable is spent from the Inventory.
5. Given a Campsite, when the player looks for the Stash or a Party swap, then neither is available.

### Added cases

6. Given a Campsite after Rest, when Party setup is opened, then Loadout, Inventory, Ability Library, and Action Bar are available.
7. Given a Campsite, when the player inspects a Character, then that Character's Ability Library is visible.
8. Given a Campsite, when the player left-clicks an Ability Library Ability, then the Ability is inspected and not used.
9. Given a Campsite and unlocked Loadout Containers, when the player unequips Equipment, then the Equipment enters the Inventory.
10. Given a Campsite, when the player uses a Consumable on the selected Character, then that Consumable's use effects apply and the Item is spent.
11. Given a Campsite, when the player tries to Take from the Stash or Return an Item to the Stash, then the Stash action fails and Adventure Items stay with the Party.
12. Given a Campsite, when the player looks for Recruit or Party swap, then Party membership stays unchanged.
13. Given Campsite setup changes, when the player Continues, then the next doors appear and those Loadout, Inventory, and Action Bar changes remain.
14. Given Campsite setup, when the next Combat Encounter starts, then Loadout Containers lock again.
15. Given a failed Campsite Loadout or Inventory move, when the action is rejected, then every Item stays in its original Container and Action Slot.

Case 3 is the TAC-37 Implement gate. Implement does not invent a 12-slot rearrangeable Action Bar to make that case pass.

## Design links

* `Docs/design/adventure/campsite.md`
* `Docs/design/items/loadout.md`
* `Docs/design/combat/carry-over.md`
* `Docs/design/items/inventory.md`
* `Docs/design/items/stash.md`
* `Docs/design/items/containers.md`
* `Docs/design/items/prepare.md`
* `Docs/design/combat/ability-library.md`
* `Docs/design/combat/action-bar.md`
* `Docs/design/party/presets.md`
* `GLOSSARY.md`
* `Docs/adr/0006-module-ownership.md`

## Glossary proposal

Propose this clarification to the existing **Campsite** entry. Do not write `GLOSSARY.md` in Plan.

**Campsite**:
An **Adventure** **Stop** where the **Party** can **Rest** and change **Loadout**, **Inventory**, **Ability Library**, **Action Bar**, and **Consumable** setup. There is no **Party** swap. The **Stash** stays unreachable.
_Avoid_: Camp, rest stop, Town

No new glossary term is required. Setup, rearrange, and Party swap stay design language.

## ADR proposal

No new ADR. Party already owns Loadout, Inventory, and Action Bar state. Campsite setup is a Stop that opens that existing surface.

## Ticket split

No split. TAC-39 stays one Story with the current acceptance criteria.

Campsite Loadout, Inventory, Ability Library, Action Bar rearrange, Consumable use, hidden Stash, and no Party swap are one player-facing Rest stop. Splitting rearrange away would leave the Campsite acceptance incomplete.

No Backlog tickets to create.

## Out of scope tickets

* TAC-37 Rearrange Action Bar shortcuts stays its own ticket. TAC-39 does not implement it.
* TAC-34, TAC-36, TAC-38, TAC-41, TAC-42, and TAC-43 stay on their own tickets.

## Implement gate

TAC-37 is not a Jira blocker on TAC-39. It is an Implement gate for Campsite Action Bar rearrangement.

At Plan time:

* TAC-37 is Implement.
* TAC-37 has not landed on `main`.
* Live Action Bar is still the packed Ability list plus Party Consumable shortcuts capped at 4.

Implement rechecks live `main`. If TAC-37 has landed, Campsite rearrange uses that 12-slot bar. If it has not landed, Implement does not invent that bar and does not move TAC-39 to Review until the rearrange acceptance can be shown on the landed Action Bar.

## Grilling

Not used. Acceptance criteria, planned tests, design links, and glossary terms were already clear. Remaining details were resolved from the Campsite, Loadout, and carry-over design docs and from live `main`.

## Impediments

None for Plan. TAC-35 and TAC-33 are Done in Jira and landed on live `main`. TAC-37 is an Implement gate, not a Plan Flag.

## Implement notes

* Work test-first from the BDD cases above after Plan approval.
* Recheck live Jira, `main`, and TAC-37 before writing Campsite Action Bar rearrange tests.
* Keep TAC-33 Combat Loadout lock tests and TAC-35 Default Action tests passing.
* Do not write `GLOSSARY.md` or `Docs/adr/` unless Plan approval accepts the glossary proposal. The serialized writer puts accepted glossary text on this ticket's core branch.
* Moving TAC-39 from Plan to Implement is Plan approval. The earlier To Do → Implement move skipped Plan and is not approval.
