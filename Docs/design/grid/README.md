# Grid

The **Grid** is the play space **Characters** move on, made of **Cells**. [Combat](../combat/README.md) uses a rectangular **Grid** of square **Cells**. See [ADR 0008](../../adr/0008-square-grid-combat.md) and [ADR 0009](../../adr/0009-two-unit-cell-module.md).

Square **Grid** conversion is its own effort. Short **Adventure** work uses the **Combat** **Grid** in play and does not own that conversion.

## Details

- [Square Combat](square-combat.md): Movement, range, line of sight, Area, and placeholder arenas
- [Cell module](cell-module.md): 2-unit **Cells**, **Character** size, and placeholder slabs

## Current build

The player build still fights on a hex **Grid**. Until square **Grid** conversion lands, `buildcraft_ambush` remains the playable **Skirmish** and the **Adventure** stub.

## Later

Handcrafted ProBuilder or custom-model levels can replace placeholder arenas. Elevation and stacked **Cells** are later work. The earlier baked-space **Grid** epic is an experimental prototype and is not settled design.
