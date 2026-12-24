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

## Authoring

Look at the **Abilities** that already exist and the **Tags** they share. A Support mutates a capability, such as Projectile, Area, or a duration **Condition**. Ask what the Support does that would still make sense on another **Ability** with those same **Tags**. A mutation that only works for one **Ability** name is tied to that **Ability**.

Keep the name open in flavor. Precision, Brutality, and Seeking Shot should feel at home on every **Ability** they can modify. A Support linked to Firebolt should feel as harmonious as the same Support linked to Throwing Knives when both are Projectiles.

Prefer a mutation that changes how the **Ability** is used, or that makes the player think about the **Ability** differently. A number-only Support can exist. It should stay the smaller set. Some Supports can carry a tradeoff, such as a higher cost or a forbidden **Tag**. A Support can also ship with no tradeoff.

After linking, the composed **Ability** tooltip and board preview should still tell the player what will happen.

A Support that cares about the **Character**'s current state reads a **Condition**. "25% more damage while Hidden" belongs on a Damage **Ability**, a **Passive Orb**, or Hidden itself. Hide is one way to apply Hidden.

Look for synergy inside one **Character**'s **Loadout**, and synergy between **Characters**.
