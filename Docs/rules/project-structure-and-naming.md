# Project Structure & Naming

## Purpose

This document defines how project files, assets, namespaces, and assemblies should be organized.

The primary organizational rule is:

Architectural Layer → Module → Asset Type (when useful)

Folders are module boundaries. Organize by responsibility first, then by module. Do not organize the project around broad asset-type directories such as a top-level Prefabs, Scripts, or Materials folder.

`Assets/Runtime/Content` is the authoring exception. ScriptableObjects and prefabs are authored there. Adapter scripts stay with the Presentation module that loads them.

## 1. Recommended Folder Structure

```text
Assets/
├── Runtime/
│   ├── Domain/
│   │   ├── Doors/
│   │   ├── Health/
│   │   └── Enemies/
│   │
│   ├── Application/
│   │   ├── Doors/
│   │   ├── Health/
│   │   └── Enemies/
│   │
│   ├── Infrastructure/
│   │   ├── Audio/
│   │   ├── Persistence/
│   │   └── Platform/
│   │
│   ├── Presentation/
│       ├── Doors/
│       │   ├── Door.cs
│       │   └── DoorMechanism.cs
│       ├── Health/
│       └── Enemies/
│
│   └── Content/
│       ├── Doors/
│       │   ├── Door.prefab
│       │   ├── DoorDefinition.asset
│       │   └── DoorPanel.prefab
│       ├── Health/
│       └── Enemies/
│
├── Editor/
│   ├── Doors/
│   ├── Health/
│   └── Enemies/
│
└── Tests/
    ├── EditMode/
    │   ├── Doors/
    │   └── Health/
    │
    └── PlayMode/
        ├── Doors/
        └── Enemies/
```

This is a representative structure, not a requirement to create every folder immediately.

Create folders when there is meaningful content to organize.

## 2. Architectural Layer First

Keep files alongside the implementation that owns them.

Examples:

- Domain models belong in Runtime/Domain.
- Use-case orchestration belongs in Runtime/Application.
- Technical integrations belong in Runtime/Infrastructure.
- MonoBehaviours and Unity presentation belong in Runtime/Presentation.
- Authored ScriptableObjects and prefabs belong in Runtime/Content.
- Custom Inspector code belongs in Editor.
- Tests belong in Tests.

A Presentation script lives in the module that owns the behavior. The prefab or ScriptableObject it loads lives in the matching Runtime/Content module folder.

Correct:

```text
Assets/Runtime/Presentation/Doors/
├── Door.cs
└── DoorMechanism.cs

Assets/Runtime/Content/Doors/
└── Door.prefab
```

Avoid:

```text
Assets/Prefabs/Environment/Doors/Door.prefab
```

Runtime/Content keeps authored assets together. Presentation keeps the scripts that bind those assets.

## 3. Module Organization

Within each architectural layer, organize by module. Folders are module boundaries.

Examples:

```text
Runtime/Domain/Doors/
Runtime/Domain/Enemies/
Runtime/Presentation/Doors/
Runtime/Presentation/Enemies/
Runtime/Infrastructure/Audio/
```

Prefer module cohesion over broad technical categories.

Do not scatter one module's implementation across unrelated folders simply because its files have different extensions. Authored assets for that module live under the matching Runtime/Content folder.

## 4. Asset-Type Subfolders

Use asset-type subfolders only when they improve navigation.

For example:

```text
Runtime/Presentation/Doors/
├── Components/
├── Materials/
├── Animations/
└── Audio/
```

These subfolders are optional.

Do not introduce additional folder depth when a feature has only a handful of files. Keep related implementation and assets easy to find.

## 5. Prefab Organization

Prefabs are authored under `Assets/Runtime/Content`, grouped by the module that owns them. This is the authoring exception to keeping assets beside Presentation scripts.

