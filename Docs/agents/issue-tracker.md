# Issue tracker: Jira

Issues and specs for this repo live in Jira, not GitHub Issues.

- **Site**: `https://frenchtr.atlassian.net`
- **Project**: `TAC`
- **Board**: [TAC board 73](https://frenchtr.atlassian.net/jira/software/projects/TAC/boards/73)
- **Issue keys**: `TAC-<number>`

Use Jira for all tracker operations. Prefer the Atlassian MCP tools or `acli` when they are available. If neither is available, stop and tell the user what is missing rather than filing the work in GitHub Issues or `.scratch/`.

`.scratch/` holds local drafts only. See `.scratch/README.md`.

The TAC software factory is retired and superseded by the TAC bot studio. Producer coordinates the studio. Work now flows through the studio's agents. Jira TAC (board 73) is the tracker. Producer moves every ticket through the workflow, including to Done. No other agent transitions or closes a ticket. To request a move, send Producer the ticket, the requested stage, and the evidence. Travis's Review is the only human gate before merge to `main`. The retired factory config is in [`factory-config.tac.md`](factory-config.tac.md) (`Factory` is `off`).

## Workflow statuses

The studio workflow is:

`Backlog` -> `To Do` -> `Plan` -> `Implement` -> `Review` -> `Done`

- **Backlog**: work that Producer has not yet scheduled.
- **To Do**: work ready for Producer to assign.
- **Plan**: refinement and Plan approval on the Jira ticket. The maturity tier is set on the ticket, and QA Lead's helpers write the test plan. The Plan is a Jira comment. Do not commit the Plan or open a pull request during Plan. Moving to Implement is approval.
- **Implement**: test-first build. Automated tests are written and run here.
- **Review**: Travis's Review is the only human gate before merge to `main`.
- **Done**: after the PR merges, Producer moves the ticket to Done.

The live TAC board has `Backlog`, `To Do`, `Plan`, `Implement`, `Review`, and `Done`. `In Progress` may still appear on leftover issues. Do not invent statuses. See [`factory-setup.md`](factory-setup.md).

## Tracks and QA gate

| Track | Ticket flow | QA |
| --- | --- | --- |
| Feature, including graduated prototypes | Plan, then Implement | Test plan and QA verdict |
| Content (`content`) | Straight from To Do to Implement | Reusable content checklist, full CI, and data validation |
| Tuning (`tuning`) | Straight from To Do to Implement | No QA unless escalated; full CI, data validation, and regression tests |
| Prototype (`prototype`) | Own branch; never merges to `main` | No QA; the builder confirms it is playable |

A new feature without a track label follows the Feature track. Feature, content, and tuning PRs declare a Door and a Blast Radius. For features, a one-way door, a wide blast radius (combat rules, save data, core loop, multiple systems), Trunk work, or a diff that touches Trunk must pass QA before Producer moves the ticket to Review. A failed content checklist also blocks Review. A two-way door with a narrow blast radius goes to Review once agent review is done and CI is green, and QA verifies features in parallel. QA may escalate a ticket but never downgrade one. Follow [Testing Standards](../rules/testing-standards.md#qa-gate) for the [tracks](../rules/testing-standards.md#tracks), [maturity tiers](../rules/testing-standards.md#maturity-tiers), and the QA gate that Producer applies before moving a ticket to Review.

## Conventions

- **Create an issue**: create it in project `TAC`. Put the summary in the title and the full spec or ticket body in the description. During Plan, record the maturity tier, and QA Lead's helpers link the test plan on the work item. Engineering's Test Engineer writes and runs automated tests during Implement.
- **Read an issue**: fetch `TAC-<number>` with its summary, description, status, labels, assignee, Flagged state, links, and comments.
- **List issues**: search project `TAC`, defaulting to the board's open work. Useful JQL:
  - Open work: `project = TAC AND statusCategory != Done ORDER BY Rank ASC`
  - Flagged work: `project = TAC AND Flagged = Impediment`
  - Board: `project = TAC AND sprint in openSprints()` when the board is sprint-based; otherwise use the open-work query above.
- **Comment on an issue**: add a Jira comment on `TAC-<number>`. Handoffs, Plans, conflict notices, and Cloud Agent URLs belong in comments. The Plan comment is the Plan of record. Do not post `Factory claim:` comments.
- **Apply / remove labels**: add or remove the TAC label strings from `Docs/agents/triage-labels.md`. Keep exactly one category label (`bug` or `enhancement`) and one state label. Labels stay optional.
- **Flag**: use Jira Flagged / Impediment for blockers. Do not move the ticket to another column. Do not retry. Wait for the Flag to be cleared.
- **Parent / child**: use Jira parent or epic links when the project supports them. Otherwise put `Part of TAC-<parent>` at the top of the child description.
- **Blocking**: use Jira's "blocks" / "is blocked by" issue links. A ticket is unblocked when every blocker is in a Done-category status. If links are unavailable, put `Blocked by: TAC-<n>, TAC-<n>` at the top of the child description.

File issues only into `TAC` on `frenchtr.atlassian.net`. Never file this repo's work into GitHub Issues, `mattpocock/skills`, or another Jira project unless the user asks.

## Pull requests as a triage surface

**PRs as a request surface: no.** _(Set to `yes` if this repo treats external PRs as feature requests; `/triage` reads this flag.)_

GitHub pull requests on `frenchtr/TacticsDungeonCrawler` are code review, not the issue tracker. Do not treat them as TAC tickets unless this flag is later set to `yes`.

## When a skill says "publish to the issue tracker"

Create a Jira issue in project `TAC`. New tickets from Plan go to `Backlog`.

## When a skill says "fetch the relevant ticket"

Read `TAC-<number>` as in **Read an issue** above. If the user passes a board URL, issue URL, or key, resolve that Jira issue.

## Wayfinding operations

Used by `/wayfinder`. The **map** is a single Jira issue with **child** issues as tickets.

- **Map**: a `TAC` issue whose summary or labels mark it as the wayfinder map, holding the Notes / Decisions-so-far / Fog body.
- **Child ticket**: a `TAC` issue linked to the map as a child, sub-task, or `Part of TAC-<map>`. Record the ticket type (`research` / `prototype` / `grilling` / `task`) in labels or at the top of the description. Once claimed, assign the ticket to the driving dev.
- **Blocking**: see **Blocking** under Conventions.
- **Frontier query**: list the map's open children with no assignee and no open blocker, in board rank order; the first wins.
- **Claim**: assign the issue to the current user, the session's first write.
- **Resolve**: comment the answer, add a context pointer (gist + link) under the map's `## Decisions so far` heading, and ask Producer to close the issue.
