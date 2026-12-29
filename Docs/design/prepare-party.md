# Prepare and Party

**Prepare** is the **Town** screen after the **Quest** is accepted and before **Embark**. **Party** is the overlay that manages the **Party** during an **Adventure**. **Prepare** is titled **Prepare**. **Party** is titled **Party**.

The loop is Title → **Town** → **Prepare** → **Embark** → **Adventure** → **Summary** → **Town**. **Recruit** stays in **Town**. **Prepare** does not change who is in the **Party**.

## Prepare

**Prepare** shows the minimum needed to pack, outfit the **Party**, and **Embark**.

Always visible:

- Accepted **Quest**
- Four **Party** seats, including empty seats
- Each **Character**: name, **Preset**, **Role**, **Health**, **Mana**, and **Loadout** icons
- Packed **Inventory** versus remaining **Stash**
- Short-**Party** warning when needed
- **Embark**, Return to **Town**, Return to Title

On selection or inspect:

- Selected **Character** sheet: **Stats**, **Resources**, **Loadout**, **Ability Library**
- **Item**, **Ability**, and **Support Orb** detail in a tooltip
- **Stash** and **Inventory** browse: search, kind chips, and a sort menu

**Town** has already restored **Health** and **Mana**. **Prepare** packs **Consumables**. It does not spend them.

A **Party** of 1, 2, or 3 can **Embark**. Empty seats stay visible. An empty **Party** cannot **Embark**. **Embark** remains allowed with empty **Inventory** and **Loadouts**. **Prepare** keeps **Embark** visible and states that empty **Inventory** and **Loadouts** can still **Embark**, so packing reads as optional.

Closing **Party** on **Prepare** returns to **Prepare**. The 3D scene stays behind an opaque **Prepare** screen.

See [Prepare](items/prepare.md), [Stash](items/stash.md), [Inventory](items/inventory.md), and [Browse Stash and Inventory](items/browse.md).

## Party

**Party** can open on every **Adventure** beat, including **Outset**, doors, **Reward**, **Combat**, and Pause. It stays closed in **Town**, **Recruit**, **Summary**, and Title.

Always visible while open:

- Remaining **Characters**
- Current **Health** and **Mana**
- Whether **Loadout** can change
- Close

On selection:

- Selected **Character** sheet
- **Inventory**
- **Ability Library**

**Party** never shows the **Stash**. After **Embark**, **Loadout** changes use the **Inventory** only. There is no **Party** swap on the **Adventure**.

Review starts with who is still here and each remaining **Character**'s current **Health** and **Mana**. **Loadout**, **Inventory**, and **Ability** detail wait until the player selects a **Character** or **Item**.

Before a door choice, **Party** review shows current **Health** and **Mana**. That choice depends on whether the **Party** can take a **Skirmish** or needs a **Campsite**.

| Situation | Player job | **Party** allows |
| --- | --- | --- |
| **Outset** and doors | Choose a **Stop** | Review only |
| **Campsite** | **Rest** stays on the **Campsite**. Setup happens in **Party** | **Loadout**, **Inventory**, **Action Bar**, **Consumables** |
| After a non-final **Skirmish** **Victory** | See the **Reward**, then optionally outfit | Same outfit actions as a **Campsite** |
| **Combat** and Pause | Keep the current **Turn** | Review, **Consumables**, **Action Bar**. **Loadout** stays readable and locked |
| **Reward** beat | See what was gained | Then open **Party** to find and equip those **Items** from the **Inventory** |

During **Combat**, opening **Party** leaves the fight and the current **Turn** in place. Closing **Party** returns to that **Turn**.

Close returns to the beat that opened **Party**. Continue advances the **Adventure** from the beat that owns that decision. On a **Campsite**, Close and **Party** Continue return to the **Campsite** **Health** readout. **Campsite** Continue then draws the next doors. After a non-final **Skirmish** **Victory**, **Reward** owns the screen. Closing outfit **Party** returns to **Reward** or the next **Outset**.

See [Outset](adventure/outset.md), [Campsite](adventure/campsite.md), [Carry-over](combat/carry-over.md), and [Action Bar](combat/action-bar.md).

## Item and Ability readout

**Items** and **Abilities** appear as **Action Slots** the size of the icon. Names, costs, **Tags**, and other detail wait for a tooltip.

**Equipment** reads as a **Loadout**, not as another bag. Weapon, Armor, and Accessory each have a named frame, and the **Action Slot** sits inside that frame.

**Loadout** summaries on **Party** seats use icon slots. Hover shows the tooltip.

The **Action Bar** stays on the HUD below **Prepare** and **Party**. Those screens do not repeat it. Setup screens keep **Action Bar** shortcuts. **Action Point** pips and **Action Point** text stay in **Combat**.

**Stash** and **Inventory** keep search and kind chips. Sort is one control beside those, opening a menu of Name or Kind and Ascending or Descending.
