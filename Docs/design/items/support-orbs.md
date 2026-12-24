# Support Orbs

A **Support Orb** links to an equipped **Ability Orb** and modifies that granted **Ability**. A **Support Orb** stays in that **Ability Orb**'s Support **Container** until unlinked. See [Orbs](orbs.md) and [Loadout](loadout.md).

Support links can change only while that **Ability Orb** is equipped. Linked **Support Orbs** stay with their **Ability Orb** when that **Ability Orb** moves between **Action Slots**, **Characters**, or **Containers**.

Each equipped **Ability Orb** has up to 4 Support Orb **Action Slots**. Those slots are positional. Empty gaps stay empty.

## Matching

**Requires** reads **Tags** on the composed **Ability**. Matching uses capability. A **Support Orb** cannot **Require** an **Ability** name, id, or **Preset**. If two **Abilities** share the same capabilities, the same **Support Orb** can modify both.

A **Support Orb** may **Require** all of a **Tag** set, any of a **Tag** set, forbid **Tags**, or combine those. See [Tags](tags.md).

A **Support Orb** may add **Tags**, remove **Tags**, or both. A Support that only changes numbers leaves **Tags** alone, except a **Mana** cost change: if the composed **Mana** cost falls to 0, the Support removes the Mana **Tag**, and if that cost rises above 0, the Support adds the Mana **Tag**. See [Mana](../combat/mana.md).

Linking checks the composed **Ability** against the **Support Orb** being linked. A new link is illegal when that composed **Ability** does not meet the new Support's **Requires**. A new link is also illegal when any already linked **Support Orb** would then fail **Requires**.

Conflicts live in the **Tags** and fail in both link orders. If Pierce and Ricochet cannot work together, Ricochet removes Pierce and adds Ricochet, and Pierce **Requires** Pierce and forbids Ricochet.

## Composition

Linked **Support Orbs** apply in Support **Action Slot** order. That order can matter when one Support adds a **Tag** another Support needs.

## Copies

A **Support Orb** may link more than once to the same **Ability Orb** unless that Support is marked unique per **Ability**. A new **Support Orb** starts unmarked. Each linked copy applies and uses a Support **Action Slot**.

Unique means unique on that **Ability Orb**. Two copies of a unique **Support Orb** may still link to two different **Ability Orbs**.

## Tooltips

A **Support Orb** tooltip shows the **Tags** it **Requires** and the **Tags** it forbids. An **Ability** tooltip shows that **Ability**'s current **Tags**. A failed link names the missing or forbidden **Tag**.
