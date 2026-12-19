# Coding Style

## Purpose

These conventions establish consistent, readable C# code across the project. Apply judgment where strict consistency would make code less clear.

## Formatting

- Use four spaces for indentation.
- Use Allman-style braces.
- Use one statement per line.
- Always declare access modifiers explicitly.
- Keep methods focused and reasonably short.
- Use blank lines to separate logical sections.
- Avoid unnecessary comments that simply restate the code.
- Prefer one primary type per file.

Example:

```csharp
public class DoorMechanism : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private float openingDuration = 1f;

    public void Open()
    {
        this.animator.SetTrigger("Open");
    }
}
```

## Naming

| Element | Convention | Example |
| --- | --- | --- |
| Classes and structs | PascalCase | DoorMechanism |
| Methods | PascalCase | OpenDoor() |
| Properties | PascalCase | IsOpen |
| Constants | PascalCase | DefaultMoveSpeed |
| Enums | PascalCase | DoorStateType |
| Enum values | PascalCase | Opening |
| Private fields | camelCase | openingDuration |
| Parameters | camelCase | targetPosition |
| Local variables | camelCase | currentState |
| Interfaces | I + capability name | IDamageable |

Private fields do not use underscores.

## Boolean Naming

Boolean fields, properties, and variables should communicate their meaning clearly. Prefer prefixes such as:

- Is — current state (IsOpen)
- Was — past state (WasInterrupted)
- Has — possession or availability (HasKey)
- Can — capability (CanOpen)
- Should — intended behavior (ShouldClose)

## Interface Naming

Interfaces should describe a capability or contract.

Examples:

- IHasHealth
- ICanMove
- IDamageable
- IOpenable

Avoid interfaces that exist only to mirror a concrete class without providing a meaningful contract.

## Instance Member Qualification

Use this. to qualify instance members wherever legal.

```csharp
public class Door
{
    private DoorMechanism mechanism;

    public void Open()
    {
        this.mechanism.Open();
    }
}
```

Do not use this. for static members.

## Unity Serialization

Prefer private serialized fields with public read-only access where external inspection is needed.

```csharp
[SerializeField] private float moveSpeed = 5f;

public float MoveSpeed => this.moveSpeed;
```

Use [SerializeField] rather than making fields public solely for Inspector access.

Use [Header] attributes to organize serialized fields into meaningful categories.

- Place [Header("Dependencies")] first when the component has serialized dependencies.
- Follow with functional categories such as Movement, Jumping, or Crouching.
- Use headers when they improve Inspector readability.
- Avoid adding headers to trivial components with only a few fields.

Example:

```csharp
[Header("Dependencies")]
[SerializeField] private DoorMechanism mechanism;
[SerializeField] private AudioService audioService;

[Header("Movement")]
[SerializeField] private float openingDuration = 1f;
[SerializeField] private float closingDuration = 1f;
```

## Documentation

- Use XML documentation for public APIs when it meaningfully clarifies behavior or intended usage.
- Use [Tooltip] for serialized fields whose purpose or expected values are not immediately obvious.
- Document non-obvious constraints, side effects, and lifecycle requirements.
- Avoid boilerplate remarks, redundant comments, and namespace documentation.
- Keep comments focused on why something is done when the reason is not apparent from the implementation.

## Methods and Responsibilities

- A method should perform one coherent operation.
- Use descriptive verbs for method names.
- Prefer explicit parameters over implicit access to unrelated state.
- Avoid methods with many unrelated responsibilities.
- Avoid unnecessary wrappers that simply forward calls without adding meaningful behavior.

## Events and Asynchronous Operations

- Prefer direct method calls when ownership and dependencies are clear.
- Use events when multiple independent listeners genuinely need to respond to something.
- Avoid introducing a global event bus for ordinary communication.
- Keep asynchronous behavior explicit and limited to cases that require it.
- Make cancellation and lifecycle ownership clear for asynchronous operations.
- Avoid unnecessary threading, synchronization primitives, and fire-and-forget operations.

## Error Handling

- Fail clearly when an object is used outside its valid lifecycle.
- Use exceptions for exceptional or invalid conditions, not routine control flow.
- Validate important external inputs at appropriate boundaries.
- Avoid silently swallowing errors or returning ambiguous fallback values.

## Example: Door

```csharp
public class Door : MonoBehaviour
{
    [Header("Dependencies")]
    [SerializeField] private DoorMechanism mechanism;
    [SerializeField] private AudioService audioService;

    public void Open()
    {
        this.mechanism.Open();
    }

    public void Close()
    {
        this.mechanism.Close();
    }
}
```

The example demonstrates private serialized references, explicit instance qualification, PascalCase methods, and meaningful Inspector organization. Actual initialization and dependency validation belong to the architectural patterns document.
