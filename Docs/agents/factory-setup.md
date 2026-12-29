# Factory setup

> **Retired for TAC (TAC-110, 2026-12-28).** TAC's software factory is off. Do not treat this file as a live start record. Live Jira and Cursor factory automations were disabled outside this repo.

This file records TAC setup status from the retired factory. [`factory-config.tac.md`](factory-config.tac.md) now records `Factory` as `off`.

## Already in the repo

- Workflow: [`software-factory.md`](software-factory.md)
- Portable config: [`factory-config.md`](factory-config.md)
- TAC config: [`factory-config.tac.md`](factory-config.tac.md)
- Automation prompts: [`automations/`](automations/)
- Skills in `.agents/skills/`

## Jira workflow

TAC now has `Backlog`, `To Do`, `Plan`, `Implement`, `Review`, and `Done`.

`Test` is gone. `In Progress` remains as a leftover global status. Epics may still sit there.

## Board cutover

Older Short Adventure stories `TAC-10` through `TAC-18` are in `Backlog`.

## Automations

The repo stores the retired prompts in [`automations/`](automations/). Live Cursor Automations and Jira Automation rules are outside this repo and were disabled at TAC cutover.

Do not assign tickets to Cursor as a pull mechanism. Do not run the retired TAC factory automations.

## Start record

Travis authorized turning the TAC factory off on 2026-12-28 under TAC-110. Agents must believe the repo config. TAC's factory is off.
