# TAC-35 Plan: Use Default Action and context menu

Cloud Agent: https://cursor.com/agents/bc-5130524c-4922-5750-afa3-030ca239efde

Ticket branch: `cursor/tac-35-ticket-agent-59b9`

Previous Plan branch: `cursor/tac-35-default-action-35ac` at `dbf27c5a`

## PR target

**Target branch:** `main`

TAC-35 depends on positional Loadout Action Slots and occupied-slot swap. That work is now on `main`:

- TAC-29 / PR #80 and TAC-31 / PR #81 first landed on `cursor/tac-23-action-slots-8ca0`
- Combined TAC-23 PR #86 squash-merged that integration branch to `main` at `9e7531b136ebaebec91e3eb73ac78a2f9a4b6455`
- `main` now contains the Action Slot domain, positional Loadout placement, and occupied Loadout swap that Default Action must reuse
- The earlier Plan targeted the integration branch only because that work had not yet merged to `main`

Plan and Implement against `main` at `9e7531b1` or later. The TAC-35 PR targets `main`. Pull requests that target `main` run CI.

## Current behavior this Plan changes

On `main`, left-click already reaches each screen’s Default Action, and right-click already opens a context menu. The missing rules are:

- Ability Orb, Passive Orb, and Support Orb Default Action uses the first empty legal Action Slot, then fails when those Action Slots are full. It does not swap.
- Equipment Default Action already replaces an occupied matching Equipment Action Slot and sends the displaced Item to the Inventory.
- A Support Orb with no selected Ability Orb links to the first equipped Ability Orb, not the first compatible one.
- Stash Default Action takes the Item into the Inventory. It does not equip or link Equipment or Orbs.
- The Ability Library context menu offers Use outside Combat.
- Inventory has no Item cap. Party Inventory Add currently always succeeds. Drops onto a locked Inventory Container already fail. Default Action must check Inventory acceptance before committing a swap.

## Spec

### Problem Statement

A player handling Action Buttons has to hunt for a special control to equip, unequip, swap, or inspect. Left-click does not yet follow Default Action placement, and the context menu can offer actions that are not legal in the current context.

### Solution

Left-click runs Default Action. Right-click opens a context menu of only the legal actions for that Action Button in the current context.

Default Action prefers the first legal Action Slot in display order. Empty and merge beat swap. If no empty or merge Action Slot exists, Default Action swaps with the first occupied legal Action Slot. The displaced Item goes to the first legal Inventory Action Slot. During Prepare, a displaced Loadout Item still goes to the Inventory, not the Stash. If the displaced Item cannot enter the Inventory, Default Action fails and nothing moves.

Unequipped Equipment and Orbs equip or link to the selected Character. Equipped Equipment and Orbs unequip or unlink to the Inventory.

### User Stories

1. As a player, I want left-click to run Default Action, so that I can equip, unequip, swap, or inspect without hunting for a special control.
2. As a player, I want right-click to open a context menu of legal actions, so that I can choose a specific legal action for that Action Button.
3. As a player, I want left-click on unequipped Equipment to equip it to the selected Character, so that I can outfit that Character quickly.
4. As a player, I want left-click on an unequipped Orb to equip or link it to the selected Character, so that I can fill Loadout Action Slots quickly.
5. As a player, I want left-click on equipped Equipment to unequip it to the Inventory, so that I can free that Equipment Action Slot.
6. As a player, I want left-click on an equipped Orb to unequip or unlink it to the Inventory, so that I can free that Orb Action Slot.
7. As a player, I want Default Action to use the first empty legal Action Slot before swapping, so that I do not displace an Item while a gap remains.
8. As a player, I want Default Action to keep empty gaps in display order, so that later empty Action Slots stay empty when an earlier gap exists.
9. As a player, I want a stackable Item to merge into the first matching stack with room before using an empty Action Slot, so that stacks stay compact.
10. As a player, I want Default Action to swap with the first occupied legal Action Slot when no empty or merge Action Slot exists, so that I can replace a full Loadout without dragging.
11. As a player, I want the displaced Item from that swap to enter the Inventory, so that the Loadout still holds one Item per Action Slot.
12. As a player in Prepare, I want a displaced Loadout Item to enter the Inventory rather than the Stash, so that Adventure gear stays with the Party.
13. As a player, I want Default Action to fail and move nothing when the displaced Item cannot enter the Inventory, so that a Loadout Item is never lost.
14. As a player, I want a Support Orb with no selected Ability Orb to link to the first compatible equipped Ability Orb, so that linking still works without an extra selection step.
15. As a player, I want a Support Orb to prefer the selected Ability Orb when one is selected, so that I can choose which Ability receives the Support Orb.
16. As a player, I want linked Support Orbs to stay with their Ability Orb when Default Action swaps that Ability Orb, so that Support links are not broken by a swap.
17. As a player in Prepare, I want left-click on Stash Equipment or an Orb to equip or link it to the selected Character, so that Prepare uses the same Default Action as other setup screens.
18. As a player in Prepare, I want the context menu Take action to move a Stash Item into the Inventory without equipping it, so that I can pack without changing Loadout.
19. As a player, I want left-click on a Stash Consumable or Ration to take it into the Inventory, so that stackable Items are packed rather than equipped.
20. As a player on an Adventure, I want left-click on an Inventory Consumable to use it, so that Consumable use stays on the Action Button.
21. As a player in Prepare, I want left-click on an Inventory Consumable to leave it unused, so that Consumables are used during the Adventure.
22. As a player, I want left-click on an Ability Library or Action Bar Ability during Combat to use that Ability, so that Combat keeps its current shortcut.
23. As a player, I want left-click on an Ability Library or Action Bar Ability outside Combat to inspect it, so that setup does not spend a Combat action.
24. As a player, I want the context menu to hide Equip, Unequip, Link, and Unlink when the Loadout is locked, so that Combat lock stays readable.
25. As a player, I want the context menu to hide Return to Stash when the Stash is unreachable, so that Adventure setup does not offer Town actions.
26. As a player, I want the context menu to hide Use for an Ability outside Combat, so that the menu matches the current context.
27. As a player, I want a failed Default Action to leave every Item in its original Container and Action Slot, so that a rejected click is recoverable.
28. As a player, I want drag, drop, swap, lock, and pickup highlighting from earlier TAC-23 tickets to keep working, so that Default Action does not undo those rules.

