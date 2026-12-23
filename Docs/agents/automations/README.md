# Factory automation prompts

These prompts are the factory's automation briefs. Copy them into Cursor Automations and Jira Automation after the Jira columns exist. Do not activate them until Travis says to turn the factory on.

| Prompt | Use |
| --- | --- |
| [`dispatcher.md`](dispatcher.md) | Webhook or poll run that claims work and starts or resumes ticket agents |
| [`ticket-agent.md`](ticket-agent.md) | Parent Cloud Agent for one ticket |
| [`plan.md`](plan.md) | Plan subagent |
| [`implement.md`](implement.md) | Implement subagent |
| [`review.md`](review.md) | Agent review before the ticket enters Review, and Review follow-up |
| [`done.md`](done.md) | Pull-request-merged transition to Done |
| [`poll.md`](poll.md) | 15-minute backup poll |

Read [`../software-factory.md`](../software-factory.md) and [`../factory-config.tac.md`](../factory-config.tac.md) with every prompt.
