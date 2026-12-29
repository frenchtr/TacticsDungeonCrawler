# Carry-over between Skirmishes

On the same **Adventure**, **Combat** state carries from one [Skirmish](../encounters/skirmish.md) to the next.

- Current **Health** carries.
- Current **Mana** carries.
- A **Killed** **Character** leaves the **Party** as soon as they are **Killed**.
- **Armor** still refills at the start of the next **Combat**.
- The start of the next **Combat** does not refill **Mana**.
- [Loadout](../items/loadout.md), [Inventory](../items/inventory.md), and [Action Bar](action-bar.md) persist.

During a **Combat Encounter**, **Loadout Containers** lock. After a **Skirmish Victory** that does not complete the [Quest](../adventure/quest.md), the player may change **Loadout** and use **Consumables** from the **Inventory**. That beat is optional. The [Stash](../items/stash.md) stays unreachable.

Carry-over records the **Health** and **Mana** the fight ended on. **Reward** and outfit show that same **Health**.

A [Campsite](../adventure/campsite.md) **Rest** restores half of missing **Health**, rounded half up, and restores full **Mana**, for remaining **Party** members, and it allows setup changes.

After the **Adventure** ends, [Town](../town/README.md) restores remaining **Party** members to full **Health** and full **Mana**. Carry-over lasts for one **Adventure** only.
