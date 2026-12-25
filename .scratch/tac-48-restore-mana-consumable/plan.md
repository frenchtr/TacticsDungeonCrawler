# Plan: TAC-48 Restore Mana with a Consumable

Ticket: [TAC-48](https://frenchtr.atlassian.net/browse/TAC-48)
Cloud Agent: https://cursor.com/agents/bc-8f9687ac-63ae-56ce-ac5b-6297a5f4b4d0
Status at Plan time: Plan
Replaces: TAC-44
Blocked by: TAC-45 (Done), TAC-47 (Done)
Blocks: none

This Plan is the Implement contract. Automated tests are written in Implement, not here.

## Spec

### Problem Statement

TAC-45 gave every **Character** a **Mana** pool and Combat readout. TAC-47 carried current **Party** **Mana** across the **Adventure** and showed outfit **Mana**. A short pool can still recover only from **Turn** restore, **Rest**, or **Town**. The Mana design already names one **Mana** **Consumable** that follows **Health Potion** use. Without that **Item**, a **Mana** shortage between **Skirmishes** cannot be recovered by spending an **Inventory** **Consumable**.

### Solution

Add one **Mana** **Consumable** that restores an authored amount of **Mana**, clamped to maximum **Mana**. It does not refill the pool to full. In **Combat**, it restores the acting **Character** and spends 1 **Action Point**. On the outfit beat, it restores the selected **Party** member with no **Action Point** cost. It spends no **Mana**. Use at full **Mana** is legal, and overflow is lost. Combat restore shows a floating number on that **Character**, and the combat log names **Mana** when the **Consumable** changes it. Existing **Items** stay unchanged. Placeholder restore amount 8 makes a lower-**Preset** shortage recoverable in one **Skirmish**. Exact **Mana** numbers stay open for tuning.

### User Stories

1. As a player with a short **Mana** pool, I want one **Mana** **Consumable** to restore an amount of **Mana**, so that I can recover without waiting only on **Turn** restore.
2. As a player using that **Consumable**, I want current **Mana** clamped to maximum **Mana**, so that the pool never sits above its maximum.
3. As a player using that **Consumable**, I want the restore to add an amount rather than refill to full, so that a large shortage can still remain after one use.
4. As a player in **Combat**, I want the **Consumable** to restore the acting **Character**, so that use stays self-targeted like **Health Potion**.
5. As a player in **Combat**, I want that use to spend 1 **Action Point**, so that **Consumable** use still costs **Turn** budget.
6. As a player on the outfit beat, I want the **Consumable** to restore the selected **Party** member, so that I can recover carried **Mana** between **Skirmishes**.
7. As a player on the outfit beat, I want that use to spend no **Action Points**, so that outfit recovery stays free of **Combat** budget.
8. As a player using the **Consumable**, I want it to spend no **Mana**, so that a short pool can still drink it.
9. As a player already at full **Mana**, I want the use to stay legal, so that a wasted drink is a player choice rather than a rejection.
10. As a player using the **Consumable** at full **Mana**, I want overflow lost, so that the pool stays at maximum **Mana**.
11. As a player in **Combat**, I want **Consumable** restore to show a floating number on that **Character**, so that the restore is readable on the board.
12. As a player in **Combat**, I want the combat log to name **Mana** when the **Consumable** changes it, so that the restore is readable without watching only the bar.
13. As a player on the outfit beat, I want the outfit **Mana** bar to show the restored carried **Mana**, so that the restore is readable between **Skirmishes**.
14. As a player at a **Campsite**, I want the same **Consumable** use path as the outfit beat, so that **Campsite** setup can recover **Mana** the way it already recovers **Health**.
15. As a player who already owns **Health Potion**, **Greater Health Potion**, and **Bandage**, I want those **Items** unchanged, so that this ticket does not retune existing restore.
16. As a developer playtesting the first slice, I want a placeholder restore amount that makes a lower-**Preset** **Mana** shortage recoverable in one **Skirmish**, so that the **Item** can be played before the tuning pass.

### Implementation Decisions

Health Potion prior art, read from the current build:

- Catalog id `health_potion`, display name **Health Potion**. `GameCatalog.Consumable` authors a Heal effect of 6. **Greater Health Potion** uses `ConsumableHeal` for 12. **Bandage** uses `ConsumableHeal` for 4. Every catalog **Consumable** authors `useActionPoints: 1`. Starting **Stash** holds 2 **Health Potions**. Runtime play loads baked `Assets/Runtime/Content` assets through `CatalogBaker`.
- Combat use is `CombatSession.TryUseConsumable`. `CheckConsumable` requires the acting **Character**'s **Turn**, a **Party** **Inventory** copy, and enough **Action Points**. There is no full-**Health** check and no ally targeting. Use spends **Action Points**, applies `item.UseEffects` with `EffectTrigger.OnItemUse` on the acting **Character**, then `Party.TryUseItem` spends one **Inventory** copy. Combat HUD left-click on a **Consumable** submits `CombatCommand.UseItem` for the selected **Character**. **Action Bar** shortcuts are the Combat **Consumable** buttons. During **Combat**, **Inventory** **Consumable** use still works.
- Outfit-beat use is `Adventure.TryUseOutfitConsumable`, reached from `PartyLoadoutView.PerformConsumableDefault` when `UsesAdventureConsumable` is true: Adventure outfit beat or **Campsite**. The view passes the selected **Party** member. The method rejects use outside that beat, rejects a missing **Character**, rejects a **Killed** **Character**, spawns a temporary **Character**, applies **Loadout**, applies carried **Health**, applies the same `UseEffects`, records carried **Health**, and spends the **Item**. It currently does not apply or record carried **Mana**. **Prepare** and **Town** refuse **Consumable** use with "Consumables are used during the Adventure." `Party.TryUseItem` only spends the **Inventory** copy; it does not restore a pool.
- Restore amount is authored on the Heal effect `min`/`max`. `EffectResolver.ApplyHealToCharacter` calls `Character.HealBy`, which clamps to maximum **Health** and floats `"+{restored}"` in Health green, including `+0` at full **Health**. Use at full **Health** is legal. Overflow is lost. The **Item** and **Action Point** are still spent.
- Combat floating numbers drain from `Character` through `CombatSession.DrainAllFloats` onto the board. Outfit use applies effects on a temporary **Character** whose floats are never presented. Outfit readability is the outfit **Health** bar after refresh, plus feedback "Used {name}."
- Combat log currently writes `"{Tag} uses {Item name}."` `TryUseConsumable` passes a null `AbilityResult`, so `EffectResolver` does not add the Heal line `"{source} {host} heals {target} for {n}."` Outfit use writes no combat log.
- Stacks: `Party.TryUseItem` removes one **Inventory** copy. When the last copy leaves, `ClearMissingActionBarItems` clears the **Action Bar** shortcut.
- Targeting: Combat restores the acting **Character**. Outfit restores the selected **Party** member. Neither path targets another **Character**.

TAC-48 decisions:

- Add one **Consumable**. Catalog id `mana_potion`. Display name **Mana Potion**. Description: `Drink to restore Mana. Spends 1 Action Point in Combat.` Authored restore amount **8**. `useActionPoints: 1`. Starting **Stash** count **2**, matching **Health Potion**, so **Prepare** can take it onto the **Adventure**.
- Restore amount 8 is a placeholder, open for later tuning. Lower **Presets** start at maximum **Mana** 12. **Turn** restore is 3. A **Character** at 0 **Mana** who drinks one **Mana Potion** reaches 8, and later **Turns** in that **Skirmish** can finish the shortage. Caster **Presets** at maximum **Mana** 24 still need more than one use to refill. The **Consumable** restores 8; it does not refill to full.
- Do not reuse `EffectKind.Heal`. Heal restores **Health**. Add a **Mana** restore effect kind and apply path that restores current **Mana**, clamps to maximum **Mana**, and returns the restored amount. Author the amount on that effect, matching Heal `min`/`max`.
- Combat use follows `CombatSession.TryUseConsumable` with no new targeting, no **Mana** cost check, and no full-**Mana** rejection. Spend 1 **Action Point**, restore the acting **Character**, spend one **Inventory** copy.
- Outfit and **Campsite** use follows `Adventure.TryUseOutfitConsumable` and `PartyLoadoutView` selected **Party** member. Apply carried **Mana** to the temporary **Character** before `UseEffects`, matching carried **Health**. After effects, record carried **Mana** beside carried **Health**. Without that, spawn would start the temporary **Character** at full **Mana**, and the restore would be lost.
- **Prepare** and **Town** keep the existing refusal. The ticket outfit beat is the post-**Victory** setup beat; **Campsite** already shares that **Health Potion** path and stays on it.
- Use at full **Mana** is legal, matching **Health Potion** at full **Health**. Overflow is lost. The **Item** is spent. Combat use still spends 1 **Action Point**.
- A **Character** with 0 maximum **Mana** is already at full **Mana**. Use stays legal, restore is 0, and overflow is lost.
- Combat floating number: show `"+{restored} Mana"` on that **Character**, using the TAC-45 **Mana** restore color. Include the restored amount even when it is 0, matching `HealBy` at full **Health**. Outfit use shows no board floating number; the outfit **Mana** bar updates, matching **Health Potion**.
- Combat log: keep the existing use line, and when restored **Mana** is above 0 add a line that names **Mana** and the restored amount. Current **Health Potion** Combat use does not name **Health**, because `TryUseConsumable` passes a null result. TAC-48 still names **Mana**, because the ticket and Mana design require it. When use at full **Mana** restores 0, the **Consumable** does not change **Mana**, so the log does not add a **Mana** change line. Outfit use writes no combat log, matching **Health Potion**.
- Insufficient **Action Points** in **Combat** rejects the use and leaves the **Item**. Outfit use spends no **Action Points**.
- The **Consumable** spends no **Mana**. A **Character** at 0 current **Mana** can still use it.
- **Mana Potion** can sit on the **Action Bar** like **Health Potion**. Combat left-click uses it for the acting **Character**.
- Existing **Items** stay unchanged: **Health Potion** restore 6, **Greater Health Potion** restore 12, **Bandage** restore 4, and every other catalog **Item** keeps current costs and behavior. Do not add **Mana Potion** to Encounter **Reward** tables.
- Bake Content assets from `GameCatalog` after the catalog entry exists. Add a `HudArtCatalog` icon for `mana_potion`. `Res_43_manapotion.png` is available.
- Domain rules stay independent of Unity presentation. Restore lives on **Character**. Combat use lives on `CombatSession`. Outfit use lives on `Adventure`. Outfit readout lives on the **Party** **Loadout** view.
- Tests that need a short pool use `SetMana`, matching TAC-45 and TAC-47. TAC-46 spend is not required.

### Testing Decisions

- Test observable behavior through public contracts. Do not couple tests to private restore helpers.
- Plan approval covers these seams. Implement does not ask again.
  1. **Adventure and Combat session.** Highest rules seam for Combat restore, **Action Point** spend, outfit restore, **Campsite** restore, clamp, full-**Mana** legality, stack spend, carried **Mana** after outfit use, and next-**Skirmish** carry-over of the restored amount.
  2. **Party Loadout view.** Highest outfit seam for selected-**Party**-member use, outfit **Mana** bar after restore, **Prepare** refusal, and **Campsite** use through the same view path.
  3. **Combat floating numbers and combat log.** Highest Combat readout seam, already used by `Character.DrainFloats` and `CombatSession.LogLines`, for the floating number and the **Mana** log line.
- Prefer existing **Health Potion** Combat use, outfit **Consumable** use, TAC-45 **Mana** floating numbers, TAC-47 outfit **Mana**, and **Inventory** stack tests as prior art.
- Keep numbers in tests as the authored placeholder restore amount 8 and the unchanged **Health Potion** amount 6.
- Re-assess these cases at Implement. Write and run automated tests only then.

### Out of Scope

- TAC-46 Spend **Mana** on **Abilities**, including **Mana** costs, spend preview, **Action Bar** **Mana** numbers, enemy AI spend, spend floating numbers, and combat-log **Mana** for **Abilities**.
- TAC-49 Change **Mana** with **Loadout Items**, including **Equipment**, **Passive Orb**, and **Support Orb** content.
- Retuning existing **Items**, including **Health Potion**, **Greater Health Potion**, and **Bandage**.
- **Mana** drain, **Mana**-restore **Abilities**, **Consumables** that spend **Mana**, and a **Support Orb** that adds a **Mana** cost.
- A second **Mana** **Consumable**, a Greater **Mana Potion**, or Encounter **Reward** table changes.
- Final tuning numbers.
- Changing **Turn** restore, **Embark** fill, enemy full start, carry-over, **Rest**, **Town** restore, or Combat HUD **Mana** readout from TAC-45 and TAC-47, except where outfit **Consumable** use must read and write carried **Mana**.

### Further Notes

Current build facts this ticket changes:

- Catalog has **Health Potion**, **Greater Health Potion**, **Bandage**, **Guard Tonic**, **Barrier Draught**, and **Stamina Tonic**. It has no **Mana** **Consumable**.
- `EffectKind` has Damage, Heal, Condition, Teleport, and GainAP. Heal restores **Health** only.
- `CombatSession.TryUseConsumable` restores through `UseEffects` and logs only the use line.
- `Adventure.TryUseOutfitConsumable` applies and records carried **Health**. It does not apply or record carried **Mana**.
- Outfit **Mana** UI from TAC-47 reads `Adventure.OutfitMana`. After a restore, that value must be the recorded carried **Mana**.
- TAC-46 is still Implement and is not a TAC-48 blocker. TAC-49 stays in To Do until TAC-46 is Done.

World of Warcraft remains the default interaction model except where these rules differ. This game restores **Mana** with a **Consumable** that follows **Health Potion** use.

## Tech decisions

### PR target branch

**`main`**

No integration branch. TAC-48 is unblocked, TAC-45 and TAC-47 are on `main`, and TAC-46 is not a TAC-48 blocker. Pull requests into `main` run CI.

### Ticket core branch name

**`cursor/tac-48-restore-mana-consumable-b4d0`**

Created from current `main` at `d838b14f` (TAC-47).

### Test seams

Plan approval covers these seams. Implement does not ask again.

1. **Adventure and Combat session** for Combat restore, **Action Point** spend, outfit and **Campsite** restore, clamp, full-**Mana** legality, stack spend, and carried **Mana** after outfit use.
2. **Party Loadout view** for selected-**Party**-member use, outfit **Mana** bar after restore, and **Prepare** refusal.
3. **Combat floating numbers and combat log** for the restore floating number and the **Mana** log line.

Use all three. The session seam proves the **Resource** and **Consumable** rules. The Loadout view seam proves outfit readability. The Combat readout seam proves the board and log.

### Other tech decisions

- Author `mana_potion` / **Mana Potion** / restore 8 / 1 **Action Point** / **Stash** count 2 in `GameCatalog`, then bake Content assets.
- Add a **Mana** restore effect rather than overloading Heal.
- Restore **Mana** on **Character**, matching `HealBy` clamp and float ownership.
- Keep Combat use on `CombatSession.TryUseConsumable`. Keep outfit use on `Adventure.TryUseOutfitConsumable`.
- Apply carried **Mana** before outfit `UseEffects`. Record carried **Mana** after outfit use.
- Follow **Health Potion** targeting: Combat acting **Character**, outfit selected **Party** member.
- Follow **Health Potion** full-pool legality: use at full **Mana** is legal.
- Name **Mana** in the Combat log when restore changes **Mana**. Do not add an outfit combat log.
- Show Combat floating numbers. Do not add outfit floating numbers.
- Leave existing **Items**, **Stash** counts, and **Reward** tables unchanged except for adding the new **Item**.
- No ADR. **Mana** **Consumable** restore follows the Mana design and **Health Potion** use. Choosing a restore effect kind is reversible implementation.
- No ticket split. TAC-46 and TAC-49 already exist.

## BDD Given-When-Then test cases

Keep the ticket cases. Added cases cover clamp remainder, stack spend, short **Action Points**, **Action Bar** use, **Campsite** use, next-**Skirmish** carry-over, outfit **Mana** bar, **Prepare** refusal, and unchanged **Health Potion** restore.

1. Given a **Character** whose current **Mana** is more than 8 below maximum **Mana**, when **Mana Potion** is used, then current **Mana** restores by 8 and does not refill to full.
2. Given a **Character** whose current **Mana** is less than 8 below maximum **Mana**, when **Mana Potion** is used, then current **Mana** clamps to maximum **Mana**.
3. Given an acting **Character** in **Combat** with enough **Action Points** and current **Mana** below maximum, when **Mana Potion** is used, then that **Character**'s **Mana** restores and 1 **Action Point** is spent.
4. Given a selected **Party** member on the outfit beat with carried **Mana** below maximum, when **Mana Potion** is used, then that member's carried **Mana** restores and no **Action Point** is spent.
5. Given a **Character** using **Mana Potion**, when **Mana** restores, then current **Mana** does not fall.
6. Given a **Character** already at maximum **Mana**, when **Mana Potion** is used, then the use is legal, current **Mana** stays at maximum **Mana**, and overflow is lost.
7. Given a **Character** below maximum **Mana** in **Combat**, when **Mana Potion** restores **Mana**, then a floating number shows the restored amount on that **Character**.
8. Given a **Character** below maximum **Mana** in **Combat**, when **Mana Potion** restores **Mana**, then the combat log names **Mana**.
9. Given **Health Potion**, **Greater Health Potion**, and **Bandage**, when those **Items** are read, then restore amounts, **Action Point** costs, and use behavior stay unchanged.
10. Given **Mana Potion** in the **Inventory** during **Combat**, when it is used, then one copy leaves the **Inventory**.
11. Given an acting **Character** in **Combat** with 0 **Action Points**, when **Mana Potion** is used, then the use is rejected and the **Item** stays in the **Inventory**.
12. Given a **Mana Potion** shortcut on the acting **Character**'s **Action Bar**, when that shortcut is used in **Combat**, then **Mana** restores and 1 **Action Point** is spent.
13. Given the Adventure outfit beat, when **Mana Potion** is used on the selected **Party** member, then one copy leaves the **Inventory**.
14. Given outfit **Mana** restore below maximum, when the next **Skirmish** on the same **Adventure** starts, then that **Party** member starts **Combat** at the restored carried **Mana**.
15. Given a **Campsite** and a selected **Party** member below maximum **Mana**, when **Mana Potion** is used, then carried **Mana** restores with no **Action Point** cost.
16. Given the Adventure outfit beat and carried **Mana** below maximum, when **Mana Potion** is used, then the outfit **Mana** bar shows the restored carried **Mana**.
17. Given **Prepare** in **Town**, when the player tries to use **Mana Potion**, then the use is refused and the **Item** stays.
18. Given **Health Potion** in **Combat**, when it is used on a **Character** below maximum **Health**, then **Health** still restores by 6 and 1 **Action Point** is spent.

## Design links

- [Docs/design/combat/mana.md](Docs/design/combat/mana.md)
- [Docs/design/combat/carry-over.md](Docs/design/combat/carry-over.md)
- [Docs/design/combat/action-bar.md](Docs/design/combat/action-bar.md)
- [Docs/design/combat/README.md](Docs/design/combat/README.md)
- [Docs/design/items/inventory.md](Docs/design/items/inventory.md)
- [Docs/design/items/containers.md](Docs/design/items/containers.md)
- [Docs/design/items/loadout.md](Docs/design/items/loadout.md)
- [Docs/design/items/prepare.md](Docs/design/items/prepare.md)
- [Docs/design/adventure/campsite.md](Docs/design/adventure/campsite.md)
- [Docs/design/encounters/skirmish.md](Docs/design/encounters/skirmish.md)
- [Docs/design/party/presets.md](Docs/design/party/presets.md)
- [GLOSSARY.md](GLOSSARY.md) — Character, Party, Item, Consumable, Inventory, Action Bar, Resource, Mana, Health, Action Points, Combat, Turn, Adventure, Skirmish, Campsite, Prepare, Loadout. Outfit is design language for the post-Victory setup beat.
- [Docs/adr/0010-mana-carries-like-health.md](Docs/adr/0010-mana-carries-like-health.md)
- [Docs/adr/0005-armor-as-resource.md](Docs/adr/0005-armor-as-resource.md) — **Armor** still refills at **Combat** start; **Mana** does not copy that rule
- [Docs/adr/0006-module-ownership.md](Docs/adr/0006-module-ownership.md) — **Party** owns **Inventory** and carried **Mana**; **Character** owns the live Combat pool
- [Docs/adr/0007-runtime-content-authoring.md](Docs/adr/0007-runtime-content-authoring.md)
- [Docs/adr/0003-power-toughness-speed.md](Docs/adr/0003-power-toughness-speed.md) — no new **Attribute**

## Glossary and ADR proposals

Propose text only. Do not edit `GLOSSARY.md` or `Docs/adr/` in Plan. The serialized writer puts accepted updates on this ticket's core branch.

### Glossary

No glossary change. **Consumable**, **Mana**, **Health**, **Action Points**, **Inventory**, and **Action Bar** already cover this work. **Mana Potion** is an **Item** display name, matching **Health Potion**. Restore amount, clamp, overflow, and outfit use stay design and Plan language.

### ADR

No new ADR. ADR 0010 already records that **Mana** **Items** matter between fights because current **Mana** carries. TAC-48 implements the first **Mana** **Consumable** on the existing **Health Potion** use paths.

## Ticket split and out-of-scope tickets

No split. TAC-48 stays in Plan with the scope above.

Already separate:

- TAC-46 Spend Mana on Abilities — still Implement; not a TAC-48 blocker
- TAC-49 Change Mana with Loadout Items — blocked by TAC-46 and TAC-47; stays in To Do until TAC-46 is Done

Do not start those tickets from this Plan.

Also out of scope, with no new tickets:

- **Ability** **Mana** spend (TAC-46)
- **Loadout Items** that raise maximum **Mana** or lower a **Mana** cost (TAC-49)
- Retuning **Health Potion**, **Greater Health Potion**, or **Bandage**

## Impediment

None. Acceptance criteria, planned tests, design links, and domain terms are clear enough to Plan without grilling. TAC-45 and TAC-47 are Done and landed on `main` at `d838b14f`.

## Implement notes

- Work test-first from the BDD cases above after Plan approval.
- Recheck live `main` and TAC-46 before writing tests. TAC-48 does not spend **Mana** on **Abilities**. Use `SetMana` for a deterministic short pool.
- Keep TAC-45 **Mana** tests, TAC-47 carry-over and outfit **Mana** tests, and existing **Health Potion** Combat and **Inventory** tests passing.
- Update outfit **Consumable** use so carried **Mana** is applied and recorded. Existing **Health Potion** outfit restore must keep recording carried **Health**.
- Bake Content assets after the `GameCatalog` entry exists, and add the `HudArtCatalog` icon so play uses the same **Item**.
- Adding **Mana Potion** to starting **Stash** also puts it in `StartingPartyFixture.CreateOutfitted`. Keep tests that look up **Health Potion** by id passing.
- Do not write `GLOSSARY.md` or `Docs/adr/` unless Plan approval accepts a glossary or ADR proposal. This Plan proposes neither.
- Moving TAC-48 from Plan to Implement is Plan approval.
