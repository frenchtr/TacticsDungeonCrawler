# MVP Prototype Slice

**Goal:** A playable 10–15 minute run that proves the fantasy mix — turn-based party tactics, a bit of loot, one orb combo beat, room pathing — then back to a stub Home.

**Success test:** A stranger can finish one run and say: “I fought on a grid, built a little power, chose a path, beat a boss.”

---

## Locked for the prototype

| Decision | MVP choice | Why |
| --- | --- | --- |
| Party size | **3** fixed heroes | Party feel without 4-unit turn bloat |
| Kits | Fixed loadouts (no draft / unlocks) | Content stays tiny |
| Death | 0 HP = Downed; wipe if all Downed | Simple; Rest can revive |
| Levels | **One** mid-run level offering (optional pick) | Spire beat without full XP curve |
| Home | Stub: title + Start Run | Meta unlocks later |
| Endless / Event / Elite | **Out** | Cut |
| Cover / elevation | **Out** | Flat grid only |
| Camera | Top-down orthographic | Fastest to read in Unity |

---

## The run (fixed spine)

```
Home (stub)
  → Combat 1          (tutorial pack)
  → Branch: Combat 2a  OR  Combat 2b (harder, better loot)
  → Rest              (heal, revive, socket/resocket orbs)
  → Shop              (gold → gear / 1 orb / potions)
  → Boss
  → Victory → Home
```

Five rooms. One meaningful fork. No Endless.

---

## Systems in

### Combat
- Square grid ~8×8
- Shared initiative (Speed)
- AP: move (1/tile or 1/2 tiles — tune later), basic attack, abilities
- Range preview + turn order UI (can be ugly)

### Party (3)
Placeholder names/roles — replace with real fantasy later:

| Role | Job | Abilities (2–3 each) |
| --- | --- | --- |
| Vanguard | Melee frontliner | Strike, Guard (or shove), one finisher |
| Channeler | Ranged / AoE | Bolt, Arc (line/AoE), setup mark |
| Warden | Support / control | Mend, Root/Slow, one party buff |

~7–9 abilities total — not 20+.

### Orbs (3 only)
Prove sockets change decisions:

1. **Widen** — AoE / shape grows  
2. **Chain** — hits a second target  
3. **Bloodprice** — cheaper AP, costs HP  

Socket free at Rest (and before Boss if we allow a camp). One socket per ability in MVP.

### Loot (thin Diablo)
- Rarities: **Common + Magic** only  
- Slots: weapon + armor (one each per hero)  
- ~6 item defs total  
- Combat drops: gold often, gear sometimes  
- Branch “hard” room: guaranteed Magic piece or orb  
- Boss: guaranteed orb if you don’t have all 3 yet  

### Economy
- Gold only  
- Shop sells 3 gear + 1 orb + potions  
- Shared inventory: unequipped gear + potions + gold (no materials)

### Rest
- Heal (% or full — tune)  
- Revive Downed  
- Socket / rearrange orbs  

---

## Systems out (explicit)

- Endless mode  
- Event rooms  
- Elite as its own type (harder branch combat is enough)  
- Legendary / Rare ladder  
- Meta currency, roster unlocks, Home upgrades  
- Crafting, attributes gating gear  
- Opportunity attacks / reactions  
- Cover, elevation, destructibles  
- Full 20+ ability pool  
- Multiplayer  

---

## Content budget (ceiling)

| Bucket | Count |
| --- | --- |
| Heroes | 3 |
| Abilities | ≤ 9 |
| Orbs | 3 |
| Enemy types | 2 trash + 1 boss |
| Gear defs | ≤ 6 |
| Consumables | 1 (potion) |
| Arenas | 2 layouts (reuse) + 1 boss arena |
| Rooms in run | 5 |

---

## Prototype milestones (build order)

1. **Combat sandbox** — 3 heroes vs 2 enemies on a grid; AP + abilities work  
2. **Orb socket** — Bloodprice or Widen visibly changes one ability  
3. **Run shell** — linear room flow Home → rooms → Boss → Home  
4. **Branch + Rest + Shop** — path choice, heal/socket, buy something  
5. **Loot drops** — one Magic item feels better in combat  
6. **Polish pass** — turn order clarity, range ghosts, win/lose screens  

Stop when milestone 4–5 feels fun. Do not expand content before the loop is sticky.

---

## Feel checklist (playtest)

- [ ] I care where I stand  
- [ ] Spending AP is a real choice (not always “use everything”)  
- [ ] Socketing an orb changes how I take a turn  
- [ ] The branch room feels riskier / juicier  
- [ ] Boss is a peak, not a sponge  
- [ ] I want a second run even with stub Home  

If two of the first three fail, fix systems before adding content.
