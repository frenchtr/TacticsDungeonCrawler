# Design

Tactics Dungeon Crawler is party tactics. Recruited **Characters** form a **Party**, take **Items** and **Abilities**, leave **Town** on an **Adventure**, and resolve **Stops**. An **Adventure** ends in **Defeat**, or when its **Quest** is completed. The **Party** then sees a **Summary** and returns to **Town**.

The loop is Title → **Town** → **Prepare** → **Embark** → **Adventure** → **Summary** → **Town**.

A new game draws four random **Characters** from the **Recruit** pool. Survivors stay in the **Party**. **Town** [Recruit](town/recruit.md) fills empty slots, up to four. A **Killed** **Character** stays gone.

Domain language lives in [GLOSSARY.md](../../GLOSSARY.md). Hard-to-reverse engineering choices live in [Docs/adr/](../adr/README.md).

## Play guidelines

Each beat owns the screen. Close returns to the beat that opened the overlay. Continue advances the **Adventure** from the beat that owns that decision.

Show the roster and current **Health** wherever the next decision depends on them: [Town](town/README.md), [Prepare](prepare-party.md), [Campsite](adventure/campsite.md), [Reward](items/rewards.md), [doors](adventure/doors.md), and [Summary](adventure/quest.md).

Setup uses the same Action Button language as **Combat**. Empty search is empty. **Action Bar** shortcuts stay on setup screens. **Action Point** chrome stays in **Combat**. See [Prepare and Party](prepare-party.md), [Browse](items/browse.md), and [Action Bar](combat/action-bar.md).

A tactics result is readable on the board first. Hit, miss, reject, **Consumable** use, and **Killed** show on the **Grid** and HUD. The combat log is backup. See [Combat](combat/README.md).

A three-**Skirmish** [Quest](adventure/quest.md) with [carry-over](combat/carry-over.md) needs a readable recovery door when [Rest](adventure/campsite.md) has work to do. A **Killed** **Character** stays gone. See [Doors](adventure/doors.md).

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

The player build runs a three-**Skirmish** **Adventure**: **Town**, **Prepare**, **Outset**, doors, **Campsite**, **Reward**, and **Summary**. Placeholder **Skirmish** arenas and kits are not lasting content.

## Named, not yet broken down

These glossary ideas exist, but they do not have design docs yet: **Reserve**, roster choice, **Skills**, **Rations**, **Shop**, **Event**, **Puzzle**, **Elite**, **Boss**, ability **Charges**, persistence, and later **Quest** variety.

Square **Grid** conversion is settled in [Grid](grid/README.md). The earlier baked-space **Grid** work is an experimental prototype and is not settled design.
