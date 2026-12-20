# Experience and Craft

## Purpose

Your job is to design an experience for both players and developers. The end product is important, and so is the process of building it.

Ship working behavior that a player can read in play and a developer can author, debug, and extend. Engineering quality still matters. It is not the only quality that matters.

## Before Changing Behavior

Before implementing a feature, bugfix, or presentation change, name in one or two sentences:

- Who this is for: a player in combat, a developer authoring or debugging, or both.
- What they should be able to see, decide, or do afterward.
- What would make the change feel broken, confusing, or expensive to iterate on.

Keep this short for a narrow bugfix or refactor. Do not invent mechanics, screens, systems, or polish passes the request did not ask for.

## Player Experience

For anything the player sees, hears, waits on, or controls, check:

- Can they tell what happened, why it happened, and what they can do next?
- Are targeting, range, cost, cooldown, telegraph, and outcome readable on the board and HUD?
- Do timing, camera, VFX, audio, and input lock help the action, or hide it?
- Does a failure, cancel, or invalid action leave the player in a recoverable state?
- Can they understand party, enemy, and turn state without reading debug output?

A domain result is not done if the player cannot perceive it. Prefer the smallest change that makes the intended play moment clear.

Do not treat "the mechanic works" as a complete player experience. A tactics action that resolves correctly but cannot be aimed, confirmed, or understood is unfinished.

## Developer Experience

For anything a developer will author, debug, or extend, check:

- Can the next person find the owner, the data, and the scene or prefab wiring?
- Are authored values inspectable, named, and safe to tune without reading code?
- Does a missing dependency fail clearly in the editor or at startup?
- Does the change keep iteration cheap: enter play, tweak, replay, without a scavenger hunt?
- Are errors, invalid content, and rejected actions explained well enough to fix?

A correct implementation that is painful to author or debug is unfinished work. Prefer explicit Inspector fields, authored data, and clear failure messages over hidden defaults and silent fallbacks.

## Scope

Apply the player and developer checks that the change actually touches.

- A combat rule change should still consider how the result is shown and how the rule is authored.
- A HUD or camera change should still consider whether the player can act and recover.
- A data or tooling change should still consider whether a designer can tune it and a programmer can find it.
- A pure internal refactor should preserve existing player-facing behavior and leave the authoring path no worse.

Do not expand a request into unsolicited juice, new menus, extra frameworks, or a rewrite of unrelated systems. If the request is too narrow to deliver a readable play moment or a workable authoring path, say so and propose the smallest missing piece.

## When Qualities Conflict

When player experience, developer experience, and engineering goals conflict, prioritize:

1. Player-facing correctness and readability
2. Developer clarity and iteration cost
3. The engineering decision hierarchy in [Code Principles](code-principles.md)

Do not improve developer experience by adding frameworks the project does not need. Do not improve player experience by adding unsolicited effects. Raise the conflict and the smallest fix.

## Example: An Ability

An ability is not finished when `ActionSystem` returns the right damage.

For the player:

- The HUD shows the ability, its cost, and whether it can be used now.
- Targeting shows range, area, and who will be affected before confirm.
- The result is visible on the board: hit, miss, status, death, or a clear rejection.
- Cancel returns control without spending the action.

For the developer:

- Cost, range, targeting, and effects live in authored data that can be tuned in the Inspector or catalog.
- Missing presentation references fail clearly instead of producing a silent no-op.
- The next person can find the ability definition, the resolver, and the HUD binding without tracing the whole combat loop.

The goal is a playable, readable action and a change the team can keep iterating on. Completing only the domain calculation leaves both unfinished.
