---
project: "retro-fps"
type: "GameMechanic"
tags:
  - project
  - memory
  - "retro-fps"
  - tower
  - procedural
---

# TowerProceduralSystem (Prosedürel Kule Katı Üretimi)

> [!abstract] ARAF'TAN BAĞIMSIZ PROSEDÜREL KULE SİSTEMİ
> `RetroFPS.Run.Tower` ad alanı altında yer alan, Araf sisteminden (`ArafWorldGenerator` / `ArafDungeonGenerator`) tamamen ayrıştırılmış 3D soket tabanlı kule katı üreticisi, 15 modüler prefab, `ProceduralTower.unity` sahnesi ve çalışma zamanı kat yaşam döngüsü.

---

## 1. GENEL BAKIŞ VE ÜRETİM MİMARİSİ
- **Araf'tan Ayrık Yapı:** `TowerGenerator` (saf C#), Araf labirent veya zindan üreticilerinden bağımsız çalışır ve `RetroFPS.Run.Tower` modülü içinde kendi soket, sınır (bounds) ve yerleşim kurallarını uygular.
- **3D 6×5 m Soket Standardı:** Tüm kapı bağlantıları `TowerDoorSocket` üzerinden standart `6 m` genişlik (`StandardWidth`) ve `5 m` yükseklik (`StandardHeight`) ölçüsüne göre hizalanır. Yerel yönler `TowerDir` (`North`, `East`, `South`, `West`) ile saat yönünde 90° adımlarla (`QuarterTurns`) döndürülür; soket rolleri `TowerSocketRole` (`Entry`, `MainExit`, `SideBranch`) ile ayrılır.
- **Düz ve Yükselen Geçişler:** Ana omurga üzerinde düz geçişler (`TransitionFlat`, $\Delta Y = 0\text{ m}$) ve kat yükselten geçişler (`TransitionClimb`, $\Delta Y = +4\text{ m}$: `Trans_ClimbRamp` ve `Trans_ClimbSwitchback`) kullanılır. `MinClimbTransitions` (varsayılan `1`) ve `ClimbTransitionChance` (`0.45`) ile her katta en az bir yükselme garanti edilir.
- **Doğrusal Omurga + Opsiyonel Yan Odalar + `Cap_Wall`:**
  - Ana omurga: `Entrance -> (Transition -> Arena) x N -> BossTransition -> BossArena` (varsayılan `ArenaCount = 3`).
  - Yan odalar: Omurga üzerindeki açık `SideBranch` soketlerine rastgele opsiyonel yan odalar (`SideShrine`, `SideArmory`, `SideBonusArena`) bağlanır (`MinSideRooms = 1`, `MaxSideRooms = 2`, `SideBranchChance = 0.65`).
  - Otomatik Kapatma: Kullanılmayan tüm `SideBranch` soketleri `WallCap` (`Cap_Wall.prefab`) ile otomatik olarak mühürlenir.
- **3D AABB Çakışma ve Backtracking:** Her yerleştirme öncesi 3 eksende `Bounds` kesişimi (`OverlapTolerance = 0.05f`) denetlenir. Y ekseni dahil olduğu için `Trans_ClimbSwitchback` gibi geri dönen tırmanış modülleri alt katın üzerine çakışmadan yerleşebilir. Çıkmazlarda arama geri sarar (`MaxBacktrackRetries = 32`, `MaxLayoutAttempts = 24`).
- **Deterministik Seed Akışı:** `TowerGenerator.DeriveFloorRng(runSeed, floorIndex)` metodu `RunStream.TowerLayout` (`9`) akışını `floorIndex` salt'ı ile karıştırarak her kat için bağımsız ve tekrarlanabilir `RunRandom` üretir.

---

## 2. BİLEŞENLER VE SINIF TABLOSU

