# Event Storming — MVP Domain

**Scope:** MVP prototype only (`Docs/MVP.md`).  
**Style:** Big-picture storm → aggregates → ubiquitous language.  
**Not code.** Terms here are the words we use in design, UI, and later C#.

Legend:

| Color (classic) | Meaning |
| --- | --- |
| Orange | Domain **Event** (past tense — something happened) |
| Blue | **Command** (intent) |
| Yellow | **Aggregate / Entity** |
| Pink | **Policy** (whenever → then) |
| Lilac | **Actor** |
| Green | **Read model / UI** |
| Red | **Hotspot** (unclear or contested term) |

---

## 1. Actors

| Actor | Role in the domain |
| --- | --- |
| **Player** | Issues all run and combat intents |
| **Turn Clock** | Advances initiative; grants turns (system actor) |
| **Encounter Director** | Spawns foes, ends encounter on wipe/clear (system) |
| **Path** | Offers room choices; admits the party into a room (system) |

---

## 2. Domain events (timeline of one run)

Grouped by phase. Events are the facts the domain cares about.

### Home → Run

1. `RunStarted`
2. `PartyAssembled` *(MVP: always the three fixed heroes)*
3. `PathRevealed`

### Path / Rooms

4. `RoomChoicesOffered`
5. `RoomSelected`
6. `RoomEntered`
7. `RoomResolved` *(generic completion; specialize below)*

**By room kind:**

| Room | Notable events |
| --- | --- |
| Combat / Boss | `EncounterStarted` → … → `EncounterWon` / `EncounterLost` → `LootGranted` |
| Rest | `RestOpened` → `PartyHealed` / `HeroRevived` / `OrbSocketed` / `OrbUnsocketed` → `RestCompleted` |
| Shop | `ShopOpened` → `ItemPurchased` / `PurchaseRejected` → `ShopClosed` |

### Encounter (combat)

8. `EncounterStarted`
9. `InitiativeOrdered`
10. `TurnStarted`
11. `HeroMoved` / `EnemyMoved`
12. `BasicAttackResolved`
13. `AbilityResolved` *(includes orb-modified behavior)*
14. `DamageApplied`
15. `HealingApplied`
16. `StatusApplied` / `StatusExpired` *(Root/Slow/Mark — keep thin)*
17. `ActionPointsSpent`
18. `TurnEnded`
19. `HeroDowned` / `EnemyDefeated`
20. `EncounterWon` / `EncounterLost`
21. `RunFailed` *(policy from EncounterLost when wipe)*

### Loot & inventory

22. `GoldGained`
23. `ItemDropped`
24. `ItemLooted` *(taken into Stash)*
25. `ItemEquipped` / `ItemUnequipped`
26. `ConsumableUsed`

### Orbs

27. `OrbAcquired`
28. `OrbSocketed`
29. `OrbUnsocketed`
30. `AbilityModified` *(read-model/fact after socket — optional as derived)*

### Progression (thin MVP)

31. `LevelOfferingPresented` *(at most once)*
32. `LevelChoiceAccepted`

### Run end

33. `BossDefeated`
34. `RunWon`
35. `ReturnedHome`

---

## 3. Commands → events (happy paths)

| Actor | Command | Aggregate | Resulting events |
| --- | --- | --- | --- |
| Player | `StartRun` | Run | `RunStarted`, `PartyAssembled`, `PathRevealed` |
| Player | `SelectRoom` | Path / Run | `RoomSelected`, `RoomEntered` |
| Player | `MoveHero` | Encounter | `HeroMoved`, `ActionPointsSpent` |
| Player | `BasicAttack` | Encounter | `BasicAttackResolved`, `DamageApplied`, … |
| Player | `UseAbility` | Encounter | `AbilityResolved`, `DamageApplied` / `HealingApplied` / `StatusApplied`, `ActionPointsSpent` |
| Player | `UseConsumable` | Encounter or Party | `ConsumableUsed`, `HealingApplied` |
| Player | `EndTurn` | Encounter | `TurnEnded` → (policy) `TurnStarted` |
| Player | `CollectLoot` | Stash | `ItemLooted`, `GoldGained` |
| Player | `EquipItem` | Hero + Stash | `ItemEquipped`, `ItemUnequipped`? |
| Player | `SocketOrb` | Hero (Ability) | `OrbSocketed`, `AbilityModified` |
| Player | `UnsocketOrb` | Hero (Ability) | `OrbUnsocketed`, `AbilityModified` |
| Player | `HealAtRest` | Party | `PartyHealed` |
| Player | `ReviveHero` | Party | `HeroRevived` |
| Player | `BuyItem` | Shop + Stash | `ItemPurchased` or `PurchaseRejected` |
| Player | `LeaveRest` / `LeaveShop` | Run | `RestCompleted` / `ShopClosed`, then path continues |
| Player | `AcceptLevelChoice` | Hero | `LevelChoiceAccepted` |
| Turn Clock | `AdvanceTurn` | Encounter | `TurnStarted` |
| Encounter Director | `SpawnEncounter` | Encounter | `EncounterStarted`, `InitiativeOrdered` |
| Encounter Director | `ResolveEncounter` | Encounter | `EncounterWon` / `EncounterLost` |

