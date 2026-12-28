---
tags: [system, tutorial, settings]
updated: 2026-12-27
---

# Tutorial Core

`RetroFPS.Tutorial.TutorialFlowState` tracks thirteen ordered objectives in four rooms. A completed step cannot be credited twice. The stake objective permits one retry. The shotgun crossing requires a hook. Counter-Verdict accepts a projectile reflection and kill or two Watcher kills. TutorialEvents carries ordered card IDs and an independent arrival flag across one scene load. Subsystem registration resets both. See [[TutorialSystem]] for the room layout and sandbox lifecycle.

The schema 2 profile stores tutorial invitation, completion and thirteen discovery flags. Resetting hints leaves completion unchanged. [[MainMenuAndSettings]] owns the showTutorialHints preference.

`TutorialEvents` istasyon metin anahtarlarını, keşif isteklerini ve hedef sahneyi taşır. `PlayerHealth.PreventDeath` normal ve savuşturulamayan hasarda canı en az 1 tutar. `ArbalestImpalerBolt.OnImpalerDetonated` her patlamanın süper olup olmadığını bildirir. `PauseRuntime` eğitimden çıkarken kayıtlı Kule koşusunu silmez ve sahne yüklemesinden hemen önce eğitim modunu kapatır.
