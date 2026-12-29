# Tactics Dungeon Crawler

Party tactics play across **Adventures**, the **Items** and **Abilities** that shape a **Party**, and the **Encounters** that must be resolved.

## Language

### Characters

**Character**:
Any friend or foe who can take part in the game, in combat or out of it. Brakka, an escort, a named Shaman, and an unnamed Goblin Bruiser are **Characters**. Players see **Character**.
_Avoid_: Actor, Hero, Unit, NPC, combatant

**Party**:
The recruited **Characters** on an **Adventure**. Every **Party** member takes part in **Combat**. Other allied **Characters**, such as an escort, may travel with the **Party** without being members.
_Avoid_: Team, squad, company, active party, deployed

**Short Party**:
A **Party** with fewer than four **Characters** and at least one **Character**. A short **Party** can still **Embark**.
_Avoid_: incomplete party, undersized party

**Reserve**:
A recruited **Character** who stays in **Town** instead of going on an **Adventure**.
_Avoid_: Bench, inactive, standby

**Preset**:
A starting setup for a **Character**, such as Warrior, including **Attributes**, **Loadout**, **Orbs**, and **Skill** starting values. A **Character** can diverge from a **Preset**.
_Avoid_: Class, archetype, template

**Role**:
The job a **Character** fills for the **Party**, such as tank, damage, healer, support, or controller. Different **Presets** can fill the same **Role** in different ways.
_Avoid_: Class, job, archetype

**Attribute**:
One of a few named special **Stats**: Power, Toughness, or Speed. Power affects the magnitude of **Abilities**. Toughness affects maximum **Health**. Speed increases Movement, **Initiative**, and **Action Point** recovery each **Turn**.
_Avoid_: Strength, Dexterity, Intelligence, Constitution, Wisdom, ability score, primary stat

**Stat**:
A gameplay value that modifiers can change. An **Attribute** is a **Stat**. Maximum **Health**, maximum **Armor**, and maximum **Mana** are **Stats**. Any **Stat** can potentially drive other **Stats**. The **Stats** are Power, Toughness, Speed, **Initiative**, Crit Chance, Attack Range, Damage, Movement, maximum **Health**, maximum **Armor**, and maximum **Mana**.
_Avoid_: property, number

**Skill**:
A ranked capability such as Stealth or Persuasion that governs **Combat** and non-combat outcomes. Every **Character** has every **Skill**, starting low and then raised or lowered by **Preset**. A **Skill** is not an **Ability** and not a **Condition**.
_Avoid_: Ability, Condition, talent, proficiency

**Rank**:
The current level of a **Skill**.
_Avoid_: Level, tier, grade

**Skill Progress**:
The fill toward the next **Rank** of a **Skill**.
_Avoid_: XP, experience, skill points

**Inventory**:
The unequipped **Items** the **Party** is carrying on an **Adventure**. The **Inventory** is a **Container** whose **Action Slots** are positional. Equipped **Items** are not in the **Inventory**.
_Avoid_: Bag, loot pool, Loadout

**Stash**:
The unequipped **Items** kept in **Town** rather than taken on an **Adventure**. The **Stash** is a **Container** whose **Action Slots** are positional. The **Stash** is not lost on **Defeat**.
_Avoid_: Inventory, storage, vault, bank

### Items

**Item**:
Anything a **Character** or the **Party** can hold, equip, or use. **Equipment**, **Consumable**, **Ration**, and **Orb** are kinds of **Item**.
_Avoid_: Loot, gear, pickup

**Container**:
A named group of **Action Slots**. The **Stash**, the **Inventory**, each part of a **Loadout**, and each **Ability Orb**'s Support **Container** hold **Items** in those **Action Slots**. An **Item** is in exactly one **Container**.
_Avoid_: Bag, panel, window

**Action Slot**:
A place that holds one **Action Button**. In the **Stash**, **Inventory**, and **Loadout**, that button is bound to an **Item**, or a stack of identical **Items**, that lives in that **Action Slot**. "Item slot" means an **Action Slot** that holds an **Item**.
_Avoid_: Slot, item slot, action button slot, socket, pocket, cell

**Action Button**:
A clickable control that exposes a Default Action, a context menu, and optional drag. An **Action Button** is bound to an **Item**, an **Ability**, or another action, and sits in an **Action Slot**.
_Avoid_: icon, tile, widget

**Default Action**:
The action a left-click runs on an **Action Button**. Default Action prefers the first legal **Action Slot** in display order, using an empty or merge **Action Slot** before a swap.
_Avoid_: primary action, auto-equip, quick equip

