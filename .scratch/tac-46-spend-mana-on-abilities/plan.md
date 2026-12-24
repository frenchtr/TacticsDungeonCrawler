# Plan: TAC-46 Spend Mana on Abilities

Ticket: [TAC-46](https://frenchtr.atlassian.net/browse/TAC-46)
Cloud Agent: https://cursor.com/agents/bc-5d1fb778-59e0-5528-9829-b454d9c59f9e
Status at Plan time: Plan
Replaces: TAC-44
Blocked by: TAC-45 (Done)
Blocks: TAC-49

This Plan is the Implement contract. Automated tests are written in Implement, not here.

## Spec

### Problem Statement

Every **Character** now has current **Mana** and maximum **Mana**, and Combat shows that pool beside **Health**. Spell-like **Abilities** still spend only **Action Points**. The player cannot see a **Mana** cost, cannot be rejected for short **Mana**, and cannot watch **Mana** leave the pool on confirm. Enemy casters never spend **Mana**. TAC-49 waits on authored **Mana** costs and the **Mana** **Tag**.

### Solution

Give every **Ability** an authored **Mana** cost. Default is 0. Attack, Defend, and current weapon or utility **Abilities** stay at 0. The current spell-like **Abilities** spend **Mana** and carry the **Mana** **Tag**. Confirm spends **Mana** with **Action Points**. Cancel spends neither. A telegraphed **Ability** spends **Mana** on the windup. An **Ability** is illegal when **Action Points** or **Mana** are short. If both are short, the rejection names both **Resources**. The **Action Bar**, **Ability Library**, **Ability** tooltips, and inspect show the **Mana** cost when it is above 0. The selected **Character** HUD shows a **Mana** spend preview. **Mana** spend shows a floating number, and the combat log names **Mana** when an **Ability** changes it. Enemy AI uses a legal **Mana** **Ability** when it can, and falls back when **Mana** is short. Placeholder costs make a shortage visible in one **Skirmish**. Carry-over, **Consumable** restore, and **Loadout** **Mana** changes stay on later tickets.

### User Stories

1. As a developer authoring content, I want each **Ability** to author a **Mana** cost with default 0, so that cost lives on the **Ability**.
2. As a player using Attack, Defend, or a weapon or utility **Ability**, I want that **Ability** to stay at 0 **Mana**, so that a short **Mana** pool still leaves a legal action.
3. As a player using Firebolt, Fireball, Frost Snare, Frost Nova, Hex Bolt, Cinder Burst, Lightning Bolt, Smite, Healing Light, Lay on Hands, Prayer of Healing, Blessing, Ward, Mass Ward, Sanctuary, Ice Block, Arcane Barrier, or Blink, I want that **Ability** to spend **Mana** and carry the **Mana** **Tag**, so that spell-like **Abilities** use the pool.
4. As a player confirming an **Ability**, I want **Mana** spent with **Action Points**, so that targeting does not spend the pool early.
5. As a player targeting an **Ability**, I want cancel to spend no **Mana** and no **Action Points**, so that a cancelled aim leaves both pools unchanged.
6. As a player watching a telegraphed **Ability**, I want its **Mana** spent on the windup, so that the cost matches when the **Ability** commits.
7. As a player in **Combat**, I want an **Ability** rejected when **Action Points** or **Mana** are short, so that I know why the action failed.
8. As a player in **Combat**, I want a rejection to name both missing **Resources** when both pools are short, so that I can see every missing cost.
9. As a player reading the **Action Bar**, I want a **Mana** number beside the **Action Point** number when the **Mana** cost is above 0, so that I can see both costs before I click.
10. As a player reading the **Ability Library**, **Ability** tooltips, or inspect, I want **Mana** cost shown when it is above 0, so that I can compare **Abilities** outside the **Action Bar**.
11. As a player acting in **Combat**, I want the selected **Character** HUD to show a **Mana** spend preview, so that I can see the cost before confirm.
12. As a player watching **Combat**, I want **Mana** spend to show a floating number, so that the pool change is visible on the **Character**.
13. As a player reading the combat log, I want **Mana** named when an **Ability** changes it, so that the log explains the pool change.
14. As a player watching enemy **Combat** AI, I want it to use a legal **Mana**-costing **Ability** when it can, so that enemy casters actually spend **Mana**.
15. As a player watching enemy **Combat** AI with short **Mana**, I want it to use a 0-cost **Ability**, Attack, or Defend, so that the enemy still acts.
16. As a developer playtesting the first slice, I want placeholder **Mana** costs that make a shortage visible in one **Skirmish**, so that the rules can be played before the tuning pass.

### Implementation Decisions

- Each **Ability** authors a **Mana** cost. Default is 0. **Mana** cost is independent of **Action Point** cost.
- Attack, Defend, and current weapon or utility **Abilities** stay at 0 **Mana**: Taunt, Backstab, Throwing Knives, Kidney Shot, Challenge, Hamstring, Heavy Strike, Shield Wall, Shadowstep, Cleave, Shield Bash, Charge, Hide, Smoke Bomb, Hold the Line, Rally, Poison Blade, Fan of Knives, Evade, and Blood Drain.
- These current **Abilities** spend **Mana** and carry the **Mana** **Tag**: Firebolt, Fireball, Frost Snare, Frost Nova, Hex Bolt, Cinder Burst, Lightning Bolt, Smite, Healing Light, Lay on Hands, Prayer of Healing, Blessing, Ward, Mass Ward, Sanctuary, Ice Block, Arcane Barrier, and Blink.
- An **Ability** whose current **Mana** cost is above 0 has the **Mana** **Tag**. TAC-46 derives that **Tag** from the current cost. TAC-49 later lets a **Support Orb** change the cost and add or remove the **Tag**.
- Until TAC-49, composed **Mana** cost equals the authored **Mana** cost. Current **Support Orbs** may still change **Action Points**. They do not change **Mana**.
- **Mana** cost is not scaled by `abilityCostScale`. The first-**Ability** **Action Point** discount does not change **Mana**.
- Confirm spends **Action Points** and **Mana** together. Targeting and hover spend neither. Cancel during targeting spends neither.
- A telegraphed **Ability** spends **Action Points** and **Mana** on the windup in the same commit that currently spends **Action Points**. Resolve spends no extra **Mana**. No current catalog **Ability** is telegraphed; Implement tests this rule with a fixture telegraphed **Ability**.
- Legality checks both pools. If only **Action Points** are short, keep the current **Action Point** rejection. If only **Mana** is short, the rejection names **Mana**. If both are short, the rejection names both **Resources**.
- Player-facing **Mana** text uses **Mana**. Existing **Action Point** rejection text may keep `AP`.
- Current **Mana** never falls below 0. A spend that would exceed current **Mana** is rejected before the **Ability** commits.
- A **Character** with 0 maximum **Mana** can still Attack, Defend, and move, and cannot use a **Mana**-costing **Ability**.
- The **Action Bar** keeps the **Action Point** number and adds a **Mana** number when that cost is above 0. A 0 **Mana** cost shows no **Mana** number. **Consumable** shortcuts stay **Action Point** only.
- The **Ability Library**, **Ability** tooltips, inspect, and Combat hover tooltip show **Mana** cost when it is above 0, beside the **Action Point** cost. Show **Mana** on the same library readout that already shows **Action Points**.
- The selected **Character** HUD already previews **Action Point** spend on hover or pending targeting. TAC-46 adds a **Mana** spend preview on that **Mana** bar for a hovered or pending **Mana**-costing **Ability**. Hide the preview when maximum **Mana** is 0. Cancel clears the preview.
- **Mana** spend shows a floating number on that **Character**, matching **Turn** restore readability, such as `-6 Mana`.
- The combat log names **Mana** when an **Ability** spends it.
- Enemy **Combat** AI uses a legal **Mana**-costing **Ability** when it can. It does not save **Mana** for later **Turns**. If **Mana** is short, it uses a 0-cost **Ability**, Attack, or Defend. Current planner skips Defend; TAC-46 lets Defend become the fallback when no 0-cost **Ability** or Attack is usable.
- Authored **Mana** costs live on the C# catalog, `AbilityTemplate` assets, catalog bake, `IAbilityTemplate`, runtime `Ability`, and `AbilitySnapshot`. Missing authoring defaults to 0. Play loads baked `GameCatalogAsset` content, so Implement updates both the C# catalog and the baked Ability assets.
- Domain rules stay independent of Unity presentation.
- Until TAC-47, Combat spawn may still start **Party** members at full **Mana**. TAC-46 spends the live **Character** pool. It does not add Adventure carry-over and does not stop a later Combat-start refill.
- Placeholder **Mana** costs, open for later tuning:
  - Firebolt 6, Fireball 10, Frost Snare 5, Frost Nova 8
  - Hex Bolt 5, Cinder Burst 8, Lightning Bolt 6, Smite 6
  - Healing Light 5, Lay on Hands 8, Prayer of Healing 8
  - Blessing 6, Ward 4, Mass Ward 7, Sanctuary 5
  - Ice Block 6, Arcane Barrier 5, Blink 4
- Those costs, with TAC-45 pools of 24 for Mage, Cleric, Hexer, and Bard, 12 for the other **Presets**, 20 for Goblin Hexer and Goblin Shaman, and **Turn** restore 3, make a shortage visible in one **Skirmish**. A Mage who casts Fireball twice from 24 **Mana** cannot cast Fireball again until restore catches up. A Cleric who casts Healing Light from 24 **Mana** runs short after several heals. A Goblin Hexer who casts Cinder Burst twice from 20 **Mana** falls back when **Mana** is short.

### Testing Decisions

- Test observable behavior through public contracts. Do not couple tests to private spend helpers.
- Plan approval covers these seams. Implement does not ask again.
  1. **Adventure and Combat session.** Highest rules seam for authored costs, **Mana** **Tag**, confirm spend, cancel, telegraph windup, dual-pool rejection, floating numbers, combat log, and enemy AI.
  2. **Combat HUD chrome snapshot.** Highest Combat UI seam, already used by `CombatHudChromeTests`, for **Action Bar** **Mana** numbers, hover tooltip **Mana** cost, selected **Character** HUD spend preview, and hide-at-zero.
  3. **Party Ability Library and inspect readout.** Highest outfit seam for **Ability Library**, **Ability** tooltips, and inspect **Mana** cost.
- Prefer existing **Action Point** spend, rejection, HUD chrome, Ability Library, Support composition, and enemy planner tests as prior art.
- Keep numbers in tests as the authored placeholder values from this Plan.
- Re-assess these cases at Implement. Write and run automated tests only then.

### Out of Scope

- TAC-47 Carry **Mana** across the **Adventure**, including Combat-start **Party** refill stop, walking restore, **Rest**, **Town** restore, **Loadout** clamp, and outfit **Mana** UI.
- TAC-48 Restore **Mana** with a **Consumable**.
- TAC-49 Change **Mana** with **Loadout Items**, including the **Mana**-cost **Support Orb**, **Requires** **Mana**, and **Mana** **Tag** removal when composed cost falls to 0.
- **Mana** drain, **Mana**-restore **Abilities**, **Consumables** that spend **Mana**, and a **Support Orb** that adds a **Mana** cost.
- Final tuning numbers.
- Changing existing **Items**.
- Outfit **Mana** bar.

### Further Notes

Current build facts this ticket changes:

- `Character` has current **Mana** and maximum **Mana**. It has `SetMana`. It has no `SpendMana`.
- `IAbilityTemplate`, `CatalogAbilityTemplate`, `AbilityTemplate`, `Ability`, and `AbilitySnapshot` author and carry **Action Points**. They have no **Mana** cost.
- Catalog **Abilities** have no **Mana** **Tag**. Tags are still string lists such as `ability`, `fire`, and `firebolt`.
- `ActionSystem.Check` rejects short **Action Points** with `Not enough AP for {name} (needs {cost})`. `Perform` spends **Action Points** on confirm. Telegraph windup spends remaining **Action Points**. No catalog **Ability** is currently telegraphed.
- `CombatSession.Cancel` clears pending targeting and spends nothing.
- `CombatSession.PreviewSpend` previews **Action Points**. The selected **Character** HUD shows **Health** and **Mana** together above the **Action Point** pips, with no **Mana** spend preview.
- The Combat **Action Bar** shows one **Action Point** cost label. Combat hover tooltip uses `ActionSystem.Describe`, which shows **Action Points**.
- **Ability Library** tiles show the **Ability** name. Library, Action Bar, and Ability Orb tooltips show **Action Points** through `LoadoutInspector` and `AbilityInspector`.
- Enemy planner skips an **Ability** when `Check` fails, skips Defend, and returns no plan when nothing scores. `EnemyTurn` then approaches or holds. Goblin Hexer uses Hex Bolt and Cinder Burst. Goblin Shaman uses Hex Bolt and Frost Snare.
- Mage starts with Fireball and Frost Nova. Cleric starts with Healing Light and Ward. Hexer starts with Frost Snare and Hex Bolt. Bard starts with Rally and Blessing.
- Play loads baked `GameCatalogAsset` Ability templates. EditMode tests still construct the C# catalog.
- TAC-45 placeholder pools and **Turn** restore 3 are already on `main`.

World of Warcraft remains the default interaction model except where these rules differ. This game gives every **Character** a **Mana** pool.

## Tech decisions

### PR target branch

**`main`**

No integration branch. TAC-46 is unblocked, TAC-47 is a parallel Plan ticket with a different carry-over scope, and TAC-48 and TAC-49 stay in To Do until their remaining blockers are Done. Pull requests into `main` run CI.

### Ticket core branch name

**`cursor/tac-46-spend-mana-on-abilities-9f9e`**

Created from current `main` at `f73d6c6c` (TAC-45).

### Test seams

Plan approval covers these seams. Implement does not ask again.

1. **Adventure and Combat session** for authored **Mana** costs, **Mana** **Tag**, confirm spend, cancel, telegraph windup, dual-pool rejection, floating numbers, combat log, and enemy AI.
2. **Combat HUD chrome snapshot** for **Action Bar** **Mana** numbers, Combat hover tooltip, selected **Character** HUD **Mana** spend preview, and hide-at-zero.
3. **Party Ability Library and inspect readout** for **Ability Library**, **Ability** tooltips, and inspect.

Use all three. The session seam proves the spend rules. The chrome seam proves Combat readability. The Party seam proves library and inspect readability outside the Combat **Action Bar**.

### Other tech decisions

- Add `ManaCost` beside `ActionPoints` on ability templates, runtime `Ability`, and `AbilitySnapshot`. Default 0.
- Add `SpendMana` on `Character`, matching `SpendAP`. Keep `SetMana` for tests that need a short pool.
- Check **Mana** in `ActionSystem.Check` beside **Action Points**. Spend **Mana** in `Perform` with **Action Points**. Telegraph resolve does not spend **Mana** again.
- Keep **Mana** cost off `abilityCostScale` and off the first-**Ability** **Action Point** discount.
- Derive the **Mana** **Tag** from current **Mana** cost above 0. Author the listed spell-like costs above 0 so those **Abilities** carry the **Tag**.
- Add **Mana** cost to `CombatLegalAction` and a **Mana** preview amount beside `PreviewSpend`.
- Add a second **Action Bar** cost label for **Mana**. Keep the existing **Action Point** label.
- Show **Mana** spend preview on the selected **Character** **Mana** bar, matching the existing **Action Point** pip preview.
- Enemy planner keeps using `Check`, so short **Mana** already removes illegal **Mana** **Abilities**. Add a Defend fallback when **Mana** is short and Attack or another 0-cost **Ability** cannot be used.
- Bake updated Ability assets after catalog authoring so play and EditMode catalog tests agree.
- No ADR. Spending **Mana** on confirm, rejecting short pools, and showing the cost follow the Mana design and ADR 0010. Choosing fields on ability templates is reversible implementation.
- No ticket split. TAC-47, TAC-48, and TAC-49 already exist.

## BDD Given-When-Then test cases

Keep the ticket cases. Added cases cover default 0 cost, **Mana** **Tag** from cost, only-**Mana** rejection, 0 maximum **Mana**, Defend fallback, and Combat hover tooltip readability required by the Mana design.

1. Given an **Ability** with no authored **Mana** cost, when that **Ability** is read, then its **Mana** cost is 0.
2. Given Attack, Defend, and a current weapon or utility **Ability**, when those **Abilities** are read, then each **Mana** cost is 0.
3. Given Firebolt, Fireball, Frost Snare, Frost Nova, Hex Bolt, Cinder Burst, Lightning Bolt, Smite, Healing Light, Lay on Hands, Prayer of Healing, Blessing, Ward, Mass Ward, Sanctuary, Ice Block, Arcane Barrier, and Blink, when those **Abilities** are read, then each spends **Mana** and carries the **Mana** **Tag**.
4. Given a **Character** with enough **Action Points** and **Mana**, when that **Character** confirms a **Mana**-costing **Ability**, then current **Mana** and **Action Points** both fall by that **Ability**'s costs.
5. Given a **Character** targeting a **Mana**-costing **Ability**, when targeting is cancelled, then current **Mana** and **Action Points** stay unchanged.
6. Given a telegraphed **Mana**-costing **Ability**, when the windup commits, then **Mana** is spent on the windup.
7. Given a **Character** with enough **Action Points** and short **Mana**, when that **Character** tries a **Mana**-costing **Ability**, then the **Ability** is illegal and the rejection names **Mana**.
8. Given a **Character** with enough **Mana** and short **Action Points**, when that **Character** tries a **Mana**-costing **Ability**, then the **Ability** is illegal and the rejection names **Action Points**.
9. Given a **Character** with short **Action Points** and short **Mana**, when that **Character** tries a **Mana**-costing **Ability**, then the **Ability** is illegal and the rejection names both **Resources**.
10. Given a **Character** with 0 maximum **Mana**, when that **Character** tries Attack or Defend, then the **Ability** stays legal, and when that **Character** tries a **Mana**-costing **Ability**, then the **Ability** is illegal.
11. Given a selected **Character** whose **Action Bar** shows a **Mana**-costing **Ability**, when chrome refreshes, then that button keeps the **Action Point** number and adds a **Mana** number.
12. Given a selected **Character** whose **Action Bar** shows Attack, when chrome refreshes, then that button shows the **Action Point** number and no **Mana** number.
13. Given a **Mana**-costing **Ability** in the **Ability Library**, when the library readout is shown, then it shows the **Mana** cost beside the **Action Point** cost.
14. Given a hovered **Mana**-costing **Ability**, when the **Ability** tooltip or inspect is shown, then it shows the **Mana** cost when that cost is above 0.
15. Given a selected **Character** hovering or targeting a **Mana**-costing **Ability**, when chrome refreshes, then the selected **Character** HUD shows a **Mana** spend preview on the **Mana** bar.
16. Given a selected **Character** with 0 maximum **Mana**, when chrome refreshes, then selected **Character** HUD **Mana** UI and **Mana** spend preview stay hidden.
17. Given a **Character** who confirms a **Mana**-costing **Ability**, when **Mana** is spent, then a floating number shows the spent amount on that **Character**.
18. Given a **Character** who confirms a **Mana**-costing **Ability**, when the combat log records the **Ability**, then the log names **Mana**.
19. Given an enemy caster with enough **Mana** for a **Mana**-costing **Ability**, when that enemy plans, then it uses a legal **Mana**-costing **Ability**.
20. Given an enemy caster with short **Mana**, when that enemy plans, then it uses a 0-cost **Ability**, Attack, or Defend.
21. Given placeholder **Mana** costs and TAC-45 pools, when a Mage casts Fireball in one **Skirmish**, then current **Mana** can fall short of another Fireball before the **Skirmish** ends.

## Design links

- [Docs/design/combat/mana.md](Docs/design/combat/mana.md)
- [Docs/design/combat/README.md](Docs/design/combat/README.md)
- [Docs/design/combat/action-bar.md](Docs/design/combat/action-bar.md)
- [Docs/design/combat/ability-library.md](Docs/design/combat/ability-library.md)
- [Docs/design/combat/carry-over.md](Docs/design/combat/carry-over.md) — carry-over itself is TAC-47; TAC-46 spends the live pool only
- [Docs/design/items/tags.md](Docs/design/items/tags.md)
- [Docs/design/items/support-orbs.md](Docs/design/items/support-orbs.md) — **Mana** cost Support is TAC-49
- [Docs/design/items/ability-orbs.md](Docs/design/items/ability-orbs.md)
- [Docs/design/items/browse.md](Docs/design/items/browse.md) — **Mana** costs stay unsearchable
- [Docs/design/party/presets.md](Docs/design/party/presets.md)
- [GLOSSARY.md](GLOSSARY.md) — Character, Ability, Ability Library, Action Bar, Resource, Mana, Action Points, Tag, Combat, Turn, Skirmish
- [Docs/adr/0010-mana-carries-like-health.md](Docs/adr/0010-mana-carries-like-health.md)
- [Docs/adr/0006-module-ownership.md](Docs/adr/0006-module-ownership.md) — **Character** owns the live **Mana** pool
- [Docs/adr/0007-runtime-content-authoring.md](Docs/adr/0007-runtime-content-authoring.md)

## Glossary and ADR proposals

Propose text only. Do not edit `GLOSSARY.md` or `Docs/adr/` in Plan. The serialized writer puts accepted updates on this ticket's core branch.

### Glossary

No glossary change. **Mana**, **Ability**, **Tag**, **Action Points**, **Ability Library**, and **Action Bar** already name this work. TAC-45 already updated **Mana** so every **Character** has current **Mana** and maximum **Mana**. Placeholder costs, spend preview, and rejection wording stay design and Plan language.

### ADR

No new ADR. ADR 0010 already records that some **Abilities** spend **Mana** beside **Action Points**. TAC-46 implements authored costs, spend on confirm, rejection, readout, and enemy AI spend. TAC-47 implements the carry-over half of ADR 0010.

## Ticket split and out-of-scope tickets

No split. TAC-46 stays in Plan with the scope above.

Already separate:

- TAC-47 Carry Mana across the Adventure — in Plan in parallel; do not start it from this ticket
- TAC-48 Restore Mana with a Consumable — blocked by TAC-45 and TAC-47
- TAC-49 Change Mana with Loadout Items — blocked by TAC-46 and TAC-47

Do not start those tickets from this Plan.

Also out of scope, with no new tickets:

- Outfit **Mana** bar (TAC-47)
- **Mana** **Consumable** restore floating numbers and combat-log **Mana** (TAC-48)
- **Support Orb** **Mana** cost change and **Mana** **Tag** add or remove after composition (TAC-49)

## Impediment

None. Acceptance criteria, planned tests, design links, and domain terms are clear enough to Plan without grilling.

## Implement notes

- Work test-first from the BDD cases above after Plan approval.
- Keep existing **Action Point**, HUD chrome, Ability Library, Support, **Mana** pool, and enemy planner tests passing. Update planner tests if placeholder **Mana** costs change a caster's legal **Abilities**.
- Update `AbilitySnapshot`, `CombatLegalAction`, catalog bake, and Ability assets when **Mana** cost is added.
- Do not write `GLOSSARY.md` or `Docs/adr/` unless Plan approval accepts a glossary or ADR proposal. This Plan proposes none.
- Moving TAC-46 from Plan to Implement is Plan approval.
