# Combat HUD paints from the Encounter snapshot

**Combat** presentation submits player commands to the **Combat Encounter** and paints from the **Encounter** snapshot. Hovering an **Ability** or **Cell** is a command. Refreshing or painting the **Combat** HUD reads snapshot state and does not write hover back into the **Encounter**. Confirm still resolves the chosen **Ability** and **Cell**. We chose this over letting HUD paint store or rewrite hover, so a player preview and a developer debugging paint share one **Encounter** owner.

## Considered Options

- Keep local HUD hover and write it into the **Encounter** during paint
- Let Presentation own hover and targeting, then copy results into the **Encounter** on confirm
