# Plan: TAC-49 Change Mana with Loadout Items

Ticket: [TAC-49](https://frenchtr.atlassian.net/browse/TAC-49)
Cloud Agent: https://cursor.com/agents/bc-e864cc16-c2aa-5e3a-adb6-e44d53821daf
Status at Plan time: Implement
Replaces: TAC-44
Blocked by: TAC-46 (Done), TAC-47 (Done)
Blocks: none

This Plan is the Implement contract. Automated tests are written in Implement, not here.

TAC-49 is already in Implement. That column move happened without a posted Plan. Factory Implement starts only after an approved Plan. This Plan is not approved until Travis comments Plan approval on TAC-49. Implement will not start from this Plan alone.

## Spec

### Problem Statement

TAC-45 gave every **Character** a **Mana** pool. TAC-46 authored **Mana** costs and the **Mana** **Tag**. TAC-47 carried current **Mana** and clamped that pool when maximum **Mana** changes. The Mana design already names the first **Loadout** slice: one **Equipment** that raises maximum **Mana**, one **Passive Orb** that raises maximum **Mana**, and one **Support Orb** that lowers an **Ability**'s **Mana** cost. Those **Items** do not exist yet. Maximum **Mana** still comes only from the **Character** template. Current **Support Orbs** may change **Action Points**. They do not change **Mana**. Without this slice, a **Loadout** cannot change the **Mana** pool or a **Mana** cost.

### Solution

Add three new **Items**. **Wellspring Charm** is **Equipment** that raises maximum **Mana** by 6. **Wellspring** is a **Passive Orb** that raises maximum **Mana** by 6. **Efficient Casting** is a **Support Orb** that lowers an **Ability**'s **Mana** cost by 2, **Requires** the **Mana** **Tag**, and removes that **Tag** if the composed **Mana** cost falls to 0. A **Loadout** change that lowers maximum **Mana** still clamps current **Mana**. A rise still leaves current **Mana** where it is. Existing **Items** stay unchanged. Placeholder numbers make the pool and cost changes visible before the tuning pass. Outfit, inspect, **Ability** tooltips, and the **Action Bar** show the new maximum **Mana** and composed **Mana** cost.

### User Stories

1. As a player outfitting a **Character**, I want one **Equipment** to raise maximum **Mana**, so that a **Loadout** can grow the pool.
2. As a player outfitting a **Character**, I want one **Passive Orb** to raise maximum **Mana**, so that a **Condition** grant can grow the pool the way Vitality grows maximum **Health**.
3. As a player changing **Loadout**, I want current **Mana** clamped when those **Items** leave and maximum **Mana** falls, so that the pool never sits above its maximum.
4. As a player changing **Loadout**, I want current **Mana** left unchanged when those **Items** raise maximum **Mana**, so that a larger pool does not grant free **Mana**.
5. As a player linking a **Support Orb**, I want one **Support Orb** to lower an **Ability**'s **Mana** cost, so that a **Loadout** can make a **Mana** **Ability** cheaper.
6. As a player linking that **Support Orb**, I want it to **Require** the **Mana** **Tag**, so that it modifies only **Abilities** that currently spend **Mana**.
7. As a player whose composed **Mana** cost falls to 0, I want the **Mana** **Tag** removed, so that later **Requires** reads the composed **Ability**.
8. As a player who already owns current **Equipment**, **Passive Orbs**, and **Support Orbs**, I want those **Items** unchanged, so that this ticket does not retune existing **Loadout** pieces.
9. As a player reading outfit, I want maximum **Mana** to include equipped **Wellspring Charm** and **Wellspring**, so that the larger pool is visible between **Skirmishes**.
10. As a player reading an **Equipment** or **Passive Orb** tooltip, I want the maximum **Mana** grant shown, so that I can compare **Items** before I equip them.
11. As a player reading a composed **Ability**, I want the **Ability Library**, tooltip, inspect, and **Action Bar** to show the lowered **Mana** cost, so that the Support change is readable before confirm.
12. As a player reading **Efficient Casting**, I want the tooltip to show that it **Requires** **Mana** and lowers **Mana** cost, so that a failed link is not the first time I learn the rule.
13. As a player confirming a composed **Mana** **Ability**, I want Combat to spend the composed **Mana** cost, so that the Support change is real in play.
14. As a player trying to link **Efficient Casting** to Attack or another 0-cost **Ability**, I want the link rejected and the missing **Mana** **Tag** named, so that I know why it failed.
15. As a developer playtesting the first slice, I want placeholder grants and cost reduction that a lower **Preset** can feel in one **Skirmish**, so that the **Items** can be played before the tuning pass.
16. As a player on **Prepare**, I want the three new **Items** in the starting **Stash**, so that the first slice can be equipped without waiting on a **Reward** table.

### Implementation Decisions

- Add three new **Items**. Do not change existing **Items**.
  - **Equipment**: catalog id `wellspring_charm`. Display name **Wellspring Charm**. Slot accessory. Description: `+6 maximum Mana.` Placeholder grant **+6** maximum **Mana**. No other stats.
  - **Passive Orb**: catalog id `passive_wellspring`. Display name **Wellspring**. Description: `Increases maximum Mana by 6.` Grants a **Condition** named **Wellspring** with trigger Always and a new maximum **Mana** grant of **6**. Two equipped copies raise maximum **Mana** twice, matching Vitality.
  - **Support Orb**: catalog id `support_efficient_casting`. Display name **Efficient Casting**. Description: `Reduces Mana cost by 2.` **Requires** all of the **Mana** **Tag**. Placeholder **Mana** cost delta **-2**. Does not change **Action Points**. Starts unmarked, so more than one copy may link to the same **Ability Orb**.
- Placeholder numbers stay open for later tuning. Lower **Presets** start at maximum **Mana** 12. Caster **Presets** start at 24. **Wellspring Charm** or **Wellspring** raises a 12 pool to 18. Both together raise it to 24. **Efficient Casting** drops Blink from 4 **Mana** to 2, and Ward from 4 to 2. Fireball drops from 10 to 8.
- Maximum **Mana** evaluation starts from the **Character** template, then adds **Equipment** and **Passive Orb** contributions. `EvaluatedLoadout.MaxMana` stays the one owner TAC-47 already uses for clamp and outfit readout.
- **Equipment** authors maximum **Mana** beside current maximum **Health**. Missing authoring defaults to 0. Existing **Equipment** stays at 0 maximum **Mana**.
- **Passive Orb** maximum **Mana** uses a **Condition** grant, matching Vitality's maximum **Health** grant. Add a maximum **Mana** grant kind. Existing grants stay unchanged.
- A **Loadout** change that lowers maximum **Mana** clamps carried current **Mana** and live Combat **Mana**. A rise leaves current **Mana** where it is. TAC-47 already clamps after **Loadout** evaluation. TAC-49 makes that clamp fire from real **Items**. Keep `ApplyMaximumManaChange` for TAC-47 tests. New cases equip and unequip the authored **Items**.
- **Support Orb** composition applies **Mana** cost delta with the other independent numeric Support deltas. Composed **Mana** cost cannot fall below 0. Unlike **Action Points**, **Mana** cost may reach 0.
- After composition, derive the **Mana** **Tag** from the composed **Mana** cost. Cost above 0 keeps or adds the **Tag**. Cost 0 removes the **Tag**. TAC-46 already derives that **Tag** from current cost. TAC-49 must re-derive it after Support composition.
- Linking **Requires** reads the composed **Ability**. **Efficient Casting** cannot link to Attack, Defend, or a current 0-cost weapon or utility **Ability**. A failed link names the missing **Mana** **Tag**.
- If one **Efficient Casting** drops composed cost to 0, a second **Efficient Casting** cannot link, because the composed **Ability** no longer has the **Mana** **Tag**.
- Linking checks already linked Supports after a new link. Current catalog **Mana** costs stay above 2, so one **Efficient Casting** does not drop a catalog **Ability** to 0. Tests that need cost 0 use a fixture **Ability** whose authored **Mana** cost is 2, or two copies against a cost of 4 only when the first copy still leaves the **Tag**.
- Current **Support Orbs**, including Reduced Cost, stay **Action Point** only. Composed **Mana** cost stays at the authored value unless **Efficient Casting** is linked.
- Combat spend, rejection, spend preview, floating numbers, and combat-log **Mana** already read the composed **Ability** **Mana** cost. After composition updates that cost, Combat uses the composed value. TAC-49 does not retune TAC-46 spend rules.
- Outfit **Mana** UI already reads evaluated maximum **Mana**. After **Wellspring Charm** or **Wellspring** is equipped, that bar's maximum rises. Hide-at-zero stays. Current **Presets** start above 0, so this slice does not create a 0-maximum **Character**.
- **Equipment** tooltips already show maximum **Health**. Show maximum **Mana** when that grant is not 0. **Passive Orb** tooltips show the granted **Condition** description. Inspect contributions include maximum **Mana** from those **Items**.
- **Ability Library**, **Ability** tooltips, inspect, Combat hover, and the **Action Bar** already show **Mana** cost when it is above 0. After **Efficient Casting**, they show the composed cost. If composed cost is 0, they hide the **Mana** number, matching a 0-cost **Ability**.
- **Efficient Casting** tooltip shows the **Mana** cost change and that it **Requires** **Mana**. Failed-link text keeps the current missing-**Tag** wording.
- Starting **Stash** holds 1 **Wellspring Charm**, 1 **Wellspring**, and 1 **Efficient Casting**, matching other first-slice **Loadout Items** already in starting **Stash**. Do not add these **Items** to Encounter **Reward** tables.
- Bake Content assets from `GameCatalog` after the catalog entries exist. Add `HudArtCatalog` icons. Available art includes `Mining_14_manastoune.png`, `Herbalism_04_manaflower.png`, and `Enchantment_39_mana_scroll.png`.
- Domain rules stay independent of Unity presentation. Maximum **Mana** evaluation lives on **Loadout** evaluation. **Mana** cost composition lives on Support composition. Outfit and tooltip readout live on the **Party** **Loadout** view and inspect.
- Existing **Items** stay unchanged: current **Equipment** maximum **Health** and other stats, Vitality and other **Passive Orbs**, Reduced Cost and other **Support Orbs**, and every current **Ability** authored **Mana** cost.

### Testing Decisions

- Test observable behavior through public contracts. Do not couple tests to private contribution or composition helpers.
- Plan approval covers these seams. Implement does not ask again.
  1. **Party Loadout evaluation and Adventure clamp.** Highest rules seam for **Equipment** and **Passive Orb** maximum **Mana**, stacked grants, clamp on unequip, rise leaving current **Mana**, and next-**Skirmish** maximum **Mana**.
  2. **Ability composition and Support Requires.** Highest Support seam for composed **Mana** cost, **Requires** **Mana**, **Tag** removal at 0, failed link to a 0-cost **Ability**, and unchanged current Supports.
  3. **Party Loadout view, inspect, and Combat Action Bar.** Highest readout seam for outfit maximum **Mana**, **Item** tooltips, composed **Ability** **Mana** cost, Support **Requires** text, and Combat spend of the composed cost.
- Prefer existing Vitality maximum **Health**, TAC-47 clamp, TAC-46 **Mana** cost and **Tag**, Support composition, Ability Library readout, and outfit **Mana** tests as prior art.
- Keep numbers in tests as the authored placeholder values from this Plan.
- Re-assess these cases at Implement. Write and run automated tests only then.

### Out of Scope

- TAC-48 Restore **Mana** with a **Consumable**.
- Retuning existing **Items**, including Vitality, Reduced Cost, Sage Circlet, and current **Ability** **Mana** costs.
- **Mana** drain, **Mana**-restore **Abilities**, **Consumables** that spend **Mana**, and a **Support Orb** that adds a **Mana** cost.
- A second maximum-**Mana** **Equipment**, a second maximum-**Mana** **Passive Orb**, or Encounter **Reward** table changes.
- Final tuning numbers.
- Changing **Turn** restore, **Embark** fill, enemy full start, carry-over, **Rest**, **Town** restore, or TAC-46 spend and rejection rules, except where composed **Mana** cost must flow through those existing readouts.
- Attack and Defend taking **Support Orbs**.

### Further Notes

Current build facts this ticket changes:

- `LoadoutEvaluator` sets `EvaluatedLoadout.MaxMana` from the **Character** template only. **Equipment** `MaxHealth` and Vitality `ConditionGrantKind.MaxHealth` already raise maximum **Health**. No **Item** currently raises maximum **Mana**.
- `IItemTemplate` authors `MaxHealth`. It has no maximum **Mana**.
- `ConditionGrantKind` has MaxHealth and other grants. It has no maximum **Mana** grant.
- `Party.ClampCarriedMana` clamps carried **Mana** to evaluated maximum **Mana** after **Loadout** changes. `ApplyMaximumManaChange` is the TAC-47 test hook used until **Items** can change the pool.
- `Character.ApplyLoadout` copies evaluated maximum **Mana** and clamps live **Mana** if it sits above that maximum. A rise does not fill current **Mana**.
- `AbilityComposer` applies Support **Action Point**, range, area, duration, extra casts, and damage deltas. It does not apply a **Mana** cost delta. TAC-46 tests currently expect Fireball composed with Increased Area to keep **Mana** cost 10.
- `AbilityMana` derives the **Mana** **Tag** from current **Mana** cost. `Ability.ApplySupportComposition` does not currently change **Mana** cost, so composition does not yet re-derive the **Tag**.
- `SupportCompatibility` already rejects a missing required **Tag** with `{support} requires the {tag} tag.`
- Outfit `PartyLoadoutView` shows the **Mana** bar from evaluated maximum **Mana**. `LoadoutInspector` shows **Equipment** maximum **Health** and **Ability** **Mana** cost. Support tooltips currently omit **Requires** **Tags**.
- Starting **Stash** already holds Sage Circlet, Vitality, and Reduced Cost. It does not hold the three new **Items**.
- Play loads baked `GameCatalogAsset` content. Implement updates both the C# catalog and the baked assets.
- TAC-46 and TAC-47 are on `main` at `4a6f6e16`. TAC-48 is a separate Implement story and stays out of this ticket.

### Implement reconciliation

Live `main` moved from `4a6f6e16` to `83dfba54` before Implement. TAC-48 landed **Mana Potion** (`mana_potion`, restore 8, starting **Stash** count 2). TAC-50 left missing **Health** after **Campsite Rest**; **Rest** still restores full **Mana**. TAC-49 still does not add **Mana Potion**. Existing **Items**, including **Mana Potion**, stay unchanged. Starting **Stash** keeps **Mana Potion** and adds one of each new **Item**. **Reward** tables stay unchanged.

World of Warcraft remains the default interaction model except where these rules differ. This game lets **Loadout Items** change maximum **Mana** and a composed **Mana** cost.

## Tech decisions

### PR target branch

**`main`**

No integration branch. TAC-49 is unblocked, TAC-46 and TAC-47 are on `main`, and TAC-48 is a separate story. Pull requests into `main` run CI.

### Ticket core branch name

**`cursor/tac-49-change-mana-loadout-items-1daf`**

Created from current `main` at `4a6f6e16` (TAC-48 Plan merge and Prepare IA). Recheck live `main` before Implement.

### Test seams

Plan approval covers these seams. Implement does not ask again.

1. **Party Loadout evaluation and Adventure clamp** for **Equipment** and **Passive Orb** maximum **Mana**, stacked grants, clamp on unequip, and rise leaving current **Mana**.
2. **Ability composition and Support Requires** for composed **Mana** cost, **Requires** **Mana**, **Tag** removal at 0, and unchanged current Supports.
3. **Party Loadout view, inspect, and Combat Action Bar** for outfit maximum **Mana**, **Item** tooltips, composed **Mana** cost readout, Support **Requires** text, and Combat spend of the composed cost.

Use all three. The Loadout seam proves the pool rules. The composition seam proves the Support rules. The readout seam proves the player can see the change.

### Other tech decisions

- Author `wellspring_charm` / **Wellspring Charm** / accessory / +6 maximum **Mana**, `passive_wellspring` / **Wellspring** / +6 maximum **Mana**, and `support_efficient_casting` / **Efficient Casting** / -2 **Mana** / **Requires** **Mana** in `GameCatalog`, then bake Content assets.
- Add maximum **Mana** beside maximum **Health** on **Equipment** templates. Default 0.
- Add a maximum **Mana** **Condition** grant kind. Evaluate it in **Loadout** evaluation the way maximum **Health** grants already work.
- Add evaluated maximum **Mana** contributions from those **Items**. Keep `EvaluatedLoadout.MaxMana` as the clamp and outfit owner.
- Keep TAC-47 clamp-after-**Loadout** behavior. Drive new clamp cases by unequipping **Wellspring Charm** or **Wellspring**.
- Add a Support **Mana** cost delta. Default 0 so existing Supports stay unchanged. Apply it in Support composition and clamp composed **Mana** cost at 0.
- Re-derive the **Mana** **Tag** after composed **Mana** cost changes.
- Keep **Requires** matching on composed **Ability** **Tags**.
- Show maximum **Mana** on **Equipment** tooltips and inspect contributions. Show composed **Mana** cost on existing **Ability** readouts. Show **Requires** **Mana** and the **Mana** cost change on the **Efficient Casting** tooltip.
- Put one of each new **Item** in starting **Stash**. Leave **Reward** tables unchanged.
- No ADR. Maximum **Mana** from **Loadout Items** and Support **Mana** cost changes follow the Mana design, Support Orb design, and ADR 0010. Choosing item fields and a grant kind is reversible implementation.
- No ticket split. TAC-48 already exists as a separate story.

## BDD Given-When-Then test cases

Keep the ticket cases. Added cases cover stacked grants, Combat spend of composed cost, failed link, Support tooltip, outfit maximum **Mana**, composed **Ability** readout, starting **Stash**, and unchanged existing **Items**.

1. Given a **Character** with no maximum-**Mana** **Equipment**, when **Wellspring Charm** is equipped, then evaluated maximum **Mana** rises by 6.
2. Given a **Character** with no maximum-**Mana** **Passive Orb**, when **Wellspring** is equipped, then evaluated maximum **Mana** rises by 6.
3. Given a **Character** with **Wellspring Charm** equipped and current **Mana** above the unequipped maximum, when **Wellspring Charm** is unequipped, then current **Mana** clamps to the new maximum **Mana**.
4. Given a **Character** with current **Mana** below maximum, when **Wellspring Charm** or **Wellspring** is equipped, then current **Mana** stays where it is.
5. Given a **Mana**-costing **Ability**, when **Efficient Casting** is linked, then the composed **Mana** cost falls by 2.
6. Given **Efficient Casting**, when a link is attempted, then the Support **Requires** the **Mana** **Tag**.
7. Given a fixture **Ability** whose **Mana** cost is 2, when **Efficient Casting** is linked, then the composed **Mana** cost is 0 and the **Mana** **Tag** is removed.
8. Given existing **Equipment**, **Passive Orbs**, **Support Orbs**, and **Abilities**, when those **Items** and **Abilities** are read, then their current stats, grants, costs, and **Requires** stay unchanged.
9. Given **Wellspring Charm** and **Wellspring** both equipped, when **Loadout** is evaluated, then maximum **Mana** rises by 12.
10. Given Attack or another 0-cost **Ability**, when **Efficient Casting** is linked, then the link is rejected and the rejection names the missing **Mana** **Tag**.
11. Given Fireball composed with Increased Area and no **Efficient Casting**, when composition finishes, then **Mana** cost stays 10.
12. Given a **Character** with **Efficient Casting** linked to a **Mana** **Ability**, when that **Character** confirms the **Ability** in Combat, then current **Mana** falls by the composed cost.
13. Given the Adventure outfit beat and **Wellspring Charm** equipped, when outfit refreshes, then the **Mana** bar maximum includes the **Equipment** grant.
14. Given **Wellspring Charm**, when the **Equipment** tooltip is shown, then it shows the maximum **Mana** grant.
15. Given **Wellspring**, when the **Passive Orb** tooltip is shown, then it shows the maximum **Mana** grant.
16. Given a composed **Mana** **Ability** with **Efficient Casting**, when the **Ability Library**, tooltip, inspect, or **Action Bar** is shown, then the composed **Mana** cost is visible.
17. Given **Efficient Casting**, when the Support tooltip is shown, then it shows that the Support **Requires** **Mana** and lowers **Mana** cost.
18. Given **Prepare** in **Town**, when starting **Stash** is read, then it holds **Wellspring Charm**, **Wellspring**, and **Efficient Casting**.
19. Given a **Character** who unequips **Wellspring** after current **Mana** sits above the unequipped maximum, when the next **Skirmish** starts, then that **Character** starts at the clamped carried **Mana** and the lower maximum **Mana**.

## Design links

- [Docs/design/combat/mana.md](Docs/design/combat/mana.md)
- [Docs/design/combat/carry-over.md](Docs/design/combat/carry-over.md)
- [Docs/design/combat/ability-library.md](Docs/design/combat/ability-library.md)
- [Docs/design/combat/action-bar.md](Docs/design/combat/action-bar.md)
- [Docs/design/combat/README.md](Docs/design/combat/README.md)
- [Docs/design/items/orbs.md](Docs/design/items/orbs.md)
- [Docs/design/items/support-orbs.md](Docs/design/items/support-orbs.md)
- [Docs/design/items/passive-orbs.md](Docs/design/items/passive-orbs.md)
- [Docs/design/items/tags.md](Docs/design/items/tags.md)
- [Docs/design/items/loadout.md](Docs/design/items/loadout.md)
- [Docs/design/items/ability-orbs.md](Docs/design/items/ability-orbs.md)
- [Docs/design/items/browse.md](Docs/design/items/browse.md) — **Mana** costs stay unsearchable; maximum **Mana** as a shown stat name can match search
- [Docs/design/items/prepare.md](Docs/design/items/prepare.md)
- [Docs/design/party/presets.md](Docs/design/party/presets.md)
- [GLOSSARY.md](GLOSSARY.md) — Character, Loadout, Item, Equipment, Passive Orb, Support Orb, Condition, Ability, Tag, Requires, Mana, Stat, Stash, Prepare
- [Docs/adr/0010-mana-carries-like-health.md](Docs/adr/0010-mana-carries-like-health.md)
- [Docs/adr/0006-module-ownership.md](Docs/adr/0006-module-ownership.md) — **Party** owns **Loadout**; **Character** owns the live **Mana** pool
- [Docs/adr/0007-runtime-content-authoring.md](Docs/adr/0007-runtime-content-authoring.md)
- [Docs/adr/0003-power-toughness-speed.md](Docs/adr/0003-power-toughness-speed.md) — no new **Attribute**
- [Docs/adr/0005-armor-as-resource.md](Docs/adr/0005-armor-as-resource.md) — maximum **Armor** already comes from **Equipment**; maximum **Mana** can likewise come from **Loadout Items**

## Glossary and ADR proposals

Propose text only. Do not edit `GLOSSARY.md` or `Docs/adr/` in Plan. The serialized writer puts accepted updates on this ticket's core branch.

### Glossary

No glossary change. **Mana**, **Equipment**, **Passive Orb**, **Support Orb**, **Requires**, **Tag**, **Loadout**, and **Stat** already name this work. **Wellspring Charm**, **Wellspring**, and **Efficient Casting** are **Item** display names. Placeholder grants and cost reduction stay design and Plan language.

### ADR

No new ADR. ADR 0010 already records that **Mana** **Items** matter between fights. The Mana design already names this first **Loadout** slice. TAC-49 implements those three **Items** on the existing **Loadout** evaluation, Support composition, and TAC-47 clamp paths.

## Ticket split and out-of-scope tickets

No split. TAC-49 stays with the scope above.

Already separate:

- TAC-48 Restore Mana with a Consumable — separate Implement story; do not start it from this ticket

Do not start TAC-48 from this Plan.

Also out of scope, with no new tickets:

- **Mana Potion** restore (TAC-48)
- Retuning Vitality, Reduced Cost, Sage Circlet, or current **Ability** **Mana** costs
- A **Support Orb** that adds a **Mana** cost

## Impediment

None. Acceptance criteria, planned tests, design links, and domain terms are clear enough to Plan without grilling. TAC-46 and TAC-47 are Done and landed on `main`. Live `main` at Plan time is `4a6f6e16`.

## Implement notes

- Do not start Implement until Travis comments Plan approval on TAC-49. The ticket is already in Implement, so that column is not Plan approval for this missing Plan.
- Work test-first from the BDD cases above after Plan approval.
- Recheck live `main` and TAC-48 before writing tests. TAC-49 does not add **Mana Potion**.
- Keep TAC-45 **Mana** tests, TAC-46 spend and **Tag** tests, TAC-47 carry-over and clamp tests, Vitality maximum **Health** tests, and existing Support composition tests passing. Update the TAC-46 Fireball-plus-Increased-Area case only to keep proving that current Supports do not change **Mana**.
- Drive new clamp cases with real **Items**. Leave `ApplyMaximumManaChange` in place for TAC-47 tests.
- Bake Content assets after the `GameCatalog` entries exist, and add `HudArtCatalog` icons so play uses the same **Items**.
- Adding the three **Items** to starting **Stash** also puts them in starting-party fixtures that copy **Stash**. Keep tests that look up existing **Items** by id passing.
- Do not write `GLOSSARY.md` or `Docs/adr/` unless Plan approval accepts a glossary or ADR proposal. This Plan proposes neither.
- TAC-48 stays out of this ticket.
