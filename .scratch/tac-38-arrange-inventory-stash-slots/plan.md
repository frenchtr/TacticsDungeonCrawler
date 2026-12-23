# Plan: TAC-38 Arrange Inventory and Stash Action Slots

Cloud Agent: https://cursor.com/agents/bc-3a82b635-8af5-5cdf-918b-d9fdba14198c

Parent: TAC-23 Improve Action Slot experience

## Spec

### Problem Statement

As a player arranging Items, Inventory and Stash Action Slots are not positional. The Party panel lists unique Item templates with counts, sorts Inventory by item id, and pads empty Inventory tiles that have no Action Slot index. Dropping an Inventory Item back onto the Inventory does not move it. Two copies of the same Equipment or Orb collapse into one counted tile. Identical Consumables already share a count, but that count is not a stack living in a chosen Action Slot. Empty gaps cannot exist, so an Item cannot stay where the player dropped it.

### Solution

Inventory and Stash Action Slots become positional, uncapped Containers with the same drag, drop, swap, stack, highlight, and dim rules. An Item stays in the Action Slot it is dropped on. Empty gaps stay empty after refresh. Identical Consumables merge into one stack in that Action Slot. Equipment and Orbs take one Action Slot each. The Containers show enough empty Action Slots for placement and gaps. Stack splitting waits.

### User Stories

1. As a player arranging Inventory Items, I want to drop an Item onto an empty Inventory Action Slot, so that the Item stays in that Action Slot.
2. As a player arranging Stash Items, I want to drop an Item onto an empty Stash Action Slot, so that the Item stays in that Action Slot.
3. As a player leaving space in a Container, I want empty Action Slots between occupied Action Slots to stay empty after refresh, so that my arrangement survives.
4. As a player carrying Consumables, I want identical Consumables dropped onto a matching stack to merge, so that one Action Slot holds the stack.
5. As a player carrying Equipment and Orbs, I want each copy to take one Action Slot, so that two Iron Swords occupy two Action Slots.
6. As a player rearranging a Container, I want a drop onto an occupied Action Slot to swap when both Items can land legally, so that I can trade places without a free gap.
7. As a player dropping an identical Consumable onto a matching stack, I want the stacks to merge instead of swapping, so that stack rules beat swap.
8. As a player in Prepare, I want a Stash Item dropped onto an empty Inventory Action Slot to land in that Action Slot, so that taking an Item keeps the destination I chose.
9. As a player in Prepare, I want an Inventory Item dropped onto an empty Stash Action Slot to land in that Action Slot, so that returning an Item keeps the destination I chose.
10. As a player receiving an Item with no chosen Action Slot, I want a stackable Item to join the first matching stack with room, otherwise the first empty Action Slot, so that Rewards, unequip, and Take still place Items without compacting existing gaps.
11. As a player viewing an empty or partly filled Inventory or Stash, I want enough empty Action Slots for placement and gaps, so that I can drop past the last occupied Action Slot.
12. As a player with no Item cap, I want Inventory and Stash to grow when I place an Item past the current last Action Slot, so that carrying more Items never fails for lack of slots.
13. As a later browse ticket, I want positional Action Slots and gaps to remain the unfiltered layout, so that search, sort, and kind chips can restore that layout.

### Implementation Decisions

