# Tags

A **Tag** is a named capability on the current **Ability**, such as Projectile or Area. **Requires** reads **Tags**. See [Support Orbs](support-orbs.md).

Authored **Tags** are the source of truth for matching. If an **Ability** deals damage, it has the Damage **Tag**.

## Jobs

**Tags** start in four jobs. The list can grow when a Support needs a new capability.

- Delivery: how the **Ability** reaches its target, such as Melee, Ranged, Projectile, or Area
- Effect: what it does, such as Damage, Heal, Condition, or Movement
- Behavior: how a delivery currently works, such as Pierce or Ricochet
- Theme: flavor that some Supports care about, such as Fire or Frost

Targeting facts such as Enemy, Ally, Self, or Cell stay targeting rules. They become **Tags** only when a Support needs to match them.

`attack` and `ability` are not matching **Tags**. An **Ability** name or id is not a **Tag**. Firebolt has Projectile and Fire. It does not have a Firebolt **Tag**.

## Starter Ability Tags

Starter **Ability Tags** are Melee, Ranged, Projectile, Area, Damage, Heal, Condition, Movement, Pierce, Fire, Frost, and Mana.

An **Ability** whose current **Mana** cost is above 0 has the Mana **Tag**. See [Mana](../combat/mana.md).

An **Ability** gets every **Tag** that is true of it now. Fireball is Ranged, Projectile, Area, Damage, Fire, and Mana. Cleave is Melee, Area, and Damage. Blink is Movement and Mana.

**Tag** names can get a later pass once the full list is visible. Pierce is the current name for that capability.

## Support Tags

A **Support Orb** carries **Tags** for what it is and what it cares about. Matching still uses the composed **Ability**'s **Tags** and the Support's **Requires**.

## Conflicts

If two **Support Orbs** cannot work together, that conflict is written in **Tags**. Linking fails in either order.

A behavior-changing **Support Orb** adds its own **Tag** and removes the **Tags** it invalidates. The other **Support Orb** **Requires** the **Tag** it needs and forbids the conflicting **Tag**.

Authoring validation rejects a **Tag** setup that can make link order matter.

## Authoring

Each **Tag** is an authored ScriptableObject that implements a Domain **Tag** interface. Designers can create **Tag** assets. The asset lives in `Runtime/Content`. The adapter script lives in Presentation. Domain matching uses the Domain interface and stays free of Unity.

**Ability** and **Support Orb** assets reference **Tag** assets. Authors pick **Tags**. They do not type tag names by hand.

Designers may delete a **Tag** asset. An editor tool finds broken **Tag** references and can clean those references after the designer confirms. Play fails clearly if a broken **Tag** reference still reaches runtime.

## Later

**Passive Orb** **Tags** for browse and search can wait.
