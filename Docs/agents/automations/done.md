# Done automation

Trigger this Cursor Automation on GitHub pull request merged.

```text
A factory pull request was merged.

Read Docs/agents/software-factory.md and Docs/agents/factory-config.tac.md.

Find the Jira ticket for this PR from the branch name, PR body, or ticket comments.

If the PR merged to the ticket's named target branch, comment the merge on the ticket and move the ticket to Done.

If the merged PR was an integration branch merging to main, do not mass-move tickets. Those tickets should already be Done from their own PR merges. Comment the integration merge on the relevant tickets if that helps the human.

Do not merge anything. Human merge already happened.
```
