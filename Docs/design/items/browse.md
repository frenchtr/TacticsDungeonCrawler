# Browse Stash and Inventory

The [Stash](stash.md) and [Inventory](inventory.md) each have their own search, kind chips, and sort. Those controls sit on the Party panel above that **Container**'s **Action Slots**. See [Containers and Action Slots](containers.md).

Each **Container** keeps its own query, chip, sort key, and direction. Changing **Stash** browse does not change **Inventory** browse.

**Loadout Containers**, the [Action Bar](../combat/action-bar.md), the Ability Orb Support **Container**, and later **Shop** screens do not use these controls.

## Search

Each **Container** has a search box with the placeholder `Search`.

Search is live. It ignores case and leading or trailing spaces. The whole typed string is one query. A blank or whitespace-only box is an empty search. The placeholder `Search` is not a query. Typed search text stays readable on the field.

Search matches the hovered **Item**'s displayed properties:

- Name
- Slot
- Description
- Stat names the tooltip shows, such as Speed or Damage
- Granted **Ability** name and description
- Current **Ability** **Tags** the tooltip shows
- **Support Orb** **Requires** and forbidden **Tags** the tooltip shows
- **Passive Orb** trigger and effect names
- Other stat names the tooltip shows, such as Range, AoE, or Cooldown

Search `Speed` finds **Items** whose tooltip shows a Speed property. Stat values, **Action Point** costs, **Mana** costs, and **Support Orb** link count are not searchable. A number that is part of a name or description can still match.

Comparison text, and any other tooltip line that describes something other than the hovered **Item**, stays out of search. Later tooltip properties join search when they appear on the **Item**.

Search and the selected kind chip both apply. An **Item** must match the query and the chip.

## Kind chips

Each **Container** has single-select chips: `All`, `Equipment`, `Consumables`, and `Orbs`.

The **Container** opens on `All`. `Orbs` shows **Ability Orbs**, **Support Orbs**, and **Passive Orbs**.

Clicking `All`, or clicking the active kind chip again, returns to `All`.

## Sort

Each **Container** has one sort control. The closed control shows the current key and direction. Opening it offers Name or Kind and Ascending or Descending. The open sort menu stays off that **Container**'s **Action Slots**.

The **Container** opens on Kind, Ascending.

Kind order is **Equipment**, **Consumable**, **Ability Orb**, **Support Orb**, **Passive Orb**. Descending flips that order.

Name order is A to Z, ignoring case. Ties use Name, then item id. Descending reverses the full order, including ties.

Sort rearranges that **Container**'s **Action Slots**. After a sort, the player can still drag **Items** to new **Action Slots**.

## Filtered view

Search and chips hide non-matching **Items**. They do not move **Items**.

While a filter is active, the **Container** shows matching **Items** in a compact view, with no empty placement **Action Slots**. Clearing the filter restores the positional **Action Slot** layout, including gaps.

A **Container** with no **Items**, empty search, and `All` selected keeps its usual empty **Action Slots**. Compact view runs only while a real query or kind chip is active. A **Container** that has **Items**, but whose filter hides all of them, shows `No matching Items`.

Drag, tooltip, Default Action, context menu, and other current **Item** actions still work on visible **Items**.

## Lifetime and input

Browse state stays while the Party panel is open, including after taking or moving **Items** and after switching the selected **Character**. Closing the Party panel resets both **Containers**.

Opening the Party panel leaves both search boxes unfocused. A focused search box owns the keyboard. Escape clears that query, then leaves the box, then closes the Party panel.
