# Testing Standards

## Purpose

Testing should provide confidence that important behavior is correct and remains correct as the project evolves.

Prefer Behavior-Driven Development (BDD) conventions. Tests should describe observable behavior in terms of a given context, an action, and an expected outcome.

Prioritize meaningful behavioral coverage, deterministic tests, and clear failure messages over arbitrary coverage targets.

This document also defines how QA fits the studio workflow: the QA gate, verdicts, playtest-branch smoke runs, the four tracks, maturity tiers, who writes and reviews tests, and what CI enforces. The studio process is owned by Producer and Travis. If this document and other process descriptions disagree, raise the disagreement through Producer; a decision Travis approved stands.

## Ownership

| Activity | Owner |
| --- | --- |
| Maturity tier, set on the ticket during Plan | Part of the Plan that Producer approves. QA reviews the tier and may raise it, but never lowers it. |
| Test plan for a Feature ticket, written during Plan, matched to its maturity tier | QA Lead, through `role:qa` helpers |
| Automated tests and fixtures that implement the plan, written during Implement | Engineering Lead's Test Engineer (`role:test-engineering`) |
| Review of the test code against the plan and the maturity tier | QA Lead, through `role:qa` helpers |
| Verification of a PR on a specific commit, and the Pass or Fail verdict | QA Lead, through `role:qa` helpers. The verdict is independent of Engineering and final for the studio. |
| Content checklist | QA Lead, through `role:qa` helpers |
| Promotion from Leaf to Branch | Travis validates the work in a playtest Review. Producer routes a separate ticket to harden its tests into regression tests. QA Lead's helpers plan and verify that ticket, and the Test Engineer implements it. |
| Automated data validation | Engineering Lead builds it on a separate ticket routed through Producer. |
| Smoke run of a combined playtest branch | QA Lead, through `role:qa` helpers |
| CI, builds, and playtest branches, including the manual CI run before each playtest smoke test | Engineering Lead's DevOps/DevEx Engineer |
| Studio coordination and moving tickets between stages | Producer only |
| Review and merge to `main` | Travis. This is the only human gate. |

Every request between departments goes through Producer. QA does not fix what it verifies. Failures go through Producer to Engineering Lead.

## When Tests Are Written

