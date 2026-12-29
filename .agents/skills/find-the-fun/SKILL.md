---
name: find-the-fun
description: >-
  Audits a game, prototype, mechanic, or loop for indicators of the intended
  experience and barriers to it, then presents the findings as a visual HTML
  report. Use when the user asks to find the fun, audit a prototype, review a
  core loop, inspect dominant strategies, or evaluate whether a mechanic
  creates tension, agency, or replay.
---

# Find the Fun

Audit the target game, prototype, mechanic, or loop. You cannot experience fun. Do not claim that something is fun, unfun, polished, or "has potential." Look for **indicators** that an intended experience can happen, and **barriers** that make it unlikely. Every finding is a hypothesis a human still has to play.

Do not give generic praise. Do not invent a new game. Do not treat missing juice as proof the idea is dead.

If the target repo has `GLOSSARY.md`, use those terms. If a design doc exists, read it before judging the loop.

## Process

### 1. Pin the target and the evidence

Decide what is being audited, and what you can actually inspect:

- Description or design doc
- Code, data, and numbers
- Video or play session notes
- Playable build

If the user named a mechanic, loop, scene, or doc, take that. If they only said "this game" or "this prototype," audit the shortest complete loop the current build or docs actually support.

State what you did not inspect. Do not pretend you watched a session you did not watch.

### 2. Run the audit

Work in this order.

1. **Intended experience.** Who is playing, what they spend most of their time doing, and which experience this is trying to sell. Use only the aesthetics that apply: Sensation, Fantasy, Narrative, Challenge, Fellowship, Discovery, Expression, Submission.
2. **Shortest complete loop.** Verb → decision → consequence → next decision. Use the real cycle length of this game. A long turn can still be tight. A short loop can still be empty.
3. **Indicators** on that loop. Mark each present, weak, or blocked, with evidence:
   - Readable loop: the player can name the next useful action
   - Agency: different legal choices change the outcome
   - Stakes: a mistake costs something the player cares about
   - Tension: the player must choose without complete safety
   - Mastery: better play produces better results
   - Fair surprise: the system can surprise without feeling arbitrary
   - Repeat pull: the loop wants another cycle, not just a first clear
   - Identity: the player can tell what kind of actor they are being
4. **Barriers.** Flag any that apply, with evidence:
   - Dead time: waiting, menus, or extra inputs between decisions
   - Unreadable state: the player cannot tell what happened, why, or what they can do next
   - Dominant strategy: one tactic makes the others pointless
   - Safe = optimal: the best play is also the least interesting play
   - Blind punishment: failure without enough information to have chosen otherwise
   - False choice: options exist, but only one is ever correct
   - Loop leak: the interesting verb is rare; the common verb is chores
   - Trapped recovery: a bad choice leaves the player unable to act or recover
5. **Worst-case playstyles.** Simulate players who will not cooperate with the intended loop. For each: what they do, what the system rewards, and whether that play still contains the intended decisions.
   - First-timer: What is unclear on first contact? What do they do because the intended verb is hidden?
   - Turtle: What happens if they always take the safest legal action? If that is also optimal, tension is gone.
   - Optimizer: What do the current rules and numbers actually reward? Which action, position, build, or resource invalidates the rest?
   - Skipper: What intended system can they ignore and still succeed? If a system is optional in practice, it is not part of the loop yet.
   - Cheeser: What stall, exploit, AI hole, or rules gap ends the challenge without the intended decisions?
   - Speed player: What can they skip, mash, or auto-resolve? What does that reveal about dead time?
   - Confused recoverer: After a bad choice, can they still act, or does the game trap them?
6. **The decision that should matter.** What choice is supposed to be interesting? Does any playstyle still have to make it?
7. **Feel as readability.** Missing anticipation, impact, audio, camera, or immediate state change is a barrier to reading the loop.
8. **Prescription last.** One cut. Three cheap experiments. Each experiment tests one hypothesis and has a pass/fail a human could see in play.

A target is in trouble when the turtle, optimizer, and skipper all succeed the same way.

Separate **intended**, **implemented**, and **played**. Flavor text loses to rules, numbers, and what a player would actually do.

### 3. Present the audit as an HTML report

Write a self-contained HTML file to the OS temp directory so nothing lands in the repo. Resolve the temp dir from `$TMPDIR`, falling back to `/tmp` (or `%TEMP%` on Windows), and write to `<tmpdir>/find-the-fun-<timestamp>.html` so each run gets a fresh file. Open it for the user (`xdg-open <path>` on Linux, `open <path>` on macOS, `start <path>` on Windows) and tell them the absolute path.

The report uses **Tailwind via CDN** for layout and styling, and **Mermaid via CDN** for loop, decision, and playstyle flow. Mix Mermaid with hand-crafted CSS/SVG visuals. Be visual. The diagrams carry the weight.

See [HTML-REPORT.md](HTML-REPORT.md) for the scaffold, card shapes, diagram patterns, and tone.

Do not dump the full audit into chat. After the file is written, give the path, the main finding in one or two sentences, and ask: "Which finding or experiment would you like to explore?"

### 4. Follow-up

Once the user picks a finding or experiment, stay on that item. Tighten the hypothesis, name the smallest playtest, and say what result would kill the finding. Do not expand into a redesign unless they ask.
