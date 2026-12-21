# Modules own their runtime state

Play is split so each module owns the state it is responsible for. `GameSession` owns the current **Adventure**. The **Adventure** owns its **Encounters**, stops, and the Combat Encounter. The **Party** owns membership, **Loadout**, and **Inventory**. **Town** owns **Reserve** **Characters** and the **Stash**. **Side** is assigned when **Combat** starts, and the Grid owns occupancy. We chose this over leaving membership on **Character** or letting Presentation construct Combat, so a later change has one owner to edit.

## Considered Options

- Keep **Party** membership and equipped **Items** on each **Character**
- Let Presentation construct the Combat Encounter and hold occupancy itself
