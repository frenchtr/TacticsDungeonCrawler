# Combat uses square Cells

**Combat** uses a rectangular **Grid** of square **Cells**. **Characters** move 8 ways, and range, line of sight, and Area use Chebyshev distance, so a diagonal neighbor is one step and range 1. A diagonal step costs 1 Movement and is illegal when both orthogonal **Cells** beside that corner are blocked. We chose this over keeping hex **Cells**, and over the old square **Grid** that mixed 4-way Movement with Chebyshev range, so adjacency, Movement, and range stay one readable rule.

## Considered Options

- Keep hex **Cells**, with 6-way Movement and hex distance
- Restore the old square **Grid**: 4-way Movement, Chebyshev range and Area
- 4-way Movement with Manhattan distance
