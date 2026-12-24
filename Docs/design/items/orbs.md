# Orbs

An **Orb** is an **Item** that a **Character** can equip and that is not **Equipment**. **Ability Orb**, **Support Orb**, and **Passive Orb** are kinds of **Orb**. See [Loadout](loadout.md).

**Orbs** are how a **Character** mixes **Abilities**, Support modifications, and **Conditions**. **Presets** choose starting **Orbs**. A **Character** can diverge from a **Preset**. A **Support Orb** may change an **Ability**'s **Mana** cost. A **Passive Orb** may change maximum **Mana**. See [Presets and the starting Party](../party/presets.md) and [Mana](../combat/mana.md).

Any **Character** can equip any **Ability Orb** or **Passive Orb**. Attack and Defend are innate **Abilities**. They do not come from an **Ability Orb**, and they cannot take **Support Orbs**.

An **Orb** is a **Loadout** choice. A **Character** has 4 Ability Orb **Action Slots**, up to 4 Support Orb **Action Slots** per equipped **Ability Orb**, and 4 Passive Orb **Action Slots**. See [Loadout](loadout.md).

## Authoring

Design a new **Orb** for the job that kind of **Orb** does.

- An [Ability Orb](ability-orbs.md) grants a complete **Ability**. Start from tactical jobs, then **Roles**, fantasy, existing assets, **Tags**, and Support hooks.
- A [Support Orb](support-orbs.md) changes a granted **Ability** in an interesting way and opens synergy. Match capability **Tags**. Keep the name open enough to fit every **Ability** those **Tags** cover.
- A [Passive Orb](passive-orbs.md) grants a **Character**-wide **Condition**. Prefer trigger play that rewards combining pieces.

Look for synergy inside one **Character**'s **Loadout**, and synergy between **Characters**. **Tags** match the **Ability** a Support modifies. **Conditions** match a **Character**'s current state, such as Hidden.

## Details

- [Ability Orbs](ability-orbs.md): granted **Abilities**, authoring, one copy per **Character**, and innate Attack and Defend
- [Support Orbs](support-orbs.md): linking, **Requires**, authoring, composition order, and uniqueness
- [Tags](tags.md): capability **Tags**, authoring, tooltips, and validation
- [Passive Orbs](passive-orbs.md): **Character**-wide **Conditions**, authoring, and stacking

## Later

Attack and Defend keep **Tags** and may be mutated later by **Equipment** or another mechanism. That path is not designed yet.

**Passive Orb** **Tags** for browse and search can wait.
