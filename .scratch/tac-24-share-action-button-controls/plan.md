# TAC-24 Plan: Share Action Button controls

Cloud Agent: https://cursor.com/agents/bc-96c4ad88-4fc6-5b32-966d-e679c8003ac4

Ticket branch: `cursor/tac-24-ticket-agent-a44f`

Live base: `main` at `9e7531b136ebaebec91e3eb73ac78a2f9a4b6455`

## PR target

**Target branch:** `main`

Live git and GitHub, not the earlier TAC-24 merge comment:

* PR #74 merged TAC-24 to `cursor/tac-23-action-slots-8ca0` at `1f859a3c858a689d92c6174bf3dcab612fc28593`.
* Combined TAC-23 PR #86 squash-merged that integration branch into `main` at `9e7531b136ebaebec91e3eb73ac78a2f9a4b6455`.
* `origin/main` is still that squash commit.
* `cursor/tac-23-action-slots-8ca0` still exists at `7fd28796`, and `main` is ahead of it.
* The only open pull request is unrelated PR #68, which already targets `main`.
* No live TAC-23 integration branch remains for combined review.

TAC-24 remaining work, if any, is verification of behavior already on `main`. The TAC-24 PR targets `main`. Pull requests into `main` run CI.

## Current behavior on main versus remaining gaps

TAC-24 was returned from Done to Plan. There is no Plan rejection comment. The work from PR #74 is already on `main`, together with later TAC-23 children through TAC-33 and the pickup-highlight follow-up.

Already on `main`:

* Stash, Inventory, Loadout, Ability Library, and Action Bar Action Buttons share left-click Default Action routing, right-click context menu routing, lock checks, and accepted Action Button kinds.
* Shared pickup, drop, and auto-place checks live in the Action Button controls. Domain Action Slots and Containers can lock. Setup-screen drop targets are configured with accepted kinds.
* Prepare markup still shows Stash, Inventory, Loadout equipment slots, Ability Library, and Action Bar.
* Existing EditMode tests in `Assets/Tests/EditMode/ActionSlots/ActionButtonControlTests.cs` already cover left-click Default Action, right-click context menu, locked pickup/drop/auto-place, rejected Action Button kinds, and setup-screen presence.

Remaining TAC-24 gaps:

* None that require rewriting landed Action Button behavior.
* TAC-24 still needs this factory Plan, Plan approval, and Implement re-assessment of the BDD cases against current `main`.
* Richer Default Action placement and context-menu legality filtering stay on TAC-35. Current left-click already runs each surface's Default Action. Current right-click already opens that surface's context menu.

Do not plan a rewrite unless Implement finds a real TAC-24 acceptance-criteria failure on `main`.

## Spec

### Problem Statement

A player using setup screens needs Stash, Inventory, Loadout, Ability Library, and Action Bar buttons to behave as the same Action Button. Without shared controls, one screen can click, lock, or accept drops differently from another.

### Solution

Every setup-screen Action Button uses the same controls:

* Left-click performs that button's Default Action.
* Right-click opens a context menu of legal actions.
* A locked Action Slot cannot be picked up, dropped on, swapped, or auto-placed.
* An Action Slot accepts only the Action Button kinds it is configured for.
* Stash, Inventory, Loadout, Ability Library, and Action Bar still appear on setup screens.

### User Stories

1. As a player on a setup screen, I want left-click on an Action Button to perform its Default Action, so that I can act without a separate control.
2. As a player on a setup screen, I want right-click on an Action Button to open a context menu of legal actions, so that I can choose an action for that button.
3. As a player, I want a locked Action Slot to refuse pickup, so that a locked Item or shortcut stays in place.
4. As a player, I want a locked Action Slot to refuse a drop, so that I cannot place an Action Button onto it.
5. As a player, I want a locked Action Slot to refuse a swap, so that a locked occupant cannot be displaced.
6. As a player, I want a locked Action Slot to refuse auto-place, so that Default Action cannot move a locked Action Button.
7. As a player, I want an Action Slot to accept only the Action Button kinds it is configured for, so that an Ability cannot land in an Item Action Slot.
8. As a player, I want an illegal drop to cancel and leave the Action Button where it was, so that a rejected drop is recoverable.
9. As a player in Prepare, I want Stash, Inventory, Loadout, Ability Library, and Action Bar to remain visible, so that shared controls do not hide setup.
10. As a player, I want Stash, Inventory, Loadout, Ability Library, and Action Bar Action Buttons to share these rules, so that every Action Slot behaves the same way.
11. As a developer, I want lock and accepted-kind checks to stay in one shared Action Button path, so that a later setup screen does not invent a second rule set.

### Implementation Decisions

See Tech decisions below. Plan approval covers the to-spec seam quiz.

### Testing Decisions

See BDD cases below. Tests assert observable click, menu, lock, kind, and setup-screen outcomes. They do not assert private helper calls.

### Out of Scope

* TAC-35 Default Action placement: first empty or merge Action Slot, then swap, displaced Item to Inventory, Prepare Stash equip, and context-menu filtering of illegal actions
* TAC-34 Stash drag onto a Loadout Action Slot
* TAC-36 moving Loadout Items between Characters
* TAC-37 rearranging Action Bar shortcuts
* TAC-38 positional Inventory and Stash Action Slots, including stack splitting
* TAC-39 Campsite setup
* Pickup highlight and dim, owned by TAC-28
* One Item in one Container, owned by TAC-27
* Loadout lock during Combat Encounters as a Combat rule, owned by TAC-33, except that TAC-24 still requires a locked Action Slot to refuse pickup, drop, swap, and auto-place
* Lock UI
* New persistence
* Rations and Shop

