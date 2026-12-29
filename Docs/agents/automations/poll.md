# Poll backup

> **Retired for TAC (TAC-110, 2026-12-28).** TAC's software factory is off. Do not run this prompt for TAC. Do not claim TAC tickets or post `Factory claim:` comments.

Schedule this Cursor Automation every 15 minutes. Use the dispatcher prompt.

```text
This is the factory poll backup. Run Docs/agents/automations/dispatcher.md.

The webhook is the fast path. This poll exists to catch a missed webhook, a cleared Flag, a stale claim, or a Review conflict.

Read the Factory field in Docs/agents/factory-config.tac.md. That field is the durable start record.

If Factory is off, stop.

If Factory is on, continue. Do not wait for Travis to repeat the start command in this session. Do not treat a missing chat instruction as the factory being off.
```
