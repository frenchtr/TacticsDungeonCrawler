# Mana

**Mana** is a **Resource** some **Abilities** spend. It sits beside **Action Points**. **Action Points** remain the **Turn** budget. See [Combat](README.md) and [ADR 0010](../../adr/0010-mana-carries-like-health.md).

Every **Character** has current **Mana** and maximum **Mana**, including enemies. Maximum **Mana** is a **Stat**. Maximum **Mana** can be 0. A **Character** at 0 maximum **Mana** can still Attack, Defend, and move, and cannot use a **Mana**-costing **Ability**.

## Spending

An **Ability** authors a **Mana** cost. The default is 0. Attack and Defend stay at 0. Weapon and utility **Abilities** stay at 0 unless a later **Support Orb** adds a **Mana** cost.

The current spell-like **Abilities** spend **Mana**: Firebolt, Fireball, Frost Snare, Frost Nova, Hex Bolt, Cinder Burst, Lightning Bolt, Smite, Healing Light, Lay on Hands, Prayer of Healing, Blessing, Ward, Mass Ward, Sanctuary, Ice Block, Arcane Barrier, and Blink.

An **Ability** whose current **Mana** cost is above 0 has the **Mana** **Tag**. A **Support Orb** that changes **Mana** cost **Requires** **Mana**. If that composed cost falls to 0, the **Mana** **Tag** is removed. See [Tags](../items/tags.md) and [Support Orbs](../items/support-orbs.md).

Using an **Ability** spends **Action Points** and **Mana** on confirm. Cancel during targeting spends neither. A telegraphed **Ability** spends its **Mana** on the windup. An **Ability** is illegal when either pool is short. If both are short, the rejection names both **Resources**. If only one is short, the rejection names that **Resource**.

## Restore and carry-over

Current **Mana** carries on the same **Adventure**, like **Health**. The start of **Combat** does not refill **Party** **Mana**. See [Carry-over](carry-over.md).

At the start of that **Character**'s **Turn**, including the first **Turn** of **Combat** and a stunned **Turn**, current **Mana** restores by one authored combat-rules amount, clamped to maximum **Mana**. That amount is the same for every **Character** and is not driven by an **Attribute**. Walking the **Adventure** restores no **Mana**.

**Embark** starts every **Party** member at full **Mana**. Each enemy starts that **Combat** at full **Mana**. A **Loadout** change that lowers maximum **Mana** clamps current **Mana**. A rise leaves current **Mana** where it is. Current **Mana** never exceeds maximum **Mana**.

**Rest** at a [Campsite](../adventure/campsite.md) and return to [Town](../town/return.md) restore full **Mana**.

## Presets, Items, and enemies

Each **Preset** starts with maximum **Mana** above 0. Mage, Cleric, Hexer, and Bard start higher. Guardian, Monk, Bloodreaver, Rogue, Ranger, and Warden start lower. Enemies author their own maximum **Mana**. See [Presets](../party/presets.md).

The first **Item** slice adds:

- one **Mana** **Consumable** that restores an amount of **Mana**, clamped to maximum **Mana**
- one **Equipment** that raises maximum **Mana**
- one **Passive Orb** that raises maximum **Mana**
- one **Support Orb** that lowers an **Ability**'s **Mana** cost

The **Mana** **Consumable** follows **Health Potion** use: it restores the acting **Character** in **Combat** for 1 **Action Point**, and the selected **Party** member on the outfit beat with no **Action Point** cost. It spends no **Mana**. Use at full **Mana** is legal, and overflow is lost.

Existing **Items** stay as they are. Exact **Mana** numbers stay open for tuning. The first playable slice uses placeholder values that make a **Mana** shortage visible in one **Skirmish**.

Enemy **Combat** AI spends **Mana** whenever a **Mana**-costing **Ability** is legal. It does not save **Mana** for later **Turns**. If **Mana** is short, it uses a 0-cost **Ability**, Attack, or Defend.

## UI

**Health** and **Mana** sit together. **Action Points** stay separate. **Mana** UI hides when maximum **Mana** is 0.

- Party cards show the **Mana** bar directly under the **Health** bar, then **Action Points**.
- Nameplates show the **Mana** bar under **Health**.
- Outfit shows the **Mana** bar directly under **Health**. **Action Point** pips stay in **Combat**.
- Inspect shows **Health** and **Mana** together, then **AP** and **Armor**.
- The selected **Character** HUD shows **Health** and **Mana** together above the **Action Point** pips, with the **Mana** spend preview on that **Mana** bar.
- The [Action Bar](action-bar.md) keeps the **Action Point** number and adds a **Mana** number when that cost is above 0.
- The [Ability Library](ability-library.md), **Ability** tooltips, and inspect show **Mana** cost when it is above 0, beside the **Action Point** cost.

**Mana** spend, **Turn** restore, and **Consumable** restore show floating numbers on that **Character**. The combat log names **Mana** when an **Ability** or **Consumable** changes it.

## Later

**Mana** drain, **Mana**-restore **Abilities**, **Consumables** that spend **Mana**, and a **Support Orb** that adds a **Mana** cost wait.
