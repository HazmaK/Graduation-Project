---
trigger: glob
globs: "**/Assets/**/Gameplay/**/*.cs, **/Assets/**/gameplay/**/*.cs"
---

# Gameplay Code Rules

- ALL gameplay values MUST come from external config/data files (`ScriptableObject`), NEVER hardcoded.
- Use `Time.deltaTime` for ALL time-dependent calculations (frame-rate independence).
- NO direct references to UI code — use C# events (`System.Action` / `UnityEvent`) for cross-system communication.
- Every gameplay system must implement a clear interface (e.g., `RetroFPS.Combat` interfaces).
- State machines must have explicit transition tables with documented states.
- Write unit tests for all gameplay logic — separate pure C# logic from `MonoBehaviour` presentation.
- Document which design doc (`design/gdd/` or `documentation/retro-fps/`) each feature implements in code comments.
- No static singletons for game state — use dependency injection.