**Equipment**:
A weapon, armor, or accessory **Item**. Being usable does not decide whether an **Item** is **Equipment**.
_Avoid_: Gear, wearable

**Consumable**:
An **Item** that is spent when used, in or out of **Combat**. A **Consumable** is not **Equipment**.
_Avoid_: Potion, usable item

**Ration**:
An **Item** consumed during an **Adventure**. A **Ration** cannot be actively used by the player.
_Avoid_: Supply, resource, provision

**Orb**:
An **Item** that a **Character** can equip but that is not **Equipment**. **Ability Orb**, **Support Orb**, and **Passive Orb** are kinds of **Orb**.
_Avoid_: Gem, socket

**Ability Orb**:
An **Orb** that grants an **Ability** when equipped. Attack and Defend do not come from an **Ability Orb**.
_Avoid_: Skill gem, ability item, ability grant

**Support Orb**:
An **Orb** that modifies an **Ability**. A **Support Orb** is linked to an **Ability Orb** and stays in that **Ability Orb**'s Support **Container** until unlinked.
_Avoid_: Support gem, modifier item, support socket

**Passive Orb**:
An **Orb** that grants a **Condition** when equipped. The **Orb** and the **Condition** it grants are separate concepts. While the **Condition** is active, it may change **Stats**, trigger effects, or do both.
_Avoid_: Passive item

### Combat

**Combat**:
The activity of fighting.
_Avoid_: Battle, fight

**Ability**:
A named **Combat** action a **Character** can take, such as Attack, Defend, Hide, or Fireball. A **Character** can have an **Ability** without an **Ability Orb**; an **Ability** has **Tags** that name its current capabilities, and moving on its own is not an **Ability**, though Blink, Charge, or Shadowstep can include movement.
_Avoid_: Spell, Skill, power

**Ability Library**:
The list of **Abilities** a **Character** currently has, including Attack, Defend, and **Abilities** from equipped **Ability Orbs**. It is the source of truth for that **Character**'s **Abilities**.
_Avoid_: Spell book, Ability Book, spellbook

**Resource**:
A pool with a current amount and a maximum amount. The current amount can be spent, lost, or restored. **Health**, **Armor**, **Mana**, and **Action Points** are **Resources**.
_Avoid_: Stat

**Action Points**:
A **Combat** **Resource** spent on actions such as moving, using an **Ability**, or using a **Consumable**. **Action Points** limit how many actions a **Character** takes per **Turn** on average.
_Avoid_: Energy, mana

**Mana**:
A **Resource** some **Abilities** spend. Every **Character** has current **Mana** and maximum **Mana**, including enemies. Current **Mana** and maximum **Mana** make the pool. Maximum **Mana** is a **Stat** and can be 0. Current **Mana** carries on the same **Adventure**, like **Health**. **Mana** is not **Action Points**.
_Avoid_: Energy, Action Points

**Cooldown**:
The **Turns** an **Ability** must wait after use before that **Character** can use it again. An **Ability** usually has a **Cooldown** or **Charges**, not both.
_Avoid_: Recharge, delay, lockout

**Charges**:
The uses an **Ability** currently has. Using the **Ability** spends one **Charge**. A spent **Charge** returns after a number of **Turns**. At 0 **Charges**, that **Character** cannot use the **Ability**. **Charges** are not the Charge **Ability**.
_Avoid_: uses, ammo

**Health**:
A **Resource** for a **Character**'s life. Current **Health** and maximum **Health** together make the pool. Maximum **Health** is a **Stat**. Damage lowers current **Health**; healing restores it. A **Character** is killed at 0 **Health**.
_Avoid_: HP, hit points

**Armor**:
A **Resource** for mitigating damage. Current **Armor** and maximum **Armor** together make the pool. Maximum **Armor** is a **Stat** and comes from **Equipment**. **Armor** returns to full at the beginning of each **Combat**. Incoming damage reduces current **Armor** first. While **Armor** remains, it mitigates that much damage. At 0 **Armor**, the full damage amount is taken.
_Avoid_: damage reduction, Toughness

**Killed**:
The state of a **Character** at 0 **Health**.
_Avoid_: Dead, dies, death, falls, Fallen

**Condition**:
The current state affecting a **Character**, such as Vitality, Guard, Stun, Hidden, or Taunt. Hidden is distinct from the Hide **Ability**; a **Condition** may last while its source is present or for a duration, and while active it may change **Stats**, trigger effects, or do both.
_Avoid_: Status, buff, debuff, boon, bane, aura, Hide

