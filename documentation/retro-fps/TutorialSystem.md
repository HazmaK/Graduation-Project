---
project: "retro-fps"
type: "SystemArchitecture"
tags:
  - project
  - memory
  - "retro-fps"
  - tutorial
  - onboarding
  - hud
  - menu
---

# Tutorial System

The four sections in `Assets/Scenes/Tutorial.unity` teach the Tower controls in order. Regenerate the HUD with **RetroFPS / Build Combat HUD**, then the wing with **RetroFPS / Tutorial / Build Tutorial Scene**.

| Section | Z (m) | Objective |
| --- | --- | --- |
| EntranceAndBlade | 0-64 | Slide through the 1.3 m arch with 1.45 m clearance. Vault the stone, lunge at the first ghoul, then chain Lunge into Meteor Slam above three ghouls. |
| Arbalest | 64-98 | Unlock slot 1, fire bolts, then super-detonate a stake in a group of three. A second group clear opens the gate even without a super-detonation. |
| ShotgunHook | 98-134 | Unlock slot 3, latch and release before landing on the far deck, fire the shotgun there and clear both enemies. The west ramp returns to the near deck. |
| ArenaAndCards | 134-172 | Start at up to 75 HP and reflect a Watcher orb with Q or MMB. Each kill drops two Health Orbs. A second kill bypasses the reflection requirement. Fight three ghouls and one eye, wait 1.2 seconds, then fight three ghouls and two eyes. Pick or refuse a card to reveal the north portal. |

## Scene and run ownership

`TutorialDirector` owns the temporary Tower-phase run, damage protection, 65 HP recovery floor and ammunition minimums. Only slot 2 starts unlocked. The director restores protection and slot access on disable and clears the run it published. The scene uses the Player prefab's PostFx rig, the Tower scene defaults and `TowerFloorEscalation.GetProfile(0)`. It has no RunDirector, Araf transition, run save or shard payout.

`TutorialSceneBuilder` wires inactive enemy prefab instances in ten groups including the stake and Watcher retries. The director caches actors on enable, tracks up to eight live enemies and evaluates clears in LateUpdate after hit events. A disabled exit gate stays open. Station exit never clears instructions. The HUD queues the next instruction behind the green completion flash.

`CardOfferRoller.TryRollTower` uses the default catalog. `ArenaClearCardOfferDirector.TriggerDirectOffer` runs the normal sequence. The chosen card belongs to the sandbox inventory and skips permanent codex discovery. Walking into the orange trigger saves completion and transfers card IDs via TutorialEvents. RunDirector applies them before publishing a fresh Tower run and notifies the HUD on Start. Resumes discard the buffer. With hints enabled, TutorialHintDirector pins Kefaret Altar until interaction, leaving range or crossing the entrance exit.

## Discovery hints

`TutorialHintDirector` (`TutorialEvents.IsInTutorial == false` ve `GameSettings.Current.ShowTutorialHints == true` iken) her ipucunu profil başına 1 kez yayınlar:

| Bit | `TutorialHintId` | Tetikleyici Olay |
| :---: | :--- | :--- |
| 0 | `KefaretAltar` | `RunEvents.OnAltarPromptChanged(true)` |
| 1 | `CurseBlessingCards` | `RunEvents.OnCardOfferOpened` |
| 2 | `OathFork` | `RunEvents.OnTowerChoiceChanged(left != null)` |
| 3 | `ActiveRelic` | `RunEvents.OnActiveRelicChanged(id != None)` |
| 4 | `BoneKeyAndReliquary` | `RunEvents.OnBoneKeysChanged(> 0)` veya `RunEvents.OnWorldPromptChanged` (`hud.prompt.locked_open` / `locked_need_key` / `supplies_open` / `supplies_need_key` / `cursed_open`) |
| 5 | `PurificationShrine` | `RunEvents.OnPurifyPromptChanged(true)` |
| 6 | `ArafSecondChance` | `RunEvents.OnEnteredAraf` |
| 7-11 | Relic-specific hints | First activation of each relic type |
| 12 | CardCodex | First card acquired outside the tutorial |

---

## İlişkiler (Sinaptik Ağ Bağlantıları)
- [[ProjectOverview]] ➔ `part_of_onboarding`
- [[MainMenuAndSettings]] ➔ `extends_menu_and_settings`
- [[PauseMenu]] ➔ `supports_tutorial_skip`
- [[CombatHudArchitecture]] ➔ `renders_hints_via` (`TutorialHintToastView`)
- [[TowerProceduralSystem]] ➔ `transitions_into`
- [[CoreLoopAndPurgatory]] ➔ `defers_araf_discovery_to_tower`
