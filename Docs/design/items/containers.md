# Containers and Action Slots

A **Container** is a named group of **Action Slots**. The [Stash](stash.md), the [Inventory](inventory.md), each part of a [Loadout](loadout.md), and each **Ability Orb**'s Support **Container** hold **Items**. An **Item** lives in exactly one **Container**.

The **Stash** and **Inventory** can be searched, filtered, and sorted. See [Browse Stash and Inventory](browse.md).

An **Action Slot** holds one **Action Button**. In the **Stash**, **Inventory**, and **Loadout**, that button is bound to the **Item**, or stack of identical **Items**, that lives in that **Action Slot**. "Item slot" means an **Action Slot** that holds an **Item**.

An **Action Button** exposes a Default Action, a context menu, and optional drag. The same rules apply to **Item Action Slots**, [Ability Library](../combat/ability-library.md) buttons, and [Action Bar](../combat/action-bar.md) shortcuts. Hovering an **Item Action Slot** shows that **Item**'s name.

## Input

- Left-click performs the Default Action.
- Right-click opens a context menu of legal actions for that button in the current context.
- Drag moves the bound **Item**, or places an **Action Bar** shortcut.

As soon as a pickable **Action Slot** is picked up, legal destination **Action Slots** light up and illegal ones dim.

## Drop

An **Item** goes to the exact **Action Slot** it is dropped on, if that **Action Slot** can accept it.

If the destination already holds an **Item**, the two **Items** swap only when each **Item** can legally occupy the **Action Slot** it would land in. Otherwise the drop cancels and both **Items** return home.

A cancelled or illegal drop restores the original **Action Slot**.

**Ability** shortcuts cannot drop into **Item Action Slots**.

## Default Action

Default Action prefers the first legal **Action Slot** in display order:

- A non-stacking **Item** uses the first empty legal **Action Slot**.
- A stackable **Item** merges into the first matching stack with room, otherwise the first empty legal **Action Slot**.
- Empty and merge beat swap.

If no empty or merge **Action Slot** exists, Default Action swaps with the first occupied legal **Action Slot**. The displaced **Item** goes to the first legal [Inventory](inventory.md) **Action Slot**. During [Prepare](prepare.md), a displaced **Loadout Item** still goes to the **Inventory**, not the **Stash**.

If the displaced **Item** cannot enter the **Inventory**, Default Action fails and nothing moves.

Unequipped **Equipment** and **Orbs** equip or link to the selected **Character**. Equipped **Equipment** and **Orbs** unequip or unlink to the **Inventory**. A **Support Orb** with no selected **Ability Orb** links to the first compatible equipped **Ability Orb**. See [Support Orbs](support-orbs.md).

## Stacks

**Consumables** and **Rations** stack. **Equipment** and **Orbs** take one **Action Slot** each.

## Lock

**Action Slots** and **Containers** can lock or unlock on their own. A locked **Action Slot** cannot be picked up, dropped on, swapped, or auto-placed, and it dims while dragging.

For now, [Loadout](loadout.md) **Containers** lock during every **Combat Encounter**: **Skirmish**, **Elite**, and **Boss**. The [Action Bar](../combat/action-bar.md) stays unlocked.

## Later

Lock UI can wait. Later screens may lock the **Stash**, **Inventory**, **Action Bar**, or other **Containers**.