- Inventory and Stash own growable positional Action Slots. Empty Action Slots stay empty. Refresh, pool rebuild, and holdings queries do not compact gaps.
- Positional Action Slots are the arrangement source of truth. `Count`, `Contains`, and available-pool totals remain holdings queries over those Action Slots.
- Each Inventory or Stash Action Slot holds one Item instance, or one stack of identical Consumables or Rations. Equipment, Ability Orbs, Support Orbs, and Passive Orbs never share an Action Slot.
- Ability Orb Action Slots keep the live Ability Orb Item and its Support Container, matching TAC-30.
- Drag payloads and drop targets for Inventory and Stash carry the source and destination Action Slot index. Two copies of the same Equipment are distinct because they occupy different Action Slots.
- A drop onto an empty legal Inventory or Stash Action Slot places the Item in that exact Action Slot, growing the Container when the index is past the current last Action Slot.
- A drop of identical Consumables onto a matching stack merges the whole dragged stack into that Action Slot. No stack cap is designed, so a matching stack always has room. If a later cap appears, leftover count uses the first empty Action Slot.
- A drop onto an occupied Action Slot that is not a matching merge swaps the two occupants when each can legally occupy the Action Slot it would land in. Otherwise the drop cancels and both Items return home.
- Ability shortcuts cannot drop into Inventory or Stash Item Action Slots.
- Same-Container rearrange is legal. Current Inventory Equipment drops onto Inventory are rejected because the payload is already in the pool; that rejection goes away.
- Cross-Container Prepare drops use the destination Action Slot index. Taking a Stash Item onto Inventory, or returning an Inventory Item to Stash, places it in the dropped-on Action Slot, merging first when the destination is a matching Consumable stack with room.
- Entries with no chosen Action Slot use Default Action placement from Containers design: a non-stacking Item uses the first empty Action Slot; a stackable Item merges into the first matching stack with room, otherwise the first empty Action Slot. That placement fills the first gap and does not compact later gaps. Full left-click Default Action remains TAC-35.
- Starting Stash fill, Take, Return to Stash, unequip, unlink, Reward grant, and successful Adventure return all write positional Action Slots through that unnamed-entry rule, except a player drop that names a destination Action Slot.
- Inventory already pads empty tiles to the visible grid, with a minimum of 40. Those empty tiles become real empty Action Slots with indices. Stash uses the same padding rule. Padding never compact-fills gaps.
- Pickup highlight and dim from TAC-28 apply to Inventory and Stash Action Slots, including empty placement slots. Occupied matching Consumable stacks stay lit for merge. Occupied swap destinations stay lit when the swap is legal.
- Inventory stays usable during Combat for Consumable use and Action Bar shortcuts. Loadout lock from TAC-33 stays unchanged.
- Existing tests that read holdings counts keep using count queries. Tests that assumed one compacted tile per template must follow positional Action Slots.

### Testing Decisions

- Test observable Container behavior: which Action Slot holds which Item or stack, whether gaps stay empty, stack counts, and swap or cancel outcomes.
- Prefer the existing PartyLoadoutView drop and refresh seam used by TAC-29 and TAC-31, plus Inventory and Stash positional queries.
- Keep tests in EditMode. Domain placement can be asserted without a scene when the view is not required.
- Re-assess these cases at Implement. Write and run automated tests only then.

### Out of Scope

- Search, sort, and kind chips: TAC-41, TAC-42, TAC-43.
- Stack splitting.
- Ration content. Rations are named and undesigned. The stack rule applies when Rations exist.
- Shop buy and sell.
- Lock UI.
- New persistence. Stash and Inventory arrangement last for the current play session.
- TAC-35 left-click Default Action and context menu, beyond unnamed-entry placement.
- TAC-34 one-drag Stash equip, except that a Stash-to-Inventory drop must honor the destination Action Slot.
- Action Bar rearrange (TAC-37).

### Further Notes

Current integration-branch behavior that this ticket changes:

- `Inventory` and `Stash` store template counts, not Action Slot positions.
- Inventory display walks unique Equipment, Consumable, Passive Orb, Ability Orb, and Support Orb pools. Inventory sorts by item id. Two Silk Robes in the starting Stash currently share one counted tile.
- Empty Inventory tiles are padding without `SlotIndex`. Stash shows occupied tiles only.
- Dropping a pool Item onto Inventory currently leaves it in the Inventory with no move. Dropping Inventory Equipment onto Inventory is rejected.

## Tech decisions

### PR target branch

**`cursor/tac-23-action-slots-8ca0`**

Do not target `main`.

Why:

