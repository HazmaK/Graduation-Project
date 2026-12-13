# Commit bölme önerisi (2026-11-27) — commit YAPILMADI, kullanıcı onayı bekliyor

`main` üzerinde 165 değişiklik var. Hepsi tek commit olmasın diye iki commit öneriyorum. Kurallar:
- Yalnızca kullanıcı "commit et" derse commit atılır.
- Önce dal açılır (`feat/araf-redesign`).
- `main`'e push yalnızca "maine pushla" ile yapılır.

## Commit 1 — `feat(nav): runtime NavMesh baking and enemy ramp navigation`
Düşman navigasyonu oturumunun işi. Araf'ın çalışma anında NavMesh pişirmesi buna dayandığı için **önce bu girmeli**.
- `Scripts/Combat/Navigation/` (+ .meta), `Tests/EditMode/Navigation/` (+ .meta)
- `Scripts/Combat/BasicEnemyAI.cs`, `FlyingEyeAI.cs`, `PenitentAI.cs`
- `Prefabs/Enemies/Enemy_FlyingEye_Watcher.prefab`, `Enemy_Ghoul_Stalker.prefab`
- `Scripts/RetroFPS.Gameplay.asmdef`, `Scripts/Editor/RetroFPS.Editor.asmdef`, `Tests/EditMode/RetroFPS.Tests.EditMode.asmdef` (Unity.AI.Navigation referansı)
- `Tests/EditMode/PenitentAttackLoopTests.cs`
- `Scripts/Editor/TestLevelBuilder.cs`, `Assets/Scenes/TestLevel_Gauntlet.unity`, `Assets/Scenes/TestLevel_Gauntlet/NavMesh-Geometry.asset` (+ .meta)
- `ProjectSettings/NavMeshAreas.asset`
- `documentation/retro-fps/EnemyAIAndSpawning.md`
- `production/qa/evidence/enemy-nav-0*.png`

## Commit 2 — `feat(araf): seals, awakening, island world, void fall and violet atmosphere`
Araf yeniden tasarımı (Faz 1a, 1b, 2a, 2b, 2c, 3 ve yer tutucu sesler). Dosyalar fazlar arasında paylaşıldığı için (ArafSceneBuilder, ArafTuning, ArafThreatDirector) faz faz bölmek temiz olmaz.
**Faz 2c ve Faz 3 Unity'de doğrulandıktan sonra** atılmalı.
- Commit 1 dışındaki tüm `Scripts/`, `Tests/EditMode/` (Araf*, LabyrinthGenerator, CardOfferRoller, RunState, StringTable, LocalizationHudSwitch, CombatHudTextFit, ArafToneSynth) değişiklikleri
- `Data/Araf/*`, `Data/UI/StringTable_CombatHud_tr.asset`, `Prefabs/Araf/**`, `Prefabs/UI/CombatHud/CombatHud.prefab`, `Assets/Scenes/Araf.unity`
- Silinenler: `ArafRoom_Exit.asset`, `Room_Exit.prefab` (+ .meta). Acıma çıkışı kaldırıldı.
- Builder'ın üreteceği yeni varlıklar: `Tex_Araf_Sky.png`, mühür ışını materyali, moloz prefabları, `Art/Audio/Araf/*.wav`. Bunlar Unity koşusundan sonra ortaya çıkacak.
- `documentation/retro-fps/ArafLabyrinthSystem.md`, `production/araf-phase2-plan.md`, `production/qa/evidence/araf-*.png`
- Body: `Story: documentation/retro-fps/ArafLabyrinthSystem.md §9`

## Commit dışında bırakılacaklar (kullanıcının dosyaları ya da çöp)
- `*.psd` (kök), `Graduation Project/Screenshots/`, `Graduation Project/AgentScripts/`: başka işlere ait, dokunulmadı.
- `Scripts/production/` ve `Tests/EditMode/production/` (+ .meta): hook'ların yanlış yere yazdığı oturum logları. Silinmeleri önerilir.
- `LiberationSans SDF - Fallback.asset`: builder bunu kirletirse geri alınır.
- `production/gece-ozeti-2026-11-27.md`: kişisel özet. İsteğe bağlı.
