# Done automation

> **Retired for TAC (TAC-110, 2026-12-28).** TAC's software factory is off. Do not run this prompt for TAC.

Trigger this Cursor Automation on GitHub pull request merged.

```text
A factory pull request was merged.

Read Docs/agents/software-factory.md and Docs/agents/factory-config.tac.md.

Find the Jira ticket for this PR from the branch name, PR body, or ticket comments.

If the merged PR is a Plan-only change, or it only changes `.scratch/` Plan files, comment that merge on the ticket and do not move the ticket to Done.

If the ticket is not in Review, do not move it to Done.

If the PR merged to the ticket's named target branch and the ticket is in Review, comment the merge on the ticket and move the ticket to Done.

If the merged PR was an integration branch merging to main, do not mass-move tickets. Those tickets should already be Done from their own PR merges. Comment the integration merge on the relevant tickets if that helps the human.

Do not merge anything. Human merge already happened.
```
