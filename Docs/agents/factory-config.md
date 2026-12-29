# Factory config

Each Unity game repo keeps a small factory config. The workflow in [`software-factory.md`](software-factory.md) stays the same. Only these values change.

## Required fields

| Field | Meaning |
| --- | --- |
| Factory | `on` or `off`. This is the durable start record for that repo |
| Jira site | Atlassian site URL |
| Jira project key | Project the factory reads and writes |
| Jira board | Board URL or id |
| Issue key prefix | Example: `TAC-<number>` |
| GitHub repo | `owner/name` |
| Default branch | Usually `main` |
| Integration branch | Optional. Used only when a Plan names one |
| Status: Backlog | Populate-only intake |
| Status: To Do | Factory pull source |
| Status: Plan | Refinement and Plan approval on the Jira ticket |
| Status: Implement | Test-first build |
| Status: Review | Human review and merge |
| Status: Done | After the PR merges |
| Flag field | Jira Flagged / Impediment |
| Claim marker | Text the dispatcher writes when it claims a ticket |
| Poll interval | Backup poll, currently 15 minutes |
| Notify path | Jira comment plus Cloud Agent URL. Discord later is extra |

## Porting to another repo

1. Copy [`software-factory.md`](software-factory.md), this file, [`factory-setup.md`](factory-setup.md), and [`automations/`](automations/).
2. Write a repo-specific config beside the TAC example in [`factory-config.tac.md`](factory-config.tac.md). TAC's factory is retired; that file is a historical TAC example, not a live TAC start record.
3. Point [`issue-tracker.md`](issue-tracker.md) at that repo's Jira project.
4. Vendor the same skills into `.agents/skills/`.
5. Align the Jira workflow to Backlog, To Do, Plan, Implement, Review, Done.
6. Create the Jira webhook automation and the Cursor Automations from [`automations/`](automations/).
7. Leave a new repo's factory off until the owner says to turn it on. Record `on` or `off` in that repo's config so later agents do not wait for a fresh verbal confirmation.

Current target projects:

- TAC: Tactics Dungeon Crawler (factory retired under TAC-110)
- APR: Action Platformer Roguelite
- AR: ActionRoguelite
- RB: RogueliteBattler
