# Author ScriptableObjects and prefabs in Runtime/Content

Authored ScriptableObjects and prefabs live under `Assets/Runtime/Content`, grouped by module. Adapter scripts stay in `Runtime/Presentation` and load those assets. We chose this over keeping each prefab beside its Presentation script so designers author content in one place, while the scripts that bind that content stay with the module that owns the behavior.

## Considered Options

- Keep prefabs and ScriptableObjects beside the Presentation scripts that use them
- Put authored assets in a top-level Prefabs or Content folder outside Runtime
