# Testing Standards

## Purpose

Testing should provide confidence that important behavior is correct and remains correct as the project evolves.

Prefer Behavior-Driven Development (BDD) conventions. Tests should describe observable behavior in terms of a given context, an action, and an expected outcome.

Prioritize meaningful behavioral coverage, deterministic tests, and clear failure messages over arbitrary coverage targets.

## When Tests Are Written

Write automated tests, and run tests for that work, only after the issue's work item reaches the Test stage.

During the Plan stage, write test cases and include them in the work item. Test cases describe the intended Given–When–Then scenarios for the work.

When the work item reaches the Test stage, re-assess each planned test case before writing tests. Keep a case only when it is still valid, valuable, and applicable to the work that was done. Then write and run tests for the cases that remain.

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

Use names that describe the scenario and expected behavior rather than the implementation method being called.

## 3. Test Categories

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

## 10. Practical Standard

Before adding a test, ask:

- Has the work item reached the Test stage?
- Has this planned test case been re-assessed as valid, valuable, and applicable?
- Does this behavior matter?
- Is this the simplest layer at which to test it?
- Does the test describe an observable behavior?
- Is the Given–When–Then scenario clear?
- Is the test deterministic?
- Will the test remain useful after a reasonable refactor?

The objective is a reliable safety net around important behavior, expressed as understandable scenarios—not a large collection of low-value tests.
