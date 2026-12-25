# TAC-50 Plan: Leave missing Health after Campsite Rest

Ticket: [TAC-50](https://frenchtr.atlassian.net/browse/TAC-50)

Cloud Agent: https://cursor.com/agents/bc-b988557f-53cb-57df-91e4-8ae3030e6fe7

Coordinator: https://cursor.com/agents/bc-812801b3-29a7-4515-9b76-0fb26dd84f68

Ticket branch: `cursor/tac-50-leave-missing-health-6fe7`

Status at Plan time: Plan, unassigned, unflagged

This Plan is the Implement contract. Automated tests are written in Implement, not here.

## PR target

**Target branch:** `main`

Live git at Plan time:

* This branch and `origin/main` are both `f73d6c6c` (`TAC-45: Show Character Mana (#104)`).
* TAC-50 is planned against current `main`.
* TAC-47 Carry Mana across the Adventure is Implement in parallel on `cursor/tac-47-carry-mana-across-adventure-a37d`. That remote branch is still at Plan commit `bcc4404d`. TAC-47 has not landed on `main`.
* On current `main`, Rest restores full Health only. Mana carry-over and Mana Rest are not on `main`.
* No TAC-50 pull request exists.

Plan and Implement against live `main`. The TAC-50 PR targets `main`. Pull requests that target `main` run CI.

## Who this is for

A player who chooses a Campsite door after earlier Skirmish damage. After Rest they must be able to read each remaining Character's current Health and maximum Health on the Campsite screen, then continue to the next two doors. A developer changing Rest must be able to find the Party Rest rule, the Town full-Health restore, and the Campsite readout without guessing the rounding.

The change feels broken if Rest still fills Health, if the Campsite screen still says everyone is at full Health, or if leftover missing Health is invisible before the next Stop.

## Current code facts (verified)

These were checked on this branch at `f73d6c6c`, not assumed:

* Choosing a Campsite door calls `Adventure.StartCampsite`, which calls `Party.Rest()` and then raises `CampsiteRequested`.
* `Party.Rest()` currently restores full Health to remaining Party members. If carried Health is 0 or below, Rest records 0 and leaves that Character Killed. If no carried Health is recorded, Rest still writes maximum Health.
* Carried Health lives on `Party` through `RecordCarriedHealth` and `TryGetCarriedHealth`. `Adventure.CaptureCarriedHealth` records it when a Combat Encounter completes. `CombatSession.ApplyCarriedHealth` applies it after Loadout evaluation. If no carried Health is recorded, Combat spawn leaves the Character at full Health.
* `Adventure.CompleteCombatEncounter` calls `Party.RemoveKilledMembers()`. A Character at 0 carried Health leaves the Party before a later Campsite. Rest still has a Killed branch that keeps 0 Health.
* `Party.RestoreFullHealth()` is the Town restore. It clears carried Health, so remaining Party members are treated as full Health.
* `GameSession.ReturnToTown` calls `Party.RestoreFullHealth()` when the Adventure is over.
* `Adventure.ContinueAfterRest` clears the Campsite and returns to the Outset, which draws two doors.
* `Application.ShowCampsite` builds the Campsite rest body. `BuildCampsiteRestBody` currently says Rest restored full Health, then either "stays Killed" or "is at full Health". It does not show current Health or maximum Health numbers.
* `CombatHud.ShowCampsite` writes that rest body onto the Campsite screen. The Campsite Party button can open Party setup. Party Loadout at a Campsite already shows a Health bar as current / maximum from `GameSession.OutfitHealth`. That bar is behind Party setup. The Campsite screen itself does not currently show those numbers.
* Campsite setup tests live in `Assets/Tests/EditMode/Campsite/CampsiteSetupTests.cs`. The fixture arrives at a Campsite from the Outset with no prior damage, then asserts carried Health equals maximum Health after Rest. There is no dedicated Rest Health test file.
* `Party.Rest()` and `Party.RestoreFullHealth()` do not touch Mana on current `main`.
* Design docs currently say Rest restores full Health and full Mana. That Health Rest rule is what this ticket changes.

## Spec

### Problem Statement

A player who chooses a Campsite door currently Rests to full Health. Earlier Skirmish damage then disappears before the next Stop. After Rest, the Campsite screen also says remaining Party members are at full Health, so the player cannot read leftover missing Health.

### Solution

Visiting a Campsite is Rest. Rest restores half of each remaining Character's missing Health, rounded half up. A Character already at full Health stays at full Health. A Killed Character stays Killed. After Rest, the Campsite screen shows each remaining Character's current Health and maximum Health. Campsite setup actions stay as they are. After Rest, Continue still shows two doors. Town still restores remaining Party members to full Health after the Adventure ends.

### User Stories

1. As a player who chooses a Campsite door, I want Rest to start, so that visiting a Campsite is the Rest action.
2. As a player whose Character is missing Health, I want Rest to restore half of that missing Health, so that earlier Skirmish damage still matters on the next Stop.
3. As a player whose Character is missing an odd amount of Health, I want Rest to round half up, so that missing 1 Health recovers 1 Health.
4. As a player whose Character is already at full Health, I want Rest to leave that Character at full Health, so that Rest does not invent extra Health.
5. As a player with a Killed Character, I want Rest to leave that Character Killed, so that Rest does not revive them.
6. As a player after Rest, I want the Campsite screen to show each remaining Character's current Health and maximum Health, so that I can read leftover damage without opening debug output.
7. As a player after Rest, I want Campsite setup to stay available, so that Loadout, Inventory, Ability Library, Action Bar, and Consumable use still work.
8. As a player after Rest, I want two doors to appear, so that the Adventure can continue.
9. As a player after Rest, I want leftover missing Health to carry into the next Skirmish, so that the next Combat starts from the post-Rest pool.
10. As a player using a Health Consumable at a Campsite after Rest, I want that Consumable to still restore Health from the post-Rest amount, so that setup can recover more of the leftover missing Health.
11. As a player returning to Town after the Adventure ends, I want remaining Party members restored to full Health, so that Town still clears Adventure Health carry-over.
12. As a player reading Rest, I want the Campsite screen to stop claiming full Health, so that the readout matches the half-missing Health rule.
13. As a developer changing Rest, I want the rounding formula written as integer arithmetic, so that Implement does not guess how half-up works.
14. As a developer changing Rest, I want Town restore to stay a separate full-Health path, so that Campsite Rest and Town return do not share one restore amount.

### Implementation Decisions

See Tech decisions below. Plan approval covers the test seams.

### Testing Decisions

See Testing Decisions and BDD cases below. Tests assert observable Rest, Campsite readout, door, setup, and Town restore behavior through GameSession, Adventure, Party, and Campsite HUD seams. They do not assert private HUD flags.

### Out of Scope

* TAC-47 Mana carry-over, Mana Rest, Town Mana restore, outfit Mana, and Mana Loadout clamp.
* Changing Mana Rest in ADR 0010 or in the Mana design.
* Changing Town full Health restore.
* Changing Campsite setup actions, Party swap, or Stash reachability.
* Changing door draw rules, Quest rules, or Skirmish Health carry-over except as Rest now leaves missing Health.
* Health Consumable retune.
* New persistence.
* TAC-43, TAC-51, and every other open ticket.

### Further Notes

Current `main` Rest restores full Health. TAC-47's Plan restores full Mana beside that full Health Rest. TAC-50 changes only Health Rest. Implement must recheck live `main` and TAC-47 before writing Rest tests. If TAC-47 has landed, keep full Mana Rest and change only Health Rest. If TAC-47 has not landed, do not add Mana Rest.

## Tech decisions

1. **Rest stays the Campsite visit.** Choosing a Campsite door still starts Rest immediately, then shows the Campsite screen. Do not add a separate Rest button.
2. **Half of missing Health, rounded half up.** For a Character who is not Killed:
   * current Health is carried Health when recorded, otherwise maximum Health.
   * missing Health is maximum Health minus current Health, and is never below 0.
   * if missing Health is 0, recovered Health is 0.
   * if missing Health is greater than 0, recovered Health is `(missing + 1) / 2` using integer arithmetic.
   * Rest writes current Health plus recovered Health as carried Health, clamped to maximum Health.
   This matches the planned tests: missing 10 recovers 5; missing 1 recovers 1; missing 0 recovers 0. Missing 3 recovers 2.
3. **A Character at full Health stays at full Health.** Rest still records the resulting full Health so later Combat spawn and Campsite readout stay consistent with current Rest recording.
4. **A Killed Character stays Killed.** If carried Health is 0 or below, Rest records 0 and does not recover Health. Rest does not return a Killed Character to the Party.
5. **Town restore stays full Health.** `Party.RestoreFullHealth` remains the Town path and still clears carried Health. Rest does not call Town restore.
6. **Campsite screen shows current Health and maximum Health.** After Rest, the Campsite rest body names each remaining Character's current Health and maximum Health. It no longer says Rest restored full Health, and it no longer says a damaged remaining Character is at full Health. Opening Party setup at a Campsite continues to show the Health bar as current / maximum.
7. **Campsite setup stays as it is.** Loadout, Inventory, Ability Library, Action Bar, Consumable use, hidden Stash, and no Party swap stay TAC-39 behavior. A Health Consumable used after Rest applies to the post-Rest carried Health.
8. **Doors still appear after Rest.** Continue after Rest still leaves the Campsite and shows two doors. The third Skirmish still ends the Adventure, so a Campsite still cannot follow that Victory.
9. **Leftover missing Health carries.** After Rest, the next Combat Encounter applies the post-Rest carried Health. Combat start does not refill Health.
10. **TAC-47 overlap.** TAC-47 is Implement in parallel and is not on `main`. TAC-47 Rest currently plans to restore full Mana beside full Health. TAC-50 changes Health Rest to half of missing Health. Both tickets touch Party Rest and the Campsite rest body. Implement reconciles later if TAC-47 lands first or if both PRs conflict. TAC-50 does not implement TAC-47 and does not plan as if TAC-47 has landed.
11. **No new ADR.** See ADR proposal below.

Proposed test seams for Plan approval:

1. GameSession / Adventure Campsite Stop: choosing a Campsite door starts Rest, half-missing Health recover, full Health stays full, Killed stays Killed, Continue shows two doors, leftover Health carries into the next Skirmish, Town return restores full Health.
2. Party Rest: the same Health Rest rule through the Party Rest operation, including the integer rounding cases.
3. Campsite HUD rest body: after Rest, the Campsite screen shows current Health and maximum Health for each remaining Character.
4. Existing Campsite setup seam: setup actions still work after Rest.

## Testing Decisions

* Test observable behavior: carried Health after Rest, Killed state, Campsite rest text, Party Health bar at a Campsite, Continue showing two doors, next Combat starting Health, Campsite setup still working, and Town return clearing carried Health.
* Prefer the existing GameSession Campsite fixture used by `CampsiteSetupTests`, plus Party carried Health recording already used by those tests.
* Highest domain seam: Adventure Campsite visit and Party Rest.
* Highest presentation seam: Campsite HUD rest body, with Party Loadout Health as the existing setup readout.
* Keep tests in EditMode unless a Play Mode scene is required to prove the Campsite screen text.
* Tests that need a known missing amount record carried Health before choosing the Campsite door. The current Campsite fixture arrives undamaged from the Outset, so Rest still leaves those Characters at full Health.
* Re-assess these cases at Implement. Write and run automated tests only then.
* Keep `CampsiteSetupTests` passing. The fixture assertion that undamaged Rest leaves maximum Health remains valid. The Consumable case that records 1 Health after Rest remains valid.

## BDD Given-When-Then test cases

Ticket planned tests are kept. Extra cases cover doors, Town full Health restore, odd missing Health, leftover carry-over, Campsite setup, and the Campsite screen readout.

### Ticket planned tests

1. GivenCharacterMissing10Health_WhenPartyRestsAtCampsite_ThenCharacterRecovers5Health
2. GivenCharacterMissing1Health_WhenPartyRestsAtCampsite_ThenCharacterRecovers1Health
3. GivenCharacterAtFullHealth_WhenPartyRestsAtCampsite_ThenCharacterStaysAtFullHealth
4. GivenKilledCharacter_WhenPartyRestsAtCampsite_ThenCharacterStaysKilled
5. GivenRestIsFinished_WhenCampsiteScreenIsShown_ThenEachRemainingCharacterCurrentHealthAndMaximumHealthAreVisible

### Added cases

6. GivenCampsiteDoor_WhenChosen_ThenRestStarts
7. GivenCharacterMissing3Health_WhenPartyRestsAtCampsite_ThenCharacterRecovers2Health
8. GivenCharacterMissing2Health_WhenPartyRestsAtCampsite_ThenCharacterRecovers1Health
9. GivenRestIsFinished_WhenPlayerContinues_ThenTwoDoorsAppear
10. GivenRestLeftMissingHealth_WhenNextSkirmishStarts_ThenCharacterStartsAtPostRestHealth
11. GivenRestLeftMissingHealth_WhenAdventureEndsAndPartyReturnsToTown_ThenRemainingPartyMembersAreAtFullHealth
12. GivenCampsiteAfterRest_WhenPlayerChangesLoadout_ThenLoadoutUpdates
13. GivenRestLeftMissingHealth_WhenPlayerUsesHealthConsumableAtCampsite_ThenHealthRisesFromPostRestAmount
14. GivenRestLeftMissingHealth_WhenPartySetupOpensAtCampsite_ThenHealthBarShowsCurrentHealthAndMaximumHealth
15. GivenRestIsFinished_WhenCampsiteScreenIsShown_ThenRestTextDoesNotClaimFullHealthRestore

Case 4 covers a Character recorded at 0 Health. If that Character has already left the Party, Rest still does not return them.

## Design links

* `Docs/design/adventure/campsite.md`
* `Docs/design/combat/carry-over.md`
* `Docs/design/town/return.md`
* `Docs/design/combat/mana.md`
* `Docs/design/adventure/doors.md`
* `Docs/design/party/presets.md`
* `Docs/design/encounters/skirmish.md`
* `Docs/design/items/loadout.md`
* `GLOSSARY.md`
* `Docs/adr/0010-mana-carries-like-health.md`
* `Docs/adr/0006-module-ownership.md`

## Glossary proposal

Propose this replacement for the existing **Rest** entry. Do not write `GLOSSARY.md` in Plan.

**Rest**:
The **Campsite** action that recovers remaining **Party** members. **Rest** restores half of missing **Health**, rounded half up. A **Killed** **Character** stays **Killed**.
_Avoid_: Heal stop, downtime, camp

The integer formula stays in design and Plan language. **Campsite** already says the Party can Rest. No new glossary term is required.

## ADR proposal

No new ADR. Half-missing Health Rest is a Campsite recover rule. Changing the recover amount later is a small Rest change, so the decision is not hard to reverse. Design docs and the Rest glossary entry can carry the rule. ADR 0010 still says Rest restores full Mana. TAC-50 does not change Mana Rest, so ADR 0010 stays as it is.

## Design-doc update proposals

Propose these updates only. Do not edit design docs in Plan. The serialized writer puts accepted updates on this ticket's core branch.

### `Docs/design/adventure/campsite.md`

Replace the Rest paragraph with:

Visiting a **Campsite** is **Rest**. **Rest** restores half of each remaining **Party** member's missing **Health**, rounded half up. A **Character** already at full **Health** stays at full **Health**. A **Killed** **Character** stays **Killed**. After **Rest**, the **Campsite** screen shows each remaining **Character**'s current **Health** and maximum **Health**. **Rest** still restores full **Mana** to remaining **Party** members. A **Killed** **Character** has already left the **Party**. See [Carry-over](../combat/carry-over.md).

Keep the setup paragraph and the doors paragraph.

### `Docs/design/combat/carry-over.md`

Replace the Campsite sentence with:

A [Campsite](../adventure/campsite.md) **Rest** restores half of missing **Health**, rounded half up, and restores full **Mana**, for remaining **Party** members, and it allows setup changes.

Keep the Town full Health and full Mana sentence.

### Other docs

* `Docs/design/town/return.md` still says Town restores remaining Party members to full Health and full Mana. No change.
* `Docs/design/party/presets.md` still says Town restores full Health and full Mana. No change.
* `Docs/design/combat/mana.md` still says Rest and Town restore full Mana. TAC-50 does not change Mana Rest. No change.
* `Docs/design/adventure/doors.md` still says two doors appear after a resolved Stop. No change.
* `Docs/adr/0010-mana-carries-like-health.md` still says Rest restores full Mana. No change.

## Ticket split

No split. TAC-50 stays one Story with the current acceptance criteria.

Half-missing Health Rest, Killed Characters staying Killed, Campsite Health readout, unchanged setup, and doors after Rest are one player-facing Campsite visit. Splitting the readout away would leave Rest unreadable.

No Backlog tickets to create.

## Out of scope tickets

* TAC-47 Carry Mana across the Adventure stays its own ticket. TAC-50 does not implement Mana carry-over or Mana Rest.
* TAC-43 Filter Stash and Inventory by kind stays its own ticket.
* TAC-51 Open each Skirmish in Combat contact stays its own ticket.
* TAC-46, TAC-48, and TAC-49 stay on their own Mana tickets.

## TAC-47 overlap

TAC-47 is Implement in parallel. It is not a Jira blocker on TAC-50.

At Plan time:

* TAC-47 has not landed on `main`.
* TAC-47 remote branch is still at Plan commit `bcc4404d`.
* Current `main` Rest restores full Health and does not restore Mana.
* TAC-47 Plan says Rest restores full Mana beside full Health, and Campsite Rest text names Mana beside Health.

Implement rechecks live `main` and TAC-47. If TAC-47 has landed, keep full Mana Rest, change Health Rest to half of missing Health, and keep Mana in the Campsite readout beside current and maximum Health. If TAC-47 has not landed, change Health Rest only. Do not start TAC-47 from this ticket.

## Grilling

Not used. Acceptance criteria, planned tests, design links, and glossary terms were already clear. Remaining details were resolved from the Campsite, carry-over, Town return, and door design docs and from current `main`.

## Impediments

None for Plan. TAC-50 is unblocked and unflagged. TAC-47 overlap is an Implement reconcile note, not a Plan Flag.

## Implement notes

* Work test-first from the BDD cases above after Plan approval.
* Recheck live Jira, `main`, and TAC-47 before writing Rest tests.
* Use integer recovered Health `(missing + 1) / 2` for positive missing Health.
* Keep Town `RestoreFullHealth` as the full Health path.
* Keep TAC-39 Campsite setup tests passing.
* Do not write `GLOSSARY.md` or `Docs/adr/` unless Plan approval accepts the glossary proposal. The serialized writer puts accepted glossary and design-doc text on this ticket's core branch.
* Moving TAC-50 from Plan to Implement is Plan approval.
