# Issue tracker: Jira

Issues and specs for this repo live in Jira, not GitHub Issues.

- **Site**: `https://frenchtr.atlassian.net`
- **Project**: `TAC`
- **Board**: [TAC board 73](https://frenchtr.atlassian.net/jira/software/projects/TAC/boards/73)
- **Issue keys**: `TAC-<number>`

Use Jira for all tracker operations. Prefer the Atlassian MCP tools or `acli` when they are available. If neither is available, stop and tell the user what is missing rather than filing the work in GitHub Issues or `.scratch/`.

`.scratch/` holds local drafts only. See `.scratch/README.md`.

## Conventions

- **Create an issue**: create it in project `TAC`. Put the summary in the title and the full spec or ticket body in the description. During Plan, include the intended test cases in the work item. Do not write or run automated tests until the work item reaches Test.
- **Read an issue**: fetch `TAC-<number>` with its summary, description, status, labels, assignee, links, and comments.
- **List issues**: search project `TAC`, defaulting to the board's open work. Useful JQL:
  - Open work: `project = TAC AND statusCategory != Done ORDER BY Rank ASC`
  - Board: `project = TAC AND sprint in openSprints()` when the board is sprint-based; otherwise use the open-work query above.
- **Comment on an issue**: add a Jira comment on `TAC-<number>`.
- **Apply / remove labels**: add or remove the TAC label strings from `Docs/agents/triage-labels.md`. Keep exactly one category label (`bug` or `enhancement`) and one state label.
- **Transition**: move the issue through the TAC workflow statuses that match the work (start, block, done). Do not invent statuses.
- **Close**: comment with the outcome, then transition the issue to a Done-category status.
- **Parent / child**: use Jira parent, epic, or sub-task links when the project supports them. Otherwise put `Part of TAC-<parent>` at the top of the child description.
- **Blocking**: use Jira's "blocks" / "is blocked by" issue links. A ticket is unblocked when every blocker is in a Done-category status. If links are unavailable, put `Blocked by: TAC-<n>, TAC-<n>` at the top of the child description.

File issues only into `TAC` on `frenchtr.atlassian.net`. Never file this repo's work into GitHub Issues, `mattpocock/skills`, or another Jira project unless the user asks.

## Pull requests as a triage surface

**PRs as a request surface: no.** _(Set to `yes` if this repo treats external PRs as feature requests; `/triage` reads this flag.)_

GitHub pull requests on `frenchtr/TacticsDungeonCrawler` are code review, not the issue tracker. Do not treat them as TAC tickets unless this flag is later set to `yes`.

## When a skill says "publish to the issue tracker"

Create a Jira issue in project `TAC`.

## When a skill says "fetch the relevant ticket"

Read `TAC-<number>` as in **Read an issue** above. If the user passes a board URL, issue URL, or key, resolve that Jira issue.

## Wayfinding operations

Used by `/wayfinder`. The **map** is a single Jira issue with **child** issues as tickets.

- **Map**: a `TAC` issue whose summary or labels mark it as the wayfinder map, holding the Notes / Decisions-so-far / Fog body.
- **Child ticket**: a `TAC` issue linked to the map as a child, sub-task, or `Part of TAC-<map>`. Record the ticket type (`research` / `prototype` / `grilling` / `task`) in labels or at the top of the description. Once claimed, assign the ticket to the driving dev.
- **Blocking**: see **Blocking** under Conventions.
- **Frontier query**: list the map's open children with no assignee and no open blocker, in board rank order; the first wins.
- **Claim**: assign the issue to the current user, the session's first write.
- **Resolve**: comment the answer, transition the issue to Done, then add a context pointer (gist + link) under the map's `## Decisions so far` heading.
