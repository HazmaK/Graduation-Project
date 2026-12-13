---
trigger: glob
globs: "**/Assets/**/AI/**/*.cs, **/Assets/**/Ai/**/*.cs, **/Assets/**/ai/**/*.cs"
---

# AI Code Rules

- AI update budget: 2ms per frame maximum — profile to verify (0 B GC in `Update`/`FixedUpdate`).
- All AI parameters must be tunable from data files (perception ranges, timers, weights).
- AI must be debuggable: implement visualization hooks for all AI state (paths, perception cones, decision trees).
- AI should telegraph intentions — players need time to read and react.
- Prefer utility-based or behavior tree approaches over hard-coded if/else chains.
- Group AI must support formation, flanking, and role assignment from data (e.g., attack tokens).
- All AI state machines must log transitions for debugging.
- Never trust AI input from the network without validation.
