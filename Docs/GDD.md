# TacticsDungeonCrawler — Game Design Document

**Status:** Draft v0.1  
**Working title:** TacticsDungeonCrawler  
**Engine:** Unity  
**Prototype scope:** See [MVP.md](./MVP.md) — cut vision down to a 10–15 minute run.  

## 1. Pitch

A party-based, turn-based tactics roguelite dungeon crawl. You lead a small party through a sequence of rooms, build characters through loot and ability orbs, and either return Home after the boss or push into Endless.

**Fantasy:** A compact expedition company that grows stronger *within* a run through gear and skill sockets, and across runs through Home unlocks — without turning combat into a real-time action RPG.

### Design coordinates

| Pillar | Reference | What we take | What we leave |
| --- | --- | --- | --- |
| Combat | Baldur's Gate 3 / Divinity: Original Sin 2 | Turn order, positioning, ability choice, status/control matter | Full CRPG dialogue trees, sprawling exploration |
| Loot | Diablo 3 | Frequent gear drops, rarity ladder, itemization that changes power fantasy | Real-time hack-and-slash pacing |
| Run structure | Hades | Room-to-room flow, Rest/Shop/Event variety, clear “Home” between runs | Continuous action combat |
| In-run progression | Slay the Spire | Branching room map, risk/reward pathing, build identity emerges mid-run | Single-character deck construction as the only build layer |
| Ability crafting | Path of Exile | Socketed “orbs” that modify or link abilities into combos | Full PoE skill tree / currency economy depth at launch |

## 2. Core loop

```
Home → Assemble / upgrade party → Enter dungeon
  → Choose next room on the path map
  → Resolve room (Combat / Elite / Boss / Rest / Shop / Event)
  → Loot, heal, shop, or build decisions
  → Repeat until Boss defeated (or party wipe)
→ Return Home → Spend meta currency / unlocks → Next run
```

**Endless mode:** After the first boss (or via a dedicated Endless entry), the path continues with escalating difficulty and loot instead of returning Home. The player may abandon to Home at Rest rooms or after any boss checkpoint.

## 3. Party & characters

### Party

- **Size:** 4 active characters (working decision — open to 3 if turn length becomes a problem).
- **Control:** Player controls the full party. No companion AI for v1.
- **Shared inventory:** One party stash for consumables, materials, and unequipped gear. Equipped items live on characters.
- **Formation:** Pre-combat placement on a small deployment zone; mid-combat repositioning costs Action Points (AP).

### Character sheet (combat-facing)

| Stat | Role |
| --- | --- |
| HP / Max HP | Survival |
| Armor / Resistances | Damage mitigation layers |
| AP (Action Points) | Spend on move, attack, abilities, items |
| Speed / Initiative | Turn order |
| Accuracy / Crit | Hit quality |
| Primary attributes | Gate gear and some orbs (exact list TBD) |

### Leveling

- Characters gain **XP** from combat (and some Events).
- Level-ups grant: HP bump + **1 ability unlock or orb slot expansion** (choose one of a small offered set).
- Levels reset or partially persist based on meta rules (see §8). Default for draft: **in-run levels reset at Home**; meta unlocks expand what can appear.

## 4. Combat

### Feel target

Combat should feel like **tight tactics**, not a spreadsheet or a button-mash. Positioning, AP economy, and combo setup matter every fight. Fights are short enough that a full room clears in a few minutes of play.

### Turn model

- **Initiative list:** All party members and enemies share one turn order by Speed (with ties broken consistently).
- **On your turn:** Spend AP on any mix of:
  - Move (grid steps cost AP)
  - Basic attack
  - Abilities (AP + optional resource)
  - Use item from shared inventory (if equipped/quick-slotted)
  - End turn (unused AP does not carry unless an orb says so)
- **Reactions / opportunity:** Minimal in v1 — at most one “reaction” slot unlocked later so rules stay teachable.

### Battlefield

- **Grid:** Square grid, room-sized arenas (roughly 8×8 to 12×12).
- **Cover / elevation:** Soft cover and high ground modifiers (DOS2-lite), not full physics.
- **Terrain tags:** Hazardous, difficult, interactive (levers, barrels) on some rooms — especially Elites and Bosses.

### Abilities

- Each character has a **kit of 20+ possible abilities** in the content pool; a given character brings a **loadout subset** into a run (starting kit + unlocks).
- Abilities have: AP cost, range/shape, tags (melee, projectile, AoE, control, support), cooldowns or resource costs.
- **Orb sockets** on abilities are the PoE-inspired layer (see §6).

### Win / lose

- **Win room:** All enemies defeated (or objective complete for rare Event-combat hybrids).
- **Wipe:** If all party members are Downed/Dead, the run ends. Return to Home with partial meta rewards (Hades-style — exact % TBD).
- **Downed vs Dead:** Characters hit 0 HP become Downed; allies can revive at Rest or with items. Full Death (if used) is rarer and costs more to undo — **open question**.

## 5. Loot & equipment

### Feel target

Diablo-like **power spikes from gear**, but filtered through turn-based identity: items should change *what you do on your turn*, not only +% damage.

### Item types

- Weapons, armor pieces, accessories
- Consumables (shared inventory)
- **Ability Orbs** (socketables — see §6)
- Materials / currency for shops and crafting (crafting scope TBD; shops first)

### Rarity

`Common → Magic → Rare → Legendary` (names flexible)

Higher rarities add more affixes and, for Legendary, unique effects that enable new tactics (extra AP on kill, orb socket rules, aura-like party effects).

### Drop sources

| Source | Expectation |
| --- | --- |
| Combat | Small chance of gear; materials common |
| Elite | Guaranteed Rare+ roll |
| Boss | Guaranteed Legendary candidate + currency |
| Shop | Buy gear/orbs/consumables |
| Event | Branching rewards, sometimes cursed |