### Further Notes

TAC-24 owns the shared Action Button controls. TAC-35 owns what Default Action and the context menu do in each context. Implement must keep that split.

## Tech decisions

**Seams (highest existing seams, preferred):**

1. Setup-screen Action Button click and context-menu routing on the shared HUD interaction host.
2. Shared Action Button pickup, drop, and auto-place checks used by Stash, Inventory, Loadout, Ability Library, and Action Bar surfaces.
3. Domain Action Slot and Container lock and accepted-kind rules.
4. Prepare setup-screen markup for Stash, Inventory, Loadout, Ability Library, and Action Bar presence.

**Keep landed ownership:**

* Keep shared click, menu, lock, and kind checks on the existing Action Button path.
* Keep each surface's Default Action and menu contents on that surface.
* Keep Container and Action Slot lock in domain state. Presentation maps that lock onto Action Button payloads and drop targets.
* Keep accepted kinds on the Action Slot or drop target. Item Action Slots accept Item kinds. Loadout Action Slots accept the matching Equipment or Orb kind. Ability Library accepts Ability. Action Bar accepts Ability and Consumable.
* Do not add a new persistence path.
* Do not rewrite drag, drop, swap, or pickup highlighting already on `main`.

**Lock:**

* A locked Action Button cannot be picked up or auto-placed.
* A drop onto a locked Action Slot cancels.
* A swap that would pick up or drop onto a locked Action Slot cancels.
* Locked Loadout Action Slots during a Combat Encounter continue to use this same lock rule.

**Kinds:**

* An Action Slot accepts only configured Action Button kinds.
* Ability shortcuts cannot drop into Item Action Slots.
* An illegal kind drop cancels and restores the original Action Slot.

**Default Action and context menu, TAC-24 scope only:**

* Left-click runs the current surface Default Action.
* Right-click opens the current surface context menu.
* TAC-35 remains the ticket for empty-then-swap placement, Stash Default Action equip, and showing only legal menu actions.

**Implement stance:**

* Re-assess the BDD cases against current `main`.
* Keep landed behavior that already meets TAC-24.
* Change production code only for a remaining TAC-24 acceptance-criteria gap.
* If a planned test does not yet prove its case, tighten that test without rewriting the feature.

## BDD Given-When-Then test cases

Keep the ticket's planned tests. Add the lock, kind, and shared-screen cases required by the acceptance criteria.

1. Given an unlocked Action Button, when the player left-clicks it, then its Default Action runs.
2. Given an Action Button, when the player right-clicks it, then a context menu of legal actions opens.
3. Given a locked Action Slot, when the player tries to pick it up, then the Action Button stays in place.
4. Given a locked Action Slot, when the player tries to drop onto it, then the Action Button stays in place.
5. Given a locked occupied Action Slot, when the player tries to swap onto it, then both Action Buttons stay in place.
6. Given a locked Action Slot, when Default Action would auto-place it, then the Action Button stays in place.
7. Given an Action Slot that does not accept that Action Button kind, when the player drops onto it, then the drop cancels.
8. Given an Item Action Slot, when the player drops an Ability Action Button onto it, then the drop cancels.
9. Given Prepare setup-screen markup, when inspected, then Stash, Inventory, Loadout, Ability Library, and Action Bar are present.
10. Given Stash, Inventory, Loadout, Ability Library, and Action Bar Action Buttons, when the player left-clicks or right-clicks one, then the shared Default Action and context-menu routing runs.

Existing tests already cover cases 1, 2, 3, 4, 6, 7, and 9 at the current seams. Implement should re-assess those tests and add cases 5, 8, and 10 only if they are still valid, valuable, and not already proven.

## Design links

* `Docs/design/items/containers.md`
* `Docs/design/items/prepare.md`
* `Docs/design/items/stash.md`
* `Docs/design/items/inventory.md`
* `Docs/design/items/loadout.md`
* `Docs/design/combat/ability-library.md`
* `Docs/design/combat/action-bar.md`
* `GLOSSARY.md`

## Glossary proposals

Add:

**Default Action**:
The action a left-click runs on an **Action Button**.
_Avoid_: primary action, auto-equip, quick equip

No other glossary change. **Action Button**, **Action Slot**, and **Container** already name the shared controls, lock, and accepted kinds.

TAC-35's posted Plan already proposes **Default Action** with empty-then-swap placement. If both Plans are approved, the serialized writer should keep one glossary entry. TAC-24's proposal is the shared-control meaning. TAC-35's placement sentence belongs with TAC-35.

Do not write `GLOSSARY.md` in Plan. The serialized writer puts accepted updates on this ticket's core branch after Plan approval.

## ADR proposals

None. Shared Action Button controls, Action Slot lock, and accepted kinds are product rules already recorded in `Docs/design/items/containers.md`. They are not a surprising architectural trade-off.

## Ticket split

None. TAC-24 stays in Plan with its current scope. No new Backlog tickets.

TAC-35 remains the separate ticket for richer Default Action and context-menu placement. TAC-27 and TAC-28 remain blocked by TAC-24.

## Grilling

Not used. Acceptance criteria, planned tests, design links, and glossary terms were already clear. Remaining details were resolved from the ticket, `Docs/design/items/containers.md`, related design docs, and the Action Button code on `main`.

## Impediment

None. TAC-24 is in Plan, unflagged, and assigned to Travis French.
