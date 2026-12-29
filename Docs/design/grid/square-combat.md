# Square Combat

**Combat** uses a rectangular **Grid** of square **Cells**. Coordinates are x and z, with a 0-based origin. See [ADR 0008](../../adr/0008-square-grid-combat.md).

## Movement

**Characters** move 8 ways. A diagonal step costs 1 Movement.

A diagonal step is illegal when both orthogonal **Cells** beside that corner are blocked. A blocked **Cell** is a rock, an occupied **Character**, or off the **Grid**. If only one of those orthogonal **Cells** is blocked, the diagonal step stays legal.

## Range, line of sight, and Area

Range, line of sight, and Area use Chebyshev distance. A diagonal neighbor is one step, and range 1 reaches that neighbor.

Line of sight is blocked only by rocks. An occupying **Character** does not block line of sight.

Current range, Area, Movement, and AI distance numbers stay the same. Only the distance rule changes. Disk Areas become square Areas. Line Areas stay lines on the square **Grid**.

## Placeholder arenas

Placeholder arenas stay low effort so later handcrafted levels can replace them.

The **Party** starts on the left, enemies start on the right, and the **Grid** has a few rock **Cells**. Placeholder arenas stay large enough to play. Authored **Skirmish** arenas keep the **Party** in contact. See [Skirmish](../encounters/skirmish.md).

Until Short **Adventure** content replaces it, `buildcraft_ambush` keeps its current ID and cast on a 16x16 square **Grid**. The **Adventure** stub and encounter picker stay on that **Skirmish**.

Fresh Short **Adventure** **Skirmishes** use this same square **Grid**. Author those arenas after square **Grid** conversion is in place. See [Skirmish](../encounters/skirmish.md).

## Out of this conversion

Ignore elevation. Do not install ProBuilder or bake handcrafted levels. Do not retune **Abilities**. Camera framing of the whole arena is later **Grid** presentation work.
