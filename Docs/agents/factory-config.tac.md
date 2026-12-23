# Factory config: TAC

These are the Tactics Dungeon Crawler values for the workflow in [`software-factory.md`](software-factory.md).

| Field | Value |
| --- | --- |
| Jira site | `https://frenchtr.atlassian.net` |
| Jira project key | `TAC` |
| Jira board | [TAC board 73](https://frenchtr.atlassian.net/jira/software/projects/TAC/boards/73) |
| Issue key prefix | `TAC-<number>` |
| GitHub repo | `frenchtr/TacticsDungeonCrawler` |
| Default branch | `main` |
| Integration branch | Named by the Plan when related tickets must be tested together. No permanent `integration` branch exists today. Pull requests into an integration branch do not run CI. Merging that branch into `main` does. |
| Status: Backlog | `Backlog` |
| Status: To Do | `To Do` |
| Status: Plan | `Plan` |
| Status: Implement | `Implement` |
| Status: Review | `Review` |
| Status: Done | `Done` |
| Flag field | `customfield_10021` / `Flagged = Impediment` |
| Claim marker | `Factory claim:` |
| Poll interval | 15 minutes |
| Notify path | Jira comment plus Cloud Agent URL |

## Current TAC board, before cutover

As of this writing, TAC still has these statuses:

- `To Do`
- `In Progress`
- `Plan`
- `Test`
- `Review`
- `Done`

The factory workflow needs `Backlog` and `Implement`, and it needs `In Progress` and `Test` removed. See [`factory-setup.md`](factory-setup.md).

## Useful JQL

Pull candidates:

```text
project = TAC AND status = "To Do" AND issuetype in (Story, Bug, Task) AND Flagged != Impediment ORDER BY Rank ASC
```

A ticket is unblocked when every `is blocked by` issue is Done.

Flagged work:

```text
project = TAC AND Flagged = Impediment
```
