# Factory config: TAC

These are the Tactics Dungeon Crawler values for the workflow in [`software-factory.md`](software-factory.md).

| Field | Value |
| --- | --- |
| Factory | `on` |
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

The factory is on. Travis turned it on. This file is the durable start record. Do not wait for Travis to repeat that command in the current session. Agents must not turn the factory off.

## Current TAC board

TAC has these statuses:

- `Backlog`
- `To Do`
- `Plan`
- `Implement`
- `Review`
- `Done`
- `In Progress`

`Test` is gone. `In Progress` remains as a leftover global status. The factory does not use it. See [`factory-setup.md`](factory-setup.md).

## Useful JQL

Pull candidates:

```text
project = TAC AND status = "To Do" AND issuetype in (Story, Bug, Task) AND (Flagged is EMPTY OR Flagged != Impediment) ORDER BY Rank ASC
```

`Flagged != Impediment` alone matches no unflagged TAC issues, because Jira treats an empty Flagged field as neither equal nor unequal to `Impediment`.

A ticket is unblocked when every `is blocked by` issue is Done.

Flagged work:

```text
project = TAC AND Flagged = Impediment
```
