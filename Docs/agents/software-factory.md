# Software factory

> **Retired for TAC (TAC-110, 2026-12-28).** TAC's software factory is off. Do not follow this workflow for TAC work. Shared factory material below remains for other game repos.

This is the shared understanding of the Unity software factory. It was proven first on Tactics Dungeon Crawler, then copied to other Unity game repos by changing only the per-repo config.

Read this overview first. TAC-specific values live in [`factory-config.tac.md`](factory-config.tac.md). Portable config fields live in [`factory-config.md`](factory-config.md). Automation prompts live in [`automations/`](automations/). TAC setup status lives in [`factory-setup.md`](factory-setup.md).

Each repo config records whether that factory is on. TAC's factory is retired. Agents treat a repo config as the durable start record for that repo. Do not wait for the owner to repeat the start command in the current session.

## Purpose

The factory pulls ready work, plans it, implements it, and prepares it for human review. A human still owns Backlog population, Plan approval, Review, and merge.

Human-in-the-loop gates:

- **Backlog**: a human populates it, with AI help if wanted.
- **Plan**: the Plan must be approved before Implement.
- **Review**: a human reviews and playtests. Human merge is the approval signal.

## Columns

```text
Backlog -> To Do -> Plan -> Implement -> Review -> Done
```

The factory never pulls from Backlog. It works whenever unblocked, unflagged work exists in any other column.

### Backlog

Populate-only. The factory does not start work from this column.

Tickets created during Plan land here as Story, Bug, or Task issues, with blocking links. They wait until a human moves them to To Do.

### To Do

This is the factory pull source. A human moves a ticket here when it should be worked.

The dispatcher considers Stories, Bugs, and Tasks in rank order. It skips Epics and Subtasks. It also skips Flagged tickets and tickets whose blockers are not Done.

### Plan

Every pulled ticket goes through Plan. This is the last chance to refine the work.

Use `grill-with-docs` only when acceptance criteria, planned tests, design links, or domain terms are not already clear. Grilling can happen in the Cloud Agent session or in Jira comments.

Plan produces:

- a spec
- tech decisions
- BDD Given-When-Then test cases
- design links
- glossary and ADR proposals
- any `to-tickets` split or out-of-scope tickets

Hard bugs use `diagnosing-bugs` only when the fix is not obvious or quick.

The Plan is posted on the Jira ticket with the Cloud Agent URL. Jira is the Plan of record. Do not commit the Plan, do not push a Plan-only branch, and do not open a pull request during Plan. Plan review happens on the Jira ticket while the ticket stays in Plan.

Moving the ticket from Plan to Implement is Plan approval. That approval covers the spec, test seams, BDD cases, and any proposed ticket split. A rejected Plan stays in Plan for revision.

### Implement

Implement starts only after Plan approval.

The Implement subagent reads the approved Plan from the Jira ticket. A leftover `.scratch/` Plan file is not the approval record. Implement creates the ticket core branch from the named target branch, then works test-first from the approved BDD cases. It re-assesses those cases, writes the remaining automated tests, and runs them. Automated tests are written and run in Implement. There is no Test column.

Large or parallelizable work may use temporary branches. Those branches merge into the ticket's core branch and are deleted before human Review, so only the core branch and PR remain.

The `pr` skill opens the feature PR to `main`, or to the integration branch named in the Plan, after Implement has produced the work. The first Implement agent creates a missing integration branch from `main`. Do not open or merge a pull request whose only change is a Plan.

### Review

Before the ticket enters Review, the agent runs `code-review`, repairs findings on the core branch, and waits for green CI when the pull request targets `main`. Pull requests into an integration branch do not run CI. Red CI is work to repair, not an automatic Flag. Flag only if the failure is blocked on a human or on something outside the ticket.

Then the agent moves the ticket to Review and notifies Travis with the PR and branch name.

Human playtest happens outside this workflow. Human merge is approval.

If a Review PR conflicts with `main` or with another open factory PR, the agent comments the conflict, notifies Travis, and waits for a manual prompt. Conflict resolution is not invented by the agent. The prompt may be a Jira comment or a Cloud Agent follow-up. The Jira comment is the durable record. After the prompt, the same agent applies the resolution on the same core branch, pushes, waits for green CI when the pull request targets `main`, and leaves the ticket in Review.

If ticket A merges and ticket B then conflicts, B uses the same wait-for-prompt path.

### Done

