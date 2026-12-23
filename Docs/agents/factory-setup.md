# Factory setup

The factory is on. Travis turned it on. [`factory-config.tac.md`](factory-config.tac.md) is the durable start record. Agents must not wait for Travis to repeat the start command in the current session.

This file records TAC setup status, including leftover work that does not keep the factory off.

## Already in the repo

- Workflow: [`software-factory.md`](software-factory.md)
- Portable config: [`factory-config.md`](factory-config.md)
- TAC config: [`factory-config.tac.md`](factory-config.tac.md)
- Automation prompts: [`automations/`](automations/)
- Skills in `.agents/skills/`

## Jira workflow

TAC now has `Backlog`, `To Do`, `Plan`, `Implement`, `Review`, and `Done`.

`Test` is gone. `In Progress` remains as a leftover global status. Epics may still sit there. The factory skips Epics and does not use `In Progress`.

## Board cutover

Older Short Adventure stories `TAC-10` through `TAC-18` are in `Backlog`. Current Action Slot stories in `To Do` are factory pull candidates when they are unblocked and unflagged.

Do not move those tickets as part of turning the factory on.

## Automations

The repo stores the prompts in [`automations/`](automations/). Live Cursor Automations and Jira Automation rules are outside this repo.

1. Jira Automation: when a TAC issue changes status, or a Flag is cleared, send a webhook to the dispatcher Cursor Automation.
2. Cursor Automation: dispatcher, triggered by that webhook.
3. Cursor Automation: 15-minute poll backup.
4. Cursor Automation: GitHub pull request merged, to move the matching ticket to Done.

Do not assign tickets to Cursor as the pull mechanism.

If a dispatcher or poll run starts, it must follow the on state in [`factory-config.tac.md`](factory-config.tac.md). It must not stop because Travis did not repeat the start command in that session.

## Start record

Travis turned the factory on. Agents must believe the repo config.

Until that config says `off`, agents may pull TAC tickets.