### Inventory rules

- Shared bag with a soft capacity (weight or slots).
- Equip/unequip freely outside combat; limited or banned mid-combat except quick-slots.
- Compare tooltips emphasize **AP interactions** and **orb compatibility**, not only DPS.

## 6. Ability orbs (PoE-inspired combos)

### Concept

Abilities have **sockets**. Orbs socket into abilities and modify them — support gems, in spirit.

Examples of orb roles (illustrative, not final content):

| Orb | Effect on host ability |
| --- | --- |
| Echo | Repeat at 50% power next turn |
| Widen | Expand AoE shape |
| Chain | Jump to a second target |
| Bloodprice | Lower AP cost; pay HP |
| Synapse | If previous ability shared a tag, gain bonus |
| Anchor | Leave a zone; next ally ability detonates it |

### Linking / combos

- Orbs can **link** when socketed on abilities that share tags or when a “Link” orb bridges two abilities on the same character.
- Combo fantasy: set up with Ability A (places a mark/zone), pay off with Ability B (consumes it) — orbs amplify either half.
- Party combos: some orbs read **ally** tags (e.g. “when an ally applies Bleed, your next hit consumes it”).

### Acquisition

- Drops, shops, Events, level-up offerings.
- Socketing/resocketing free at Rest and Home; limited mid-path (or paid with currency).

### Design guardrails

- Orbs must be readable in one tooltip line for the main effect.
- No infinite loops without a hard cap.
- Prefer orbs that create **turn decisions**, not passive +% only.

## 7. Run structure (rooms)

### Path map

Slay the Spire–style branching: after each room, 2–3 exits with visible room types (and sometimes fogged rewards).

### Room types

| Type | Purpose | Design notes |
| --- | --- | --- |
| **Combat** | Standard fight + light loot | Bread and butter; teaches enemy packs |
| **Elite** | Harder fight, better loot | Telegraphed danger; optional path risk |
| **Boss** | Act / run climax | Unique arena + mechanics; ends standard run |
| **Rest** | Heal, socket orbs, maybe train | Opportunity cost vs more loot rooms |
| **Shop** | Spend run currency | Stock refreshes per shop; rarity biased by depth |
| **Event** | Narrative / choice node | Risk, reward, character moments; may start combat |

### Depth

- A standard run has **N rooms** culminating in a Boss (exact N TBD; target a complete run in one sitting).
- Optional mini-boss or “guardian” elite before the Boss on some paths.

### After the Boss

1. Victory screen → loot → **Return Home** (default).
2. Or choose **Endless** continuation (if unlocked / mode selected).

## 8. Progression layers

### In-run (StS / Diablo)

- Path choices
- Loot & orb socketing
- Character XP / level-ups
- Shop purchases
- Temporary Event modifiers

### Between runs — Home (Hades)

Home is the hub between expeditions.

**Home activities (draft):**

- Review party roster / unlock new characters
- Permanent upgrades (meta currency from runs)
- Cosmetic / lore boards (later)
- Start Standard or Endless run

**Meta currency:** Earned from depth reached, elites/bosses, and challenges. Spent on unlocks that expand *what can appear* (orbs, item pools, events, starting kits) rather than only raw +damage — keeps runs feeling different.

### Endless

- Escalating enemy modifiers and loot quality
- Periodic “boss checkpoints” with optional extract
- Leaderboards / personal best depth (optional)

## 9. Economy (run)

- **Gold** (or named currency): shops, some Event bribes, Rest services.
- **Materials:** orb upgrades / rarity bumps (if crafting exists later).
- Gold sinks must matter by mid-run so shops are decisions, not auto-buys.

## 10. UX pillars

- Combat UI always shows: turn order, selected unit AP, ability range preview, orb-modified ability text.
- Path map always shows room type icons; reward hints where fair.
- Inventory is party-wide with character filter tabs.
- One-screen “build summary” per character: gear + socketed abilities.

## 11. Content scope for vertical slice

Ship a playable loop with:

1. 4 characters (or 2 if staffing is tight) with distinct kits
2. ~20 abilities in pool; ~8–12 orbs
3. Room types: Combat, Elite, Rest, Shop, Boss (Event can be thin)
4. One biome / act
5. Home with 2–3 meta unlocks
6. Shared inventory + equip flow
7. XP / level-up offering

## 12. Non-goals (v1)

- Full multiplayer / co-op
- Real-time combat hybrid
- PoE-scale passive tree
- Open-world exploration between rooms
- Deep crafting bench (shops + sockets first)
- Voice-acted CRPG narrative

## 13. Open questions

Decisions needed next; do not invent final numbers until playtested.

1. Party size: **4 or 3**?
2. Grid size and AP economy (move cost, attack cost baseline)?
3. Downed-only vs permanent death in a run?
4. Do character levels **fully reset** at Home, or is there a soft meta level?
5. Ability loadout: fixed class kits vs draft-at-start vs unlock-into-run only?
6. Theme / setting / tone (grimdark, mythic, pulp)?
7. Camera: 45° tactical vs top-down?
8. Endless entry: post-boss only, or separate mode from Home?
9. Orb socket counts per ability by rarity/level?
10. Working title → real title?

## 14. Glossary

| Term | Meaning |
| --- | --- |
| **Home** | Hub between runs; meta progression |
| **Room** | One node on the path map |
| **Run** | One expedition from Home until return or wipe |
| **Orb** | Socketable modifier for an ability |
| **Shared inventory** | Party-wide stash for unequipped items & consumables |
| **Endless** | Post-boss or alternate mode with escalating depth |
