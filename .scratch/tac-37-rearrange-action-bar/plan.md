# TAC-37 Plan: Rearrange Action Bar shortcuts

Ticket: [TAC-37](https://frenchtr.atlassian.net/browse/TAC-37)
Parent: TAC-23 Improve Action Slot experience
Status at Plan time: Plan
Blocker: TAC-32 Drag Abilities from the Ability Library (Done)

This Plan is the Implement contract. Automated tests are written in Implement, not here.

## PR target and branches

**PR target:** `cursor/tac-23-action-slots-8ca0`

**Ticket core branch:** `cursor/tac-37-rearrange-action-bar`

Live git and GitHub state at Plan time:

- Integration branch `cursor/tac-23-action-slots-8ca0` is at `7fd287961731be3d60a01f168cfe17576df0bae4`.
- `main` is at `8c2aead525e38dee4aa7cb61b9f951ca951d851d`.
- `main` does not contain `7fd28796`. `origin/main` has no `CharacterActionBar.cs`. TAC-23 Action Slot work has not merged to `main`.
- TAC-32 PR [#82](https://github.com/frenchtr/TacticsDungeonCrawler/pull/82) merged into `cursor/tac-23-action-slots-8ca0` at `628e344e53911e14229939fca6f5d82e2fd2869c`.
- Parent TAC-23 comments say combined review stays on the integration branch.
- Compare `main...cursor/tac-23-action-slots-8ca0`: diverged, integration ahead 17, behind 3.
- No open PRs currently target the integration branch.
- Local checkout `cursor/tac-37-rearrange-action-bar` currently points at the same commit as the integration branch.

A PR into `main` would miss TAC-24 through TAC-33 and the TAC-32 Ability Library drag work this ticket builds on. Implement opens the TAC-37 PR against `cursor/tac-23-action-slots-8ca0`. Pull requests into that integration branch do not run CI.

## Current code facts (verified)

These were checked on this checkout, not assumed:

- `PartyModel.MaxActionBarItems` is `4`.
- Consumable Action Bar state lives on **Party**: `actionBarItems`, `ActionBarItems`, `TryPlaceActionBarItem`, `TryClearActionBarItem`, `ClearMissingActionBarItems`. That list is shared by the whole Party, packed, and capped at 4.
- Ability shortcuts already live per **Character** in `CharacterActionBar`, stored on Party in `actionBars`. That list is packed, rejects duplicates, and `Sync` re-places a missing Ability the Character still has.
- Prepare HUD draws Ability shortcuts, then Party Consumable shortcuts, then empty Item tiles until the Consumable count reaches 4. It does not draw 12 positional Action Slots.
- Combat HUD draws every current Ability from `LegalActions()`, then Party `ActionBarItems`. Combat use is keyed by Ability index, not by Action Bar Action Slot.
- TAC-32 tests live in `Assets/Tests/EditMode/Party/AbilityLibraryActionBarTests.cs` and read `Party.ActionBarAbilities`.
- TAC-33 Combat lock tests still look up Party `ActionBarItems`.
- `IPartyInventory.ActionBarItems` exposes the Party Consumable list.
- Dropping an Ability Orb onto the Action Bar is already rejected (`CanDropAbilityOrb` accepts Inventory, Party, and Ability Orb Action Slots only).
- There is no Action Bar Clear action in the current context menus.

## Spec

### Problem Statement

A player setting up a Character cannot keep a 12-slot Action Bar of shortcuts in the order they want. The current bar is a packed mix of per-Character Ability shortcuts and a Party-wide Consumable list capped at 4 Item slots. The player cannot swap, clear, duplicate, or leave gaps. A cleared shortcut does not stay gone. Each Character does not keep their own Consumable shortcuts. Combat still lists every Ability instead of that Character's Action Bar.

### Solution

Give each Character a 12-slot Action Bar of shortcuts. The Action Bar is not a Container. Default fill is Attack, Defend, then equipped Ability Abilities, then Consumable shortcuts. After that the player can swap shortcuts, drag shortcuts on, clear shortcuts, and place the same shortcut more than once. A cleared Action Slot stays empty. A new Ability goes to the first empty Action Bar Action Slot. Consumable shortcuts leave the Item in the Inventory and clear if that Consumable leaves the Inventory. Each Character keeps their arrangement in memory for the current play session, including during a Combat Encounter. The Action Bar stays unlocked. During Combat, left-click uses the shortcut. Outside Combat, left-click inspects.

### User Stories

1. As a player setting up a Character, I want that Character's Action Bar to show 12 Action Slots, so that I can see every shortcut place I can use.
2. As a player seeing a Character for the first time in a play session, I want the Action Bar filled with Attack, Defend, then equipped Ability Abilities, then Consumable shortcuts, so that the Character starts with a usable bar.
3. As a player, I want Attack and Defend to stay visible in the Ability Library after I clear them from the Action Bar, so that I can drag them back on later.
4. As a player, I want to drag an Ability from the Ability Library onto an Action Bar Action Slot, so that I can place that shortcut without removing the Ability from the library.
5. As a player, I want to drag the same Ability onto more than one Action Bar Action Slot, so that I can keep duplicate shortcuts.
6. As a player, I want to drag a Consumable from the Inventory onto the Action Bar, so that a shortcut appears and the Item stays in the Inventory.
7. As a player, I want to drag the same Consumable onto more than one Action Bar Action Slot, so that I can keep duplicate Consumable shortcuts.
8. As a player, I want dropping one Action Bar shortcut onto another to swap them, so that I can rearrange the bar.
9. As a player, I want dropping an Action Bar shortcut onto an empty Action Bar Action Slot to move it and leave the source Action Slot empty, so that I can leave gaps.
10. As a player, I want to clear an Action Bar shortcut, so that Action Slot stays empty until I place a shortcut there again.
11. As a player, I want a cleared Attack, Defend, or other Ability shortcut to stay gone after the Action Bar refreshes, so that the bar does not refill itself.
12. As a player, I want a newly gained Ability to land in the first empty Action Bar Action Slot, so that a newly equipped Ability Orb becomes usable without wiping my arrangement.
13. As a player, I want losing an Ability to clear every Action Bar shortcut for that Ability, so that the bar never points at an Ability the Character no longer has.
14. As a player, I want a Consumable shortcut to clear when that Consumable leaves the Inventory, so that the bar never points at a missing Item.
15. As a player, I want dragging an Ability Orb to equip the Orb and not put the Orb on the Action Bar, so that Orbs stay Loadout Items.
16. As a player, I want Ability shortcuts to stay unable to drop into Item Action Slots, so that the Action Bar remains shortcuts rather than a Container.
17. As a player, I want each Character to keep their own Action Bar arrangement, so that rearranging one Character does not rearrange another.
18. As a player, I want a rearranged Action Bar to remain when I show the same Character later in the play session, so that setup work is not lost.
19. As a player in a Combat Encounter, I want the Action Bar to stay unlocked, so that I can still rearrange shortcuts while Loadout Containers are locked.
20. As a player in a Combat Encounter, I want Combat to show that Character's 12-slot Action Bar, so that Combat uses the arrangement I set up.
21. As a player in a Combat Encounter, I want left-click on an Ability shortcut to use that Ability, so that the bar is the Combat action row.
22. As a player in a Combat Encounter, I want left-click on a Consumable shortcut to use that Consumable, so that Item shortcuts still work in Combat.
23. As a player outside Combat, I want left-click on an Action Bar shortcut to inspect it, so that setup clicks do not spend the Ability or Consumable.
24. As a player, I want the Action Bar to reject Equipment, Orbs, and Rations, so that only Ability and Consumable shortcuts can occupy those Action Slots.
25. As a player, I want dropping a library Ability or Inventory Consumable onto an occupied Action Bar Action Slot to replace that shortcut, so that I can overwrite a slot without a separate clear.
26. As a player, I want a full Action Bar with no empty Action Slot to leave a newly gained Ability off the bar until I clear a slot, so that a new Ability never shoves my arrangement aside.

### Implementation Decisions

See Tech decisions below. Plan approval covers the test seams.

### Testing Decisions

See Testing Decisions and BDD cases below. Tests assert observable Action Bar behavior through Party and HUD seams. They do not assert private list packing.

### Out of Scope

- New persistence. Arrangement lasts for the current play session only.
- Ability Library sections.
- TAC-35 Default Action and context menu work for Loadout, Inventory, and Stash Items.
- TAC-34 Stash-to-Loadout equip.
- TAC-36 moving Loadout Items between Characters.
- TAC-38 positional Inventory and Stash Action Slots.
- TAC-39 Campsite setup. TAC-39 can use this Action Bar after TAC-37 lands.
- Lock UI.
- Stack splitting.
- Enemy Action Bars. Enemy Characters keep using their Ability lists.
- Changing Combat rules, Action Point costs, Cooldowns, or targeting.

### Further Notes

TAC-32 already places Ability Library shortcuts and clears shortcuts when an Ability is lost. TAC-37 keeps that library-source behavior and makes the bar positional, per Character, 12 slots, and freely rearrangeable.

## Tech decisions

1. **Party still owns Action Bar state.** ADR 0006 already puts Party runtime state on Party. Each Character gets a `CharacterActionBar` owned by Party. Consumable shortcuts leave the Party-wide `actionBarItems` list.

2. **One positional 12-slot bar per Character.** Replace `MaxActionBarItems = 4` with 12 Action Bar Action Slots. Each slot holds empty, one Ability shortcut, or one Consumable shortcut. Empty gaps stay empty. Ability shortcuts and Consumable shortcuts share the same 12 slots.

3. **Default fill runs once per Character per play session.** Fill Attack, Defend, then equipped Ability Abilities in Ability Library order, then one shortcut for each distinct Consumable currently in the Inventory, stopping at 12. After that fill, later Inventory gains do not auto-place Consumable shortcuts. The player drags those on.

4. **Sync stops refilling cleared shortcuts.** After default fill, `Sync` may clear shortcuts whose Ability is lost or whose Consumable left the Inventory, and may place a newly gained Ability in the first empty Action Slot. It must not put back Attack, Defend, or any Ability the player cleared while the Character still has that Ability.

5. **A new Ability uses the first empty Action Slot.** If every Action Slot is occupied, the new Ability stays in the Ability Library only. Re-equipping an Ability Orb counts as gaining that Ability again, so its shortcut returns to the first empty Action Slot.

6. **Duplicates are allowed.** Placing an Ability or Consumable that is already on the bar adds another shortcut when the destination can take it. Current "already present, do nothing" behavior goes away.

7. **Drop rules.**
   - Ability Library or Inventory source onto an empty Action Bar Action Slot: place the shortcut. The Ability stays in the library. The Consumable stays in the Inventory.
   - Ability Library or Inventory source onto an occupied Action Bar Action Slot: replace that shortcut.
   - Action Bar source onto an occupied Action Bar Action Slot: swap.
   - Action Bar source onto an empty Action Bar Action Slot: move, and leave the source Action Slot empty.
   - Ability Orb, Equipment, Support Orb, Passive Orb, or Ration onto the Action Bar: reject. Dragging an Ability Orb still equips through Loadout Action Slots.
   - Ability shortcut onto an Item Action Slot: still cancel.

8. **Clear is an Action Bar context-menu action.** Right-click on an occupied Action Bar Action Slot offers Clear. Clear empties that Action Slot and does not move the Ability or Item. Left-click is not Clear.

9. **Prepare and Combat both draw the selected Character's 12 Action Slots.** Combat HUD stops listing every `LegalActions()` Ability as the action row. Combat use looks up the Ability or Consumable on the clicked Action Bar Action Slot. Cost, Cooldown, and legality still come from Combat. An Ability that is not on the bar is not a Combat Action Bar button.

10. **Left-click.** During a Combat Encounter, left-click uses the Ability or Consumable shortcut. Outside Combat, including Prepare, left-click inspects. This ticket changes Action Bar left-click only. TAC-35 still owns Loadout Default Action.

11. **The Action Bar stays unlocked in Combat.** TAC-33 already keeps Action Bar placement available while Loadout Containers lock. TAC-37 keeps swap, clear, duplicate, and rearrange available during Combat.

12. **Session memory only.** Switching the shown Character, leaving Combat, and returning later in the same play session keep that Character's arrangement. No save file, no new persistence module.

13. **Call sites that still read Party `ActionBarItems` move to the selected Character's bar.** That includes Combat HUD, Prepare HUD, `CombatSession.LegalItems`, `IPartyInventory`, TAC-32 tests, TAC-33 tests, Slice4 Action Bar tests, and `StartingPartyFixture`.

14. **Keep TAC-32 library behavior.** Ability Library order, empty Ability Orb Action Slots omitted, drag from library leaves the Ability in the library, and losing an Ability still clears that Ability's shortcuts.

## Testing Decisions

- Test observable behavior: slot count, shortcut identity, empty gaps, Inventory membership, Ability Library membership, and Combat use.
- Prefer the existing Party and HUD seams used by `AbilityLibraryActionBarTests` and `CombatLoadoutLockTests`.
- Highest domain seam: Party Action Bar operations for one Character.
- Highest presentation seam: Prepare Action Bar refresh and drop, plus Combat Action Bar left-click.
- Do not assert private packed-list indexes except as the public 12-slot order.
- Existing TAC-32 cases stay valid and must keep passing after the bar becomes positional.
- Existing tests that read Party `ActionBarItems` are updated in Implement to the per-Character bar.

Proposed test seams for Plan approval:

1. Party per-Character Action Bar state and operations.
2. Prepare HUD Action Bar show, drop, swap, clear, and inspect.
3. Combat HUD Action Bar show, unlock, rearrange, and left-click use.

## BDD Given-When-Then test cases

Ticket planned tests are kept. Extra cases cover the rest of the acceptance criteria and the ticket body.

### Ticket planned tests

1. Given a Character, when the Action Bar is shown, then it has 12 Action Slots.
2. Given two Action Bar shortcuts, when the player drops one onto the other, then the shortcuts swap.
3. Given an Action Bar shortcut, when the player clears it, then that Action Slot stays empty.
4. Given a Consumable in the Inventory, when the player drags it onto the Action Bar, then a shortcut appears and the Item stays in the Inventory.
5. Given that Consumable shortcut, when the Consumable leaves the Inventory, then the shortcut clears.
6. Given a rearranged Action Bar, when the same Character is shown later in the session, then that arrangement remains.

### Added cases

7. Given a Character whose Action Bar has not yet been arranged, when the Action Bar is shown, then the default fill is Attack, Defend, then equipped Ability Abilities, then Consumable shortcuts.
8. Given Attack cleared from the Action Bar, when the Ability Library is shown, then Attack is still in the Ability Library.
9. Given an Ability already on the Action Bar, when the player drags that Ability from the Ability Library onto another Action Bar Action Slot, then both Action Slots hold that shortcut and the Ability stays in the Ability Library.
10. Given a Consumable already on the Action Bar, when the player drags that Consumable from the Inventory onto another Action Bar Action Slot, then both Action Slots hold that shortcut and the Item stays in the Inventory.
11. Given an Action Bar shortcut and an empty Action Bar Action Slot, when the player drops the shortcut onto the empty Action Slot, then the shortcut moves and the source Action Slot stays empty.
12. Given a cleared Attack shortcut, when the Action Bar is shown again later in the session, then that Action Slot stays empty.
13. Given a Character with an empty Action Bar Action Slot, when that Character gains a new Ability, then the new Ability shortcut appears in the first empty Action Bar Action Slot.
14. Given a Character with no empty Action Bar Action Slot, when that Character gains a new Ability, then the Action Bar arrangement stays unchanged and the Ability stays in the Ability Library.
15. Given Action Bar shortcuts for an Ability, when that Ability is lost, then those shortcuts clear.
16. Given an Ability Orb, when the player drags it toward the Action Bar, then the Orb is not placed on the Action Bar.
17. Given two Characters, when the player rearranges one Character's Action Bar, then the other Character's Action Bar stays unchanged.
18. Given a rearranged Action Bar, when a Combat Encounter starts, then that Character's Action Bar still shows the rearranged shortcuts.
19. Given a Combat Encounter, when the player rearranges the Action Bar, then the shortcut moves.
20. Given a Combat Encounter, when the player left-clicks an Ability shortcut, then that Ability is used.
21. Given Prepare or another out-of-Combat setup view, when the player left-clicks an Action Bar shortcut, then the shortcut is inspected and not used.
22. Given an occupied Action Bar Action Slot, when the player drops an Ability Library Ability onto it, then that Action Slot holds the new shortcut and the Ability stays in the Ability Library.
23. Given a Combat Encounter, when the Action Bar is shown, then it shows that Character's 12 Action Bar Action Slots rather than every Ability the Character currently has.

## Design links

- `Docs/design/combat/action-bar.md`
- `Docs/design/combat/ability-library.md`
- `Docs/design/items/containers.md`
- `Docs/design/items/inventory.md`
- `Docs/design/combat/README.md`
- `GLOSSARY.md`

## Glossary proposal

Propose this clarification to the existing **Action Bar** entry. Do not write `GLOSSARY.md` in Plan.

**Action Bar**:
A row of 12 **Action Slots** per **Character**. Those **Action Buttons** are shortcuts to **Abilities** and **Consumables**. An **Action Bar** button does not hold the **Item**; the **Item** stays in its **Container**. The **Action Bar** is not a **Container**.
_Avoid_: hotbar, Container, Loadout

No new glossary term is required. Shortcut, rearrange, and default fill stay design language.

## ADR proposal

No new ADR. Per-Character Action Bar ownership is already in the Action Bar design, and ADR 0006 already puts Party runtime state on Party. Implement keeps Party as the owner of each Character's Action Bar.

## Ticket split

No split. TAC-37 stays one Story with the current acceptance criteria.

The 12-slot model, rearrange, per-Character session memory, Consumable shortcut rules, and Combat display are one player-facing Action Bar. Splitting Combat display away would leave "arrangement remains during Combat" invisible.

No Backlog tickets to create.

## Out of scope tickets

None. Remaining TAC-23 children TAC-34, TAC-35, TAC-36, TAC-38, and TAC-39 stay on their own tickets.

## Impediments

None. TAC-37 should not be Flagged.

## Implement notes

- Work test-first from the BDD cases above after Plan approval.
- Keep TAC-32 Ability Library tests passing.
- Update existing Action Bar tests and fixtures that still use Party-wide `ActionBarItems` or `MaxActionBarItems = 4`.
- Do not write `GLOSSARY.md` or `Docs/adr/` unless Plan approval accepts the glossary proposal. The serialized writer puts accepted glossary text on this ticket's core branch.
