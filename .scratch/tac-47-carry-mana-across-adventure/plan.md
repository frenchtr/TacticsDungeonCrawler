# Plan: TAC-47 Carry Mana across the Adventure

Ticket: [TAC-47](https://frenchtr.atlassian.net/browse/TAC-47)
Cloud Agent: https://cursor.com/agents/bc-d0f66356-029b-5b82-9e58-3ac196cca37d
Status at Plan time: Plan
Replaces: TAC-44
Blocked by: TAC-45 (Done)
Blocks: TAC-48, TAC-49

This Plan is the Implement contract. Automated tests are written in Implement, not here.

## Spec

### Problem Statement

TAC-45 gave every **Character** current **Mana** and maximum **Mana**, filled the pool on **Embark** and enemy **Combat** start, restored a small amount each **Turn**, and showed **Mana** in **Combat**. Current **Party** **Mana** still does not carry. **Combat** spawn starts every **Party** member at full **Mana**, so a spent pool from one **Skirmish** would refill at the next fight. **Rest** and **Town** still restore only **Health**. Outfit still shows **Health**, **Armor**, and **AP**, so the player cannot read carried **Mana** between **Skirmishes**. ADR 0010 and the Mana design already require Adventure carry-over. TAC-48 and TAC-49 wait on that carry-over.

### Solution

Carry current **Party** **Mana** from one **Skirmish** to the next on the same **Adventure**, matching **Health** carry-over. **Combat** start does not refill **Party** **Mana**. Walking the **Adventure** restores none. **Rest** at a **Campsite** and return to **Town** restore full **Mana** to remaining **Party** members. A **Loadout** change that lowers maximum **Mana** clamps current **Mana**; a rise leaves current **Mana** where it is. Outfit shows the **Mana** bar directly under **Health**, then **Armor** and **AP**, and hides that **Mana** UI when maximum **Mana** is 0. Enemies still start each **Combat** at full **Mana**. Spending **Mana**, **Consumable** restore, and **Loadout Items** that change **Mana** stay on later tickets.

### User Stories

1. As a player between **Skirmishes**, I want current **Party** **Mana** to carry, so that spending in one fight still matters in the next.
2. As a player starting a later **Combat**, I want **Party** **Mana** to stay at the carried amount, so that **Combat** start does not refill the pool.
3. As a player walking the **Adventure**, I want no **Mana** restore between **Stops**, so that only **Turns**, **Items**, **Rest**, and **Town** recover the pool.
4. As a player at a **Campsite**, I want **Rest** to restore full **Mana**, so that **Rest** recovers the same Adventure attrition as **Health**.
5. As a player returning to **Town**, I want remaining **Party** members restored to full **Mana**, so that the next **Adventure** starts clean.
6. As a player changing **Loadout**, I want current **Mana** clamped when maximum **Mana** falls, so that the pool never sits above its maximum.
7. As a player changing **Loadout**, I want current **Mana** left unchanged when maximum **Mana** rises, so that a larger pool does not grant free **Mana**.
8. As a player on outfit, I want the **Mana** bar directly under **Health**, then **Armor** and **AP**, so that carried **Mana** is visible between **Skirmishes**.
9. As a player looking at a **Character** with 0 maximum **Mana**, I want outfit **Mana** UI hidden, so that an empty pool does not add noise.
10. As a player facing an enemy, I want that enemy to start **Combat** at full **Mana**, so that a fresh foe is not already spent.
11. As a player starting an **Adventure**, I want the first **Skirmish** to start every **Party** member at full **Mana**, so that carry-over begins from the **Embark** fill.
12. As a player entering the first **Turn** of a later **Combat**, I want that **Turn** to restore **Mana** from the carried amount, so that carry-over and **Turn** restore stay distinct.
13. As a player reading **Rest**, I want the **Campsite** text to name **Mana** beside **Health**, so that the restore is readable without opening outfit.
14. As a developer implementing later **Mana** tickets, I want carried **Mana** recorded on **Party** the way **Health** already is, so that TAC-48 can restore **Mana** on the outfit beat.

### Implementation Decisions

- Current **Mana** carries like current **Health**. **Party** records carried **Mana** after a **Combat Encounter**. **Character** still owns the live **Combat** pool.
- After a **Skirmish**, capture each remaining **Party** member's current **Mana** beside current **Health**. A **Killed** **Character** still leaves the **Party** from carried **Health**.
- **Combat** spawn still starts a **Character** at full **Mana**. Then **Party** **Combat** start applies carried **Mana**, clamped to current maximum **Mana**. If no carried **Mana** is recorded, the **Party** member stays at full **Mana**. That keeps the first **Skirmish** after **Embark** full.
- **Combat** start still refills **Armor**. It does not refill **Party** **Mana**. `Character.ApplyLoadout` currently refills **Health** and **Armor**; TAC-47 must not add a **Mana** refill there, and carried **Mana** is applied after **Loadout** evaluation.
- Enemies still start that **Combat** at full **Mana**. Carry-over is **Party**-only.
- Walking the **Adventure** restores no **Mana**. Choosing a door, continuing after outfit, and leaving a **Campsite** do not change carried **Mana**.
- **Rest** restores full **Mana** to remaining **Party** members, beside full **Health**. A **Killed** **Character** stays gone.
- Return to **Town** restores remaining **Party** members to full **Mana**, beside full **Health**. Carry-over lasts for one **Adventure** only.
- **Embark** still starts every **Party** member at full **Mana**. The first **Skirmish** therefore starts full unless a later restore or spend changes the pool.
- Maximum **Mana** on outfit and carry-over comes from `EvaluatedLoadout`. Until TAC-49, that value is the **Character** template maximum **Mana**. TAC-47 adds `MaxMana` to the evaluated **Loadout** so clamp and outfit readout have one owner.
- A **Loadout** change that lowers maximum **Mana** clamps carried current **Mana**. A rise leaves current **Mana** where it is. Current **Mana** never exceeds maximum **Mana**. Until TAC-49, no authored **Item** changes maximum **Mana**; the clamp rule still lands here so TAC-49 can change the pool without inventing a second clamp.
- Tests that need a short pool set current **Mana** through the public **Character** API from TAC-45, matching `SetMana`. TAC-46 spend is not required for these cases. If TAC-46 has landed when Implement starts, tests may still use `SetMana` for a deterministic short pool.
- Tests that need a maximum **Mana** change use a public clamp path on **Party** after **Loadout** evaluation. Implement may add a test-facing maximum **Mana** change only if no authored **Loadout** change can lower the pool yet.
- Outfit is the **Party** **Loadout** view used after a non-final **Skirmish Victory**, at a **Campsite**, and on **Prepare**. That view currently shows **Health**, then **Armor**, then **AP**. TAC-47 inserts **Mana** directly under **Health**.
- On **Prepare** and in **Town**, outfit **Mana** shows full **Mana**, matching **Health** showing maximum **Health** there. On the Adventure outfit beat and at a **Campsite**, outfit **Mana** shows carried current **Mana**.
- **Mana** UI on that view hides when maximum **Mana** is 0.
- **Campsite** Rest text currently names only **Health**. TAC-47 names **Mana** in that restore text so the player can read the **Rest** result.
- Domain rules stay independent of Unity presentation. Carried **Mana** lives on **Party**. Outfit readout lives on the **Party** **Loadout** view.
- Placeholder **Mana** numbers stay the TAC-45 values. TAC-47 does not retune them.

### Testing Decisions

- Test observable behavior through public contracts. Do not couple tests to private capture or clamp helpers.
- Plan approval covers these seams. Implement does not ask again.
  1. **Adventure and Combat session.** Highest rules seam for carry-over, **Combat**-start refill stop, walking, **Rest**, **Town** restore, first **Skirmish** full **Mana**, enemy full start, and **Loadout** clamp.
  2. **Party Loadout view.** Highest outfit seam for the **Mana** bar under **Health**, then **Armor** and **AP**, carried current **Mana**, and hide-at-zero.
- Prefer existing **Health** carry-over, **Rest**, **Town** return, outfit **Health**, **Combat** spawn, and TAC-45 **Mana** tests as prior art.
- Keep numbers in tests as the authored TAC-45 placeholder values.
- Re-assess these cases at Implement. Write and run automated tests only then.

### Out of Scope

- TAC-46 Spend **Mana** on **Abilities**, including **Mana** costs, spend preview, **Action Bar** **Mana** numbers, enemy AI spend, spend floating numbers, and combat-log **Mana** for **Abilities**.
- TAC-48 Restore **Mana** with a **Consumable**.
- TAC-49 Change **Mana** with **Loadout Items**, including new **Equipment**, **Passive Orb**, and **Support Orb** content.
- **Mana** drain, **Mana**-restore **Abilities**, **Consumables** that spend **Mana**, and a **Support Orb** that adds a **Mana** cost.
- Final tuning numbers.
- Changing **Turn** restore, **Embark** fill, enemy full start, or Combat HUD **Mana** readout from TAC-45, except where carry-over must stop **Combat** start from refilling **Party** **Mana**.

### Further Notes

Current build facts this ticket changes:

- `Character` owns live **Mana**. Spawn starts current **Mana** at maximum **Mana**. `ApplyLoadout` does not currently touch **Mana**.
- **Health** carry-over lives on `Party.RecordCarriedHealth`. `CombatSession.ApplyCarriedHealth` applies it after **Loadout**. `Adventure.CaptureCarriedHealth` records it when a **Combat Encounter** completes.
- `Party.Rest` and `Party.RestoreFullHealth` restore **Health** only.
- `GameSession.ReturnToTown` calls `RestoreFullHealth`.
- Outfit `PartyLoadoutView.RebuildStats` shows **Health**, then **Armor**, then **AP**. Adventure outfit **Health** reads carried **Health**.
- `EvaluatedLoadout` has maximum **Health** and **Armor**. It has no maximum **Mana**.
- TAC-45 left Combat spawn starting **Party** members at full **Mana**. TAC-47 stops later **Combat** starts from keeping that refill.
- TAC-46 is in Plan in parallel. TAC-47 does not wait on TAC-46.

World of Warcraft remains the default interaction model except where these rules differ. This game carries current **Mana** across **Skirmishes**.

## Tech decisions

### PR target branch

**`main`**

No integration branch. TAC-47 is unblocked, TAC-45 is on `main`, and TAC-48 and TAC-49 stay in To Do until their remaining blockers are Done. Pull requests into `main` run CI.

### Ticket core branch name

**`cursor/tac-47-carry-mana-across-adventure-a37d`**

Created from current `main` at `f73d6c6c` (TAC-45).

### Test seams

Plan approval covers these seams. Implement does not ask again.

1. **Adventure and Combat session** for carry-over, **Combat**-start refill stop, walking, **Rest**, **Town** restore, and **Loadout** clamp.
2. **Party Loadout view** for outfit **Mana** under **Health**, carried current **Mana**, and hide-at-zero.

Use both. The session seam proves the Adventure rules. The Loadout view seam proves the player readout between **Skirmishes**.

### Other tech decisions

- Record carried **Mana** on **Party**, matching `RecordCarriedHealth` / `TryGetCarriedHealth`.
- Capture carried **Mana** in the same Adventure completion path that captures carried **Health**.
- Apply carried **Mana** in `CombatSession` after `ApplyLoadout`, matching `ApplyCarriedHealth`. Clamp to the spawned **Character** maximum **Mana**.
- Do not refill **Party** **Mana** in `ApplyLoadout`.
- Extend **Rest** and **Town** restore to **Mana**. Keep **Killed** handling on carried **Health**.
- Add `MaxMana` to `EvaluatedLoadout` from the **Character** template. TAC-49 later adds **Item** contributions to that same field.
- Clamp carried **Mana** when a **Loadout** change lowers maximum **Mana**. Leave current **Mana** unchanged when maximum **Mana** rises.
- Show outfit **Mana** from carried **Mana** on the Adventure outfit beat and at a **Campsite**. Show full **Mana** on **Prepare**.
- Hide outfit **Mana** from evaluated maximum **Mana**, not from a **Preset** name check.
- Update **Campsite** Rest text to name **Mana**.
- Clear carried **Mana** when a **Killed** **Character** leaves the **Party**, when a recruit joins, and when **Town** restores full pools.
- No ADR. Carry-over is already recorded in ADR 0010. Choosing carried **Mana** on **Party** follows the existing **Health** carry-over implementation.
- No ticket split. TAC-48 and TAC-49 already exist.

## BDD Given-When-Then test cases

Keep the ticket acceptance as cases. Added cases cover first **Skirmish** full **Mana**, enemy full start, first **Turn** restore from carried **Mana**, **Rest** text, and **Prepare** full **Mana**.

1. Given a **Party** member whose current **Mana** is below maximum at the end of a **Skirmish**, when the next **Skirmish** on the same **Adventure** starts, then that **Character** starts **Combat** at the carried current **Mana**.
2. Given carried **Party** **Mana** below maximum, when the next **Combat** starts, then **Combat** start does not refill that **Party** member's **Mana**.
3. Given carried **Party** **Mana** below maximum, when the player walks the **Adventure** to the next **Stop**, then current **Mana** stays at the carried amount.
4. Given remaining **Party** members below maximum **Mana**, when **Rest** happens at a **Campsite**, then those members are at full **Mana**.
5. Given remaining **Party** members below maximum **Mana**, when the **Party** returns to **Town**, then those members are at full **Mana**.
6. Given a **Loadout** change that lowers maximum **Mana** below current **Mana**, when the **Loadout** change is applied, then current **Mana** clamps to the new maximum **Mana**.
7. Given a **Loadout** change that raises maximum **Mana**, when the **Loadout** change is applied, then current **Mana** stays where it is.
8. Given the Adventure outfit beat, when the **Party** **Loadout** view refreshes, then the **Mana** bar sits directly under **Health**, then **Armor** and **AP**.
9. Given a **Character** with 0 maximum **Mana**, when outfit refreshes, then outfit **Mana** UI is hidden.
10. Given a **Party** ready to **Embark**, when the first **Skirmish** starts, then every **Party** member starts that **Combat** at full **Mana**.
11. Given an enemy template, when a later **Combat** on the same **Adventure** starts, then that enemy starts at full **Mana**.
12. Given carried **Party** **Mana** below maximum, when that **Character**'s first **Turn** of the next **Combat** starts, then current **Mana** restores by the authored **Turn** amount from the carried value, clamped to maximum **Mana**.
13. Given the Adventure outfit beat and a **Party** member with carried **Mana** below maximum, when outfit refreshes, then the **Mana** bar shows the carried current **Mana**.
14. Given **Prepare** in **Town**, when the **Party** **Loadout** view refreshes, then **Mana** shows full current **Mana** under **Health**.
15. Given **Rest** at a **Campsite**, when the **Campsite** screen is shown, then the Rest text names full **Mana** beside full **Health**.

## Design links

- [Docs/design/combat/mana.md](Docs/design/combat/mana.md)
- [Docs/design/combat/carry-over.md](Docs/design/combat/carry-over.md)
- [Docs/design/combat/README.md](Docs/design/combat/README.md)
- [Docs/design/adventure/campsite.md](Docs/design/adventure/campsite.md)
- [Docs/design/town/return.md](Docs/design/town/return.md)
- [Docs/design/encounters/skirmish.md](Docs/design/encounters/skirmish.md)
- [Docs/design/items/loadout.md](Docs/design/items/loadout.md)
- [Docs/design/items/prepare.md](Docs/design/items/prepare.md)
- [Docs/design/party/presets.md](Docs/design/party/presets.md)
- [GLOSSARY.md](GLOSSARY.md) — Character, Party, Resource, Mana, Health, Armor, Rest, Campsite, Town, Embark, Adventure, Skirmish, Loadout, Outfit is design language for the post-Victory setup beat
- [Docs/adr/0010-mana-carries-like-health.md](Docs/adr/0010-mana-carries-like-health.md)
- [Docs/adr/0005-armor-as-resource.md](Docs/adr/0005-armor-as-resource.md) — **Armor** still refills at **Combat** start; **Mana** does not copy that rule
- [Docs/adr/0006-module-ownership.md](Docs/adr/0006-module-ownership.md) — **Party** owns carried **Health**; TAC-47 records carried **Mana** there too
- [Docs/adr/0003-power-toughness-speed.md](Docs/adr/0003-power-toughness-speed.md) — no new **Attribute**

## Glossary and ADR proposals

Propose text only. Do not edit `GLOSSARY.md` or `Docs/adr/` in Plan. The serialized writer puts accepted updates on this ticket's core branch.

### Glossary

**Mana** — replace the current definition with:

A **Resource** some **Abilities** spend. Every **Character** has current **Mana** and maximum **Mana**, including enemies. Current **Mana** and maximum **Mana** make the pool. Maximum **Mana** is a **Stat** and can be 0. Current **Mana** carries on the same **Adventure**, like **Health**. **Mana** is not **Action Points**.
_Avoid_: Energy, Action Points

No new glossary terms. Outfit, clamp, and walking restore stay design and Plan language.

### ADR

No new ADR. ADR 0010 already records that current **Mana** carries from one **Skirmish** to the next, **Rest** and **Town** restore full **Mana**, and **Combat** start does not refill **Party** **Mana**. TAC-47 implements that carry-over half of ADR 0010.

## Ticket split and out-of-scope tickets

No split. TAC-47 stays in Plan with the scope above.

Already separate, still blocked until their blockers are Done:

- TAC-46 Spend Mana on Abilities — blocked by TAC-45; in Plan in parallel; not a TAC-47 blocker
- TAC-48 Restore Mana with a Consumable — blocked by TAC-45 and TAC-47
- TAC-49 Change Mana with Loadout Items — blocked by TAC-46 and TAC-47

Do not start those tickets from this Plan.

Also out of scope, with no new tickets:

- **Mana** **Consumable** restore on the outfit beat (TAC-48)
- **Loadout Items** that raise maximum **Mana** or lower a **Mana** cost (TAC-49)
- **Ability** **Mana** spend (TAC-46)

## Impediment

None. Acceptance criteria, planned tests, design links, and domain terms are clear enough to Plan without grilling. TAC-45 is Done and landed on `main` at `f73d6c6c`.

## Implement notes

- Work test-first from the BDD cases above after Plan approval.
- Recheck live `main` and TAC-46 before writing tests. TAC-47 does not spend **Mana**.
- Keep TAC-45 **Mana** tests, **Health** carry-over, **Rest**, **Town** return, and Combat HUD chrome tests passing. Update the TAC-45 first-**Skirmish** full-**Mana** case only if spawn now applies carried **Mana**; the first **Skirmish** must still start full.
- Update **Party** Loadout view fixtures when the **Mana** bar is added.
- Do not write `GLOSSARY.md` or `Docs/adr/` unless Plan approval accepts the glossary proposal. The serialized writer puts accepted glossary text on this ticket's core branch.
- Moving TAC-47 from Plan to Implement is Plan approval.
