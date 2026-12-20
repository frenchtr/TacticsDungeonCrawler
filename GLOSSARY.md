# Tactics Dungeon Crawler

Party tactics combat and the items, abilities, and encounters that make up a fight.

## Language

### Combatants

**Actor**:
Any friend or foe who can take part in the game, in combat or out of it.
_Avoid_: Unit, hero

**Character**:
A playable **Actor**.
_Avoid_: Hero, player character, party member

### Items

**Item**:
Anything the party can hold, assign, equip, or use. **Equipment**, **Consumable**, and Orbs are kinds of **Item**.
_Avoid_: Loot, gear, pickup

**Equipment**:
A weapon, armor, or accessory **Item**. Being usable does not decide whether an **Item** is **Equipment**.
_Avoid_: Gear, wearable

**Consumable**:
An **Item** that is spent when used. A **Consumable** is not **Equipment**.
_Avoid_: Potion, usable item

**Ability Orb**:
An **Item** that grants an **Ability** when assigned.
_Avoid_: Skill gem, ability item

**Support Orb**:
An **Item** that modifies an **Ability** when linked to an **Ability Orb**.
_Avoid_: Support gem, modifier item

**Passive Orb**:
An **Item** that grants a **Condition** when assigned. The **Item** and the **Condition** it grants are separate concepts.
_Avoid_: Passive item

### Combat

**Ability**:
A combat action that can be used by spending AP. Attack and Defend are **Abilities**.
_Avoid_: Spell, skill, power

**Condition**:
The current state affecting an **Actor**, such as Vitality, Guard, Stun, Stealth, or Taunt. A **Condition** may last while its source is present, or for a duration.
_Avoid_: Status, buff, debuff, boon, bane, aura
