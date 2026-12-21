# Short Adventure

This is the next playable slice. It turns the current one-**Skirmish** stub into a short **Adventure**. Decisions here are high fidelity: concrete enough to build, test, and play.

Parked glossary features are in [Later features](later-features.md). Domain words are defined in [GLOSSARY.md](../../GLOSSARY.md).

## Current build

The player build is still a combat slice. **Town** is a shell. **Prepare** outfits a fixed **Party**. **Embark** starts one **Skirmish**. **Victory** or **Defeat** shows a **Summary** and returns to **Town**.

The latest module pass added empty **Town**, **Stash**, **Campsite**, **Shop**, and **Event** slots. Those slots are not play yet. The shipped **Adventure** still starts one stub **Combat Encounter** and completes a stub **Quest** after one **Victory**.

The baked-**Grid** epic is an experimental prototype. This slice does not assume **Grid** changes. Any **Grid** work stays in its own effort.

## Player loop

1. Title: New Game. Continue still starts a new game.
2. **Town**.
3. **Prepare**: move **Items** from the **Stash** into the **Inventory**, then outfit each **Character**'s **Loadout**.
4. **Embark**.
5. **Outset**: peaceful start. Show **Quest** progress. Offer two doors.
6. Choose one door. Enter a **Skirmish** or a **Campsite**.
7. Repeat until the **Quest** is complete, or until **Defeat**.
8. **Summary**, then **Town**.

## Party

The **Party** is four rebuilt **Characters**. They start from the Warrior, Cleric, Rogue, and Mage **Presets**. The current named **Characters** and their kits are placeholder and go away.

The four **Presets** keep distinct roles and should cover a balanced **Party**. Overall combat contribution should be similar. Exact **Attributes**, **Abilities**, **Orbs**, and **Equipment** are authored with the fresh content.

Roster choice, **Reserve**, and **Party** swaps are out of this slice. The same four **Characters** go on every **Adventure**.

## Content

Author a fresh content set for this slice:

- Four **Characters** and rebuilt **Preset** starting values.
- Three **Skirmishes**.
- One **Campsite**.
- **Items**, **Abilities**, **Orbs**, **Consumables**, and enemies those fights and the starting **Stash** need.
- A small authored starting **Stash** that can outfit the four **Characters**.

Remove placeholder catalog content, including the current stub **Skirmish**, sandbox kits, and leftover slice or prototype content.

Combat systems stay: **Ability Orbs**, **Support Orbs**, **Passive Orbs**, **Equipment**, **Consumables**, **Conditions**, **Armor**, **Action Points**, **Initiative**, and **Initiative Groups**.

**Skills**, **Mana**, and ability **Charges** stay unimplemented.

## Stash, Inventory, and Prepare

**Stash** is **Town** holdings. **Inventory** is what the **Party** takes on the **Adventure**. **Loadout** is what one **Character** has equipped. There is one **Party** **Inventory**, not a separate **Inventory** per **Character**.

**Prepare** shows the **Stash**, the **Inventory**, and each **Loadout**.

- Taking an **Item** for the **Adventure**, including equipping it, moves it from the **Stash** into the **Inventory**.
- **Items** left in the **Stash** stay in **Town**.
- The **Inventory** has no **Item** cap.
- **Embark** is allowed with any chosen **Inventory**, including an empty one.
- After **Embark**, **Loadout** changes use the **Inventory** only. The **Stash** is unreachable until **Town**.

After a successful **Adventure**, remaining **Inventory** **Items**, including equipped **Loadout** **Items**, return to the **Stash**.

**Defeat** loses the **Inventory**. The **Stash** remains.

The **Stash** lasts for the current play session only. Persistence is out of this slice.

## Adventure structure

An **Adventure** always begins at the **Outset**. The **Outset** is peaceful. It is not a **Campsite**, not a **Skirmish**, and not a random draw. At the **Outset**, the player sees **Quest** progress and chooses one of two doors. There is no **Loadout**, **Stash**, or **Rest** at the **Outset**.