---

## 4. Aggregates & entities (yellow)

Consistency boundaries for the MVP — keep few.

### Run *(aggregate root)*
Owns the expedition as a whole.

- **Contains / refs:** Party, Path, Stash (gold + unequipped), current Room
- **Invariants:** one active room at a time; run is `InProgress` | `Won` | `Failed`
- **Commands:** `StartRun`, room transitions, end run

### Party
- **Contains:** Heroes (3)
- **Invariants:** wipe if all heroes Downed during an encounter resolution

### Hero *(entity inside Party, or own aggregate if equip/socket gets hot)*
- Stats: HP, AP, Speed, Downed?
- Loadout: Abilities, equipped Weapon, equipped Armor
- Sockets: at most one Orb per Ability (MVP)

### Ability *(entity / value on Hero)*
- Definition id, AP cost, shape/range tags
- Optional socketed Orb

### Orb *(entity in Stash or socketed on Ability)*
- Kind: Widen | Chain | Bloodprice
- Location: Stash **or** socketed (not both)

### Stash *(shared inventory)*
- Gold
- Unequipped Items
- Unsocketed Orbs
- Consumables (Potion stack)

### Item
- Slot: Weapon | Armor
- Rarity: Common | Magic
- Affixes (thin)

### Path
- Nodes / edges for the fixed spine + one branch
- Current node; offered exits

### Room *(value or entity while active)*
- Kind: Combat | Rest | Shop | Boss
- State: Entered → Resolved

### Encounter *(aggregate root — combat session)*
- Participants: Heroes + Enemies on a Board
- Initiative order, active turn, AP remaining
- **Invariants:** only the active unit acts; AP cannot go negative

### Board
- Grid cells, unit positions
- Occupancy: one unit per cell (MVP assumption)

### Enemy *(entity in Encounter)*
- HP, Speed, AP/AI script (simple)

### Shop *(transient aggregate while room active)*
- Stock lines, prices
- **Invariant:** cannot buy without enough Gold

### RestSite *(transient)*
- Allows heal / revive / socket while room active

---

## 5. Policies (pink — whenever → then)

| When | Then |
| --- | --- |
| `RoomEntered` and kind is Combat/Boss | `SpawnEncounter` |
| `EncounterWon` | `LootGranted` / offer collect → eventually `RoomResolved` |
| `EncounterLost` (all Downed) | `RunFailed` → `ReturnedHome` |
| `TurnEnded` | `AdvanceTurn` → `TurnStarted` (next in initiative) |
| Active unit has 0 AP and no legal acts | suggest / auto `TurnEnded` (UI policy — hotspot) |
| `BossDefeated` | `RunWon` → `ReturnedHome` |
| `RoomResolved` | `RoomChoicesOffered` or auto-advance if single exit |
| `OrbSocketed` | ability resolution uses orb rules |
| `ItemEquipped` | previous item in slot returns to Stash |
| `HeroDowned` | hero skips turns until revived; removed from initiative or flagged |

---

## 6. Read models / UI (green)

| Read model | Shows |
| --- | --- |
| **Path Map** | Current room, exits, room kinds |
| **Initiative Bar** | Turn order, whose turn |
| **Board View** | Grid, units, range ghosts |
| **Hero Sheet** | HP, AP, abilities + socketed orbs, gear |
| **Stash Panel** | Gold, items, orbs, potions |
| **Shop Panel** | Stock + affordability |
| **Rest Panel** | Heal / revive / socket actions |
| **Loot Popup** | Drops after encounter |
| **Run Summary** | Won/Failed, brief loot |

---

## 7. Bounded contexts (lightweight)

For MVP we implement as modules, not microservices.

| Context | Responsibility | Owns |
| --- | --- | --- |
| **Run** | Expedition lifecycle, path, room flow | Run, Path, Room |
| **Party** | Heroes, stash, equip, socket out of combat | Party, Hero, Stash, Item, Orb |
| **Encounter** | Turns, board, damage, downed | Encounter, Board, Enemy |
| **Commerce** | Shop stock & purchases | Shop |
| **Catalog** *(pure data)* | Ability defs, orb defs, item defs, enemy defs | Definitions only |

**Upstream:** Catalog → everyone (read-only defs).  
**Encounter** should not own persistent loot; it emits `LootGranted` for Run/Party to apply.

---

## 8. Ubiquitous language glossary

