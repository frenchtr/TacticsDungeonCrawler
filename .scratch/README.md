# Scratch

Local working files for specs, tickets, maps, and notes. Published work still lives in Jira project TAC.

Published Plans and specs live on the Jira ticket. Do not commit a Plan-only change, and do not open a pull request whose only change is a Plan.

Use one directory per feature:

```
.scratch/<feature-slug>/
├── spec.md
└── issues/
    ├── 01-<slug>.md
    └── 02-<slug>.md
```

- The spec is `.scratch/<feature-slug>/spec.md`.
- Implementation tickets are one file per ticket, numbered from `01`.
- Record triage state as a `Status:` line near the top of each issue file. Use the strings in `Docs/agents/triage-labels.md`.
- Append comments under a `## Comments` heading.

When a skill says to publish to the issue tracker, create a TAC issue. Copy a finished local draft into that issue rather than treating `.scratch/` as the tracker of record.