During the Plan stage of a Feature ticket, the [maturity tier](#maturity-tiers) is set on the TAC ticket. QA Lead's helpers then write a test plan at that tier's depth and link it on the TAC ticket. The plan lists Given–When–Then cases, each mapped to an acceptance criterion, and splits them into EditMode, PlayMode, and Manual checks. Producer hands the plan to Engineering Lead's Test Engineer.

When the ticket reaches Implement, the Test Engineer implements the plan test-first. Before writing tests, re-assess each planned case. Keep a case only when it is still valid, valuable, and applicable to the work that was done. If a case is dropped or changed, or a case cannot be automated, record the reason in the case-to-test mapping and return it through Producer so QA can review it. Do not drop a planned case silently. On gated tickets, QA has the final say on dropping a planned case.

The Test Engineer hands back the PR and commit, the mapping from each planned case to a test, the test commands and results, and the cases not automated with their reasons. Every automated case in the plan must have a deterministic behavior test that passes on the current commit. A test must fail when the expected behavior is broken, not merely repeat the implementation.

QA reviews the test code against the plan and the ticket's maturity tier, and returns missing cases, weak assertions, or nondeterministic tests through Producer.

Content, tuning, and prototype tickets do not get a test plan. See [Tracks](#tracks).

## Tracks

A ticket may carry one track label. A new feature without a track label follows the Feature track. The track determines which QA process applies; the [maturity tier](#maturity-tiers) determines the depth of testing.

| Track | Ticket flow | QA |
| --- | --- | --- |
| Feature, including graduated prototypes | Plan, then Implement | Test plan at the depth of the maturity tier, and QA verdict |
| Content (`content`) | Straight from To Do to Implement | Reusable content checklist, plus full CI and data validation |
| Tuning (`tuning`) | Straight from To Do to Implement | No QA. Full CI, data validation, and existing regression tests. |
| Prototype (`prototype`) | Own branch `proto/TAC-<n>-<short-name>`, never merges to `main` | No QA. The builder confirms it is playable. |

### Feature

Features, including prototypes that graduated, go through Plan and Implement with a test plan and a QA verdict. Set the maturity tier at Plan and write tests for that tier. Trunk features need full coverage and contract-style tests of their public API. Branch features need a standard test plan and regression protection. Leaf features need lighter behavior-level tests, but never zero tests. The production ticket for a graduated prototype gets its own tier at Plan. The QA gate below decides whether the verdict must exist before Review.

### Content

Content batches are Design-owned and change only data in `Assets/Runtime/Content/`. They use existing systems. After full CI and data validation, they go through Design Lead review, then Travis at Review.

QA checks each content batch with the reusable checklist and records the result on the TAC ticket with the commit SHA:

- **Tooltips match behavior.** Each tooltip or description states what the content actually does, using `GLOSSARY.md` terms.
- **Readable visuals.** The content can be told apart and understood in play: icons, names, highlights, and state readouts.
- **Balance sanity.** Values sit in a sensible range next to comparable existing content, with no obvious outlier or broken reference.

A failed content checklist blocks Review until the problem is corrected and the checklist passes on the corrected commit.

Content and tuning PRs declare a Door and a Blast Radius. QA may escalate either into the gated set. Content keeps its reusable checklist rather than a per-ticket test plan, and existing regression tests for Trunk and Branch systems still run in CI. If a content ticket needs a code change, that change follows the Feature track and the maturity tier of the code it changes.

If content needs a behavior that does not exist, that is an Engineering request through Producer, not a content change.

### Tuning

Tuning tickets are Design-owned balance passes that change only data in `Assets/Runtime/Content/`. Each tuning PR records the old value, new value, and reason for every change. Tuning relies on full CI, data validation, and the existing regression tests for affected features, including regression tests for Trunk and Branch code. QA writes no plan and gives no verdict for a tuning ticket unless QA escalates it through the [QA gate](#qa-gate). An escalated tuning ticket must pass QA before Review. A tuning change that is part of a combined playtest branch is covered by that branch's smoke run.

### Interim manual data validation

Automated data validation does not exist yet. Engineering has a separate ticket to build it. Until it does, content and tuning PRs may proceed with a manual checklist for data validation, recorded with the commit SHA:

- Values in `Assets/Runtime/Content/` are within their allowed ranges.
- References between content entries resolve.

Engineering records the result of this check, and it is included in the handoff to Design Lead for review. A failed check blocks Review until corrected. Full CI still runs. For content, QA also applies its reusable checklist. Tuning still gets no QA unless QA escalates it. Once automated data validation exists, it becomes the required check and replaces this manual one.

### Prototype

Prototypes get no QA. A prototype included in a combined playtest branch is covered by that branch's smoke run. A graduated prototype is rebuilt or hardened on a new Feature ticket, which gets a test plan for its maturity tier and a verdict. Prototype code is never merged to `main` as-is. Prototypes do not need a maturity tier. The Leaf tier is for production code and is different: Leaf work always has some tests.

## Maturity Tiers

From highest to lowest: **Trunk**, **Branch**, **Leaf**.

| Tier | Code | Test depth | QA gate |
| --- | --- | --- | --- |
| **Trunk** | Backbone infrastructure that most of the codebase depends on, often not game-specific and reusable in another game. | Full coverage, with contract-style tests of its public API. | Always gated. |
| **Branch** | Mature, validated, game-specific code. | Standard test plan plus regression protection. | Driven by the PR diff through Door and Blast Radius. |
| **Leaf** | New features and early code that may not be validated yet. | Lighter behavior-level tests that pin no specific values. Never zero tests. These tests are expected to churn. | Driven by the PR diff through Door and Blast Radius. Gated if the diff touches Trunk, combat rules, save data, the core loop, or multiple systems, or if it is a one-way door. |

- **Set at Plan.** The tier is set at Plan on the ticket. QA bases the test plan on it, and the Test Engineer and QA test review use the same tier.
- **Raising a tier.** QA can raise a tier but never lower it. A raised tier is reported through Producer, and the plan and tests are updated to the higher tier.
- **Promotion.** Leaf becomes Branch once Travis validates it in a playtest Review. Its tests are then hardened into regression tests on a ticket of its own.
- **Gate.** The tier sets test depth, but the PR diff still drives the Door and Blast Radius gate.

## QA Gate

Every feature, content, and tuning PR declares a **Door** and a **Blast Radius** in its body, using the repo's `/pr` skill. A two-way door is cheap to roll back. A one-way door is destructive or hard to reverse.

The Blast Radius comes from this fixed list:

- Wide: `combat rules`, `save data`, `core loop`, or `multiple systems`.
- Narrow: `narrow`, only when none of the wide values applies.

List each wide value that applies. Base the declaration on the PR diff. In the optional description, say if the diff touches Trunk.

- **Gated:** A one-way door, a wide blast radius (combat rules, save data, the core loop, or multiple systems), Trunk work, or Leaf or Branch work whose diff touches Trunk must pass QA before Producer moves the ticket to Review.
- **Parallel:** A two-way door with a narrow blast radius outside Trunk goes to Review once agent review is done and CI is green. On a Feature, QA verifies it in parallel with Travis's Review.
- **Content and tuning:** Both declare Door and Blast Radius. Content uses the reusable checklist, and a failed checklist blocks Review. Tuning relies on full CI, data validation, and regression tests. QA may escalate either ticket into the gated set, including when its declaration or diff shows a one-way door, a wide blast radius, or a change to Trunk. Escalated tickets must pass QA before Review.
- The [maturity tier](#maturity-tiers) sets test depth, but the PR diff still drives the Door and Blast Radius gate. Leaf work whose diff touches Trunk, combat rules, save data, the core loop, or multiple systems is gated.
- QA Lead may move a ticket into the gated set but never downgrade one. Engineering cannot overrule QA.
- A missing Door or Blast Radius is corrected before the ticket moves to Review.
- A QA failure, gated or parallel, includes reproduction steps and sends the ticket back through Producer. The ticket stays blocked until it is reverified.
- If Travis merges a parallel-QA ticket before QA finishes, QA completes its verification. A later Fail is sent to Producer and becomes a **P1 bug** linked to the merged ticket, with reproduction steps, plus a small retro.

## Verdicts

- A verdict is tied to one commit SHA and to the CI result for that same SHA. Record the PR, the full SHA, the CI result for that SHA, the checks run, and the evidence on the TAC ticket, and tell Producer.
- Any code change after a verdict, including a conflict-resolution merge into the issue branch, voids the verdict for the new commit. The changed code is reverified, and CI reruns on the new commit.
- A verdict needs verification of the real artifact against the acceptance criteria. Another agent's report, an older commit's checks, or skipped CI is not proof of a pass.
- CI must be green on the verified SHA. A red or missing CI result cannot produce a Pass.
- A docs-only PR may skip CI. Any verdict on that PR must cite the CI skip for that SHA. A skip never counts as a pass for code.
- Pass or Fail is QA Lead's decision. Engineering cannot overrule, ignore, or alter it. Disagreements go to Producer, and the verdict stands.

## Playtest Branches

When Producer picks a playtestable slice from Review, Engineering builds a throwaway combined playtest branch from `main` with all of that slice's tickets, plus any prototypes being included.

- Before the smoke test, Engineering manually triggers CI (`workflow_dispatch`) on the playtest branch's current commit, because playtest branches do not run CI automatically.
- QA runs a smoke test on every combined playtest branch and reports the result to Producer before Travis plays it. Only the combined playtest branch gets a smoke test. Individual tuning or prototype tickets do not.
- The smoke report names the playtest branch, its commit SHA, the manually triggered CI result for that SHA, the tickets included, what was run, and Pass or Fail with reproduction steps for any failure.
- If conflicts were resolved and an issue branch changed, CI reruns on that branch, and QA rechecks any gated change that was affected. If the playtest branch itself changes, trigger CI again for its new commit before running the smoke test.
- The playtest branch is never merged to `main`. Accepted work lands through each ticket's own PR.

## 1. Core Principles

### Describe Behavior, Not Implementation

- Tests should communicate what the system does, not how it does it.
- Use domain language and meaningful scenarios.
- Verify observable outcomes through public APIs and contracts.
- Avoid coupling tests to private implementation details.
- Refactor implementation without unnecessarily rewriting tests.

### Keep Tests Deterministic

- Avoid dependence on real time, random values, network services, or external state unless specifically testing those integrations.
- Control inputs and dependencies.
- Make test setup explicit.
- Ensure tests can run independently and in any order.
- When randomness is part of the behavior, inject it and use a fixed seed, so a failure can be replayed.

### Prefer Small, Focused Tests

- Each test should verify one meaningful behavior.
- Use descriptive scenario names.
- Keep setup minimal and relevant.
- Avoid excessive mocking or elaborate test infrastructure.

### Test Important Logic Independently

- Prefer plain C# domain logic when Unity is not required.
- Use Unity tests when validating Unity-specific behavior.
- Keep the boundary between unit and integration tests clear.

## 2. Given–When–Then

Use the BDD Given–When–Then structure as the default convention.

1. Given: Establish the initial context or preconditions.
2. When: Describe the action or event being performed.
3. Then: Verify the expected observable outcome.

Example:

```csharp
[Test]
public void GivenClosedDoor_WhenOpened_ThenDoorIsOpen()
{
    // Given
    DoorState doorState = new DoorState();

    // When
    doorState.Open();

    // Then
    Assert.IsTrue(doorState.IsOpen);
}
```

Use comments to separate the three phases when they improve readability. The test name and structure should make the scenario understandable even without the comments.

### Test Naming

Prefer:

`Given[Context]_When[Action]_Then[ExpectedOutcome]`

Examples:

- GivenClosedDoor_WhenOpened_ThenDoorIsOpen
- GivenOpenDoor_WhenClosed_ThenDoorIsClosed
- GivenLockedDoor_WhenOpened_ThenDoorRemainsClosed
- GivenUninitializedMechanism_WhenOpened_ThenExceptionIsThrown

Use names that describe the scenario and expected behavior rather than the implementation method being called. Naming is advisory and does not fail CI.

## 3. Test Categories

Test plans split cases into EditMode, PlayMode, and Manual checks. The ticket's [maturity tier](#maturity-tiers) sets the depth of testing. EditMode holds unit and integration tests that do not need the Unity runtime. PlayMode holds tests that depend on Unity's runtime. Manual checks cover what automation cannot judge, such as readability, and are run by QA during verification.

### Unit Tests

Test individual pieces of logic in isolation.

Good candidates:

- Domain state.
- State transitions.
- Calculations.
- Validation rules.
- Decision-making logic.
- Pure C# behavior.

Unit tests should generally avoid requiring a Unity scene or runtime lifecycle.

### Integration Tests

Test meaningful interactions between collaborators.

Examples:

- A Door composition root correctly initializes its components.
- Door interaction correctly invokes the appropriate operation.
- A service integration correctly communicates with its contract.
- Multiple domain objects cooperate to complete a use case.

Use real collaborators where practical. Introduce test doubles when controlling a dependency is necessary.

### Play Mode Tests

Use Play Mode tests to validate behavior that depends on Unity's runtime.

Examples:

- MonoBehaviour lifecycle and initialization.
- Physics interactions.
- Animation integration.
- Prefab composition.
- Instantiation and destruction.
- Scene behavior.

Do not use Play Mode tests for logic that can be tested more simply as plain C#.

## 4. Test Organization

Organize tests by feature and test category.

```text
Assets/Tests/
├── EditMode/
│   ├── Doors/
│   │   └── DoorStateTests.cs
│   └── Health/
│
└── PlayMode/
    ├── Doors/
    │   └── DoorPlayModeTests.cs
    └── Enemies/
```

Use descriptive names ending in Tests for test classes.

## 5. What to Test

Prioritize:

1. Critical domain rules.
2. Important state transitions.
3. Core use cases and system interactions.
4. Error handling and invalid conditions.
5. Unity-specific behavior and lifecycle.
6. Minor implementation details only when they carry meaningful risk.

Do not chase a coverage percentage at the expense of useful tests.

A test should exist because it provides confidence about behavior that matters.

## 6. Testing Unity Components

When testing MonoBehaviours:

- Create only the GameObjects and components required by the test.
- Initialize dependencies explicitly.
- Avoid relying on scene state or execution order.
- Clean up created objects and resources.
- Test prefab composition when it represents an important integration boundary.
- Use Play Mode when Unity runtime behavior is part of what is being tested.

Do not write exhaustive tests for trivial Inspector wiring. Test composition roots when initialization, coordination, or dependency provision is consequential.

## 7. ScriptableObject Testing

ScriptableObject assets can introduce shared mutable state between tests.

- Avoid mutating shared project assets during tests.
- Prefer isolated instances when testing mutable behavior.
- Reset any stateful test dependencies after use.
- Keep authored configuration separate from runtime state.
- Use test-specific implementations or instances when they make behavior easier to control.

## 8. Test Doubles

Use test doubles when they make a test more focused or deterministic.

Examples:

- A fake audio service to verify that an audio request was made.
- A controlled clock to test time-dependent rules.
- A fake persistence service to test application logic.

Avoid mocking every collaborator by default. Excessive mocking can make tests brittle and disconnected from actual system behavior.

Prefer simple fakes when they are easier to understand than complex mock configurations.

## 9. Example: Door Tests

A Door has several distinct responsibilities, so tests should target the appropriate layer.

### Domain: DoorState

Test state transitions without Unity.

```csharp
[Test]
public void GivenClosedDoor_WhenOpened_ThenDoorIsOpen()
{
    // Given
    DoorState doorState = new DoorState();

    // When
    doorState.Open();

    // Then
    Assert.IsTrue(doorState.IsOpen);
}
```

Additional scenarios might include:

- Given an open door, when closed, then the door is closed.
- Given an already open door, when opened, then the door remains open.
- Given a locked door, when opened, then the door remains closed.
- Given a door that cannot transition, when an invalid transition is requested, then the state remains unchanged.

### Integration: Door Composition

Test that the Door composition root provides the required dependencies and initializes its components correctly.

Describe scenarios in terms of expected entity behavior rather than internal initialization calls.

### Play Mode: Door Prefab

Test Unity-specific behavior such as:

- Given a configured Door prefab, when instantiated, then its required components are available.
- Given a closed door, when opened, then the mechanism begins opening.
- Given an opening door, when the animation completes, then the door reaches its open state.
- Given a player entering the interaction volume, when interaction is requested, then the appropriate Door behavior occurs.

## 10. Continuous Integration

CI is defined in `.github/workflows/ci.yml`. It runs on pull requests that target `main` and on manual dispatch. Lint, EditMode tests, PlayMode tests, and the Windows build run for every PR that changes code or game data. Docs-only PRs may skip CI. Each combined playtest branch gets a manually triggered CI run before its smoke test.

### Required checks

Except for the docs-only skip below, these must pass on the PR's current head commit before merge, and a QA verdict requires them green on the verified SHA:

- **Lint**: formatting, file and type names, `.meta` presence, and folder layout.
- **Test - EditMode**
- **Test - PlayMode**
- **Build (StandaloneWindows64)**
- **Data validation**: checks authored content in `Assets/Runtime/Content/` for out-of-range values and broken references. Required for `content` and `tuning` PRs, which depend on it. This check does not exist yet; Engineering will build it on a separate ticket. Until then, the [interim manual data validation](#interim-manual-data-validation) replaces only this check.

Docs-only PRs may skip CI. The skipped checks report success without running. A verdict on a docs-only PR must cite the skip for that SHA, and a skip never counts as a pass for code.

The current workflow also skips PRs that change only `.github/workflows/`. Treat any such skip under the same rule: cite it, and never count it as a pass for code or for the workflow itself.

### Advisory checks

These inform QA and Engineering but do not block merge on their own:

- Test naming that does not follow `Given[Context]_When[Action]_Then[ExpectedOutcome]`.
- Static hints of nondeterminism, such as unseeded randomness, real-time waits, or dependence on test order.
- Tests marked `[Ignore]` or `[Explicit]`, and tests removed or weakened in the PR.
- Mapping from planned cases to tests, which QA reviews by hand.

Flaky tests are reported to Engineering Lead through Producer.

## 11. Practical Standard

Before adding a test, ask:

- Has the work item reached the Implement stage?
- Is this case in QA's test plan, and has it been re-assessed as valid, valuable, and applicable?
- Does the test match the depth required by the ticket's maturity tier?
- Does this behavior matter?
- Is this the simplest layer at which to test it?
- Does the test describe an observable behavior?
- Is the Given–When–Then scenario clear?
- Is the test deterministic?
- Will it fail if the expected behavior is broken?
- Will the test remain useful after a reasonable refactor?

The objective is a reliable safety net around important behavior, expressed as understandable scenarios—not a large collection of low-value tests.