- TAC-23 comments record that combined review is one PR from the integration branch into `main`, and that child PRs target `cursor/tac-23-action-slots-8ca0`.
- TAC-24 through TAC-33, including blockers TAC-27 and TAC-31, merged to that branch. Latest integration commit is `7fd287961731be3d60a01f168cfe17576df0bae4`. The branch has not merged to `main`.
- Child PRs #72, #74, #75, #76, #77, #79, #80, #81, #82, #83, and #84 all used that base. TAC-29 and TAC-31 named the same target.
- `factory-config.tac.md` says the Plan names the integration branch when related tickets must be tested together. TAC-38 depends on Container ownership, positional Loadout Action Slots, swap, highlight, and Ability Orb Support Containers that exist only on the integration branch.
- `main` is at `8c2aead525e38dee4aa7cb61b9f951ca951d851d`. It has factory docs, but it does not have `Assets/Runtime/Domain/ActionSlots/` or the TAC-23 Action Slot work. A PR from TAC-38 into `main` would miss its blockers.

The TAC-38 core branch is created from `cursor/tac-23-action-slots-8ca0`. Pull requests into that integration branch do not run CI. Implement still runs lint and tests locally. Combined TAC-23 review stays on the integration branch until a later human merge to `main`.

### Ticket core branch name

**`cursor/tac-38-inventory-stash-slots`**

Prior child branches used `cursor/tac-<n>-<slug>-<suffix>`, for example `cursor/tac-29-positional-loadout-slots-91a3` and `cursor/tac-31-swap-action-slots-4924`. The ticket agent may append a suffix. The PR base remains `cursor/tac-23-action-slots-8ca0`.

### Test seams

Plan approval covers these seams. Implement does not ask again.

1. **PartyLoadoutView drop and refresh.** Highest player seam, already used by `PositionalLoadoutActionSlotTests` and `OccupiedActionSlotSwapTests`. Drive Inventory and Stash drops through `ApplyDrop`, then read Action Slot contents after `Refresh`.
2. **Inventory and Stash positional Action Slot queries.** Domain seam for placement, gaps, stack merge, one-slot Equipment and Orbs, unnamed-entry placement, and holdings counts.

Use both. The view seam proves the player drop. The domain seam proves Container rules without relying on compacted pool lists.

### Other tech decisions

- Reuse `PositionalActionSlots<T>` gap behavior. Loadout keeps a fixed slot count. Inventory and Stash need a growable positional store, either by extending that type or wrapping it. Empty slots stay empty either way.
- Keep `Container` lock objects already created on PartyLoadoutView for Stash and Inventory. Inventory and Stash stay unlocked in this ticket.
- `HudDropTarget.SlotIndex` already exists for Loadout. Inventory and Stash occupied and empty tiles must set it. `HudIconPayload` must identify the source Action Slot so two identical Equipment copies can move independently.
- Keep Ability Orb instance identity in Stash and Inventory Action Slots. Do not collapse Ability Orbs to template counts.
- Holdings APIs (`Count`, `Contains`, `HasItem`, available pools) stay. Pool rebuild may still group templates for counts, but display order comes from Action Slot order, including gaps.
- Starting Stash `silk_robe` count 2 and `health_potion` count 2 become two Silk Robe Action Slots and one Health Potion stack of 2, placed by unnamed-entry order.
- No ADR. Growable positional Containers follow the design docs and can be reversed without a surprising trade-off.
- No ticket split.

## BDD Given-When-Then test cases

Keep the ticket cases, with Stash gap coverage and one-slot Equipment copies made explicit. Added cases cover Drop and stack rules required by Containers design so occupied drops are defined.

