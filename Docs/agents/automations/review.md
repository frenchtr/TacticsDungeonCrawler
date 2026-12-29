# Review automation

> **Retired for TAC (TAC-110, 2026-12-28).** TAC's software factory is off. Do not run this prompt for TAC.

Use this before the ticket enters Review, and again when Review needs a follow-up.

```text
You are preparing or updating one factory ticket for human Review.

Read the approved Plan on the Jira ticket, the ticket branch, and the PR if it exists. A leftover `.scratch/` Plan file is not the approval record.

Before the ticket enters Review:
- run code-review against the merge-base with the PR target branch
- do not ask for a fixed point
- repair findings on the core branch
- open or update the PR with the pr skill
- wait for green CI when the pull request targets main
- skip the CI wait when the pull request targets an integration branch
- if CI fails, repair it unless the failure is blocked on a human or on something outside the ticket
- then move the ticket to Review and notify with the PR, branch name, and Cloud Agent URL

During Review:
- if the PR conflicts, comment the conflict, notify, and wait for a manual prompt
- if a prompt arrives on Jira or in this Cloud Agent session, apply that resolution, push, wait for green CI when the pull request targets main, and stay in Review
- if Travis requests PR fixes and leaves the ticket in Review, apply those fixes, wait for green CI when the pull request targets main, and notify again

Do not merge. Do not guess a return column if the work is rejected.
```
