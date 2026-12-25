# Save System Architecture

## Overview
The roguelite run-save system persists active run state across floor transitions and scene reloads while keeping `RetroFPS.Core` decoupled from gameplay and UI assemblies.

## Slice 1: Core Persistence & Runtime Contract (`RetroFPS.Save` in `RetroFPS.Core`)
- **`RunSaveData`**: Versioned, `[Serializable]` checkpoint snapshot (`SchemaVersion`, `Seed`, `FloorIndex`, `Phase`, `SceneName`, `ElapsedSeconds`, `CardIds`, player vitals/ammo, RNG stream states, and bounty counters). Implements `ISerializationCallbackReceiver` with `IsStructurallyValid()` and `EnsureValid()` self-repair.
- **`RunSaveSummary`**: `readonly struct` preview (`HasSave`, `FloorNumber`, `CardCount`, `ElapsedSeconds`, `SceneName`, `IsInAraf`, `SavedAtUtcTicks`) returned without loading full runtime state.
- **`RunSaveRuntime`**: Static facade (`HasValidSave`, `PeekSummary()`, `Load()`, `Save(RunSaveData)`, `Delete()`, `SetPendingResume(RunSaveData)`, `ConsumePendingResume()`, `HasPendingResume`, `SetForTesting(RunSaveData)`, `ResetForTesting()`).

### Checkpoint lifecycle

`SaveFileIO` stages JSON in a sibling `.tmp` file and keeps the previous generation in `.bak`. The profile and run use separate files. The run loader validates the header before repairing counters so a damaged primary can fall back to its backup.

`RunDirector` consumes the queued run once in Awake. `RunSaveMapper` applies permanent stats, replays card acquisitions and upgrades, and restores the offer history, record, relic, keys, bounty progress and eleven four-word random stream slots. Publishing the run transfers its bounty counters through the normal tracker reset.

Floor construction, resolved offers, Araf entry and escape, floor clearance and leaving through pause create checkpoints. A cleared floor targets the next floor even while the summary is open. True death and restarts clear all generations. Resume uses the tower scene and reconstructs the floor or Araf entrance. The checkpoint omits individual enemy positions and encounter progress. Player resources are applied after startup and any Araf revival, before floor-start writes can replace the checkpoint.

## Slice 2: Main Menu Integration (`RetroFPS.Menu` & `RetroFPS.Editor`)
- **`MainMenuStateMachine`**:
  - Adds `MainMenuState.NewGameConfirm` and `MenuFocusTarget.Continue` / `MenuFocusTarget.NewGameNo`.
  - Constructor accepts optional trailing `bool hasActiveSave = false, string continueSceneName = null`.
  - On `FirstLoad` completion, focuses `Continue` when `hasActiveSave` is true, otherwise `Start`.
  - `Continue()` transitions `Root` -> `Loading` (`IsContinuingRun = true`) and raises `MenuEvents.RaiseStartRequested(continueSceneName)`.
  - `Start()` transitions `Root` -> `NewGameConfirm` (focusing `NewGameNo`) when `hasActiveSave` is true; otherwise starts immediately (`IsContinuingRun = false`).
  - `ConfirmNewGame()` clears `hasActiveSave`, sets `IsContinuingRun = false`, and loads the default gameplay scene.
  - `Back()` from `NewGameConfirm` returns to `Root` focusing `Start`; `LoadFailed()` restores focus to `Continue` if `hasActiveSave`, else `Start`.
- **`MainMenuController`**:
  - Peeks `RunSaveRuntime.PeekSummary()` in `Awake()`, toggles `continueItem`, and prewarms `continueSummaryLabel` in `PrewarmLabels()` / `RefreshLanguage()` (zero-GC in `Update`).
  - `ContinueRun()` loads `RunSaveData`, calls `RunSaveRuntime.SetPendingResume(save)`, and invokes `machine.Continue()`.
  - `ConfirmNewGame()` calls `RunSaveRuntime.Delete()` and invokes `machine.ConfirmNewGame()`.
  - Manages `newGameDialog` fade group, input gating, and focus trapping alongside `quitDialog` and `revertDialog`.
- **`MainMenuBuilder` & `StringTable_MainMenu_tr.asset`**:
  - Adds `menu.continue`, `menu.continue_summary_format`, and `menu.new_game_prompt` (TR/EN).
  - Builds and wires `Continue` (with `Summary` `TMP_Text`) and `NewGameConfirm` dialog in `MainMenuCanvas` and `WireScene`.
  - `PauseMenuBuilder.cs` `pause.main_menu_prompt` is preserved as-is to maintain compatibility with `PauseStringTableTests`.
