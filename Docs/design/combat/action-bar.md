# Action Bar

The **Action Bar** is a row of 12 **Action Slots** per **Character**. Those buttons are shortcuts to **Abilities** and **Items**. An **Action Bar** button does not hold the **Item**; the **Item** stays in its **Container**. See [Containers and Action Slots](../items/containers.md) and [Ability Library](ability-library.md).

Default fill is Attack, Defend, then equipped Ability **Abilities**, then **Consumable** shortcuts. After that, the player can rearrange freely: swap shortcuts, drag shortcuts on, clear shortcuts, and place the same shortcut more than once. A cleared **Action Slot** stays empty. A new **Ability** goes to the first empty **Action Bar Action Slot**.

Attack and Defend are ordinary shortcuts. They stay visible in the **Ability Library**. If cleared from the bar, they stay gone until dragged back on.

Dragging an **Ability Orb** equips the **Orb**. It does not put the **Orb** on the **Action Bar**. Dragging a **Consumable** onto the bar adds a shortcut and leaves the **Item** in the [Inventory](../items/inventory.md). If that **Consumable** leaves the **Inventory**, the shortcut clears.

Each **Character** keeps their own **Action Bar** arrangement in memory for the current play session. No new persistence system is part of this work.

The **Action Bar** stays unlocked, including during a **Combat Encounter**. Using an **Ability** or **Consumable** from the bar during **Combat** still works. Left-click uses the **Ability** during **Combat**. Outside **Combat**, left-click inspects.

Packed **Consumables** appear on each remaining **Character**'s **Combat** **Action Bar** by default, after Attack, Defend, and equipped **Abilities**.

**Action Point** pips and **Action Point** text stay in **Combat**. **Prepare**, **Party**, and outfit keep **Action Bar** shortcuts and hide that **Action Point** chrome.

An **Action Bar** **Ability** button shows the **Action Point** cost. When that **Ability** has a **Mana** cost above 0, the button also shows the **Mana** cost. See [Mana](mana.md).
