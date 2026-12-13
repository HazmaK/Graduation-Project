---
trigger: glob
globs: "**/tests/**, **/Assets/**/Tests/**/*.cs"
---

# Test Standards (Unity NUnit)

- Test naming follows C# / NUnit conventions — every name says the scenario and the expected result:
  - Class `[System]Tests` in a file of the same name, method `[Scenario]_[Expected]` in PascalCase.
- Every test must have a clear Arrange / Act / Assert structure.
- Unit tests must not depend on external state (filesystem, network, database).
- Integration tests must clean up after themselves.
- Performance tests must specify acceptable thresholds and fail if exceeded.
- Test data must be defined in the test or in dedicated fixtures, never shared mutable state.
- Mock external dependencies — tests should be fast and deterministic.
- Every bug fix must have a regression test that would have caught the original bug — **watch it fail before you trust it**: run the new test against the unfixed code, confirm it fails, then apply the fix and confirm it passes.
