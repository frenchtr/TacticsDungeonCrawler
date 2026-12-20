# Armor is a Resource pool

**Armor** is a **Resource**, not a flat damage-reduction **Stat**. Current **Armor** and maximum **Armor** make the pool. Maximum **Armor** comes from **Equipment** and is a **Stat**. **Armor** returns to full at the beginning of each **Combat**. Incoming damage reduces current **Armor** first; at 0 **Armor**, the full damage amount is taken. We chose this over armor as a permanent **Stat** so **Equipment** grants a pool that can be worn down in **Combat**.

## Considered Options

- Armor as a **Stat** that always reduces incoming damage
- Toughness reducing damage taken, which we removed until Toughness has a better second job
