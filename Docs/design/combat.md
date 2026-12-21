# Combat

## High fidelity

**Combat** is turn-based party tactics on a hex **Grid**. **Characters** spend **Action Points** to move, use an **Ability**, or use a **Consumable**.

**Turns** are ordered by **Initiative**. Adjacent **Characters** on the same **Side** form an **Initiative Group** and may act in a shared stretch. See [ADR 0002](../adr/0002-initiative-groups.md).

Attack and Defend are innate **Abilities**. Other **Abilities** can come from **Ability Orbs**. **Support Orbs** modify linked **Abilities**. **Passive Orbs** grant **Conditions**.

**Health**, **Armor**, and **Action Points** are **Resources**. **Armor** is a pool that returns to full at the start of each **Combat**. See [ADR 0005](../adr/0005-armor-as-resource.md). A **Character** is **Killed** at 0 **Health**.

**Conditions**, **Cooldowns**, and enemy **Combat** AI are part of the current combat rules.

Between **Skirmishes** on the same **Adventure**:

- Current **Health** carries.
- A **Killed** **Character** stays **Killed**.
- **Armor** still refills at the start of the next **Combat**.
- **Loadout** and **Inventory** persist.

After a **Skirmish** **Victory** that does not complete the **Quest**, the player may change **Loadout** and use **Consumables** from the **Inventory**. That beat is optional.

A **Combat Encounter** ends in **Victory** or **Defeat**. **Defeat** means every **Party** member is **Killed**.

## Low fidelity

**Mana** is a **Resource** and is not **Action Points**. Its rules are not designed.

Ability **Charges** are named in the glossary and are not designed. The Charge **Ability** is a different thing.

Telegraphs, Jump, and other combat presentation or movement extras are not settled here.
