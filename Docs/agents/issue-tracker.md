# Issue tracker: Jira

Issues and specs for this repo live in Jira, not GitHub Issues.

- **Site**: `https://frenchtr.atlassian.net`
- **Project**: `TAC`
- **Board**: [TAC board 73](https://frenchtr.atlassian.net/jira/software/projects/TAC/boards/73)
- **Issue keys**: `TAC-<number>`

Use Jira for all tracker operations. Prefer the Atlassian MCP tools or `acli` when they are available. If neither is available, stop and tell the user what is missing rather than filing the work in GitHub Issues or `.scratch/`.

`.scratch/` holds local drafts only. See `.scratch/README.md`.

The software factory workflow is in [`software-factory.md`](software-factory.md). TAC factory values are in [`factory-config.tac.md`](factory-config.tac.md). The factory is on. Treat that config as the durable start record. Do not wait for Travis to repeat the start command in the current session.

## Workflow statuses

The factory workflow is:

`Backlog` -> `To Do` -> `Plan` -> `Implement` -> `Review` -> `Done`

- **Backlog**: populate-only. The factory never pulls from here.
- **To Do**: factory pull source.
- **Plan**: refinement and Plan approval on the Jira ticket. The Plan is a Jira comment. Do not commit the Plan or open a pull request during Plan. Moving to Implement is approval.
- **Implement**: test-first build. Automated tests are written and run here.
- **Review**: human review, playtest, and merge.
- **Done**: after the PR merges.

The live TAC board has `Backlog`, `To Do`, `Plan`, `Implement`, `Review`, and `Done`. `In Progress` may still appear on leftover issues. Do not invent statuses. See [`factory-setup.md`](factory-setup.md).

## Conventions

- **Create an issue**: create it in project `TAC`. Put the summary in the title and the full spec or ticket body in the description. During Plan, include the intended test cases in the work item. Write and run automated tests during Implement.
- **Read an issue**: fetch `TAC-<number>` with its summary, description, status, labels, assignee, Flagged state, links, and comments.
- **List issues**: search project `TAC`, defaulting to the board's open work. Useful JQL:
  - Open work: `project = TAC AND statusCategory != Done ORDER BY Rank ASC`
  - Factory pull candidates: `project = TAC AND status = "To Do" AND issuetype in (Story, Bug, Task) AND (Flagged is EMPTY OR Flagged != Impediment) ORDER BY Rank ASC`
  - Flagged work: `project = TAC AND Flagged = Impediment`
  - Board: `project = TAC AND sprint in openSprints()` when the board is sprint-based; otherwise use the open-work query above.
- **Comment on an issue**: add a Jira comment on `TAC-<number>`. Factory claims, handoffs, Plans, conflict notices, and Cloud Agent URLs belong in comments. The Plan comment is the Plan of record.
- **Apply / remove labels**: add or remove the TAC label strings from `Docs/agents/triage-labels.md`. Keep exactly one category label (`bug` or `enhancement`) and one state label. Columns drive the factory. Labels stay optional.
- **Transition**: move the issue through the TAC workflow statuses that match the work. Do not invent statuses.
- **Flag**: use Jira Flagged / Impediment for blockers. Do not move the ticket to another column. Do not retry. Wait for the Flag to be cleared.
- **Close**: comment with the outcome, then transition the issue to a Done-category status. After a factory PR merges, the Done automation moves the ticket to Done.
- **Parent / child**: use Jira parent or epic links when the project supports them. Factory-created tickets are Story, Bug, or Task issues in Backlog, not Subtasks. Otherwise put `Part of TAC-<parent>` at the top of the child description.
- **Blocking**: use Jira's "blocks" / "is blocked by" issue links. A ticket is unblocked when every blocker is in a Done-category status. If links are unavailable, put `Blocked by: TAC-<n>, TAC-<n>` at the top of the child description.

File issues only into `TAC` on `frenchtr.atlassian.net`. Never file this repo's work into GitHub Issues, `mattpocock/skills`, or another Jira project unless the user asks.

## Pull requests as a triage surface

**PRs as a request surface: no.** _(Set to `yes` if this repo treats external PRs as feature requests; `/triage` reads this flag.)_

GitHub pull requests on `frenchtr/TacticsDungeonCrawler` are code review, not the issue tracker. Do not treat them as TAC tickets unless this flag is later set to `yes`.

## When a skill says "publish to the issue tracker"

Create a Jira issue in project `TAC`. Factory-created tickets from Plan go to `Backlog`.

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
