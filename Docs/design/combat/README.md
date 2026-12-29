# Combat

**Combat** is turn-based party tactics on a square [Grid](../grid/README.md). **Characters** spend **Action Points** to move, use an **Ability**, or use a **Consumable**. See [Square Combat](../grid/square-combat.md).

**Turns** are ordered by **Initiative**. Adjacent **Characters** on the same **Side** form an **Initiative Group**. See [ADR 0002](../../adr/0002-initiative-groups.md).

Attack and Defend are innate **Abilities**. Other **Abilities** can come from **Ability Orbs**. **Support Orbs** modify linked **Abilities**. **Passive Orbs** grant **Conditions**. **Requires** reads **Tags** on the composed **Ability**. See [Orbs](../items/orbs.md). The [Ability Library](ability-library.md) lists a **Character**'s current **Abilities**. The [Action Bar](action-bar.md) holds shortcuts to those **Abilities** and to **Consumables**.

**Health**, **Armor**, **Mana**, and **Action Points** are **Resources**. **Armor** returns to full at the start of each **Combat**. See [ADR 0005](../../adr/0005-armor-as-resource.md). Some **Abilities** spend **Mana** beside **Action Points**. Current **Mana** carries between **Skirmishes**. See [Mana](mana.md) and [ADR 0010](../../adr/0010-mana-carries-like-health.md). A **Character** is **Killed** at 0 **Health**.

**Conditions**, **Cooldowns**, and enemy **Combat** AI are part of the current combat rules.

During every **Combat Encounter**, **Loadout Containers** lock. The **Action Bar** stays unlocked. See [Containers and Action Slots](../items/containers.md).

A **Skirmish** frames the occupied **Cells**. The turn strip shows the next few actors. Hit, miss, **Killed**, and rejected actions show on the board and HUD. A reject keeps the Flash and marks the invalid **Cell** or **Action Slot** until the next legal action. The combat log stays as backup.

After **Victory** or **Defeat**, **Combat** presentation leaves the screen before [Reward](../items/rewards.md) or [Summary](../adventure/quest.md).

## Details

- [Carry-over between Skirmishes](carry-over.md)
- [Mana](mana.md)
- [Ability Library](ability-library.md)
- [Action Bar](action-bar.md)

## Later

Ability **Charges** are named in the glossary and are not designed yet. The Charge **Ability** is a different thing.