- Entity prefabs live in the Runtime/Content folder for their module.
- The composition-root script stays in Runtime/Presentation for that module.
- Reusable child prefabs may live in a meaningful Content subfolder such as Components.
- Nested prefabs should represent meaningful reuse or independent ownership.
- Avoid creating a global Prefabs directory.
- Avoid creating prefab folders that separate a module's authored assets from that module.

A prefab should be discoverable by navigating to the Content module it represents.

## 6. Editor and Test Organization

Apply the same layer-and-module principle to Editor and Tests.

Examples:

```text
Assets/Editor/Doors/
Assets/Editor/Enemies/

Assets/Tests/EditMode/Doors/
Assets/Tests/EditMode/Health/

Assets/Tests/PlayMode/Doors/
Assets/Tests/PlayMode/Enemies/
```

Editor tooling should be organized around the feature or workflow it supports.

Tests should be organized around the module being tested and the testing environment. Folders are module boundaries.

## 7. File Naming

Use PascalCase for files and match the filename to the primary type.

Examples:

| File | Primary type |
| --- | --- |
| Door.cs | Door |
| DoorState.cs | DoorState |
| DoorMechanism.cs | DoorMechanism |
| DoorDefinition.cs | DoorDefinition |
| IDamageable.cs | IDamageable |
| DoorEditor.cs | DoorEditor |

Prefer descriptive names that communicate responsibility.

Avoid generic names such as Manager, Helper, Controller, or Utility unless the name is genuinely appropriate and its responsibility is clear.

## 8. Namespace Naming

Namespaces should reflect the project and architectural location.

Example:

```text
Project.Runtime.Domain.Doors
Project.Runtime.Application.Doors
Project.Runtime.Infrastructure.Audio
Project.Runtime.Presentation.Doors
Project.Editor.Doors
Project.Tests.EditMode.Doors
```

Use module namespaces to group related types.

Avoid overly broad namespaces that collect unrelated types.

## 9. Assembly Definitions

Use assembly definitions to reinforce architectural boundaries.

Suggested assemblies:

| Assembly | Responsibility |
| --- | --- |
| Project.Domain | Unity-independent domain logic |
| Project.Application | Use cases and orchestration |
| Project.Infrastructure | Technical integrations |
| Project.Presentation | Unity-facing presentation |
| Project.Editor | Editor-only tooling |
| Project.Tests.EditMode | Edit Mode tests |
| Project.Tests.PlayMode | Play Mode tests |

Keep the dependency direction intentional:

- Domain should not reference Unity.
- Application depends on Domain.
- Infrastructure implements technical integrations and contracts as needed.
- Presentation depends on Domain and Application.
- Editor and Tests reference the assemblies they need.

Keep interfaces in the layer that owns the contract, rather than introducing circular dependencies to reach an implementation.

## 10. General Organization Rules

- Keep related files together.
- Avoid unnecessary folder depth.
- Avoid premature folder creation.
- Avoid organizing primarily by file extension.
- Keep architectural boundaries visible.
- Keep authored ScriptableObjects and prefabs in Runtime/Content, grouped by module.
- Keep Unity-specific scripts with the module and layer that own them.
- Prefer consistency over inventing a new organization scheme for each feature.

## Example: Door

A Door feature might be organized as follows:

```text
Assets/
├── Runtime/
│   ├── Domain/
│   │   └── Doors/
│   │       └── DoorState.cs
│   │
│   ├── Presentation/
│   │   └── Doors/
│   │       ├── Door.cs
│   │       ├── DoorMechanism.cs
│   │       ├── DoorInteraction.cs
│   │       ├── DoorAudio.cs
│   │       └── DoorDefinition.cs
│   │
│   └── Content/
│       └── Doors/
│           └── Door.prefab
│
├── Editor/
│   └── Doors/
│       └── DoorEditor.cs
│
└── Tests/
    ├── EditMode/
    │   └── Doors/
    │       └── DoorStateTests.cs
    │
    └── PlayMode/
        └── Doors/
            └── DoorPlayModeTests.cs
```

This keeps the domain state independent, the Unity-facing composition in Presentation, and the authored prefab in Runtime/Content.
