# Carry-over between Skirmishes

On the same **Adventure**, **Combat** state carries from one [Skirmish](../encounters/skirmish.md) to the next.

- Current **Health** carries.
- A **Killed** **Character** stays **Killed**.
- **Armor** still refills at the start of the next **Combat**.
- [Loadout](../items/loadout.md) and [Inventory](../items/inventory.md) persist.

After a **Skirmish** **Victory** that does not complete the [Quest](../adventure/quest.md), the player may change **Loadout** and use **Consumables** from the **Inventory**. That beat is optional. The [Stash](../items/stash.md) stays unreachable.

A [Campsite](../adventure/campsite.md) can restore **Health** for **Characters** who are not **Killed**.

After the **Adventure** ends, a **Killed** **Character** leaves the **Party**. [Town](../town/README.md) restores remaining **Party** members to full **Health**. Carry-over lasts for one **Adventure** only.