Preferred term first. Avoid synonyms in code and UI.

| Term | Meaning | Avoid saying |
| --- | --- | --- |
| **Home** | Hub outside a run (stub in MVP) | Town, Hub, Base (pick one later — Home for now) |
| **Run** | One expedition from Start until Won/Failed | Campaign, Adventure, Session |
| **Party** | The three heroes as a group | Squad, Team |
| **Hero** | Player-controlled combatant | Character, Unit (Unit = either Hero or Enemy) |
| **Enemy** | Foe in an encounter | Monster (ok flavor; Enemy in rules) |
| **Unit** | Hero or Enemy on the board | — |
| **Room** | One node on the path | Stage, Level, Scene |
| **Path** | Graph of rooms + current position | Map (UI may say Path Map) |
| **Encounter** | A combat instance inside a Combat/Boss room | Fight, Battle (flavor OK; Encounter in rules) |
| **Board** | The grid for an encounter | Arena, Field |
| **Cell** | One square on the board | Tile (Tile OK if we standardize — **Cell** preferred) |
| **Initiative** | Turn order by Speed | Timeline |
| **Turn** | One unit’s action window | Round (Round = full cycle through initiative — define if needed) |
| **Action Points (AP)** | Spendable resource on a turn | Energy, Mana (Mana reserved if we add a second resource later) |
| **Ability** | Named hero action with cost/shape | Skill, Spell, Power |
| **Basic Attack** | Default attack, not an Ability card | Auto-attack |
| **Orb** | Socketable modifier on an Ability | Gem, Rune, Support |
| **Socket** | Slot on an Ability that holds one Orb | Link (PoE word — avoid until we add linking) |
| **Stash** | Shared unequipped inventory + gold + potions | Inventory, Bag (UI: Stash) |
| **Item** | Equippable gear (Weapon / Armor) | Equipment (Equipment = collective) |
| **Rarity** | Common \| Magic (MVP) | Quality, Tier |
| **Gold** | Run currency | Coin, Money |
| **Shop** | Room/vendor where Gold buys stock | Merchant (flavor) |
| **Rest** | Room for heal / revive / socket | Camp, Fire |
| **Downed** | 0 HP state; not acting; revivable at Rest | Dead, Unconscious |
| **Wipe** | All heroes Downed → run fails | Game over (UI) |
| **Loot** | Gold/items/orbs granted after an encounter | Drops (verb: drop; noun: Loot) |
| **Boss** | Final room’s special enemy / encounter | — |
| **Level Offering** | Single mid-run choice that improves a hero | Level-up UI, Reward draft |

---

## 9. Hotspots (red — decide before coding)

1. **Hero vs Character vs Unit** — Proposal: Hero (party), Enemy (foe), Unit (either on board).
2. **Tile vs Cell** — Proposal: **Cell** in domain; “tile” only if art pipeline needs it.
3. **Round vs Turn** — Proposal: Turn = one unit; Round = optional later; don’t use Round in MVP UI.
4. **Inventory vs Stash** — Proposal: **Stash** for shared bag; no per-hero bags.
5. **Skill vs Ability** — Proposal: **Ability** everywhere.
6. **Gem/Rune vs Orb** — Proposal: **Orb** (matches design docs).
7. **When is loot applied?** — Auto into Stash vs Loot Popup confirm? Affects `ItemLooted` timing.
8. **Is Encounter an aggregate separate from Run?** — Proposal: **yes**; Run stays coarse, Encounter is hot write model during combat.
9. **Socket only at Rest?** — MVP yes; hotspot if Shop/path also allows.
10. **Downed heroes on the board** — Occupy a Cell or removed? Affects movement rules.

---

## 10. Event flow sketch (ASCII storm)

```
[Player] StartRun
    → RunStarted → PartyAssembled → PathRevealed
        → RoomChoicesOffered
[Player] SelectRoom
    → RoomSelected → RoomEntered
         │
         ├─ Combat/Boss ─► EncounterStarted → InitiativeOrdered
         │                    ↕ TurnStarted / actions / TurnEnded
         │                 EncounterWon → LootGranted → RoomResolved
         │                 EncounterLost → RunFailed → ReturnedHome
         │
         ├─ Rest ─► RestOpened → (Heal/Revive/Socket)* → RestCompleted → RoomResolved
         │
         └─ Shop ─► ShopOpened → ItemPurchased* → ShopClosed → RoomResolved

RoomResolved → RoomChoicesOffered | (Boss path) BossDefeated → RunWon → ReturnedHome
```

---

## 11. Next after this storm

1. Resolve hotspots §9 (especially loot confirm + Downed occupancy).  
2. Freeze glossary §8 into code namespaces / ScriptableObject names.  
3. Optional: command/event stubs as empty C# types matching these names — no behavior yet.
