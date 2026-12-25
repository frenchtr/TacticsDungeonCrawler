# Design

Tactics Dungeon Crawler is party tactics. Recruited **Characters** form a **Party**, take **Items** and **Abilities**, leave **Town** on an **Adventure**, and resolve **Stops**. An **Adventure** ends in **Defeat**, or when its **Quest** is completed. The **Party** then sees a **Summary** and returns to **Town**.

The loop is Title → **Town** → **Prepare** → **Embark** → **Adventure** → **Summary** → **Town**.

A new game draws four random **Characters** from the **Recruit** pool. Survivors stay in the **Party**. **Town** [Recruit](town/recruit.md) fills empty slots, up to four. A **Killed** **Character** stays gone.

Domain language lives in [GLOSSARY.md](../../GLOSSARY.md). Hard-to-reverse engineering choices live in [Docs/adr/](../adr/README.md).

## Areas

- [Party](party/README.md): the four **Characters**, **Roles**, **Presets**, and **Attributes**
- [Prepare and Party](prepare-party.md): **Prepare** in **Town**, and the **Party** overlay on an **Adventure**
- [Items](items/README.md): **Stash**, **Inventory**, **Loadout**, **Orbs**, **Containers**, **Action Slots**, **Prepare**, and **Rewards**
- [Combat](combat/README.md): **Turns**, **Resources**, **Abilities**, **Tags**, **Ability Library**, **Action Bar**, and carry-over between **Skirmishes**
- [Encounters](encounters/README.md): **Skirmish**, **Victory**, **Defeat**, and **Rewards**
- [Adventure](adventure/README.md): **Outset**, doors, **Quest**, and **Campsite**
- [Town](town/README.md): return, **Stash**, **Health** restore, **Recruit**, and **Killed** **Characters** leaving the **Party**
- [Grid](grid/README.md): the square **Combat** **Grid**, **Cell** module, and placeholder arenas

## Current build

The player build is still a combat slice with a stub **Adventure**. **Town** offers generated **Recruits**. **Prepare** outfits the current **Party**. **Embark** starts one **Skirmish**. Placeholder **Skirmish** content is not lasting content.

## Named, not yet broken down

These glossary ideas exist, but they do not have design docs yet: **Reserve**, roster choice, **Skills**, **Rations**, **Shop**, **Event**, **Puzzle**, **Elite**, **Boss**, ability **Charges**, persistence, and later **Quest** variety.

Square **Grid** conversion is settled in [Grid](grid/README.md). The earlier baked-space **Grid** work is an experimental prototype and is not settled design.