| Sınıf / Varlık | Konum | Sorumluluğu |
| :--- | :--- | :--- |
| `TowerTypes.cs` | `Scripts/Run/Tower/` | `TowerDir`, `TowerDirExtensions` (sıfır tahsisli saat yönü dönüşü), `TowerModuleKind`, `TowerSocketRole`, `TowerSocketSpec`, `TowerModuleSpec`, `TowerModuleSet`. |
| `TowerLayout.cs` | `Scripts/Run/Tower/` | `TowerSocketConnection`, `TowerPlacedModule` ve `TowerFloorLayout` (yerleşim sırası, dünya sınırları, arena/yan oda/tırmanış/duvar kapağı sayaçları). |
| `TowerGeneratorSettings.cs` | `Scripts/Run/Tower/` | Kat üretim parametreleri (`ArenaCount`, `MinSideRooms`, `MaxSideRooms`, `ClimbTransitionChance`, `OverlapTolerance`, backtracking limitleri). |
| `TowerGenerator.cs` | `Scripts/Run/Tower/` | Saf C# kat üreticisi: `DeriveFloorRng` ve `Generate`; ana omurga arama, 3D AABB çakışma kontrolü, yan oda ve `WallCap` bağlama. |
| `TowerModule.cs` | `Scripts/Run/Tower/` | Prefab kök bileşeni: `ModuleId`, `Kind`, `LocalBounds`, `Weight`, `MaxPerFloor`, soket önbelleği ve `PlayerSpawnAnchor` / `KefaretAltarAnchor` / `PurificationShrineAnchor` / `CardAltarAnchor`. |
| `TowerDoorSocket.cs` | `Scripts/Run/Tower/` | 6×5 m kapı soketi bileşeni (`StandardWidth = 6f`, `StandardHeight = 5f`) ve editör gizmosu. |
| `TowerModuleCatalog.cs` | `Scripts/Run/Tower/` | `ScriptableObject` havuz kataloğu; `BuildModuleSet()` ve tahsissiz `ResolvePrefab(kind, catalogIndex)`. |
| `TowerDirector.cs` | `Scripts/Run/Tower/` | Çalışma zamanı kat yöneticisi: modülleri `_GeneratedTower` altında örnekler, encounter/sunak kurulumunu yapar, NavMesh fırınlar, oyuncuyu ışınlar. |
| `TowerPrefabBuilder.cs` | `Scripts/Editor/` | 15 modüler prefabı ve `TowerModuleCatalog_Default.asset` kataloğunu üretir (`Missing Only` ve `Rebuild` menüleri). |
| `TowerSceneBuilder.cs` | `Scripts/Editor/` | `Assets/Scenes/ProceduralTower.unity` sahnesini kurar ve Build Settings'e kaydeder. |
| `RunDirector.SetTowerFallbackRespawn` | `Scripts/Run/RunDirector.cs` | Giriş modülü doğduğunda Araf dönüşü yedek dirilme noktasını (`_playerSpawn`) günceller. |
| `WaveSpawnDirector.SetWaveSet` | `Scripts/Combat/` | `TowerDirector` tarafından seçilen `WaveSet` varlığını arena karşılaşmasına çalışma zamanında atar. |

---

## 3. MODÜLER PREFABLAR, KATALOG VE SAHNE
- **15 Modüler Prefab (`Assets/_Project/Prefabs/Tower/`):**
  - **Entrance (1):** `Entrance/Entrance_Hall.prefab`
  - **Transitions (5):** `Transitions/Trans_Straight.prefab`, `Trans_TurnL.prefab`, `Trans_TurnR.prefab`, `Trans_ClimbRamp.prefab`, `Trans_ClimbSwitchback.prefab`
  - **Arenas (3):** `Arenas/Arena_Pit.prefab`, `Arenas/Arena_Balcony.prefab`, `Arenas/Arena_Bridge.prefab`
  - **SideRooms (3):** `SideRooms/Side_PurificationShrine.prefab`, `SideRooms/Side_Armory.prefab`, `SideRooms/Side_BonusArena.prefab`
  - **Boss (2):** `Boss/Trans_BossHall.prefab`, `Boss/Arena_Boss_Judge.prefab`
  - **Kit (1):** `Kit/Cap_Wall.prefab`
- **Tahribatsız İş Akışı (`Missing Only`):** `RetroFPS/Tower/Build Tower Prefabs (Missing Only)` (`TowerPrefabBuilder.BuildAll(false)`) yalnızca eksik prefabları üretir ve mevcut prefablar üzerindeki elle yapılan düzenlemeleri korur. Tümünü sıfırdan yazmak için `RetroFPS/Tower/Rebuild Tower Prefabs` (`BuildAll(true)`) kullanılır.
- **Katalog ve Sahne:**
  - Katalog: `Assets/_Project/Data/Tower/TowerModuleCatalog_Default.asset`
  - Sahne: `Assets/Scenes/ProceduralTower.unity` (`RetroFPS/Tower/Build Procedural Tower Scene` ile üretilir; `Player.prefab`, `CombatSystems.prefab`, `RunDirector.prefab` ve `TowerLevel` üzerinde `RuntimeNavMeshBaker` + `TowerDirector` içerir).
  - `TestLevel_Gauntlet.unity` sahnesi olduğu gibi dokunulmadan korunur.

---

