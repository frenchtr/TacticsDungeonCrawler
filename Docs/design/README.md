# Design

This is the high-level design of Tactics Dungeon Crawler. Domain language lives in [GLOSSARY.md](../../GLOSSARY.md). Hard-to-reverse engineering choices live in [Docs/adr/](../adr/README.md).

Fidelity follows how settled a mechanic is:

- **High**: nailed down, concrete enough to build and test.
- **Medium**: direction is known, details are still open.
- **Low**: named in the glossary or ADRs, not designed yet.

Mechanics we are about to work on are high fidelity. Farther mechanics stay medium or low.

## The game

Tactics Dungeon Crawler is party tactics. Recruited **Characters** form a **Party**, take **Items** and **Abilities**, leave **Town** on an **Adventure**, and resolve **Stops**. An **Adventure** ends in **Defeat**, or when its **Quest** is completed. The **Party** then sees a **Summary** and returns to **Town**.

The lasting loop is Title → **Town** → **Prepare** → **Embark** → **Adventure** → **Summary** → **Town**.

## Mechanic map

| Area | Document | Fidelity |
| --- | --- | --- |
| **Party**, **Presets**, **Attributes** | [Party](party.md) | High for the four rebuilt **Characters** and **Preset** roles. **Reserve** and roster choice are medium. **Skills** are low. |
| **Items**, **Stash**, **Inventory**, **Loadout**, **Prepare** | [Items](items.md) | High for **Stash**, **Inventory**, **Loadout**, **Prepare**, **Orbs**, **Equipment**, and **Consumables**. **Rations** are low. |
| **Combat** | [Combat](combat.md) | High for the current combat rules, including carry-over between **Skirmishes**. **Mana** and **Charges** are low. |
| **Encounters** and **Rewards** | [Encounters](encounters.md) | High for **Skirmish**, **Victory**, **Defeat**, and **Rewards**. **Elite**, **Boss**, and **Puzzle** are low. |
| **Adventure**, **Stops**, **Quest** | [Adventure](adventure.md) | High for **Outset**, doors, **Campsite**, **Rest**, and the three-**Skirmish** **Quest**. Door presentation is medium. Later **Stop** draws are medium. **Shop** and **Event** are low. |
| **Town** | [Town](town.md) | High for **Stash**, return, and **Health** restore. **Reserve**, **Shop**, and persistence are medium to low. |
| **Grid** | [Grid](grid.md) | High for the current hex **Grid**. The baked-space epic is an experimental prototype, not settled design. |

## Current build

The player build is still a combat slice with a stub **Adventure**. **Town** is a shell. **Prepare** outfits a fixed **Party**. **Embark** starts one **Skirmish**. Empty **Stash**, **Campsite**, **Shop**, and **Event** slots exist in code, but they are not play yet.

Placeholder **Characters**, kits, and the stub **Skirmish** are not lasting content. Settled **Party** and **Adventure** rules replace them.

## What is ready to build

These high-fidelity mechanics are the ones the current work items should implement:

- Four rebuilt **Characters** from Warrior, Cleric, Rogue, and Mage **Presets**
- Fresh **Skirmish** and **Item** content, and removal of placeholder content
- **Stash**, **Prepare**, **Inventory**, and **Loadout**
- **Outset**, two-door **Stop** choice, and rudimentary doors
- **Health** carry-over, **Killed** persistence, and **Town** restore
- Encounter **Rewards**, post-**Victory** **Loadout**, and Adventure **Rewards**
- **Campsite** **Rest**
- Three-**Skirmish** **Quest**, tracker, **Summary**, **Defeat**, and return to **Town**

Door presentation beyond a rudimentary entrance needs a prototype before it becomes high fidelity.
