# Plan: TAC-51 Open each Skirmish in Combat contact

Ticket: [TAC-51](https://frenchtr.atlassian.net/browse/TAC-51)
Cloud Agent: https://cursor.com/agents/bc-c4a96b35-f277-5d44-843a-63c2c12a8a33
Status at Plan time: Plan
Blocks: TAC-52

This Plan is the Implement contract. Automated tests are written in Implement, not here.

## Spec

### Problem Statement

Ridge Watch, Stone Ford, and Caster Hollow currently start the **Party** on the left around x=2–3 and enemies on the right around x=12–14 on a 16x16 square **Grid**. The nearest **Party** **Character** and enemy are about 9–10 **Cells** apart by Chebyshev distance. A melee **Character** with Movement 4 or 5 cannot reach Attack range on the first **Turn**, even after spending Movement. The first **Party** **Initiative Group** therefore spends the opening **Turn** walking, and the **Grid** cannot show a legal Attack or Ability against an enemy.

The **Quest** is still three **Skirmishes**. Enemy casts, rocks, and the square **Grid** already exist. TAC-52 later retunes those **Skirmishes** so kit **Abilities** matter. TAC-51 only opens each of those three **Skirmishes** in Combat contact.

### Solution

Keep the **Party** starting **Cells**, the 16x16 square **Grid**, the rocks, the enemy casts, and the **Quest**. Move each of those three **Skirmishes**' enemy starting **Cells** left so the **Party** and enemies start close enough for Combat contact.

Combat contact here means: when the first **Party** **Initiative Group** acts, at least one of those **Characters** can Attack or use an **Ability** without spending the whole **Turn** on Movement. That **Character** may Move first, as long as Movement leaves enough **Action Points** for the Attack or **Ability**. The first **Party** **Turn** can then show that Attack or **Ability** on the **Grid**.

The **Party** stays left of the enemies. `prototype` stays unchanged.

### User Stories

1. As a player entering Ridge Watch, I want the **Party** and enemies to start in Combat contact, so that the first **Party** **Initiative Group** can Attack or use an **Ability** without spending the whole **Turn** on Movement.
2. As a player entering Stone Ford, I want the **Party** and enemies to start in Combat contact, so that the first **Party** **Initiative Group** can Attack or use an **Ability** without spending the whole **Turn** on Movement.
3. As a player entering Caster Hollow, I want the **Party** and enemies to start in Combat contact, so that the first **Party** **Initiative Group** can Attack or use an **Ability** without spending the whole **Turn** on Movement.
4. As a player taking the first **Party** **Turn** in Ridge Watch, I want the **Grid** to show an Attack or **Ability**, so that I can see the legal action before I confirm it.
5. As a player taking the first **Party** **Turn** in Stone Ford, I want the **Grid** to show an Attack or **Ability**, so that I can see the legal action before I confirm it.
6. As a player taking the first **Party** **Turn** in Caster Hollow, I want the **Grid** to show an Attack or **Ability**, so that I can see the legal action before I confirm it.
7. As a player reading the opening board, I want the **Party** still on the left and enemies still on the right, so that the placeholder arena stays readable.
8. As a player fighting Ridge Watch, I want the same enemy cast, so that Combat contact does not change who I face.
9. As a player fighting Stone Ford, I want the same enemy cast, so that Combat contact does not change who I face.
10. As a player fighting Caster Hollow, I want the same enemy cast, so that Combat contact does not change who I face.
11. As a player moving on those **Skirmishes**, I want the same square **Grid** and the same rocks, so that Movement, range, and line of sight stay the rules I already know.
12. As a player on an **Adventure**, I want the **Quest** to stay complete three **Skirmishes**, so that opening contact does not change the **Adventure** goal.
13. As a developer authoring those **Skirmishes**, I want the new enemy **Cells** on the authored encounter content, so that play and tests start from the same layout.
14. As a developer playtesting TAC-52 later, I want Turn 1 Combat contact already in place, so that the later retune can keep that opening.

### Implementation Decisions

- Combat contact is an authored starting-layout change. It is not a new targeting rule, Movement rule, or retune system.
- Keep **Party** starting **Cells** on all three **Skirmishes**:
  - slot 0: (2, 6)
  - slot 1: (2, 8)
  - slot 2: (3, 5)
  - slot 3: (3, 9)
- Combat spawn still places `Party.PartyMembers[i]` on encounter **Party** spawn `i`. Those **Cells** stay the left-side starts for the catalog **Party** and for a generated **Party**.
- Keep each **Skirmish** at 16x16. Keep the current rocks. Keep enemy template ids and counts. Keep **Party** rightmost x less than enemy leftmost x.
- Current rules that set the contact distance:
  - Square **Grid**, 8-way Movement, diagonal step costs 1 Movement, Chebyshev range.
  - Movement costs 1 **Action Point** per **Cell**.
  - Attack costs 2 **Action Points**. Innate Attack range is 1, except Mage Attack range 2 and weapon Attack range from **Loadout**.
  - First-**Turn** **Action Points** are `startAp + Speed`, clamped to `maxAp + Speed`. Catalog starting **Party** therefore starts with enough **Action Points** to Move up to Movement and still Attack.
  - Movement this **Turn** is also capped by the **Character**'s Movement stat. Guardian, Cleric, Bloodreaver, Mage, Bard, Hexer, and Warden have Movement 4. Monk, Rogue, and Ranger have Movement 5.
  - A Movement 4, Attack range 1 **Character** can Attack after at most 4 Movement when the path to an Attack **Cell** is at most 4 steps, which is the conservative generated-**Party** case.
- Author these enemy starting **Cells**. Each **Party** starting **Cell** is then Chebyshev 5 or less from at least one enemy, and a 4-step path can reach an Attack-range **Cell** around the current rocks:
  - Ridge Watch, rocks stay (6, 7), (7, 8), (9, 6):
    - Ogre Bruiser: (8, 8), was (12, 8). (7, 8) stays a rock.
    - Goblin Skirmisher: (7, 4), was (13, 4).
    - Goblin Skirmisher: (7, 11), was (13, 11).
  - Stone Ford, rocks stay (5, 4), (8, 8), (10, 5), (7, 11):
    - Goblin Skirmisher: (7, 4), was (12, 4).
    - Goblin Skirmisher: (7, 8), was (12, 8). (8, 8) stays a rock.
    - Goblin Skirmisher: (8, 12), was (13, 12).
    - Goblin Hexer: (9, 7), was (14, 7).
  - Caster Hollow, rocks stay (6, 5), (6, 10), (9, 7):
    - Ogre Bruiser: (7, 7), was (12, 7). (9, 7) stays a rock.
    - Goblin Hexer: (8, 5), was (14, 5).
    - Goblin Skirmisher: (7, 10), was (13, 10). (6, 10) stays a rock.
- Those **Cells** stay in bounds, off rocks, and unoccupied. Front enemies sit at x=7 so a back-row **Party** **Character** at x=2 with Movement 4 and Attack range 1 can still Attack after 4 Movement.
- Catalog starting **Party** first **Initiative Group** is typically Nyx, because Rogue **Initiative** is 6 + Speed 6 + 1–4. Nyx starts at (3, 5) with Movement 5 and Attack range 1, so the authored layout also covers that first group.
- Update both authored encounter sources so Edit Mode tests and the playable catalog stay aligned: the C# catalog encounter table, and the three encounter assets under Runtime Content. Play loads the baked catalog asset, which references those encounter assets.
- Do not change enemy **Ability** lists, enemy AI, Attack costs, Movement costs, **Action Point** rules, **Party** **Loadout**, rocks, **Grid** size, door pool, or **Quest**.
- Closer spawn may let a Goblin Hexer reach Hex Bolt or Cinder Burst sooner. That is a contact consequence. Enemy casts stay the same templates and counts. TAC-52 owns later kit-**Ability** retune.
- `prototype` keeps its current 20x20 layout and far enemy **Cells**.
- Domain spawn data stays on the encounter templates. Presentation continues to load those authored assets. No new targeting, range, or AI system.

### Testing Decisions

- Test observable Combat start and first **Party** **Initiative Group** behavior through public session and board contracts. Do not couple tests to private path helpers.
- Plan approval covers these seams. Implement does not ask again.
  1. **Adventure and Combat session.** Highest rules seam for spawn **Cells**, first **Party** **Initiative Group** Attack or **Ability**, remaining **Action Points** after Movement, unchanged enemy casts, square **Grid**, rocks, and **Quest**.
  2. **Combat board snapshot.** Highest **Grid** paint seam, already used by square-arena range tests, for showing Attack or **Ability** range and a legal enemy **Cell** on the first **Party** **Turn**.
- Prefer existing `CombatTestWorld`, square-arena spawn tests, Attack **Action Point** tests, **Initiative Group** turn opening, and board range-paint tests as prior art.
- Use the catalog starting **Party** and the same Combat session fixture as current encounter tests. Open **Turns**, advance to the first **Party** **Initiative Group**, and judge contact from that group's living **Characters**.
- Keep the ticket's three planned tests. Add cases for the fourth acceptance criterion and for unchanged enemy casts, square **Grid**, rocks, and **Quest**.
- Re-assess these cases at Implement. Write and run automated tests only then.

### Out of Scope

- TAC-52 Retune Skirmishes so kit Abilities matter, including Attack-spam comparisons, Cinder Burst clustering, and later Health-spend balance.
- Changing enemy **Ability** lists, enemy AI, **Character** stats, weapon range, Movement, or **Action Point** rules.
- Moving or adding rocks, changing 16x16 size, changing the 2-unit **Cell** module, or camera framing.
- Changing the **Quest**, door pool, **Campsite**, **Reward**, or carry-over.
- Changing `prototype` spawn **Cells**.
- A new targeting, contact, or encounter-generation system.
- TAC-43, TAC-50, and any other ticket.

### Further Notes

Current build facts this ticket changes:

- Ridge Watch enemies start at (12, 8), (13, 4), and (13, 11). Nearest **Party**-enemy Chebyshev distance is 9.
- Stone Ford enemies start at (12, 4), (12, 8), (13, 12), and (14, 7). Nearest distance is 9.
- Caster Hollow enemies start at (12, 7), (14, 5), and (13, 10). Nearest distance is 10.
- All three **Party** starts are (2, 6), (2, 8), (3, 5), and (3, 9).
- Outfitted catalog Mage Fireball range 5 can already come close after 4 Movement from the current far layout. The first **Party** **Initiative Group** is usually the melee Rogue, who cannot Attack from 9–10 **Cells** away. Combat contact is judged by that first group, not by a later ranged **Ability**.
- Square-arena tests already require a 16x16 **Grid**, legal free spawn **Cells**, **Party** left of enemies, and the current rocks. Those assertions stay valid after the enemy **Cells** move.
- Existing enemy-planner tests place **Characters** themselves. They do not depend on the authored far enemy **Cells**.

Players see **Skirmish**, **Character**, **Party**, **Combat**, **Grid**, **Cell**, **Turn**, **Initiative Group**, **Ability**, Attack, Movement, **Action Points**, and **Quest**. Combat contact is ticket language for the opening distance those terms already describe.

## Tech decisions

### PR target branch

**`main`**

No integration branch. TAC-51 is unblocked. TAC-52 stays in To Do until TAC-51 is Done. Pull requests into `main` run CI.

### Ticket core branch name

**`cursor/tac-51-skirmish-combat-contact-8a33`**

Created from current `main` at `f73d6c6c` (TAC-45).

### Test seams

Plan approval covers these seams. Implement does not ask again.

1. **Adventure and Combat session** for starting **Cells**, first **Party** **Initiative Group** Attack or **Ability**, Movement that still leaves **Action Points**, unchanged enemy casts, square **Grid**, rocks, and **Quest**.
2. **Combat board snapshot** for showing Attack or **Ability** on the **Grid** during the first **Party** **Turn**.

Use both. The session seam proves the opening action is legal. The board seam proves the player can see that action on the **Grid**.

### Other tech decisions

- Change authored enemy starting **Cells** only. Keep **Party** starting **Cells**.
- Keep the C# catalog and the Runtime Content encounter assets in sync. Play uses the baked catalog asset that references those encounter assets.
- Judge contact with current Movement, Chebyshev range, Attack cost 2, and first-**Turn** **Action Points**. Do not add a contact flag or a new spawn service.
- Keep existing square-arena left/right and rock tests passing.
- No ADR. Moving authored spawn **Cells** is reversible content. ADR 0008 and ADR 0009 already settle square **Cells** and the 2-unit module.
- No ticket split. TAC-52 already exists for later retune.

## BDD Given-When-Then test cases

Keep the ticket cases. Added cases cover the fourth acceptance criterion and unchanged enemy casts, square **Grid**, rocks, and **Quest**.

1. Given Ridge Watch has started, when the first **Party** **Initiative Group** acts, then at least one **Character** can Attack or use an **Ability** from a legal starting **Cell** after at most the Movement that still leaves **Action Points** for that action.
2. Given Stone Ford has started, when the first **Party** **Initiative Group** acts, then at least one **Character** can Attack or use an **Ability** without spending the whole **Turn** on Movement.
3. Given Caster Hollow has started, when the first **Party** **Initiative Group** acts, then at least one **Character** can Attack or use an **Ability** without spending the whole **Turn** on Movement.
4. Given Ridge Watch has started, when the first **Party** **Turn** selects Attack or an **Ability** after at most that allowed Movement, then the **Grid** shows that action's range and a legal enemy **Cell**.
5. Given Stone Ford has started, when the first **Party** **Turn** selects Attack or an **Ability** after at most that allowed Movement, then the **Grid** shows that action's range and a legal enemy **Cell**.
6. Given Caster Hollow has started, when the first **Party** **Turn** selects Attack or an **Ability** after at most that allowed Movement, then the **Grid** shows that action's range and a legal enemy **Cell**.
7. Given Ridge Watch has started, when the enemy cast is read, then it is still one Ogre Bruiser and two Goblin Skirmishers.
8. Given Stone Ford has started, when the enemy cast is read, then it is still three Goblin Skirmishers and one Goblin Hexer.
9. Given Caster Hollow has started, when the enemy cast is read, then it is still one Ogre Bruiser, one Goblin Hexer, and one Goblin Skirmisher.
10. Given Ridge Watch, Stone Ford, or Caster Hollow has started, when the **Grid** is read, then it is still 16x16, the **Party** is still left of the enemies, and every **Character** occupies a free in-bounds **Cell**.
11. Given Ridge Watch has started, when rocks are read, then the rocks are still (6, 7), (7, 8), and (9, 6).
12. Given Stone Ford has started, when rocks are read, then the rocks are still (5, 4), (8, 8), (10, 5), and (7, 11).
13. Given Caster Hollow has started, when rocks are read, then the rocks are still (6, 5), (6, 10), and (9, 7).
14. Given an **Adventure** that uses those three **Skirmishes**, when the **Quest** is read, then the **Quest** is still complete three **Skirmishes**.
15. Given the baked playable catalog, when Ridge Watch, Stone Ford, and Caster Hollow are read, then their enemy starting **Cells** match the authored Combat-contact layout.

## Design links

- [Docs/design/encounters/skirmish.md](Docs/design/encounters/skirmish.md)
- [Docs/design/encounters/README.md](Docs/design/encounters/README.md)
- [Docs/design/combat/README.md](Docs/design/combat/README.md)
- [Docs/design/combat/carry-over.md](Docs/design/combat/carry-over.md) — carry-over stays; TAC-51 does not change **Health** or **Mana** between **Skirmishes**.
- [Docs/design/adventure/README.md](Docs/design/adventure/README.md)
- [Docs/design/adventure/doors.md](Docs/design/adventure/doors.md) — door pool stays the three **Skirmishes** and one **Campsite**.
- [Docs/design/adventure/quest.md](Docs/design/adventure/quest.md) — **Quest** stays complete three **Skirmishes**.
- [Docs/design/grid/README.md](Docs/design/grid/README.md)
- [Docs/design/grid/square-combat.md](Docs/design/grid/square-combat.md) — **Party** left, enemies right, few rocks, current Movement and range numbers stay.
- [Docs/design/grid/cell-module.md](Docs/design/grid/cell-module.md)
- [Docs/design/README.md](Docs/design/README.md)
- [GLOSSARY.md](GLOSSARY.md) — Character, Party, Combat, Ability, Attack, Action Points, Grid, Cell, Turn, Initiative, Initiative Group, Encounter, Combat Encounter, Skirmish, Adventure, Quest
- [Docs/adr/0002-initiative-groups.md](Docs/adr/0002-initiative-groups.md)
- [Docs/adr/0006-module-ownership.md](Docs/adr/0006-module-ownership.md) — encounter templates own authored spawn **Cells**; Combat spawn reads them.
- [Docs/adr/0007-runtime-content-authoring.md](Docs/adr/0007-runtime-content-authoring.md)
- [Docs/adr/0008-square-grid-combat.md](Docs/adr/0008-square-grid-combat.md)
- [Docs/adr/0009-two-unit-cell-module.md](Docs/adr/0009-two-unit-cell-module.md)

## Glossary and ADR proposals

Propose text only. Do not edit `GLOSSARY.md` or `Docs/adr/` in Plan. The serialized writer puts accepted updates on this ticket's core branch.

### Glossary

No glossary change. Combat contact stays ticket language for this opening distance:

When the first **Party** **Initiative Group** acts, at least one of those **Characters** can Attack or use an **Ability** without spending the whole **Turn** on Movement.

That sentence uses existing glossary terms. Players do not need a new **Combat contact** entry.

### ADR

No new ADR. ADR 0008 already records square **Cells**, 8-way Movement, and Chebyshev range. ADR 0009 already records the 2-unit **Cell** module. Changing authored enemy starting **Cells** is reversible content, not a hard-to-reverse architecture choice.

## Ticket split and out-of-scope tickets

No split. TAC-51 stays in Plan with the scope above.

Already separate, still blocked until TAC-51 is Done:

- TAC-52 Retune Skirmishes so kit Abilities matter — blocked by TAC-51

Do not start TAC-52, TAC-43, TAC-50, or any other ticket from this Plan.

Also out of scope, with no new tickets:

- `prototype` spawn **Cells**
- Enemy AI or **Ability** retune
- Rock, **Grid**, camera, **Quest**, or door-pool changes

## Impediment

None. Acceptance criteria, planned tests, design links, and domain terms are clear enough to Plan without grilling.

## Implement notes

- Work test-first from the BDD cases above after Plan approval.
- Update both the C# catalog encounter table and the three Runtime Content encounter assets. Keep the baked playable catalog reading those assets.
- Keep existing square-arena, catalog, framing, Attack, and enemy-planner tests passing.
- Do not change **Party** starting **Cells**, rocks, enemy casts, Movement, range, or **Action Point** rules.
- Do not write `GLOSSARY.md` or `Docs/adr/` unless Plan approval accepts a glossary or ADR proposal. This Plan proposes neither change.
- Moving TAC-51 from Plan to Implement is Plan approval.
