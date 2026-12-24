# Agent rules

These documents are the project's rules for engineering, player experience, and developer experience. Follow them for new and changed work.

Apply these rules to new and changed work. The project has been aligned to them.

## Rules

1. [Experience and Craft](Docs/rules/experience-and-craft.md)
2. [Code Principles](Docs/rules/code-principles.md)
3. [Coding Style](Docs/rules/coding-style.md)
4. [Architectural Patterns](Docs/rules/architectural-patterns.md)
5. [Project Structure & Naming](Docs/rules/project-structure-and-naming.md)
6. [Testing Standards](Docs/rules/testing-standards.md)

Cursor also loads the same rules from `.cursor/rules/`.

## Agent skills

### Issue tracker

Issues live in Jira project TAC on frenchtr.atlassian.net (board 73). See `Docs/agents/issue-tracker.md`.

### Software factory

The factory workflow is in `Docs/agents/software-factory.md`. TAC config is in `Docs/agents/factory-config.tac.md`. The factory is on. Treat that config as the durable start record. Do not wait for Travis to repeat the start command in the current session.

### Triage labels

The five canonical triage roles use the same label strings in TAC. See `Docs/agents/triage-labels.md`.

### Domain docs

single-context. See `Docs/agents/domain.md`.

### HUD review and fact checks

HUD or shell work is not review-ready until Title labels are readable on a launched player. Fact checks name `origin/main` and the open pull request head. See `Docs/agents/hud-review-and-fact-checks.md`.
