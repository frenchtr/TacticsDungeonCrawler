# Code Principles

## Purpose

These principles guide engineering decisions across the project. They prioritize code that is understandable, maintainable, testable, and practical to extend without introducing unnecessary complexity.

## Core Principles

### 1. Clarity Over Cleverness

- Code should communicate its intent directly.
- Prefer explicit control flow and descriptive names over clever abstractions or compact expressions.
- A developer should be able to understand a component's responsibilities without tracing the entire project.
- Avoid hidden behavior, implicit dependencies, and surprising side effects.

### 2. Simplicity Over Abstraction

- Introduce abstractions to solve demonstrated problems, not hypothetical future ones.
- Prefer the simplest implementation that satisfies current requirements.
- Avoid premature generalization, unnecessary interfaces, and excessive indirection.
- Refactor toward reusable solutions when repeated patterns or changing requirements justify them.

### 3. Explicit Ownership and Dependencies

- Every object should have a clear responsibility and ownership boundary.
- Dependencies should be visible and intentionally provided.
- Prefer serialized references and explicit initialization over runtime discovery or global access.
- Avoid global singletons, service locators, and hidden dependency resolution.

### 4. Composition Over Inheritance

- Build entities from focused components with distinct responsibilities.
- Components should be independently understandable and reusable where practical.
- Use inheritance only when a genuine, stable "is-a" relationship exists.
- Prefer optional capabilities over deep class hierarchies.

### 5. Separation of Concerns

- Keep domain rules separate from Unity-specific implementation details.
- Separate authored configuration from mutable runtime state.
- Separate an entity's coordination responsibilities from the specialized behavior of its components.
- Avoid mixing unrelated responsibilities in a single class.

### 6. Testability

- Design important behavior so it can be tested independently.
- Keep domain logic free of unnecessary Unity dependencies.
- Make dependencies and state transitions explicit.
- Prefer deterministic behavior and controllable collaborators.

### 7. Practical Extensibility

- Make likely changes straightforward without designing for every conceivable future requirement.
- Keep systems modular where independent variation is expected.
- Avoid coupling unrelated features through shared implementation details.
- Prefer localized changes over broad rewrites when requirements evolve.

### 8. Measure Before Optimizing

- Prioritize correctness and maintainability.
- Avoid speculative performance optimizations.
- Profile meaningful workloads before introducing complexity for performance.
- When optimization is necessary, preserve understandable ownership and behavior.

## Prefab-Driven Development

Authored prefabs are the default way to define reusable Unity entities and their composition.

- Use prefabs to establish entity boundaries, component composition, serialized dependencies, and visual hierarchy.
- Prefer modifying an authored prefab over constructing its hierarchy procedurally.
- Keep prefab boundaries aligned with meaningful ownership and reuse.
- Instantiate authored prefabs for runtime-created entities.
- Use code-generated GameObjects when construction is genuinely procedural, transient, test-specific, or infrastructure-related.

Prefab organization must follow the project's architectural structure: Architectural Layer → Feature → Asset Type (when useful). Do not create a separate top-level Assets/Prefabs directory.

## Decision Hierarchy

When engineering decisions conflict, prioritize:

1. Correctness
2. Clarity
3. Simplicity and maintainability
4. Modularity and extensibility
5. Measured performance
6. Convenience

## Example: A Door

A Door should have clear ownership and focused responsibilities:

- Door coordinates the entity and its components.
- DoorState owns the door's domain state and rules.
- DoorMechanism handles the physical or animated movement.
- DoorInteraction handles interaction with the player.
- DoorAudio handles door-specific audio behavior.
- DoorDefinition contains authored configuration.

The Door prefab brings these pieces together. The composition root provides their dependencies and coordinates initialization.

The goal is not to maximize the number of classes or components. It is to make each responsibility clear and keep the overall entity understandable.