**Requires**:
A **Tag** rule that an **Ability** must satisfy before a **Support Orb** can modify it. **Requires** reads the composed **Ability**, including **Tags** changed by already linked **Support Orbs**.
_Avoid_: Condition, prerequisite

**Tag**:
A named capability on the current **Ability**, such as Projectile or Area. **Requires** reads **Tags**. A **Support Orb** may add or remove **Tags**.
_Avoid_: Skill, keyword, flag

**Grid**:
The play space **Characters** move on, in and out of **Combat**, made of **Cells**.
_Avoid_: Board, map, battlefield

**Cell**:
One space on a **Grid**.
_Avoid_: Tile, hex, square

**Turn**:
A single **Character** taking their actions in **Combat**. **Turns**, **Rounds**, and **Initiative** apply only in **Combat**.
_Avoid_: Phase, activation

**Round**:
One full cycle in which each **Character** who is not **Killed** takes a **Turn**.
_Avoid_: Cycle, wave

**Initiative**:
The value that orders **Turns** in a **Round**.
_Avoid_: priority

**Side**:
The fighting group a **Character** belongs to in **Combat**. A **Combat Encounter** may have more than two **Sides**.
_Avoid_: Team, Alignment, Disposition

**Initiative Group**:
**Characters** on the same **Side** who are adjacent in **Initiative** order. Members of an **Initiative Group** may take their **Turns** in a shared stretch, switching among themselves until the group is done.
_Avoid_: Phase, side turn, simultaneous turn

### Encounters

**Encounter**:
A challenge the **Party** must resolve before the **Adventure** can continue, such as a **Combat Encounter** or a **Puzzle**.
_Avoid_: Fight, battle, mission, node, event

**Combat Encounter**:
An **Encounter** resolved through **Combat**. A **Combat Encounter** ends in **Victory** or **Defeat**. A **Combat Encounter** is a **Skirmish**, **Elite**, or **Boss**.
_Avoid_: Combat, fight, battle

**Skirmish**:
A **Combat Encounter** that is not an **Elite** or a **Boss**. Players see **Skirmish**.
_Avoid_: Standard, normal combat, regular combat, combat

**Elite**:
A harder **Combat Encounter** than a **Skirmish**.
_Avoid_: Champion, veteran

**Boss**:
A climactic **Combat Encounter**.
_Avoid_: Elite, finale

**Puzzle**:
An **Encounter** resolved by solving a problem rather than by **Combat**. A **Puzzle** ends in **Solved** or **Failed**.
_Avoid_: Riddle, challenge

**Resolved**:
The state of an **Encounter** that is over, so the **Adventure** can continue. **Victory**, **Solved**, and some **Failed** outcomes resolve an **Encounter**. **Defeat** does not.
_Avoid_: Cleared, completed, passed

**Solved**:
The successful outcome of a **Puzzle**. A **Solved** **Puzzle** is **Resolved**.
_Avoid_: Cleared, success, victory

**Failed**:
The unsuccessful outcome of a **Puzzle**. Depending on the **Puzzle**, the **Party** may retry it, or the **Puzzle** is **Resolved** with a cost such as damage or a **Character** being killed. A **Failed** **Puzzle** that kills every **Party** member is a **Defeat**.
_Avoid_: Defeat, loss

**Victory**:
The successful outcome of a **Combat Encounter**. A **Combat Encounter** that ends in **Victory** is **Resolved**.
_Avoid_: Win, success, cleared

**Defeat**:
The outcome when every **Party** member is killed during an **Adventure**, whether in **Combat**, a **Puzzle**, or an **Event**. The **Adventure** ends, every **Item** in the **Inventory** and in **Party** **Loadouts** is lost, and the **Party** sees the **Summary** before returning to **Town**.
_Avoid_: Loss, wipe, TPK, falls

**Reward**:
What the **Party** gains after an **Encounter**, **Event**, or **Adventure** that offers one. Not every **Encounter**, **Event**, or **Adventure** has a **Reward**. A **Reward** is not a **Summary**.
_Avoid_: Spoils, loot, drop, Summary

**Summary**:
The **Adventure**-only outcome shown after an **Adventure** ends, before the **Party** returns to **Town**. A **Summary** is not a **Reward**.
_Avoid_: Run summary, results screen, recap, Reward

### Adventure

**Town**:
The place where **Reserve** **Characters** and the **Stash** stay, and where the **Party** returns after an **Adventure**.
_Avoid_: Hub, base

