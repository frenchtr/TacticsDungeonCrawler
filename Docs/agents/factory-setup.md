# Factory setup

The factory stays off until Travis says to turn it on. This file records the setup that must exist first, including work this repo change cannot finish by itself.

## Already in the repo

- Workflow: [`software-factory.md`](software-factory.md)
- Portable config: [`factory-config.md`](factory-config.md)
- TAC config: [`factory-config.tac.md`](factory-config.tac.md)
- Automation prompts: [`automations/`](automations/)
- Skills in `.agents/skills/`

## Jira workflow

TAC currently has `To Do`, `In Progress`, `Plan`, `Test`, `Review`, and `Done`.

Before the factory can run, TAC needs:

- add `Backlog`
- add `Implement`
- remove `In Progress`
- remove `Test`

Jira workflow admin is not available through the current agent tools. Travis, or a Jira admin, has to make those column changes.

## Board cutover

Almost every open TAC story is currently in `To Do`, and TAC-10 is unblocked. After `Backlog` exists, move current `To Do` stories to `Backlog`, except any tickets Travis explicitly leaves in `To Do` for the factory.

Do not move those tickets as part of landing the factory docs.

## Automations

Create these after the prompts exist. This repo can store the prompts. It cannot save live Cursor Automations or Jira Automation rules.

1. Jira Automation: when a TAC issue changes status, or a Flag is cleared, send a webhook to the dispatcher Cursor Automation.
2. Cursor Automation: dispatcher, triggered by that webhook.
3. Cursor Automation: 15-minute poll backup.
4. Cursor Automation: GitHub pull request merged, to move the matching ticket to Done.

Do not assign tickets to Cursor as the pull mechanism.

## Start gate

Turn the factory on only after:

- the Jira columns exist
- the board cutover is done
- the automations exist
- Travis says to turn it on

Until then, agents must not pull TAC tickets.
