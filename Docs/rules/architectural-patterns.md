# Architectural Patterns

## Purpose

This document defines the preferred architectural patterns for building Unity systems. The goal is to maintain clear ownership, explicit dependencies, modular behavior, and a clean separation between game logic and Unity-specific implementation.

## 1. Composition Over Inheritance

Build entities from focused components.

- Each component should have a clear responsibility.
- Components should be independently understandable.
- Entity-specific behavior should be coordinated by an entity composition root.
- Avoid deep inheritance hierarchies.
- Do not split every method or behavior into its own component without a meaningful reason.

Prefer optional capabilities that can be composed onto an entity rather than large base classes containing unrelated behavior.

## 2. Entity Composition Roots

Meaningful entities should have a clear composition root on the root GameObject of their prefab.

Examples:
- `PlayerCharacter`
- `EnemyCharacter`
- `Door`

The composition root is responsible for:

- Holding entity-specific serialized references.
- Providing dependencies to the entity's components.
- Coordinating initialization.
- Exposing meaningful entity-level operations.
- Coordinating interactions between components when necessary.

The composition root should not become a monolithic implementation of every behavior.

### Example: Door Composition

```text
Door.prefab
└── Door (Composition Root)
    ├── DoorMechanism
    ├── DoorInteraction
    ├── DoorAudio
    ├── Visuals
    │   ├── Frame
    │   └── DoorPanel
    └── Interaction
        └── InteractionVolume
```

The `Door` component coordinates the entity. Specialized components own their respective behavior.

## 3. Explicit Dependency Injection

Prefer explicit serialized references and initialization over global access or runtime discovery.

The default approach is:

- Serialize dependencies directly on the owning composition root.
- Pass dependencies to components through explicit initialization methods.
- Use ScriptableObject assets for shared services when appropriate.
- Keep dependencies visible in the Inspector and in the component's API.

Do not use:
- Global singletons.
- Service locators.
- Container-managed dependency injection.
- Scene-wide automatic dependency discovery.
- Hidden initialization through execution order assumptions.

### ScriptableObject Services

Use ScriptableObjects as shared service assets when a capability needs to be provided to multiple entities.

Examples:
- `AudioService`
- `SaveService`
- `SceneTransitionService`

A service asset can expose a clear contract while delegating Unity-specific integration to appropriate implementation objects.

Guidelines:

- Service dependencies should be explicitly serialized.
- Avoid storing per-entity mutable runtime state in shared service assets.
- Keep service responsibilities focused.
- Do not turn every utility or dependency into a ScriptableObject.
- Use ordinary C# objects for logic that does not require Unity asset behavior.

ScriptableObject services are not global singletons. An entity uses the service because its composition root explicitly provides a reference.

## 4. Initialization and Lifecycle

Do not assume dependencies have been provided before `Awake` or `OnEnable` when using an explicit initialization approach.

- Use an explicit initialization method when a component requires dependencies from its composition root.
- Initialize components in a deliberate order.
- Do not rely on Unity execution order attributes to hide dependencies.
- Components with fully serialized local references may not need a separate initialization step.
- Make invalid lifecycle usage fail clearly.

Example:

```csharp
public class Door : MonoBehaviour
{
    [Header("Dependencies")]
    [SerializeField] private DoorMechanism mechanism;
    [SerializeField] private AudioService audioService;

    private void Awake()
    {
        this.mechanism.Initialize(this.audioService);
    }
}
```

The composition root owns the initialization sequence.

## 5. Domain and Unity Separation

Separate domain rules from Unity-specific implementation where doing so provides meaningful value.

### Domain

The Domain layer contains:
- Core game rules.
- State and state transitions.
- Domain entities and value objects.
- Logic that can be tested without Unity.

Prefer plain C# objects. Domain code should not depend on `MonoBehaviour`, `GameObject`, `Transform`, or other Unity APIs.

### Application

The Application layer coordinates use cases and meaningful workflows.

It can coordinate domain behavior and communicate through defined contracts without owning Unity presentation details.

### Infrastructure

The Infrastructure layer implements technical integrations such as:
- Persistence.
- External services.
- Platform-specific functionality.
- Audio or other engine-facing service adapters where appropriate.

### Presentation

The Presentation layer contains:
- MonoBehaviours.
- Prefabs.
- Animation and visual behavior.
- Input and interaction integration.
- Unity-facing representations of domain behavior.

