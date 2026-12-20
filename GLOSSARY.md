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
Anything the party can hold, assign, or use. **Equipment** is a kind of **Item**.
_Avoid_: Loot, gear, pickup

**Equipment**:
A kind of **Item** that can be equipped. Being usable or consumed does not decide whether an **Item** is **Equipment**.
_Avoid_: Gear, wearable

**Consumable**:
An **Item** that is used up when used. A **Consumable** is not **Equipment**.
_Avoid_: Potion, usable item

**Ability Orb**:
An equippable **Item** that grants an **Ability** when assigned.
_Avoid_: Skill gem, ability item

**Support Orb**:
An equippable **Item** that modifies an **Ability** when linked to an **Ability Orb**.
_Avoid_: Support gem, modifier item

**Passive Orb**:
An equippable **Item** that grants an always-on rule when assigned. The **Item** and the rule it grants are separate concepts.
_Avoid_: Passive item

### Combat

**Ability**:
A combat action that can be used by spending AP. Attack and Defend are **Abilities**.
_Avoid_: Spell, skill, power
