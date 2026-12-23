# TAC-28 Plan: Light legal Action Slots on pickup

Cloud Agent: https://cursor.com/agents/bc-47f276a1-4f9c-5ef4-9a96-c596fe4107a1

Ticket branch: `cursor/tac-28-ticket-agent-50a0`

PR target: `main`

## Live state checked

- Jira TAC-28 is **Plan**, not Flagged. Travis moved it Done → Plan. There is no rejection comment naming a product gap.
- TAC-28 is still **blocked by TAC-24**. TAC-24 is also **Plan**, not Done. TAC-24 Action Button code is already on `main`.
- Ticket branch `cursor/tac-28-ticket-agent-50a0` is based on `origin/main` `9e7531b136ebaebec91e3eb73ac78a2f9a4b6455`.
- PR #77 merged TAC-28 to `cursor/tac-23-action-slots-8ca0`. PR #84 later matched pickup highlighting to real Loadout drop rules. Combined TAC-23 PR #86 squash-merged that work to `main` at `9e7531b1`.
- No open GitHub PR still requires the old TAC-23 integration branch. The only open PR is unrelated #68.
- Sibling TAC-23 tickets TAC-24 through TAC-27 and TAC-34 through TAC-39 are in Plan. TAC-29 through TAC-33 are Done. TAC-39 is Flagged. Those tickets stay out of this Plan except as landed dependencies.

## Who this is for

A player dragging an **Action Button** should see legal destination **Action Slots** light and illegal ones dim as soon as pickup starts, including locked **Action Slots**, and see that look clear when the drag is cancelled. A developer should be able to verify that landed behavior on `main` without rebuilding it.

## Current main vs acceptance criteria

Current `main` already implements the ticket on the shared HUD drag path used by **Stash**, **Inventory**, **Loadout**, **Ability Library**, and **Prepare** **Action Bar**.

| Acceptance criterion | Current `main` |
| --- | --- |
| Picking up a pickable **Action Button** lights legal destination **Action Slots**. | `HudInteractionHost.OnDragStarted` calls `HighlightDropTargets`, which adds `drop-valid` when the destination is unlocked and both `ActionButtonControls.CanDrop` and `Surface.CanDrop` succeed. `CombatHud.uss` styles `.icon-slot.drop-valid` and `.ability.drop-valid`. Covered by `GivenPickableActionButton_WhenPickedUp_ThenLegalActionSlotsLightUp`. |
| Picking up a pickable **Action Button** dims illegal destination **Action Slots**. | The same highlight pass adds `drop-invalid` when the destination is not valid. Covered by `GivenPickableActionButtonPickup_WhenIllegalActionSlotsAreShown_ThenThoseActionSlotsAreDimmed`. Loadout legality, including incompatible Support links and illegal occupied swaps, is covered by `LoadoutPickupCanDropTests` against `PartyLoadoutView.CanDrop`. |
| The light and dim appear as soon as the **Action Button** is picked up. | Highlighting runs in `OnDragStarted`, which fires when `HudIconManipulator` crosses the drag threshold. There is no hover-only wait on this path. |
| A locked **Action Slot** dims while an **Action Button** is being dragged. | `HighlightDropTargets` treats `target.IsLocked` as illegal. `PartyLoadoutView` registers **Loadout** drop targets with `loadoutContainer.IsLocked`. Covered by `GivenLockedActionSlot_WhenActionButtonIsDragged_ThenLockedActionSlotDims`. |
| Cancelling the drag clears the light and dim. | `OnDragCancelled` calls `ClearDragVisuals`, which removes `drop-valid` and `drop-invalid`. Covered by `GivenDragInProgress_WhenCancelled_ThenActionSlotsReturnToNormalLook`. |

**Product conclusion:** current `main` already meets the five acceptance criteria on the landed setup path. Implement is verification plus gap-fill only. Do not rebuild pickup highlighting.

## Remaining gaps

These are named from code and tests, not from guesswork.

