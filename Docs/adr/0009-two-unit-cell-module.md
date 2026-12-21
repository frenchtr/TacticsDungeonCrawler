# Square Cells use a 2-unit module

Each square **Cell** occupies 2 Unity units in X and Z, matching the 2×2×2 module planned for later ProBuilder and custom-model levels. **Characters** keep their current size, so a capsule-sized **Character** stands in the middle of a **Cell** with room to reach. Placeholder **Cells** are flat prefabbed slabs. We chose this over keeping the current 1-unit spacing, and over scaling **Characters** up with the larger **Cell**, so later handcrafted floors can replace placeholders without rescaling the **Party**.

## Considered Options

- Keep about 1 Unity unit per **Cell** and scale later ProBuilder floors to Combat
- Scale **Character** views, selection rings, and rocks up with the 2-unit **Cell**