The **Quest** is to complete three **Skirmishes**. A lightweight on-screen tracker, inspired by World of Warcraft, shows that objective and the current count. There is no full quest log.

After each resolved **Stop**, unless the third **Skirmish** just ended the **Adventure**, the player gets two doors.

- Each door independently draws from a pool of the three **Skirmishes** and one **Campsite**.
- Draws are straight and unweighted. Repeats are allowed. Both doors may show the same type.
- Each door shows whether it leads to a **Skirmish** or a **Campsite**.
- Choosing one door discards the other.
- There is no second confirmation step. Showing the upcoming **Stop** and entering through the door is enough.

Smarter or weighted randomization is later work. This slice keeps the unweighted draw.

When the third **Skirmish** is completed, the **Adventure** ends immediately. No trailing **Campsite**. No further doors.

## Skirmish

A **Skirmish** is a **Combat Encounter**. Current combat rules apply.

**Health** carries from one **Skirmish** to the next. A **Killed** **Character** stays **Killed** for the rest of the **Adventure**. **Armor** still returns to full at the start of each **Combat**.

**Victory** grants an Encounter **Reward** into the **Inventory**. Then the player may change **Loadout** and use **Consumables** from the **Inventory**. That beat is optional. Then the two doors appear, unless the **Quest** is complete.

**Defeat** ends the **Adventure**.

The Adventure **Reward** is granted only when the **Quest** is completed.

## Campsite

Visiting a **Campsite** is **Rest**. **Rest** restores full **Health** to **Party** members who are not **Killed**. **Killed** **Characters** stay **Killed**.

A **Campsite** has no **Loadout**, no **Consumable** stop, and no **Party** swap. After **Rest**, the two doors appear.

## Town after an Adventure

**Town** restores every **Party** member to full **Health**, including **Killed** **Characters**. Carry-over lasts for one **Adventure** only.

The loop stays Title → **Town** → **Prepare** → **Embark** → **Adventure** → **Summary** → **Town**.

## Door presentation

The first build should put in rudimentary door structure so the **Adventure** can be played and later replaced. The Hades-like entrance is high fidelity and needs a prototype after that structure exists. Do not fold **Grid** changes into that prototype unless the prototype itself needs them.

## Out of this slice

Do not build **Shop**, **Event**, **Puzzle**, **Elite**, **Boss**, **Skills**, **Mana**, **Reserve**, roster choice, **Rations**, persistence, or weighted **Stop** draws.

## Planned play checks

- Given a new game, when the player opens **Prepare**, then the starting **Stash**, empty or starting **Inventory**, and four **Loadouts** are visible.
- Given **Items** in the **Stash**, when the player takes one for the **Adventure**, then it leaves the **Stash** and enters the **Inventory**.
- Given **Prepare**, when the player **Embarks** with the chosen **Inventory**, then the **Adventure** begins at the **Outset** with two doors.
- Given the **Outset**, when the player chooses a door, then that **Stop** begins and the other door is discarded.
- Given a **Skirmish** **Victory** that is not the third, when the **Reward** is granted, then the player may outfit from the **Inventory** and then sees two new doors.
- Given a damaged **Character** who is not **Killed**, when the **Party** visits a **Campsite**, then that **Character** **Rests** to full **Health**.
- Given a **Killed** **Character**, when the **Party** visits a **Campsite**, then that **Character** stays **Killed**.
- Given three **Skirmish** **Victories**, when the third **Victory** resolves, then the **Quest** completes, the Adventure **Reward** is granted, and the **Summary** appears.
- Given **Defeat**, when the **Party** returns to **Town**, then the **Inventory** is empty and the **Stash** still holds **Items** left behind.
- Given a completed **Adventure**, when the **Party** returns to **Town**, then remaining **Inventory** **Items** are in the **Stash** and every **Party** member is at full **Health**.
