# Plan: TAC-52 Retune Skirmishes so kit Abilities matter

Ticket: [TAC-52](https://frenchtr.atlassian.net/browse/TAC-52)
Cloud Agent: https://cursor.com/agents/bc-17b6fdcc-831e-51ab-8554-077deb82bedd
Coordinator: https://cursor.com/agents/bc-836d4b66-ff08-4c2d-9a5a-65a5c9b2a8ab
Status at Plan time: Implement, unassigned, unflagged. Plan was missing when the ticket moved. This posted Plan is the Implement contract. Chat approval of "52" does not cover a missing Plan.
Blocked by: TAC-51, Done

This Plan is the Implement contract. Automated tests are written in Implement, not here.

Plan written Thursday 24 Dec 2026, 5:52 PM PT, after live Jira, git, and current Skirmish checks. Recheck those before Implement.

## Live verification

Checked Thursday 24 Dec 2026, 5:52 PM PT:

- TAC-52 is Implement, unflagged, and unassigned. Story. Blocked by TAC-51, which is Done.
- Jira comments before this Plan: factory claim 10585, Plan handoff 10590, coordinator note 10601 that a missing Plan is not an approved Implement contract.
- Live `main` is `69384c260657b705b0e232f6e4a7c09837500d6c` (`Plan TAC-59 Combat HUD talks to the Encounter through commands and snapshots. (#119)`).
- This core branch `cursor/tac-52-retune-skirmishes-bedd` was created from `83dfba549c7b1d9417b683c6a148fb27a1ef7fe3` and rebased onto live `main` `69384c260657b705b0e232f6e4a7c09837500d6c` before this Plan commit.
- TAC-51 Combat contact is on `main`. Ridge Watch, Stone Ford, and Caster Hollow already start in Turn 1 Combat contact.

Do not Implement until the coordinator confirms that the chat approval covers this posted Plan.

## Who this is for

A player fighting Ridge Watch, Stone Ford, or Caster Hollow. After this change, kit **Abilities**, Defend, and positioning should be the cheaper way through, so **Prepare** and **Preset** identity change the **Skirmish**. A developer retuning those **Skirmishes** must be able to find the authored enemy **Health** and Power on the **Skirmish** enemy templates, keep Turn 1 Combat contact, and replay the same **Quest**.

The change feels broken if Attack spam still wins as cheaply as kit play, if Turn 1 Combat contact is lost, if the **Quest** is no longer three **Skirmishes**, or if **Health** no longer carries into later **Skirmishes**.

## Spec

### Problem Statement

Ridge Watch, Stone Ford, and Caster Hollow already open in Turn 1 Combat contact. The outfitted catalog **Party** can still finish those **Skirmishes** with Movement and Attack. Kit **Abilities**, Defend, and positioning do not change the cost of the **Skirmish** enough for **Prepare** and **Preset** identity to matter.

A Plan diagnostic on the current contact layout, using the outfitted catalog **Party** and deterministic minimum damage, found:

- Ridge Watch Attack spam, Attack-and-Defend, and kit play all reached **Victory** with 28 **Party** **Health** spent and 1 **Kill**.
- Stone Ford Attack spam and kit play both reached **Victory** with 33 **Party** **Health** spent and 1 **Kill**. Clustering Attack spam spent 43. Clustering kit play spent 28.
- Caster Hollow Attack spam and kit play both reached **Victory** with 28 **Party** **Health** spent and 1 **Kill**. Clustering Attack spam spent 37. Clustering kit play spent 28.

Those fights ended in 3 to 5 **Initiative Group** stretches. Enemy **Health** is still Ogre Bruiser 30, Goblin Skirmisher 14, and Goblin Hexer 16. Attack damage at minimum roll is enough to drop those enemies before kit **Abilities**, Defend, or spreading can save **Health**.

The **Quest** is still three **Skirmishes**. **Health** still carries. TAC-52 retunes those three **Skirmishes** so kit **Abilities** matter. It does not reopen Combat contact, **Quest** length, or carry-over.

### Solution

Keep Turn 1 Combat contact, the 16x16 square **Grid**, the rocks, the enemy casts, the **Party** starting **Cells**, the **Quest**, and **Health** carry-over.

Retune authored **Skirmish** enemy durability and threat so a **Party** that uses only Movement, Attack, and Defend takes a **Kill** or **Defeat**, or spends clearly more **Health** than a **Party** that uses kit **Abilities**. In each of those **Skirmishes**, a kit **Ability**, Defend, or positioning play spends less **Party** **Health** or fewer **Kills** than Attack spam.

Keep `prototype` on the current `bruiser`, `skirmisher`, and `caster` templates. Give Ridge Watch, Stone Ford, and Caster Hollow **Skirmish**-only enemy templates so the retune does not change `prototype`.

Players still see **Skirmish**, **Character**, **Party**, **Ability**, Defend, **Health**, **Kill**, **Defeat**, **Quest**, and **Adventure**. Kit **Ability** stays ticket language for an **Ability** from the **Character**'s kit, **Ability Orb**, or **Preset** identity, distinct from innate Attack. Attack spam stays ticket language for a **Party** that uses Movement and Attack without kit **Abilities**.

### User Stories

1. As a player fighting Ridge Watch, I want a kit **Ability**, Defend, or positioning to be cheaper than Attack spam, so that **Prepare** and **Preset** identity change that **Skirmish**.
2. As a player fighting Stone Ford, I want a kit **Ability**, Defend, or positioning to be cheaper than Attack spam, so that **Prepare** and **Preset** identity change that **Skirmish**.
3. As a player fighting Caster Hollow, I want a kit **Ability**, Defend, or positioning to be cheaper than Attack spam, so that **Prepare** and **Preset** identity change that **Skirmish**.
4. As a player fighting Caster Hollow, I want spreading or control to spend less **Party** **Health** than staying clustered into Cinder Burst, so that positioning matters on that **Grid**.
5. As a player who uses only Movement, Attack, and Defend, I want those three **Skirmishes** to take a **Kill** or **Defeat**, or to spend clearly more **Health** than kit play, so that skipping kit **Abilities** is costly.
6. As a player entering Ridge Watch, I want Turn 1 Combat contact to stay, so that the first **Party** **Initiative Group** can still Attack or use an **Ability** without spending the whole **Turn** on Movement.
7. As a player entering Stone Ford, I want Turn 1 Combat contact to stay, so that the first **Party** **Initiative Group** can still Attack or use an **Ability** without spending the whole **Turn** on Movement.
8. As a player entering Caster Hollow, I want Turn 1 Combat contact to stay, so that the first **Party** **Initiative Group** can still Attack or use an **Ability** without spending the whole **Turn** on Movement.
9. As a player on an **Adventure**, I want the **Quest** to stay complete three **Skirmishes**, so that the retune does not change the **Adventure** goal.
10. As a player finishing a **Skirmish**, I want current **Health** to carry into the next **Skirmish**, so that a costly fight still matters later on the **Adventure**.
11. As a player reading Ridge Watch, I want the same enemy cast, so that the retune changes the cost of the fight rather than who I face.
12. As a player reading Stone Ford, I want the same enemy cast, so that the retune changes the cost of the fight rather than who I face.
13. As a player reading Caster Hollow, I want the same enemy cast and Cinder Burst, so that clustering is still the readable mistake.
14. As a player moving on those **Skirmishes**, I want the same square **Grid** and the same rocks, so that Movement, range, and line of sight stay the rules I already know.
15. As a player using Defend, Shield Wall, Ward, Healing Light, Hamstring, Frost Nova, Fireball, or Challenge, I want those kit **Abilities** to change **Health** spent or **Kills**, so that the **Action Bar** is worth using.
16. As a developer authoring those **Skirmishes**, I want the retuned enemy **Health** and Power on authored **Skirmish** enemy templates, so that play and tests start from the same numbers.
17. As a developer keeping `prototype` stable, I want `prototype` to keep the current `bruiser`, `skirmisher`, and `caster` templates, so that this retune stays on the three **Quest** **Skirmishes**.
18. As a developer running TAC-51 contact tests, I want the current spawn **Cells** to stay, so that Turn 1 Combat contact remains proven.

### Implementation Decisions

- This is an authored **Skirmish** retune. It is not a new targeting rule, Movement rule, **Quest** rule, or carry-over rule.
- Keep **Party** starting **Cells** on all three **Skirmishes**:
  - slot 0: (2, 6)
  - slot 1: (2, 8)
  - slot 2: (3, 5)
  - slot 3: (3, 9)
- Keep enemy starting **Cells** from TAC-51:
  - Ridge Watch: Ogre Bruiser (8, 8), Goblin Skirmisher (7, 4), Goblin Skirmisher (7, 11)
  - Stone Ford: Goblin Skirmisher (7, 4), Goblin Skirmisher (7, 8), Goblin Skirmisher (8, 12), Goblin Hexer (9, 7)
  - Caster Hollow: Ogre Bruiser (7, 7), Goblin Hexer (8, 5), Goblin Skirmisher (7, 10)
- Keep rocks:
  - Ridge Watch: (6, 7), (7, 8), (9, 6)
  - Stone Ford: (5, 4), (8, 8), (10, 5), (7, 11)
  - Caster Hollow: (6, 5), (6, 10), (9, 7)
- Keep each **Skirmish** at 16x16. Keep **Party** rightmost x less than enemy leftmost x. Keep enemy counts and roles: Ridge Watch one Ogre Bruiser and two Goblin Skirmishers; Stone Ford three Goblin Skirmishers and one Goblin Hexer; Caster Hollow one Ogre Bruiser, one Goblin Hexer, and one Goblin Skirmisher.
- Keep Goblin Hexer **Abilities** Hex Bolt and Cinder Burst. Cinder Burst stays Area radius 1, range 4, **Cooldown** 1. Caster AI already scores Cinder Burst up when it hits two or more foes and down when it hits one, so clustering remains the readable Caster Hollow mistake.
- Do not change **Party** **Loadout**, kit **Ability** numbers, Attack, Defend, Movement, **Action Point** rules, **Mana** rules, **Quest**, door pool, or **Health** carry-over.
- Do not change `prototype` spawn **Cells** or `prototype` enemy templates `bruiser`, `skirmisher`, and `caster`.
- Add **Skirmish**-only enemy templates used only by Ridge Watch, Stone Ford, and Caster Hollow:
  - `skirmish_bruiser`: same kit, AI, Movement, **Initiative**, Attack range, **Armor**, and maximum **Mana** as `bruiser`. Starting retune: maximum **Health** 48, Power 7. Current `bruiser` is **Health** 30, Power 6, **Armor** 2.
  - `skirmish_skirmisher`: same kit, AI, Movement, **Initiative**, Attack range, **Armor**, and maximum **Mana** as `skirmisher`. Starting retune: maximum **Health** 24, Power 7. Current `skirmisher` is **Health** 14, Power 6, **Armor** 0.
  - `skirmish_hexer`: same kit, AI, Movement, **Initiative**, Attack range, **Armor**, maximum **Mana**, Hex Bolt, and Cinder Burst as `caster`. Starting retune: maximum **Health** 22, Power 6. Current `caster` is **Health** 16, Power 5, **Armor** 0.
- Those starting numbers are the Implement starting point. If a BDD comparison still fails, Implement may nudge **Skirmish** enemy **Health** or Power until the comparison passes. Do not nudge spawn **Cells**, rocks, **Quest**, carry-over, **Party** kits, or `prototype` templates.
- Point the three **Skirmish** encounter spawns at those **Skirmish** enemy templates. Keep display names Ogre Bruiser, Goblin Skirmisher, and Goblin Hexer so players still read the same cast.
- Update both authored sources so Edit Mode tests and the playable catalog stay aligned: the C# catalog encounter and character tables, and the Runtime Content encounter and character assets. Play loads the baked catalog asset, which references those assets.
- Keep existing TAC-51 contact tests passing. Contact is still judged by the first **Party** **Initiative Group**.
- Domain spawn data stays on the encounter templates. Presentation continues to load those authored assets. No new retune service.

### Testing Decisions

- Test observable **Skirmish** outcomes through public Combat session and **Adventure** contracts. Do not couple tests to private planner scores.
- Plan approval covers these seams. Implement does not ask again.
  1. **Adventure and Combat session.** Highest rules seam for scripted **Skirmish** plays, **Party** **Health** spent, **Kills**, **Victory** or **Defeat**, Turn 1 Combat contact, **Quest**, and **Health** carry-over.
  2. **Catalog and authored encounter content.** Highest content seam for **Skirmish** enemy templates, spawn **Cells**, rocks, and `prototype` remaining on the current enemy templates.
- Prefer existing `CombatTestWorld`, `StartingPartyFixture.CreateOutfitted`, `SkirmishCombatContactTests`, square-arena spawn tests, and carry-over fixtures as prior art.
- Use the outfitted catalog **Party** and deterministic `CombatRandom` minimum rolls, matching current Combat tests.
- Script these plays:
  - Attack spam: Movement toward the nearest enemy and Attack. No kit **Ability**. No Defend.
  - Movement, Attack, and Defend: Attack spam plus Defend when that **Character** is at or below half **Health**.
  - Kit play: use the outfitted kit **Abilities** Shield Wall, Challenge, Healing Light, Ward, Hamstring, Fireball, and Frost Nova when legal, then Attack.
  - Defend play: Defend when legal, then Attack.
  - Position play: spread so Cinder Burst hits fewer **Party** **Characters**, or use Hamstring or Frost Nova control, then Attack.
  - Clustered play: keep **Party** **Characters** within Chebyshev 2 of the **Party** center.
- Cheaper means fewer **Kills**, or the same **Kills** and at least 8 less **Party** **Health** spent. Clearly more **Health** means at least 8 more **Party** **Health** spent.
- Keep the ticket's four planned tests. Add cases for the Movement-Attack-Defend baseline, unchanged contact, **Quest**, **Health** carry-over, enemy casts, rocks, and `prototype`.
- Re-assess these cases at Implement. Write and run automated tests only then.

### Out of Scope

- Reopening TAC-51 spawn **Cells**, rocks, or Turn 1 Combat contact except to keep those tests passing.
- Changing the **Quest**, door pool, **Campsite**, **Reward**, **Mana** carry-over, or **Health** carry-over rules.
- Changing **Party** kits, **Ability Orb** numbers, Attack, Defend, Fireball, Cinder Burst as a **Party** **Ability**, or **Support Orbs**.
- Changing `prototype` spawn **Cells** or `prototype` enemy templates.
- A new AI system, targeting system, or encounter generator.
- Elite, Boss, Puzzle, Shop, Event, or later **Quest** variety.
- TAC-53, TAC-59, and any other ticket.

### Further Notes

Current build facts this ticket changes:

- Ridge Watch, Stone Ford, and Caster Hollow already use the TAC-51 contact **Cells**.
- Shared enemy templates are still `bruiser` **Health** 30, `skirmisher` **Health** 14, and `caster` **Health** 16 with Hex Bolt and Cinder Burst.
- `CombatTestWorld` outfits the catalog **Party** through `StartingPartyFixture`: Rowan Shield Wall and Challenge, Sera Healing Light and Ward, Nyx Shadowstep and Hamstring, Alden Fireball and Frost Nova.
- Attack is 2 **Action Points**, damage 4–6 plus Power. Defend is 2 **Action Points** and applies Defending, which mitigates 4. Shield Wall applies +6 **Armor**. Healing Light restores 6–9 plus Power.
- Caster AI already prefers Cinder Burst when two or more **Party** **Characters** are in the Area.
- `prototype` still uses `bruiser` and `skirmisher` on the far 20x20 layout.
- Existing contact tests already require Turn 1 Combat contact, unchanged rocks, unchanged **Quest** length, and the baked catalog spawn **Cells**.

Players see **Skirmish**, **Character**, **Party**, **Ability**, Defend, **Health**, **Kill**, **Defeat**, **Quest**, and **Adventure**. Kit **Ability**, Attack spam, and Combat contact stay ticket language for costs and opening distance those terms already describe.

## Tech decisions

### PR target branch

**`main`**

No integration branch. TAC-52 is unblocked. Pull requests into `main` run CI.

### Ticket core branch name

**`cursor/tac-52-retune-skirmishes-bedd`**

Created from `main` at `83dfba549c7b1d9417b683c6a148fb27a1ef7fe3`, then rebased onto live `main` `69384c260657b705b0e232f6e4a7c09837500d6c`.

### Test seams

Plan approval covers these seams. Implement does not ask again.

1. **Adventure and Combat session** for scripted **Skirmish** plays, **Health** spent, **Kills**, Turn 1 Combat contact, **Quest**, and **Health** carry-over.
2. **Catalog and authored encounter content** for **Skirmish** enemy templates, spawn **Cells**, rocks, and unchanged `prototype` templates.

Use both. The session seam proves kit **Abilities**, Defend, or positioning are cheaper than Attack spam. The content seam proves the authored **Skirmish** enemies and unchanged contact layout.

### Other tech decisions

- Retune **Skirmish**-only enemy **Health** and Power. Keep spawn **Cells**, rocks, casts, and **Party** kits.
- Keep the C# catalog and the Runtime Content encounter and character assets in sync.
- Keep `prototype` on `bruiser`, `skirmisher`, and `caster`.
- Judge cheaper and clearly more **Health** with the deterministic scripted plays above.
- Keep existing TAC-51 contact, square-arena, catalog, and carry-over tests passing.
- No ADR. Changing authored **Skirmish** enemy **Health** and Power is reversible content.
- No ticket split. The three **Skirmishes** share one retune and one comparison.

## BDD Given-When-Then test cases

Keep the ticket cases. Added cases cover the Movement-Attack-Defend baseline, contact, **Quest**, **Health** carry-over, casts, rocks, and `prototype`.

1. Given Ridge Watch, when a kit **Ability**, Defend, or position play is used, then that play spends less **Party** **Health** or fewer **Kills** than Attack spam.
2. Given Stone Ford, when a kit **Ability**, Defend, or position play is used, then that play spends less **Party** **Health** or fewer **Kills** than Attack spam.
3. Given Caster Hollow, when the **Party** clusters into Cinder Burst, then spreading or control spends less **Party** **Health** than staying clustered.
4. Given any of those three **Skirmishes**, when the first **Party** **Initiative Group** acts, then Turn 1 Combat contact is still present.
5. Given Ridge Watch, when the **Party** uses only Movement, Attack, and Defend, then that **Party** takes a **Kill** or **Defeat**, or spends clearly more **Health** than a **Party** that uses kit **Abilities**.
6. Given Stone Ford, when the **Party** uses only Movement, Attack, and Defend, then that **Party** takes a **Kill** or **Defeat**, or spends clearly more **Health** than a **Party** that uses kit **Abilities**.
7. Given Caster Hollow, when the **Party** uses only Movement, Attack, and Defend, then that **Party** takes a **Kill** or **Defeat**, or spends clearly more **Health** than a **Party** that uses kit **Abilities**.
8. Given Caster Hollow, when a kit **Ability**, Defend, or position play is used, then that play spends less **Party** **Health** or fewer **Kills** than Attack spam.
9. Given Ridge Watch has started, when the enemy cast is read, then it is still one Ogre Bruiser and two Goblin Skirmishers.
10. Given Stone Ford has started, when the enemy cast is read, then it is still three Goblin Skirmishers and one Goblin Hexer.
11. Given Caster Hollow has started, when the enemy cast is read, then it is still one Ogre Bruiser, one Goblin Hexer, and one Goblin Skirmisher.
12. Given Ridge Watch, Stone Ford, or Caster Hollow has started, when the **Grid** is read, then it is still 16x16, the **Party** is still left of the enemies, spawn **Cells** are still the TAC-51 contact layout, and rocks are still the authored **Cells**.
13. Given an **Adventure** that uses those three **Skirmishes**, when the **Quest** is read, then the **Quest** is still complete three **Skirmishes**.
14. Given a **Skirmish** **Victory** that does not complete the **Quest**, when the next **Skirmish** starts, then current **Health** still carries.
15. Given the baked playable catalog, when Ridge Watch, Stone Ford, and Caster Hollow are read, then they use the **Skirmish** enemy templates and the TAC-51 contact **Cells**.
16. Given the baked playable catalog, when `prototype` is read, then it still uses `bruiser` and `skirmisher` on the current far **Cells**.

## Design links

- [Docs/design/encounters/skirmish.md](Docs/design/encounters/skirmish.md)
- [Docs/design/encounters/README.md](Docs/design/encounters/README.md)
- [Docs/design/combat/README.md](Docs/design/combat/README.md)
- [Docs/design/combat/carry-over.md](Docs/design/combat/carry-over.md) — **Health** carry-over stays.
- [Docs/design/combat/ability-library.md](Docs/design/combat/ability-library.md)
- [Docs/design/combat/mana.md](Docs/design/combat/mana.md)
- [Docs/design/adventure/README.md](Docs/design/adventure/README.md)
- [Docs/design/adventure/doors.md](Docs/design/adventure/doors.md)
- [Docs/design/adventure/quest.md](Docs/design/adventure/quest.md) — **Quest** stays complete three **Skirmishes**.
- [Docs/design/grid/README.md](Docs/design/grid/README.md)
- [Docs/design/grid/square-combat.md](Docs/design/grid/square-combat.md)
- [Docs/design/party/presets.md](Docs/design/party/presets.md)
- [Docs/design/items/ability-orbs.md](Docs/design/items/ability-orbs.md)
- [Docs/design/items/prepare.md](Docs/design/items/prepare.md)
- [Docs/design/README.md](Docs/design/README.md)
- [GLOSSARY.md](GLOSSARY.md) — Character, Party, Preset, Loadout, Ability, Ability Orb, Combat, Health, Armor, Action Points, Grid, Cell, Turn, Initiative Group, Encounter, Combat Encounter, Skirmish, Kill, Defeat, Victory, Adventure, Quest, Prepare
- [Docs/adr/0001-classless-presets.md](Docs/adr/0001-classless-presets.md)
- [Docs/adr/0002-initiative-groups.md](Docs/adr/0002-initiative-groups.md)
- [Docs/adr/0005-armor-as-resource.md](Docs/adr/0005-armor-as-resource.md)
- [Docs/adr/0006-module-ownership.md](Docs/adr/0006-module-ownership.md)
- [Docs/adr/0007-runtime-content-authoring.md](Docs/adr/0007-runtime-content-authoring.md)
- [Docs/adr/0008-square-grid-combat.md](Docs/adr/0008-square-grid-combat.md)
- [Docs/adr/0009-two-unit-cell-module.md](Docs/adr/0009-two-unit-cell-module.md)
- [Docs/adr/0010-mana-carries-like-health.md](Docs/adr/0010-mana-carries-like-health.md)

## Glossary and ADR proposals

Propose text only. Do not edit `GLOSSARY.md` or `Docs/adr/` in Plan. The serialized writer puts accepted updates on this ticket's core branch.

### Glossary

No glossary change. Kit **Ability**, Attack spam, and Combat contact stay ticket language:

- Kit **Ability**: an **Ability** from the **Character**'s kit, **Ability Orb**, or **Preset** identity, distinct from innate Attack.
- Attack spam: a **Party** that uses Movement and Attack without kit **Abilities**.
- Combat contact: when the first **Party** **Initiative Group** acts, at least one of those **Characters** can Attack or use an **Ability** without spending the whole **Turn** on Movement.

Those sentences use existing glossary terms. Players do not need new glossary entries.

### ADR

No new ADR. ADR 0001 already records **Presets** and **Loadout** identity. ADR 0008 and ADR 0009 already settle square **Cells**. Changing authored **Skirmish** enemy **Health** and Power is reversible content, not a hard-to-reverse architecture choice.

## Ticket split and out-of-scope tickets

No split. TAC-52 stays with the scope above.

Do not start TAC-53, TAC-59, or any other ticket from this Plan.

Also out of scope, with no new tickets:

- `prototype` spawn **Cells** and `prototype` enemy templates
- **Party** kit or **Ability** number changes
- Rock, **Grid**, camera, **Quest**, door-pool, or carry-over rule changes

## Impediment

None. Acceptance criteria, planned tests, design links, and domain terms are clear enough to Plan without grilling.

The ticket is in Implement, but this Plan was not posted before that move. Implement waits until the coordinator confirms that the chat approval covers this posted Plan.

## Implement notes

- Work test-first from the BDD cases above after Plan approval is confirmed against this posted Plan.
- This branch is already rebased onto live `main` `69384c26`. Recheck `main` before Implement.
- Add **Skirmish**-only enemy templates. Point Ridge Watch, Stone Ford, and Caster Hollow at those templates. Keep `prototype` on `bruiser`, `skirmisher`, and `caster`.
- Update both the C# catalog and the Runtime Content encounter and character assets. Keep the baked playable catalog reading those assets.
- Start from **Health** 48 / 24 / 22 and Power 7 / 7 / 6. Nudge only those **Skirmish** enemy numbers if a BDD comparison fails.
- Keep spawn **Cells**, rocks, **Party** kits, **Quest**, and **Health** carry-over.
- Keep existing TAC-51 contact tests passing.
- Do not write `GLOSSARY.md` or `Docs/adr/` unless Plan approval accepts a glossary or ADR proposal. This Plan proposes neither change.
- Do not open Implement work from the earlier chat approval until the coordinator confirms that approval covers this posted Plan.
