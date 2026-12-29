# Factory config: TAC

> **Retired for TAC (TAC-110, 2026-12-28).** TAC's software factory is off. Do not follow this file as a live start record.

These were the Tactics Dungeon Crawler values for the retired workflow in [`software-factory.md`](software-factory.md). Other game repos still use [`factory-config.md`](factory-config.md) for their own configs.

| Field | Value |
| --- | --- |
| Factory | `off` |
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

TAC's factory is retired. It was turned off at cutover on 2026-12-28 under [TAC-110](https://frenchtr.atlassian.net/browse/TAC-110). Travis French authorized the change. The live Jira and Cursor factory automations were disabled outside this repo. Work now flows through the studio's agents. Jira TAC (board 73) remains the tracker. Travis's Review is the only human gate before merge to `main`.

Do not claim TAC tickets. Do not post `Factory claim:` comments.

## Current TAC board

TAC has these statuses:

- `Backlog`
- `To Do`
- `Plan`
- `Implement`
- `Review`
- `Done`
- `In Progress`

`Test` is gone. `In Progress` remains as a leftover global status. See [`factory-setup.md`](factory-setup.md).

## Useful JQL

Open work:

```text
project = TAC AND statusCategory != Done ORDER BY Rank ASC
```

Flagged work:

```text
project = TAC AND Flagged = Impediment
```
