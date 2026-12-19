# Testing Standards

> This is the earlier Arrange–Act–Assert draft. The active testing rule is [Testing Standards](testing-standards.md), which uses Given–When–Then.

## Purpose

Testing should provide confidence that important behavior is correct and remains correct as the project evolves.

Prioritize meaningful behavioral coverage, deterministic tests, and clear failure messages over arbitrary coverage targets.

## 1. Core Principles

### Test Behavior, Not Implementation Details

- Verify observable outcomes.
- Avoid coupling tests to private implementation details.
- Prefer testing through public APIs and meaningful contracts.
- Refactor implementation without unnecessarily rewriting tests.

### Keep Tests Deterministic

- Avoid dependence on real time, random values, network services, or external state unless specifically testing those integrations.
- Control inputs and dependencies.
- Make test setup explicit.
- Ensure tests can run independently and in any order.

### Prefer Small, Focused Tests

- Each test should verify one meaningful behavior.
- Use descriptive test names.
- Keep setup minimal and relevant.
- Avoid excessive mocking or elaborate test infrastructure.

### Test Important Logic Independently

- Prefer plain C# domain logic when Unity is not required.
- Use Unity tests when validating Unity-specific behavior.
- Keep the boundary between unit and integration tests clear.

## 2. Arrange–Act–Assert

Use the Arrange–Act–Assert pattern.

1. Arrange: Establish the initial state and dependencies.
2. Act: Perform the operation being tested.
3. Assert: Verify the expected outcome.

Example:

```csharp
[Test]
public void Open_WhenClosed_SetsIsOpenToTrue()
{
    // Arrange
    DoorState doorState = new DoorState();

    // Act
    doorState.Open();

    // Assert
    Assert.IsTrue(doorState.IsOpen);
}
```

Test names should describe the operation, conditions, and expected result where practical.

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

## 5. Test Naming

Prefer:

`MethodName_Condition_ExpectedResult`

Examples:

- Open_WhenClosed_SetsIsOpenToTrue
- Close_WhenOpen_SetsIsOpenToFalse
- Open_WhenLocked_RemainsClosed
- Initialize_WhenAudioServiceIsMissing_ThrowsException

Names should communicate the behavior being verified without requiring the reader to inspect the test body.

## 6. What to Test

Prioritize:

1. Critical domain rules.
2. Important state transitions.
3. Core use cases and system interactions.
4. Error handling and invalid conditions.
5. Unity-specific behavior and lifecycle.
6. Minor implementation details only when they carry meaningful risk.

Do not chase a coverage percentage at the expense of useful tests.

A test should exist because it provides confidence about behavior that matters.

## 7. Testing Unity Components

When testing MonoBehaviours:

- Create only the GameObjects and components required by the test.
- Initialize dependencies explicitly.
- Avoid relying on scene state or execution order.
- Clean up created objects and resources.
- Test prefab composition when it represents an important integration boundary.
- Use Play Mode when Unity runtime behavior is part of what is being tested.

Do not write exhaustive tests for trivial Inspector wiring. Test composition roots when initialization, coordination, or dependency provision is consequential.

## 8. ScriptableObject Testing

ScriptableObject assets can introduce shared mutable state between tests.

- Avoid mutating shared project assets during tests.
- Prefer isolated instances when testing mutable behavior.
- Reset any stateful test dependencies after use.
- Keep authored configuration separate from runtime state.
- Use test-specific implementations or instances when they make behavior easier to control.

## 9. Test Doubles

Use test doubles when they make a test more focused or deterministic.

Examples:

- A fake audio service to verify that an audio request was made.
- A controlled clock to test time-dependent rules.
- A fake persistence service to test application logic.

Avoid mocking every collaborator by default. Excessive mocking can make tests brittle and disconnected from actual system behavior.

Prefer simple fakes when they are easier to understand than complex mock configurations.

## 10. Example: Door Tests

A Door has several distinct responsibilities, so tests should target the appropriate layer.

### Domain: DoorState

Test state transitions without Unity.

```csharp
[Test]
public void Open_WhenClosed_SetsIsOpenToTrue()
{
    // Arrange
    DoorState doorState = new DoorState();

    // Act
    doorState.Open();

    // Assert
    Assert.IsTrue(doorState.IsOpen);
}
```

Additional cases might include:

- Closing an open door.
- Opening an already open door.
- Preventing an invalid transition.
- Preventing opening when the door is locked.

### Integration: Door Composition

Test that the Door composition root provides the required dependencies and initializes its components correctly.

### Play Mode: Door Prefab

Test Unity-specific behavior such as:

- The prefab contains the required components.
- The mechanism responds to an open request.
- The animation or transform reaches the expected state.
- The interaction volume behaves correctly.

## 11. Practical Standard

Before adding a test, ask:

- Does this behavior matter?
- Is this the simplest layer at which to test it?
- Does the test verify behavior rather than implementation?
- Is the test deterministic?
- Will the test remain useful after a reasonable refactor?

The objective is a reliable safety net around important behavior, not a large collection of low-value tests.