### Implementation Decisions

See Tech decisions below. Plan approval covers the to-spec seam quiz.

### Testing Decisions

See BDD cases below. Tests assert observable Container, Loadout, Inventory, and menu outcomes through the setup-screen Action Button surface. They do not assert private helper calls.

### Out of Scope

- Dragging a Stash Item onto a Loadout Action Slot (TAC-34)
- Moving Loadout Items between Characters (TAC-36)
- Rearranging Action Bar shortcuts (TAC-37)
- Making Inventory and Stash Action Slots positional, including stack splitting (TAC-38)
- Campsite setup (TAC-39)
- Lock UI
- New persistence
- Changing drop, swap, lock, or pickup-highlight rules already delivered on `main`
- Destroying Items through the leftover Drop menu action, except hiding Drop when it is not legal

### Further Notes

TAC-38 may land on `main` before or after TAC-35. Default Action must place a displaced Item into the Inventory using the Inventory placement that exists at Implement time. If positional Inventory Action Slots exist, use the first legal Inventory Action Slot in display order. If Inventory is still a bag, adding the Item to the Inventory is that placement.

## Tech decisions

**Seams (highest existing seams, preferred):**

1. Setup-screen Default Action and context menu on the Party Loadout surface. Existing EditMode tests already construct that surface, call Default Action, and read Party Loadout and Inventory state.
2. Party Loadout, Orb, and Inventory operations that already equip, unequip, link, unlink, and swap. Default Action chooses the destination; those operations perform the move.
3. Shared Action Button click routing already sends left-click to Default Action and right-click to the context menu. TAC-24 covered that routing. TAC-35 changes what Default Action and the menu do.

**Placement rule:**

- Walk legal destination Action Slots in display order.
- Non-stacking Item: first empty legal Action Slot.
- Stackable Item: first matching stack with room, otherwise first empty legal Action Slot.
- If none of those exist: swap with the first occupied legal Action Slot.
- Equipment has one legal Action Slot per Equipment kind. Empty uses that Action Slot. Occupied swaps and sends the displaced Equipment to the Inventory.
- Ability Orb, Passive Orb, and Support Orb Action Slots are positional. A gap is used before any swap.
- Support Orb destinations are the selected Ability Orb’s Support Action Slots. With no selected Ability Orb, use the first compatible equipped Ability Orb in Ability Orb Action Slot order.

**Swap destination and atomicity:**

- Displaced Loadout Item goes to the Inventory, including during Prepare.
- Reuse the occupied-slot swap already used by drag, including TAC-30 Support Orb ownership: linked Support Orbs stay with their Ability Orb.
- Check Inventory acceptance before committing the swap. If the Inventory cannot accept the displaced Item, return failure and leave every Item where it was.
- Inventory has no Item cap. Party Inventory Add currently always succeeds. The planned “cannot enter the Inventory” case locks the Inventory Container so Default Action fails and nothing moves. Do not add an Inventory cap.

**Stash Default Action:**

- Prepare uses the same Action Button rules as other setup screens.
- Stash Equipment or Orb: equip or link to the selected Character, using the same empty-then-swap rule. The Item leaves the Stash. It does not enter the Inventory unless a swap displaces a Loadout Item.
- Stash Consumable or Ration: take into the Inventory.
- Context menu Take remains available on a Stash Item so Prepare can pack without equipping.
- TAC-34 still owns Stash drag onto a Loadout Action Slot.

**Other Default Actions to keep:**

- Equipped Equipment or Orb: unequip or unlink to the Inventory.
- Inventory Consumable on an Adventure: use.
- Inventory Consumable in Prepare: do not use.
- Ability Library and Action Bar during Combat: use the Ability.
- Ability Library and Action Bar outside Combat: inspect.
- Locked Loadout Action Slot: Default Action fails and the Item stays equipped.