1. **Loadout light/dim is split across two test seams.** `ActionSlotPickupHighlightTests` asserts `drop-valid` / `drop-invalid` on a fake surface that only uses `ActionButtonControls.CanDrop`. `LoadoutPickupCanDropTests` asserts `PartyLoadoutView.CanDrop` booleans, including Hemorrhage on Shield Wall, War Hammer on Armor, legal occupied Passive and Support swaps, duplicate Ability Orbs, and unique Support links. No test asserts that a **Loadout** pickup actually puts those `CanDrop` results onto **Action Slot** classes.

2. **Combat Encounter locked Loadout dim is not asserted as highlight classes.** `CombatLoadoutLockTests` proves locked **Loadout** moves stay put. `PartyLoadoutView` registers locked **Loadout** targets, and `HudInteractionHost` dims locked targets. No test picks up an **Inventory** **Consumable** during a **Combat Encounter** and asserts those locked **Loadout** **Action Slots** have `drop-invalid`.

3. **Combat Action Bar Consumable Action Slots are not registered as drop targets.** `CombatHudChrome.RebuildAbilities` registers the Action Bar container and Ability buttons, then binds Consumable **Action Bar** buttons without `RegisterDropTarget`. **Prepare** `CombatHud.RefreshPrepareActionBar` does register Ability, Consumable, and empty **Action Bar** **Action Slots**. Rearranging **Action Bar** shortcuts is TAC-37. TAC-28 Implement should verify **Prepare** **Action Bar** highlighting and leave Combat **Action Bar** rearrange highlighting to TAC-37 unless Plan approval explicitly pulls that Combat registration into this ticket.

4. **Orb Workshop leftover drag helpers are unused.** `OrbWorkshopView` still has private `OnDragStarted` / `HighlightDropTargets` that dim only the hovered illegal target. Live pickup goes through `HudInteractionHost.BindIcon`. This is leftover code, not the player path. Do not expand TAC-28 into an Orb Workshop cleanup.

No missing light/dim product behavior was found on **Stash**, **Inventory**, **Loadout**, **Ability Library**, or **Prepare** **Action Bar**.

## Spec

### Problem Statement

A player dragging an **Action Button** needs to see where it can go before the drop. Legal destination **Action Slots** should light. Illegal ones, including locked **Action Slots**, should dim. That look should appear as soon as pickup starts and clear when the drag is cancelled.

### Solution

Keep the landed shared pickup highlight: as soon as a pickable **Action Button** is picked up, every registered destination **Action Slot** lights if the drop is legal and dims if it is not. Cancel clears the light and dim. Implement verifies that landed behavior on `main` and fills the named test gaps.

### User Stories

1. As a player dragging an **Action Button**, I want legal destination **Action Slots** to light up, so that I can see where the drop can land.
2. As a player dragging an **Action Button**, I want illegal destination **Action Slots** to dim, so that I can see where the drop will fail.
3. As a player, I want that light and dim as soon as I pick the **Action Button** up, so that I do not have to hover each **Action Slot**.
4. As a player, I want a locked **Action Slot** to dim while I drag, so that I can see it will not accept the drop.
5. As a player, I want cancelling the drag to restore the normal **Action Slot** look, so that the setup screen is readable again.
6. As a player picking up a **Support Orb**, I want incompatible **Ability Orb** Support **Action Slots** to dim, so that the highlight matches the real drop.
7. As a player in a **Combat Encounter**, I want locked **Loadout** **Action Slots** to dim while I drag an **Inventory** **Action Button**, so that the lock is visible before I drop.

### Implementation Decisions