1. Given an empty Inventory Action Slot, when the player drops an Inventory Item there, then the Item stays in that Action Slot.
2. Given an empty Stash Action Slot, when the player drops a Stash Item there, then the Item stays in that Action Slot.
3. Given Items in the first and fourth Inventory Action Slots, when the Inventory refreshes, then the second and third Action Slots stay empty.
4. Given Items in the first and fourth Stash Action Slots, when the Stash refreshes, then the second and third Action Slots stay empty.
5. Given a matching Consumable stack with room, when the player drops another of that Consumable onto it, then the stack count increases and the dragged Action Slot becomes empty.
6. Given two copies of the same Equipment, when they are placed in the Inventory or Stash, then they occupy two Action Slots.
7. Given an Orb, when it is placed in the Inventory or Stash, then it occupies one Action Slot.
8. Given two Items that can occupy each other's Inventory Action Slots, when one is dropped onto the occupied Action Slot and the destination is not a matching Consumable merge, then the Items swap.
9. Given a Stash Item and an empty Inventory Action Slot during Prepare, when the player drops the Stash Item there, then the Item leaves the Stash and stays in that Inventory Action Slot.
10. Given a stackable Consumable already in the Inventory, when another of that Consumable enters with no chosen Action Slot, then it merges into the first matching stack with room.
11. Given a non-stacking Item entering the Inventory with no chosen Action Slot, when a gap exists before later occupied Action Slots, then the Item occupies the first empty Action Slot and later gaps stay empty.

## Design links

- [Docs/design/items/inventory.md](Docs/design/items/inventory.md)
- [Docs/design/items/stash.md](Docs/design/items/stash.md)
- [Docs/design/items/containers.md](Docs/design/items/containers.md)
- [Docs/design/items/prepare.md](Docs/design/items/prepare.md)
- [Docs/design/items/loadout.md](Docs/design/items/loadout.md)
- [Docs/design/items/README.md](Docs/design/items/README.md)
- [Docs/design/items/browse.md](Docs/design/items/browse.md) — later TAC-41, TAC-42, TAC-43. TAC-38 leaves positional Action Slots and gaps as the unfiltered layout those tickets restore.
- [Docs/design/items/rewards.md](Docs/design/items/rewards.md) — Reward Items enter the Inventory through unnamed-entry placement.
- [GLOSSARY.md](GLOSSARY.md) — Inventory, Stash, Container, Action Slot, Item, Consumable, Ration, Equipment, Orb
- [Docs/adr/0006-module-ownership.md](Docs/adr/0006-module-ownership.md) — Party owns Inventory; Town owns Stash

## Glossary and ADR proposals

Propose text only. Do not edit `GLOSSARY.md` or `Docs/adr/` in Plan. The serialized writer puts accepted updates on this ticket's core branch.

### Glossary

**Inventory** — replace the current definition with:

The unequipped **Items** the **Party** is carrying on an **Adventure**. The **Inventory** is a **Container** whose **Action Slots** are positional. Equipped **Items** are not in the **Inventory**.
_Avoid_: Bag, loot pool, Loadout

**Stash** — replace the current definition with:

The unequipped **Items** kept in **Town** rather than taken on an **Adventure**. The **Stash** is a **Container** whose **Action Slots** are positional. The **Stash** is not lost on **Defeat**.
_Avoid_: Inventory, storage, vault, bank

**Action Slot** — keep the current definition. It already says the bound **Item**, or stack of identical **Items**, lives in that **Action Slot**.

No new glossary terms. "Stack" stays ordinary language for identical **Consumables** or **Rations** sharing one **Action Slot**.

### ADR

No ADR proposal. Positional uncapped Inventory and Stash Action Slots are the design already written in `inventory.md`, `stash.md`, and `containers.md`. Choosing a growable positional store is an implementation detail, not a hard-to-reverse surprising trade-off.

## Ticket split and out-of-scope tickets

No split. Inventory and Stash share one positional, stack, and drop rule set. Splitting them would duplicate the same Container work.

TAC-38 stays in Plan with the scope above.

Already separate, still blocked by TAC-38:

- TAC-41 Search Stash and Inventory Items
- TAC-42 Sort Stash and Inventory Action Slots
- TAC-43 Filter Stash and Inventory by kind

Also out of scope, with no new tickets:

- Stack splitting
- Ration content
- TAC-35 Default Action and context menu
- TAC-34 Equip from the Stash in one drag

## Impediment

None. Acceptance criteria, design links, blockers, and PR target are clear enough to Plan without grilling.
