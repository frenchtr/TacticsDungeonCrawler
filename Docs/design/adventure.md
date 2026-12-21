# Adventure

## High fidelity

An **Adventure** begins at an **Outset** and continues through **Stops**. A **Stop** is an **Outset**, **Encounter**, **Campsite**, **Shop**, or **Event**.

**Embark** leaves **Town** and begins the **Adventure**.

The **Outset** is the peaceful **Stop** where every **Adventure** begins. It is not a **Campsite**, not a **Skirmish**, and not a random draw. At the **Outset**, the player sees **Quest** progress and chooses one of two doors. There is no **Loadout**, **Stash**, or **Rest** at the **Outset**.

The **Quest** is to complete three **Skirmishes**. Completing the **Quest** ends the **Adventure**. A lightweight on-screen tracker, inspired by World of Warcraft, shows that objective and the current count. There is no full quest log.

After each resolved **Stop**, unless the third **Skirmish** just ended the **Adventure**, the player gets two doors.

- Each door independently draws from a pool of the three **Skirmishes** and one **Campsite**.
- Draws are straight and unweighted. Repeats are allowed. Both doors may show the same type.
- Each door shows whether it leads to a **Skirmish** or a **Campsite**.
- Choosing one door discards the other.
- There is no second confirmation step. Showing the upcoming **Stop** and entering through the door is enough.

The first build uses rudimentary doors so the **Adventure** can be played.

When the third **Skirmish** is completed, the **Adventure** ends immediately. The Adventure **Reward** is granted. The **Summary** appears. There is no trailing **Campsite** and no further doors.

A **Campsite** is a **Stop** where the **Party** can **Rest**. Visiting a **Campsite** is **Rest**. **Rest** restores full **Health** to **Party** members who are not **Killed**. **Killed** **Characters** stay **Killed**. A **Campsite** has no **Loadout**, no **Consumable** stop, and no **Party** swap. After **Rest**, the two doors appear.

**Defeat** ends the **Adventure**, loses the **Inventory**, and shows the **Summary**.

## Medium fidelity

The lasting door presentation should feel like choosing and entering a Hades door. That needs a prototype after rudimentary doors exist. The prototype should not silently become a **Grid** rewrite.

Later **Adventures** will want better **Stop** draws: weighting, fewer dead streaks, and a larger pool. The current unweighted draw is temporary.

**Quest** variety beyond completing three **Skirmishes** is later work.

## Low fidelity

A **Shop** is a place to buy or sell **Items**, in **Town** or as an **Adventure** **Stop**.

An **Event** is an optional **Adventure** **Stop** built around a situation the **Party** can respond to.

Neither **Shop** nor **Event** is designed for play yet.