## 4. ÇALIŞMA ZAMANI AKIŞI
1. **Kat İnşası (`TowerDirector.BuildFloor`):** Aktif koşunun `Seed` ve `FloorIndex` değerleriyle `TowerGenerator.Generate` çağrılır. `_GeneratedTower` geçici olarak devre dışı bırakılır, önceki katın alt nesneleri temizlenir ve yeni modüller yerleştirilir.
2. **Özel Çapa ve Encounter Bağlantıları:**
   - `Entrance`: `PlayerSpawnAnchor` üzerinden `RunDirector.SetTowerFallbackRespawn(_playerSpawn)` güncellenir. `KefaretAltar` varsayılan olarak yalnızca `floorIndex == 0` iken `KefaretAltarAnchor` üzerinde doğar (`spawnKefaretAltarEveryFloor` opsiyoneldir).
   - `Arena` & `SideBonusArena`: `WaveSetPool` (`bonusArenaWaveSetPool` varsa bonus arena için o kullanılır) üzerinden `WaveSpawnDirector.SetWaveSet` ile dalga seçilir; `TowerRoomCardAltarSpawner` yapılandırılarak oda temizlendiğinde `CardAltarAnchor` üzerinde kart sunağı doğması sağlanır.
   - `SideShrine`: `PurificationShrineAnchor` üzerinde `PurificationShrine` doğar.
3. **NavMesh ve Oyuncu Yerleşimi:** `_GeneratedTower` aktif edilir, `Physics.SyncTransforms()` çağrılır, `RuntimeNavMeshBaker.Bake(generatedRoot)` ile tüm kat tek seferde fırınlanır, ardından oyuncu giriş noktasına ışınlanır ve `OnFloorBuilt` olayı tetiklenir.
4. **Çoklu Kat Yenilemesi:** `RunEvents.OnFloorContinued` olayı dinlenir (`regenerateOnFloorContinue = true` iken); sonraki kata geçildiğinde `BuildFloorForCurrentRun()` otomatik olarak yeni katı üretir.
5. **F9 Dev Panel Kısayolları (`DevPanelActions`):**
   - `RegenerateTowerFloor()` → `TowerDirector.DevRegenerateCurrentFloor()` ile aktif katı bir sonraki seed ofsetiyle yeniden kurar.
   - `TeleportToTowerBoss()` → `TowerDirector.DevTeleportToBossRoom()` ile oyuncuyu doğrudan katın boss odasına ışınlar.

---

## 5. DOĞRULAMA VE TESTLER
- **`TowerGeneratorTests` (9/9 Test):** Determinizm (`SameSeedAndFloorReplayExactly`), katlar arası ayrışma (`ThreeFloorsHaveDistinctLayouts`), 1.000 seed stres testi (`ThousandSeedsBuildCompleteFloors`: soket bağlantıları, `WallCap` kapanışı, arena tekrarsızlığı, 3D AABB çakışmasızlık), dikey üst üste binmeme (`StackedRoomsDoNotCollide`), backtracking (`BacktracksFromBlockedPassage`), havuz limitleri (`MinimalPoolsRespectFloorLimit`), zorunlu tırmanış (`RequiredClimbsOverrideChance`), 3D ofsetli boss girişi (`OffsetBossEntrySnapsInThreeDimensions`) ve eksik katalog reddi (`RejectsIncompleteCatalog`).
- **`TowerPrefabBuilderTests`:** 15 prefabın soket yönleri ve `Trans_ClimbRamp` / `Trans_ClimbSwitchback` (`+4 m`) yükselti doğrulaması; `BuildAll(false)` ile tahribatsız üretim + 50 seed katalog doğrulaması; 4 savaş arenasınn (`Arena_Pit`, `Arena_Balcony`, `Arena_Bridge`, `Side_BonusArena`) `EncounterValidator` üzerinden 0 hata ile geçmesi; `Entrance`, `Side_PurificationShrine`, `Side_Armory` ve `Arena_Boss_Judge` (`BossEncounter`) bağlantıları.
- **`TowerDirectorTests`:** Yerleşim poz/rotasyon doğrulaması, giriş spawn çözümlemesi, `KefaretAltar` ilk kat kısıtı, `PurificationShrine` yerleşimi, önceki katın tamamen temizlenip yerine yenisinin kurulması ve arena `TowerRoomCardAltarSpawner` bağlanması.

---

## İlişkiler (Sinaptik Ağ Bağlantıları)
- [[RunRandomness]] ➔ `seeded_by` (`RunStream.TowerLayout`)
- [[ArafLabyrinthSystem]] ➔ `decoupled_from`
- [[CurseBlessingCards]] ➔ `spawns_altars_via` (`TowerRoomCardAltarSpawner`)
- [[ProjectFileMap]] ➔ `documented_in`
