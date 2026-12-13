---
trigger: glob
globs: "**/Assets/**/*.shader, **/Assets/**/*.hlsl, **/Assets/**/*.cginc, **/Assets/**/*.compute, **/Assets/**/*.shadergraph"
---

# Shader Code Standards (Unity URP)

- File naming: `SG_[Category]_[Name]` for Shader Graph, descriptive names for HLSL/shader files.
- All uniforms/parameters must have descriptive names, `[Header]`, and appropriate hints.
- Comment non-obvious calculations; no magic numbers — use named constants or documented properties.
- Document target platform, complexity budget, and URP compatibility.
- Use `half` / `mediump` where full precision isn't needed; minimize texture samples and avoid dynamic branching in fragment shaders (use `step()`, `smoothstep()`, `lerp()`).
- No texture reads inside loops; use two-pass approach for blur effects.
- Minimize shader variants — document all keywords/variants and use feature stripping where possible.