**Adventure**:
An outing that begins at an **Outset** and continues through a series of **Stops**. A single **Adventure** may include one or more **Quests**. An **Adventure** ends in **Defeat** or when a **Quest** is completed.
_Avoid_: Run, expedition, delve, dungeon

**Stop**:
One visit on an **Adventure**. A **Stop** is an **Outset**, **Encounter**, **Campsite**, **Shop**, or **Event**.
_Avoid_: Node, visit, room

**Outset**:
The peaceful **Stop** where an **Adventure** begins and the first door choice happens.
_Avoid_: Entrance, gate, trailhead, camp, Town

**Prepare**:
The **Town** stage immediately before **Embark**, used to pack **Inventory**, outfit **Characters**, and **Embark**. **Prepare** does not change who is in the **Party**.
_Avoid_: Loadout screen, setup

**Loadout**:
The **Items** a **Character** has equipped. A **Loadout** is made of separate **Containers**: Equipment, Ability Orbs, Passive Orbs, and the Support Orb **Container** of each equipped Ability Orb.
_Avoid_: Build, kit, setup

**Action Bar**:
A row of 12 **Action Slots** per **Character**. Those **Action Buttons** are shortcuts to **Abilities** and **Consumables**. An **Action Bar** button does not hold the **Item**; the **Item** stays in its **Container**. The **Action Bar** is not a **Container**.
_Avoid_: hotbar, Container, Loadout

**Campsite**:
An **Adventure** **Stop** where the **Party** can **Rest** and change **Loadout**, **Inventory**, **Ability Library**, **Action Bar**, and **Consumable** setup. There is no **Party** swap. The **Stash** stays unreachable.
_Avoid_: Camp, rest stop, Town

**Shop**:
A place to buy or sell **Items**, in **Town** or as an **Adventure** **Stop**.
_Avoid_: Vendor, merchant, store

**Rest**:
The **Campsite** action that recovers remaining **Party** members. **Rest** restores half of missing **Health**, rounded half up. A **Killed** **Character** stays **Killed**.
_Avoid_: Heal stop, downtime, camp

**Event**:
An optional **Adventure** **Stop** built around a situation the **Party** can respond to. The **Adventure** can continue whether or not the **Party** engages.
_Avoid_: Encounter, incident

**Embark**:
Leaving **Town** to begin an **Adventure**.
_Avoid_: Start run, depart, launch

**Quest**:
A goal the **Party** pursues on an **Adventure**. Completing a **Quest** ends the **Adventure**. A **Quest** left incomplete can be attempted again on a later **Adventure**.
_Avoid_: Mission, objective, task

### Playtest

**Playtest session**:
A developer-facing session that opens a seeded **Combat Encounter**, reads the **Encounter** snapshot, submits the same player commands the HUD submits, and settles presentation. A playtest session does not click pixels.
_Avoid_: harness, bot driver, pixel player

**Encounter snapshot**:
The read-only **Combat Encounter** state a HUD or playtest session observes, including busy, Selected, Hover, Side, and **Character** **Resources**.
_Avoid_: dump, debug state, HUD model

**Transcript**:
The playtest record of the seed, each submitted command, each command result, and the **Encounter** snapshot after settle.
_Avoid_: log file, replay movie, command dump

**Playtest policy**:
A deterministic script that reads the **Encounter snapshot** and submits **Playtest session** commands until the **Skirmish** stops. A **Playtest policy** is not an agent and does not click pixels.
_Avoid_: bot, AI player, agent policy

**Command log**:
The ordered playtest commands recorded on a **Transcript**, used with the seed to replay a **Playtest session**.
_Avoid_: replay movie, input dump, macro

**Timeout**:
The playtest stop when a command cap or **Round** cap is reached and the **Combat Encounter** is not over. **Timeout** is not **Victory** or **Defeat**.
_Avoid_: hang, time limit fail, unfinished Victory

**Stuck**:
The playtest stop when the **Combat Encounter** is not over and no legal progress remains. A stuck session records that no legal progress remained.
_Avoid_: softlock, deadlock, hung session

**Game View still**:
A captured composited Game View image of one named **Combat** beat, including the **Combat** HUD. A Game View still is paired with the **Encounter snapshot** from that same beat.
_Avoid_: screenshot dump, camera grab, pixel capture

**Named Combat beat**:
One playtest capture point in **Combat**: **Combat** start, targeting after Choose Ability and Hover, or the result after one Attack settles.
_Avoid_: frame grab, checkpoint, screenshot event