- Pickup highlighting stays on `HudInteractionHost`. Drag start applies `drop-valid` or `drop-invalid` to every registered drop target. Cancel and completed drop clear those classes.
- A destination lights only when it is unlocked, `ActionButtonControls.CanDrop` accepts the **Action Button** kind, and the active surface `CanDrop` accepts the real **Stash**, **Inventory**, **Loadout**, **Ability Library**, or **Action Bar** rule.
- Locked **Action Slots** dim. **Loadout** **Containers** lock during every **Combat Encounter**. The **Action Bar** stays unlocked.
- Visual light and dim stay in `CombatHud.uss` `drop-valid` / `drop-invalid` styles for **Action Slots**, empty **Action Slots**, Support links, hover, and **Action Bar** buttons.
- **Loadout** legality stays on `PartyLoadoutView.CanDrop`, including Support compatibility, occupied swaps, unique links, Equipment slot kind, and Combat **Loadout** lock.
- Implement does not retarget the old TAC-23 integration branch. After PR #86, the PR target is `main`.
- Implement does not take TAC-34 through TAC-39, or sibling TAC-24 through TAC-27 and TAC-29 through TAC-33, except as already landed dependencies.

### Testing Decisions

- Test observable light and dim on **Action Slots**, not private highlight helpers, except where the existing host tests already invoke drag start and cancel.
- Prefer the existing seams: `HudInteractionHost` pickup highlight classes, and `PartyLoadoutView.CanDrop` for **Loadout** legality.
- Keep the four ticket cases already written in `ActionSlotPickupHighlightTests`.
- Keep `LoadoutPickupCanDropTests` as the **Loadout** legality seam.
- Add gap-fill tests only for the two unasserted highlight mappings named above.
- Re-run EditMode highlight and Loadout pickup tests, then the EditMode suite if those pass.

### Out of Scope

- TAC-34 Equip from the **Stash** in one drag
- TAC-35 Use Default Action and context menu
- TAC-36 Move **Loadout** **Items** between **Characters**
- TAC-37 Rearrange **Action Bar** shortcuts, including Combat **Action Bar** Consumable drop-target registration
- TAC-38 Arrange **Inventory** and **Stash** **Action Slots**
- TAC-39 Change setup at a **Campsite**
- TAC-24 through TAC-27 and TAC-29 through TAC-33, except as landed dependencies already on `main`
- Lock UI, new persistence, **Ability Library** sections, **Rations**, **Shop**, and stack splitting
- Orb Workshop leftover private drag helpers

## Tech decisions

- **PR target:** `main`. Combined TAC-23 work is already on `main`. Do not target `cursor/tac-23-action-slots-8ca0`.
- **Core branch:** `cursor/tac-28-ticket-agent-50a0`, based on `main` `9e7531b1`.
- **Implement shape:** verification plus gap-fill. If verification finds a failed acceptance criterion, fix only that gap on the existing `HudInteractionHost` / `PartyLoadoutView.CanDrop` / `CombatHud.uss` path.
- **No new highlight system.** Keep one host highlight pass driven by surface `CanDrop`.
- **Test seams:**
  1. Existing `HudInteractionHost` pickup seam in `ActionSlotPickupHighlightTests` (`drop-valid` / `drop-invalid` after drag start and cancel).
  2. Existing `PartyLoadoutView.CanDrop` seam in `LoadoutPickupCanDropTests`.
  3. Gap-fill: drive `HudInteractionHost` with `PartyLoadoutView` as the surface and assert **Loadout** **Action Slot** classes.
  4. Gap-fill: Combat Encounter locked **Loadout** **Action Slots** dim on **Inventory** pickup.
- Do not add a PlayMode seam unless EditMode cannot observe the class change. The landed tests already observe UI Toolkit classes in EditMode.

## BDD Given-When-Then test cases

Keep these landed cases:

1. Given a pickable **Action Button**, when the player picks it up, then legal **Action Slots** light up.
2. Given that pickup, when the player looks at illegal **Action Slots**, then those **Action Slots** are dimmed.
3. Given a locked **Action Slot**, when the player drags an **Action Button**, then that locked **Action Slot** dims.
4. Given a drag in progress, when the player cancels it, then **Action Slots** return to their normal look.

Keep these landed **Loadout** legality cases, because highlight uses `Surface.CanDrop`:

5. Given a Hemorrhage **Support Orb**, when it is picked up, then Shield Wall Support **Action Slots** reject the drop.
6. Given a Hemorrhage **Support Orb**, when it is picked up, then Fireball Support **Action Slots** accept the drop.
7. Given a **Stash** War Hammer, when it is picked up, then the Armor **Action Slot** rejects the drop and the Weapon **Action Slot** accepts it.
8. Given two equipped **Passive Orbs**, when one is picked up, then the occupied Passive **Action Slot** accepts the swap.
9. Given two compatible linked **Support Orbs**, when one is picked up, then the occupied Support **Action Slot** accepts the swap.
10. Given a linked **Support Orb**, when it is picked up, then an incompatible occupied Support **Action Slot** rejects the swap.

Add these gap-fill cases if Implement re-assessment still finds them valuable:

11. Given a **Loadout** with Shield Wall and Fireball equipped, when the player picks up Hemorrhage, then Fireball Support **Action Slots** light and Shield Wall Support **Action Slots** dim.
12. Given a **Combat Encounter** with **Loadout** locked, when the player picks up an **Inventory** **Consumable**, then locked **Loadout** **Action Slots** dim and legal **Inventory** or **Action Bar** destinations light.
13. Given that Combat pickup, when the player cancels the drag, then those **Action Slots** return to their normal look.

Case 13 is the cancel criterion on the Combat lock path. If cases 11–13 already pass after a first verification run with no new tests, Implement may keep the landed four plus Loadout `CanDrop` coverage and record that the class mapping was verified.

Also verify immediately on pickup, with no hover: given a pickable **Action Button**, when drag start fires, then legal **Action Slots** already have `drop-valid` and illegal ones already have `drop-invalid`. The landed tests already assert this at drag start.

## Design links

- `Docs/design/items/containers.md` — pickup light and dim, lock dim, drop and swap
- `Docs/design/items/loadout.md` — **Loadout** **Containers**, Combat lock, **Action Bar** stays unlocked
- `Docs/design/items/inventory.md` — **Inventory** is a **Container**
- `Docs/design/items/stash.md` — **Stash** uses the same drag, highlight, and dim rules
- `Docs/design/items/prepare.md` — **Prepare** shows **Stash**, **Inventory**, **Loadout**, **Ability Library**, and **Action Bar**
- `Docs/design/combat/ability-library.md` — library **Action Buttons**
- `Docs/design/combat/action-bar.md` — **Action Bar** shortcuts
- `GLOSSARY.md`

## Glossary proposals

No glossary change. **Action Slot**, **Action Button**, **Container**, **Loadout**, **Inventory**, **Stash**, **Ability Library**, and **Action Bar** already name this work. Pickup light and dim belong in `Docs/design/items/containers.md`, not in the glossary.

## ADR proposals

No ADR. Highlighting destination **Action Slots** on pickup is presentation behavior already described by the design doc. It is not a hard-to-reverse architecture choice. ADR-0006 module ownership and ADR-0007 Runtime/Content authoring are unchanged.

## Ticket split

No split. Remaining work is one verification and gap-fill ticket. Do not create new Jira issues.

## Out-of-scope tickets

TAC-34, TAC-35, TAC-36, TAC-37, TAC-38, TAC-39. Sibling TAC-24, TAC-25, TAC-26, TAC-27, TAC-29, TAC-30, TAC-31, TAC-32, TAC-33 stay out of this ticket except as landed dependencies.

## Implement notes after Plan approval

1. Re-run `ActionSlotPickupHighlightTests` and `LoadoutPickupCanDropTests` on current `main`.
2. Re-assess cases 11–13. Add them only if they still buy confidence the landed tests do not already give.
3. If verification fails an acceptance criterion, gap-fill on the existing host, `CanDrop`, and USS path.
4. Open the PR to `main`.
5. Do not move TAC-28 until Implement is approved and later Review rules apply.

## Approval

Moving TAC-28 from Plan to Implement is Plan approval. That approval covers this spec, the test seams, the BDD cases, and the decision not to split the ticket.
