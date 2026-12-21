# Design

Tactics Dungeon Crawler is party tactics. Recruited **Characters** form a **Party**, take **Items** and **Abilities**, leave **Town** on an **Adventure**, and resolve **Stops**. An **Adventure** ends in **Defeat**, or when its **Quest** is completed. The **Party** then sees a **Summary** and returns to **Town**.

The loop is Title → **Town** → **Prepare** → **Embark** → **Adventure** → **Summary** → **Town**.

Domain language lives in [GLOSSARY.md](../../GLOSSARY.md). Hard-to-reverse engineering choices live in [Docs/adr/](../adr/README.md).

## Areas

- [Party](party/README.md): the four **Characters**, **Presets**, and **Attributes**
- [Items](items/README.md): **Stash**, **Inventory**, **Loadout**, **Prepare**, and **Rewards**
- [Combat](combat/README.md): **Turns**, **Resources**, **Abilities**, and carry-over between **Skirmishes**
- [Encounters](encounters/README.md): **Skirmish**, **Victory**, **Defeat**, and **Rewards**
- [Adventure](adventure/README.md): **Outset**, doors, **Quest**, and **Campsite**
- [Town](town/README.md): return, **Stash**, and **Health** restore
- [Grid](grid.md): the current hex **Grid**

## Current build

The player build is still a combat slice with a stub **Adventure**. **Town** is a shell. **Prepare** outfits a fixed **Party**. **Embark** starts one **Skirmish**. Placeholder **Characters**, kits, and that stub **Skirmish** are not lasting content.

## Named, not yet broken down

These glossary ideas exist, but they do not have design docs yet: **Reserve**, roster choice, **Skills**, **Rations**, **Shop**, **Event**, **Puzzle**, **Elite**, **Boss**, **Mana**, ability **Charges**, persistence, and later **Quest** variety.

The baked-space **Grid** work is an experimental prototype. It is not settled design.
