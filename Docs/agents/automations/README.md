# Factory automation prompts

> **Retired for TAC (TAC-110, 2026-12-28).** TAC's software factory is off. Do not run these prompts for TAC. Do not claim TAC tickets or post `Factory claim:` comments. Live Jira and Cursor factory automations were disabled outside this repo. These copies remain for other game repos.

These prompts are the factory's automation briefs. Copy them into Cursor Automations and Jira Automation for a repo whose factory config is `on`. Follow that repo's factory config. Do not wait for the owner to repeat the start command in the current session.

| Prompt | Use |
| --- | --- |
| [`dispatcher.md`](dispatcher.md) | Webhook or poll run that claims work and starts or resumes ticket agents |
| [`ticket-agent.md`](ticket-agent.md) | Parent Cloud Agent for one ticket |
| [`plan.md`](plan.md) | Plan subagent |
| [`implement.md`](implement.md) | Implement subagent |
| [`review.md`](review.md) | Agent review before the ticket enters Review, and Review follow-up |
| [`done.md`](done.md) | Pull-request-merged transition to Done |
| [`poll.md`](poll.md) | 15-minute backup poll |

Read [`../software-factory.md`](../software-factory.md) and that repo's factory config with every prompt. TAC's config in [`../factory-config.tac.md`](../factory-config.tac.md) is retired.