A ticket moves to Done after its feature PR merges to the named target branch. A pull-request-merged automation performs that transition. Human merge is the approval; the extra Done click is not required. A leftover Plan-only merge does not move the ticket to Done.

If several tickets targeted an integration branch, each ticket is Done when its PR merges to that branch. Merging the integration branch to `main` is a separate human step.

## Agent boundaries

- Each ticket gets its own Cloud Agent.
- Plan runs as a subagent of that ticket agent.
- Implement runs as a subagent of that ticket agent.
- A large `code-review` may run in a subagent. A smaller review may stay in the parent agent.
- Use `handoff` whenever work changes hands between agents. Post the handoff text as a Jira comment. Cloud Agent temp files disappear when the VM ends.
- Do not assign tickets to Cursor as the pull mechanism. Assigning a ticket to Cursor starts a generic agent that tries to implement immediately. `@Cursor` remains available for manual follow-up.

## Dispatch, claims, and Flags

Cursor Automations have no native Jira column trigger. The factory uses a Jira Automation webhook on status change, plus a 15-minute poll as backup.

The dispatcher claims a ticket first by commenting on it, then starts the ticket Cloud Agent. The ticket agent adds its Cloud Agent URL to that claim. Later webhook or poll runs skip a live claim.

The dispatcher starts every unblocked, unflagged To Do ticket, claiming in rank order. Parallel tickets are allowed. Overlapping files are not pre-blocked. Conflicts are resolved later with a manual prompt during Review.

When the dispatcher claims an unblocked To Do ticket, it moves that ticket to Plan and starts the ticket agent there.

Impediments use Jira's Flagged field, `Flagged = Impediment`. Do not move the ticket to another column. Do not retry. Wait for the Flag to be cleared.

An agent may clear a Flag it set if the blocker is gone, and must comment why.

A claim is stale when the agent errors, finishes without advancing the ticket, or shows no Jira or agent progress for 2 hours. The dispatcher Flags the ticket and waits. It does not start a replacement agent on its own.

When a Flag is cleared, resume the same ticket agent if that session still exists. If the old session is gone, start a fresh ticket agent from the Jira handoff.

If Plan cannot build a reliable repro for a hard bug, Flag the ticket, comment what was tried, and wait. Do not guess a fix.

## Human gates and rejection

Plan approval is the move from Plan to Implement.

When Review work is rejected, Travis moves the ticket to the column that should take the feedback:

- Plan, if the Plan or requirements were wrong
- Implement, if the code or tests were wrong
- Review, if only a small PR fix remains

The agent does not guess the return column. A handoff comment records the feedback.

If the ticket stays in Review, the same ticket agent applies the requested PR fixes on the same core branch, waits for green CI when the pull request targets `main`, and notifies again.

Notify with a Jira comment and the Cloud Agent URL. Discord, once it exists, copies the same events. Discord does not replace the Jira comment.

## Skills and factory overrides

Vendor and use:

- `grill-with-docs`
- `grilling`
- `domain-modeling`
- `to-spec`
- `to-tickets`
- `implement`
- `tdd`
- `diagnosing-bugs`
- `code-review`
- `pr`
- `handoff`

Keep the upstream skill files. The factory overrides these live-human defaults:

- Plan approval covers the `to-spec` seam quiz and the `to-tickets` split quiz.
- New tickets from Plan are Story, Bug, or Task issues in Backlog, not Subtasks, and not To Do.
- If Plan splits a ticket, the original ticket stays in Plan with the reduced scope. New tickets wait in Backlog.
- Glossary and ADR updates are proposed in the Plan. One serialized writer puts accepted updates on that ticket's core branch so they merge with the feature PR. Later conflicts use the Review conflict rule.
- Implement uses the seams and BDD cases approved in the Plan. There is no second seam confirmation.
- `code-review` uses the merge-base with the PR target branch and does not ask for a fixed point.
- `code-review` reads the approved Plan from the Jira ticket. A `.scratch/` Plan file is not the spec source.
- `handoff` is also posted as a Jira comment.

Columns drive the factory. Triage labels stay optional.

## Working defaults from the last unanswered grill round

These are the working rules unless Travis changes them:

- The dispatcher claims a ticket before starting its agent.
- A stale claim Flags after 2 hours.
- A Plan split keeps the original ticket in Plan and puts new tickets in Backlog.
- The Plan lives on the Jira ticket. Plan review happens there. A pull request opens only after Implement produces the feature work.
- Implement uses Plan-approved seams.
- An unreproducible hard bug Flags.
- Clearing a Flag resumes the same agent when that session still exists.
