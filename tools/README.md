# Domain pure tests

Runs MVP domain rules without opening a Unity Scene or Editor.

```bash
export PATH="$HOME/.dotnet:$PATH"   # if needed
dotnet run --project tools/Domain.PureTests -c Release
```

Uses a tiny `UnityEngine` stub so ScriptableObject catalog defs compile alongside pure aggregates.
EditMode NUnit tests under `Assets/Tests/EditMode/` mirror the same cases for the Unity Test Runner.
