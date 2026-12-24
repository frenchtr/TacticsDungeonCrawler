# Plan: TAC-45 Show Character Mana

Ticket: [TAC-45](https://frenchtr.atlassian.net/browse/TAC-45)
Cloud Agent: https://cursor.com/agents/bc-ec0d1033-02e5-567c-aca2-b5a0cb870f88
Status at Plan time: Plan
Replaces: TAC-44
Blocks: TAC-46, TAC-47, TAC-48

This Plan is the Implement contract. Automated tests are written in Implement, not here.

## Spec

### Problem Statement

Every **Character** already has **Health**, **Armor**, and **Action Points**, but the build has no **Mana**. **Presets** cannot author a **Mana** pool, **Embark** cannot start the **Party** full, **Turns** cannot restore **Mana**, and Combat party cards, nameplates, inspect, and the selected **Character** HUD cannot show **Mana** beside **Health**. The glossary, Mana design, and ADR 0010 already name the **Resource**. TAC-46 through TAC-49 wait on this pool and its Combat readout.

### Solution

Give every **Character**, including enemies, current **Mana** and maximum **Mana**. Maximum **Mana** is a **Stat** authored on **Presets** and enemy templates, and it can be 0. **Embark** starts every **Party** member at full **Mana**. Each enemy starts that **Combat** at full **Mana**. At the start of that **Character**'s **Turn**, including the first **Turn** and a stunned **Turn**, current **Mana** restores by one authored combat-rules amount, clamped to maximum **Mana**. Combat party cards, nameplates, inspect, and the selected **Character** HUD show **Health** and **Mana** together. **Mana** UI hides when maximum **Mana** is 0. Placeholder values make the pool visible in one **Skirmish**. Spending **Mana**, Adventure carry-over, **Consumable** restore, and **Loadout** **Mana** changes stay on later tickets.

### User Stories

1. As a player in **Combat**, I want every **Character**, including enemies, to have current **Mana** and maximum **Mana**, so that **Mana** is a real pool on the board.
2. As a developer authoring content, I want maximum **Mana** to be a **Stat** that can be 0, so that a **Character** can exist with no **Mana** pool.
3. As a player reading **Presets**, I want each **Preset** to start with maximum **Mana** above 0, so that any **Party** **Character** has a visible pool.
4. As a player reading **Presets**, I want Mage, Cleric, Hexer, and Bard to start with higher maximum **Mana** than Guardian, Monk, Bloodreaver, Rogue, Ranger, and Warden, so that caster **Presets** can spend **Mana** more often later.
5. As a player starting an **Adventure**, I want every **Party** member to **Embark** at full **Mana**, so that the first **Skirmish** starts from a known pool.
6. As a player facing an enemy, I want that enemy to start **Combat** at full **Mana**, so that a fresh foe is not already spent.
7. As a player taking a **Turn**, I want that **Character** to restore a small amount of **Mana** at **Turn** start, so that 0 **Mana** is a squeeze for that **Turn** and not a trap for the rest of the fight.
8. As a player entering the first **Turn** of **Combat**, I want that **Turn** to restore **Mana** before the **Character** acts, so that the pool can recover before the first action.
9. As a player whose **Character** is stunned, I want that **Turn** start to still restore **Mana**, so that stun does not also skip the restore.
10. As a player in **Combat**, I want party cards to show the **Mana** bar directly under the **Health** bar, then **Action Points**, so that **Health** and **Mana** stay together.
11. As a player in **Combat**, I want nameplates to show the **Mana** bar under **Health**, so that I can read **Mana** on the board.
12. As a player inspecting a **Character**, I want **Health** and **Mana** shown together, then **Action Points** and **Armor**, so that inspect matches the same pairing.
13. As a player acting in **Combat**, I want the selected **Character** HUD to show **Health** and **Mana** together above the **Action Point** pips, so that I can read both pools while I act.
14. As a player looking at a **Character** with 0 maximum **Mana**, I want **Mana** UI hidden, so that an empty pool does not add noise.
15. As a developer playtesting the first slice, I want placeholder maximum **Mana** and **Turn** restore values that make the pool visible in one **Skirmish**, so that the rules can be played before the tuning pass.

### Implementation Decisions

- **Mana** is a **Resource** with current **Mana** and maximum **Mana**. Maximum **Mana** is a **Stat**. No new **Attribute**.
- Every **Character** owns a **Mana** pool, including enemies. Maximum **Mana** can be 0. Current **Mana** never exceeds maximum **Mana**. Current **Mana** never falls below 0.
- **Character** owns the live pool, matching **Health**. Spawn copies authored maximum **Mana** and starts current **Mana** at that maximum.
- **Presets** author starting maximum **Mana**. `RecruitPreset` and generated recruit templates carry that value. Catalog prototype **Party** members author maximum **Mana** from the same **Preset** table. The leftover catalog **Warrior** prototype uses the lower **Preset** amount.
- Enemies author their own maximum **Mana** on the enemy character template.
- `CombatRules` authors one **Turn** restore amount shared by every **Character**. The amount is not driven by an **Attribute**.
- **Embark** fills every **Party** member to full **Mana**. Each enemy starts that **Combat** at full **Mana**.
- Until TAC-47, Combat spawn may start **Party** members at full **Mana**. TAC-45 does not record carried **Mana** on **Party**, and it does not stop a later Combat-start refill. TAC-47 adds Adventure carry-over and stops **Combat** start from refilling **Party** **Mana**.
- **Turn** start restore runs in `Character.BeginTurn`, including the first **Turn** and a stunned **Turn**. Restore happens even when the **Character** is already at maximum **Mana**; the clamp keeps the pool at maximum. Restore of 0, or restore on a **Character** with 0 maximum **Mana**, leaves the pool unchanged.
- TAC-45 does not spend **Mana**. Tests that need a short pool set current **Mana** through a public **Character** API, matching `SetHealth`.
- **Turn** restore shows a floating number on that **Character** when the restored amount is above 0, matching **Health** restore readability. The combat log does not name **Turn** restore; the Mana design names the log only when an **Ability** or **Consumable** changes **Mana**.
- Combat HUD chrome reads **Mana** from `CharacterSnapshot`. Party cards show current/maximum **Mana** on a bar directly under **Health**, then **Action Points**. Nameplates show a **Mana** bar under the **Health** bar. Inspect shows **Health** and **Mana** together, then **Action Points** and **Armor**. The selected **Character** HUD currently shows name and **Action Points** only; TAC-45 adds **Health** and **Mana** together above the **Action Point** pips.
- **Mana** UI hides when maximum **Mana** is 0: party-card **Mana** bar and numbers, nameplate **Mana** bar, inspect **Mana**, and selected **Character** HUD **Mana**.
- Placeholder values, open for later tuning:
  - Mage, Cleric, Hexer, Bard: maximum **Mana** 24
  - Guardian, Monk, Bloodreaver, Rogue, Ranger, Warden, and catalog **Warrior**: maximum **Mana** 12
  - Goblin Hexer and Goblin Shaman: maximum **Mana** 20
  - Ogre Bruiser, Goblin Skirmisher, Ogre Captain, Goblin Cutthroat: maximum **Mana** 8
  - **Turn** restore: 3
- Domain rules stay independent of Unity presentation. Authored maximum **Mana** lives on **Preset**, enemy, and character templates. The **Turn** restore amount lives on combat rules.
- `ICharacterTemplate`, `CatalogCharacterTemplate`, `CharacterTemplate`, catalog bake, and recruit generation all carry authored maximum **Mana**. Missing authoring fails clearly rather than silently using 0 for a **Preset**.

### Testing Decisions

- Test observable behavior through public contracts. Do not couple tests to private restore helpers.
- Plan approval covers these seams. Implement does not ask again.
  1. **Adventure and Combat session.** Highest rules seam for spawn pools, **Embark** full **Mana**, enemy full start, and **Turn** restore, including the first **Turn** and a stunned **Turn**.
  2. **Combat HUD chrome snapshot.** Highest UI seam, already used by `CombatHudChromeTests`, for party cards, nameplates, inspect, selected **Character** HUD, and hide-at-zero.
- Prefer existing **Health**, **Action Point**, **Turn** start, Regeneration, stun, and HUD chrome tests as prior art.
- Keep numbers in tests as the authored placeholder values from this Plan.
- Re-assess these cases at Implement. Write and run automated tests only then.

### Out of Scope

- TAC-46 Spend **Mana** on **Abilities**, including **Mana** costs, spend preview, **Action Bar** **Mana** numbers, enemy AI spend, spend floating numbers, and combat-log **Mana** for **Abilities**.
- TAC-47 Carry **Mana** across the **Adventure**, including Combat-start **Party** refill stop, walking restore, **Rest**, **Town** restore, **Loadout** clamp, and outfit **Mana** UI.
- TAC-48 Restore **Mana** with a **Consumable**.
- TAC-49 Change **Mana** with **Loadout Items**.
- **Mana** drain, **Mana**-restore **Abilities**, **Consumables** that spend **Mana**, and a **Support Orb** that adds a **Mana** cost.
- Final tuning numbers.
- Outfit, Prepare, Town, and Ability Library **Mana** readout.

### Further Notes

Current build facts this ticket changes:

- `Character` has **Health**, **Armor**, and **Action Points**. It has no **Mana**.
- `CharacterSnapshot` has no **Mana**.
- `CombatRules` has no **Turn** **Mana** restore amount.
- `RecruitPreset`, `ICharacterTemplate`, and enemy templates have no maximum **Mana**.
- Combat party cards show **Health**, then **Action Points**. Nameplates show a **Health** bar. Inspect shows **Health**, **Action Points**, and **Armor**. The selected **Character** HUD shows name and **Action Point** pips, and it does not currently show **Health**.
- **Health** carry-over lives on **Party**. **Mana** carry-over is TAC-47.
- Catalog still has prototype **Party** members named Warrior, Cleric, Rogue, and Mage beside the ten recruit **Presets**.

World of Warcraft remains the default interaction model except where these rules differ. This game gives every **Character** a **Mana** pool.

## Tech decisions

### PR target branch

**`main`**

No integration branch. TAC-45 is the first Mana ticket, it is unblocked, and later Mana tickets stay in To Do until this ticket is Done. Pull requests into `main` run CI.

### Ticket core branch name

**`cursor/tac-45-show-character-mana-0f88`**

Created from current `main` at `9e182f20` (TAC-37).

### Test seams

Plan approval covers these seams. Implement does not ask again.

1. **Adventure and Combat session** for pool ownership, authored maximum **Mana**, **Embark** full **Mana**, enemy full start, and **Turn** restore.
2. **Combat HUD chrome snapshot** for party cards, nameplates, inspect, selected **Character** HUD, and hide-at-zero.

Use both. The session seam proves the **Resource** rules. The chrome seam proves the player readout.

### Other tech decisions

- Keep **Mana** on **Character**, not on **Party**. TAC-47 can later record carried **Mana** on **Party** the way **Health** already does.
- Add `Mana` and `MaxMana` to `Character` and `CharacterSnapshot`. Add a public setter for tests, matching `SetHealth`.
- Author maximum **Mana** on templates. Do not derive it from Power, Toughness, or Speed.
- Put the shared **Turn** restore amount on `CombatRules`.
- Restore **Mana** in `BeginTurn` beside **Action Point** recovery and Regeneration, before the stunned **Character** loses the **Turn**.
- Hide **Mana** chrome from snapshot maximum **Mana**, not from a **Preset** name check.
- Add **Health** to the selected **Character** HUD in the same change that adds **Mana**, because the acceptance criteria require **Health** and **Mana** together there.
- No ADR. Showing **Mana** and restoring a shared **Turn** amount follow the Mana design and ADR 0010. Choosing fields on `Character` and `CombatRules` is reversible implementation.
- No ticket split. TAC-46 through TAC-49 already exist.

## BDD Given-When-Then test cases

Keep the ticket cases. Added cases cover first **Turn**, stun, clamp, catalog **Preset** authoring, and **Turn** restore readability required by the Mana design.

1. Given a spawned **Party** **Character**, when the **Combat** session starts, then that **Character** has current **Mana** and maximum **Mana**.
2. Given a spawned enemy, when the **Combat** session starts, then that enemy has current **Mana** and maximum **Mana**.
3. Given a **Character** authored with maximum **Mana** 0, when the **Combat** session starts, then current **Mana** and maximum **Mana** are 0.
4. Given the Mage, Cleric, Hexer, and Bard **Presets**, when maximum **Mana** is read, then each value is above 0 and higher than Guardian, Monk, Bloodreaver, Rogue, Ranger, and Warden.
5. Given a generated recruit from each **Preset**, when that recruit template is read, then maximum **Mana** matches that **Preset**.
6. Given an enemy template, when that enemy starts **Combat**, then current **Mana** equals that template's maximum **Mana**.
7. Given a **Party** ready to **Embark**, when **Embark** starts the **Adventure**, then every **Party** member is at full **Mana**.
8. Given a **Character** below maximum **Mana**, when that **Character**'s **Turn** starts, then current **Mana** restores by the authored combat-rules amount, clamped to maximum **Mana**.
9. Given the first **Turn** of **Combat**, when that **Character**'s **Turn** starts, then current **Mana** restores by the authored amount before the **Character** acts.
10. Given a stunned **Character** below maximum **Mana**, when that **Character**'s **Turn** starts, then current **Mana** still restores by the authored amount.
11. Given a **Character** already at maximum **Mana**, when that **Character**'s **Turn** starts, then current **Mana** stays at maximum **Mana**.
12. Given a ready Combat HUD snapshot, when chrome refreshes, then each party card shows the **Mana** bar directly under the **Health** bar, then **Action Points**.
13. Given living **Characters** on the board, when nameplates update, then each nameplate shows the **Mana** bar under **Health**.
14. Given a hovered living **Character**, when chrome refreshes, then inspect shows **Health** and **Mana** together, then **Action Points** and **Armor**.
15. Given a selected **Character** who can act, when chrome refreshes, then the selected **Character** HUD shows **Health** and **Mana** together above the **Action Point** pips.
16. Given a **Character** with 0 maximum **Mana**, when Combat HUD chrome refreshes, then party-card, nameplate, inspect, and selected **Character** HUD **Mana** UI is hidden.
17. Given a **Character** below maximum **Mana**, when **Turn** start restores **Mana**, then a floating number shows the restored amount on that **Character**.

## Design links

- [Docs/design/combat/mana.md](Docs/design/combat/mana.md)
- [Docs/design/combat/README.md](Docs/design/combat/README.md)
- [Docs/design/combat/carry-over.md](Docs/design/combat/carry-over.md) — carry-over itself is TAC-47; TAC-45 must not refill **Party** **Mana** in a way that contradicts this later ticket beyond the temporary spawn-full seam named above.
- [Docs/design/party/presets.md](Docs/design/party/presets.md)
- [Docs/design/party/recruit-pool.md](Docs/design/party/recruit-pool.md)
- [Docs/design/combat/action-bar.md](Docs/design/combat/action-bar.md) — **Mana** cost on the bar is TAC-46.
- [Docs/design/combat/ability-library.md](Docs/design/combat/ability-library.md) — **Mana** cost in the library is TAC-46.
- [GLOSSARY.md](GLOSSARY.md) — Character, Party, Preset, Stat, Resource, Mana, Health, Armor, Action Points, Turn, Combat, Embark, Adventure, Skirmish
- [Docs/adr/0010-mana-carries-like-health.md](Docs/adr/0010-mana-carries-like-health.md)
- [Docs/adr/0003-power-toughness-speed.md](Docs/adr/0003-power-toughness-speed.md) — no new **Attribute**
- [Docs/adr/0005-armor-as-resource.md](Docs/adr/0005-armor-as-resource.md) — **Armor** still refills at **Combat** start; **Mana** does not copy that rule
- [Docs/adr/0006-module-ownership.md](Docs/adr/0006-module-ownership.md) — **Character** owns live combat pools; **Party** later owns carried **Mana**
- [Docs/adr/0007-runtime-content-authoring.md](Docs/adr/0007-runtime-content-authoring.md)

## Glossary and ADR proposals

Propose text only. Do not edit `GLOSSARY.md` or `Docs/adr/` in Plan. The serialized writer puts accepted updates on this ticket's core branch.

### Glossary

**Mana** — replace the current definition with:

A **Resource** some **Abilities** spend. Every **Character** has current **Mana** and maximum **Mana**, including enemies. Current **Mana** and maximum **Mana** make the pool. Maximum **Mana** is a **Stat** and can be 0. **Mana** is not **Action Points**.
_Avoid_: Energy, Action Points

No new glossary terms. Hide-at-zero, **Turn** restore, and placeholder numbers stay design and Plan language.

### ADR

No new ADR. ADR 0010 already records that **Mana** carries like **Health**, restores a small amount each **Turn**, and does not refill **Party** **Mana** at **Combat** start. TAC-45 implements the pool, **Embark** fill, enemy full start, **Turn** restore, and Combat readout. TAC-47 implements the carry-over half of ADR 0010.

## Ticket split and out-of-scope tickets

No split. TAC-45 stays in Plan with the scope above.

Already separate, still blocked until their blockers are Done:

- TAC-46 Spend Mana on Abilities — blocked by TAC-45
- TAC-47 Carry Mana across the Adventure — blocked by TAC-45
- TAC-48 Restore Mana with a Consumable — blocked by TAC-45 and TAC-47
- TAC-49 Change Mana with Loadout Items — blocked by TAC-46 and TAC-47

Do not start those tickets from this Plan.

Also out of scope, with no new tickets:

- Outfit **Mana** bar (TAC-47)
- **Mana** spend preview (TAC-46)
- Combat log **Mana** lines for **Ability** or **Consumable** changes (TAC-46, TAC-48)

## Impediment

None. Acceptance criteria, planned tests, design links, and domain terms are clear enough to Plan without grilling.

## Implement notes

- Work test-first from the BDD cases above after Plan approval.
- Keep existing **Health**, **Action Point**, HUD chrome, and **Turn** start tests passing.
- Update `CharacterSnapshot` construction and HUD chrome fixtures when **Mana** fields are added.
- Do not write `GLOSSARY.md` or `Docs/adr/` unless Plan approval accepts the glossary proposal. The serialized writer puts accepted glossary text on this ticket's core branch.
- Moving TAC-45 from Plan to Implement is Plan approval.