Do not force trivial behavior into separate layers or classes. Separation should make ownership and testing clearer, not create unnecessary indirection.

## 6. Authored Data and Runtime State

Use ScriptableObjects for authored definitions and configuration.

Examples:
- `DoorDefinition`
- `EnemyDefinition`
- `WeaponDefinition`

Keep mutable runtime state separate from shared authored data.

A definition should describe what an entity is configured to do. Runtime objects should own the state that changes during play.

For example, `DoorDefinition` may define:
- Opening duration.
- Closing duration.
- Whether the door can be locked.
- Audio configuration.

The runtime `DoorState` owns whether the door is currently open or closed.

## 7. Communication Between Components

Prefer direct references and method calls when ownership is clear.

Use events when:
- Multiple independent listeners need to respond.
- The publisher should not know about its listeners.
- The relationship is genuinely event-driven.

Avoid using events to obscure ordinary dependencies or control flow.

Do not introduce a global event bus by default. Shared messaging infrastructure should only be added when a concrete project requirement justifies it.

## 8. State Machines

Use explicit state machines when an entity has meaningful states, transitions, or transition-specific behavior.

Examples for a Door:
- Closed
- Opening
- Open
- Closing

A state machine should make valid transitions and transition ownership clear.

Avoid state machines for simple boolean behavior that does not benefit from explicit state modeling.

## 9. Mechanism and Policy

Separate mechanism from policy when the distinction is meaningful.

- Policy decides what should happen.
- Mechanism performs the operation.

For a Door:
- Interaction logic determines whether the player is allowed to open it.
- Door state owns the relevant domain state.
- Door mechanism performs the physical or animated movement.

This separation allows behavior to change without unnecessarily rewriting the underlying mechanism.

## 10. Prefab-Driven Composition

Authored prefabs are the default way to define reusable Unity entities.

Use prefabs to establish:
- Entity boundaries.
- Component composition.
- Serialized dependencies.
- Child GameObject relationships.
- Visual and audio configuration.

Prefer authored prefab hierarchies over building GameObjects and adding components procedurally.

### Prefab Boundaries

- A prefab should represent a meaningful entity or reusable sub-entity.
- Keep components together when they share ownership and lifecycle.
- Use nested prefabs when a child object has meaningful independent reuse or ownership.
- Avoid splitting every visual child into a separate prefab.
- Keep the composition understandable when inspecting the prefab.

### Runtime Instantiation

Runtime instantiation is appropriate for:
- Projectiles.
- Temporary VFX.
- Damage numbers.
- Dynamically spawned enemies.
- Procedural environments.
- Runtime-created UI.
- Other transient or inherently dynamic objects.

Instantiate authored prefab assets when possible.

Avoid routine use of `new GameObject` and `AddComponent` as a substitute for prefab authoring. They remain appropriate for tests, infrastructure, tooling, and genuinely procedural construction.

## 11. References and Discovery

Prefer explicit serialized references for dependencies and known relationships.

Avoid routine use of:
- `Find`
- `FindObjectOfType`
- Repeated `GetComponent` calls to resolve known dependencies.
- Runtime hierarchy traversal to locate known children.

Runtime discovery is appropriate when the relationship is genuinely dynamic or cannot reasonably be authored ahead of time.

## 12. Assemblies and Boundaries

Use assembly definitions to reinforce meaningful architectural boundaries.

- Domain should not reference Unity assemblies.
- Application should depend on Domain contracts and types.
- Infrastructure should implement the integrations required by Application or Domain.
- Presentation may depend on Domain and Application.
- Editor and test assemblies should remain separate from runtime assemblies.

Do not create assembly boundaries solely for organizational appearance. They should represent real dependency constraints.

## Example: Door

A practical Door implementation might contain:

**Domain**
- `DoorState`: owns whether the door is open and handles state transitions.
- `DoorDefinition`: authored configuration, implemented as a ScriptableObject where appropriate.

**Presentation**
- `Door`: composition root on the prefab root.
- `DoorMechanism`: handles movement and animation.
- `DoorInteraction`: handles player interaction.
- `DoorAudio`: handles door-specific audio behavior.

**Infrastructure**
- `AudioService`: shared audio capability provided explicitly to the Door.

The Door prefab composes these pieces. The `Door` component provides dependencies and coordinates initialization. The domain state remains independent of Unity's presentation and lifecycle.