**Context menu legal actions:**

Show an action only when it can succeed in the current context.

- Unequipped Equipment or Orb, Loadout unlocked: Equip or Link.
- Equipped Equipment or Orb, Loadout unlocked: Unequip or Unlink.
- Stash Item in Prepare: Take.
- Inventory or Loadout Item in Prepare: Return to Stash.
- Inventory Consumable on an Adventure: Use.
- Ability during Combat: Use.
- Ability outside Combat: Inspect.
- Loadout locked: no Loadout move actions.
- Stash unreachable: no Take or Return to Stash.
- Drop stays hidden unless that discard is legal in the current context. TAC-35 does not add a new discard flow.

**Code ownership:**

- Keep Default Action choice in Presentation, next to the existing setup-screen Action Button surface.
- Keep legality, occupancy, swap, and Inventory membership in Party / Loadout / Orb domain operations.
- Do not add a new persistence path.
- Do not rewrite drag and drop.

## BDD Given-When-Then test cases

Keep the ticket’s planned tests and add the cases required by the design rules above.

1. Given unequipped Equipment and an empty legal Loadout Action Slot, when the player left-clicks the Equipment, then it equips into that Action Slot.
2. Given equipped Equipment, when the player left-clicks it, then it unequips into the Inventory.
3. Given an unequipped Ability Orb and an empty earlier Ability Orb Action Slot with a later occupied Action Slot, when the player left-clicks the Ability Orb, then it equips into the first empty Ability Orb Action Slot.
4. Given full legal Loadout Action Slots, when the player left-clicks an unequipped Orb, then it swaps with the first occupied legal Action Slot.
5. Given that swap, when the Loadout refreshes, then the displaced Orb is in the Inventory.
6. Given Prepare, full legal Loadout Action Slots, and a Stash Orb, when the player left-clicks the Stash Orb, then the Orb equips and the displaced Loadout Item enters the Inventory, not the Stash.
7. Given a displaced Item that cannot enter the Inventory, when Default Action would swap, then nothing moves.
8. Given a Support Orb, no selected Ability Orb, and a first equipped Ability Orb that cannot take that Support Orb, when the player left-clicks the Support Orb, then it links to the first compatible equipped Ability Orb.
9. Given an equipped Ability Orb with linked Support Orbs and full Ability Orb Action Slots, when Default Action swaps that Ability Orb, then those Support Orbs stay linked to the displaced Ability Orb in the Inventory.
10. Given equipped Passive Orb, when the player left-clicks it, then it unequips into the Inventory.
11. Given a locked Loadout Action Slot, when the player left-clicks equipped Equipment, then the Equipment stays equipped.
12. Given an Action Button, when the player right-clicks it, then the context menu lists only legal actions.
13. Given an Ability Library Action Button outside Combat, when the player right-clicks it, then the context menu does not list Use.
14. Given a Loadout Action Button during a Combat Encounter, when the player right-clicks it, then the context menu does not list Equip or Unequip.
15. Given a Stash Equipment Action Button in Prepare, when the player left-clicks it, then that Equipment equips to the selected Character and does not enter the Inventory.
16. Given a Stash Consumable in Prepare, when the player left-clicks it, then it enters the Inventory.

## Design links

- `Docs/design/items/containers.md`
- `Docs/design/items/loadout.md`
- `Docs/design/items/inventory.md`
- `Docs/design/items/prepare.md`
- `Docs/design/items/stash.md`
- `Docs/design/items/orbs.md`
- `Docs/design/items/ability-orbs.md`
- `Docs/design/items/support-orbs.md`
- `Docs/design/items/passive-orbs.md`
- `Docs/design/combat/ability-library.md`
- `Docs/design/combat/action-bar.md`
- `GLOSSARY.md`

## Glossary proposals

Add:

**Default Action**:
The action a left-click runs on an **Action Button**. Default Action prefers the first legal **Action Slot** in display order, using an empty or merge **Action Slot** before a swap.
_Avoid_: primary action, auto-equip, quick equip

No other glossary change. **Action Button** already names Default Action, context menu, and drag.

## ADR proposals

None. Empty-then-swap Default Action, displaced Items going to the Inventory, and Prepare not returning displaced Loadout Items to the Stash are already recorded in `Docs/design/items/containers.md`. Those rules are product behavior, not a surprising architectural trade-off.

## Ticket split

None. TAC-35 stays in Plan with its current scope. No new Backlog tickets.

TAC-34, TAC-36, TAC-37, TAC-38, and TAC-39 remain separate tickets. TAC-39 stays blocked by TAC-35.

## Grilling

Not used. Acceptance criteria, planned tests, the containers design link, and glossary terms were already clear. Remaining details were resolved from `Docs/design/items/containers.md`, related design docs, and the Action Button code on `main`. The PR target was revised after TAC-23 PR #86 merged to `main`.

## Impediment

None.
