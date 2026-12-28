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
> `RetroFPS.Run.Tower` ad alanı altında yer alan, Araf sisteminden (`ArafWorldGenerator` / `ArafDungeonGenerator`) tamamen ayrıştırılmış 3D soket tabanlı kule katı üreticisi, 17 modüler prefab, `ProceduralTower.unity` sahnesi ve çalışma zamanı kat yaşam döngüsü.

---

## 1. GENEL BAKIŞ VE ÜRETİM MİMARİSİ
- **Araf'tan Ayrık Yapı:** `TowerGenerator` (saf C#), Araf labirent veya zindan üreticilerinden bağımsız çalışır ve `RetroFPS.Run.Tower` modülü içinde kendi soket, sınır (bounds) ve yerleşim kurallarını uygular.
- **3D 6×5 m Soket Standardı:** Tüm kapı bağlantıları `TowerDoorSocket` üzerinden standart `6 m` genişlik (`StandardWidth`) ve `5 m` yükseklik (`StandardHeight`) ölçüsüne göre hizalanır. Yerel yönler `TowerDir` (`North`, `East`, `South`, `West`) ile saat yönünde 90° adımlarla (`QuarterTurns`) döndürülür; soket rolleri `TowerSocketRole` (`Entry`, `MainExit`, `SideBranch`) ile ayrılır.
- **Düz ve Yükselen Geçişler:** Ana omurga üzerinde düz geçişler (`TransitionFlat`, $\Delta Y = 0\text{ m}$) ve kat yükselten geçişler (`TransitionClimb`, $\Delta Y = +4\text{ m}$: `Trans_ClimbRamp` ve `Trans_ClimbSwitchback`) kullanılır. `MinClimbTransitions` (varsayılan `1`) ve `ClimbTransitionChance` (`0.45`) ile her katta en az bir yükselme garanti edilir.
- **Doğrusal Omurga + Opsiyonel Yan Odalar + `Cap_Wall`:**
  - Ana omurga: `Entrance -> (Transition -> Arena) x N -> BossTransition -> BossArena` (varsayılan `ArenaCount = 3`).
  - Kat başına 2–3 yan oda vardır. Üçüncü oda için olasılık %65. Dallar doğrudan, dönüşlü koridor üzerinden veya iki hedefli T kavşağıyla bağlanır. Gizli oda bu bütçenin dışındadır.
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
| `TowerPrefabBuilder.cs` | `Scripts/Editor/` | 17 modüler prefabı ve `TowerModuleCatalog_Default.asset` kataloğunu üretir (`Missing Only` ve `Rebuild` menüleri). |
| `TowerSceneBuilder.cs` | `Scripts/Editor/` | `Assets/Scenes/ProceduralTower.unity` sahnesini kurar ve Build Settings'e kaydeder. |
| `RunDirector.SetTowerFallbackRespawn` | `Scripts/Run/RunDirector.cs` | Giriş modülü doğduğunda Araf dönüşü yedek dirilme noktasını (`_playerSpawn`) günceller. |
| `WaveSpawnDirector.SetWaveSet` | `Scripts/Combat/` | `TowerDirector` tarafından seçilen `WaveSet` varlığını arena karşılaşmasına çalışma zamanında atar. |

---

## 3. MODÜLER PREFABLAR, KATALOG VE SAHNE
- **17 Modüler Prefab (`Assets/_Project/Prefabs/Tower/`):**
  - **Entrance (1):** `Entrance/Entrance_Hall.prefab`
  - **Transitions (6): Trans_OathFork,** `Transitions/Trans_Straight.prefab`, `Trans_TurnL.prefab`, `Trans_TurnR.prefab`, `Trans_ClimbRamp.prefab`, `Trans_ClimbSwitchback.prefab`
  - **Arenas (3):** `Arenas/Arena_Pit.prefab`, `Arenas/Arena_Balcony.prefab`, `Arenas/Arena_Bridge.prefab`
  - **SideRooms (4): Side_EmberVault,** `SideRooms/Side_PurificationShrine.prefab`, `SideRooms/Side_Armory.prefab`, `SideRooms/Side_BonusArena.prefab`
  - **Boss (2):** `Boss/Trans_BossHall.prefab`, `Boss/Arena_Boss_Judge.prefab`
  - **Kit (1):** `Kit/Cap_Wall.prefab`

### Yol seçimi ve ilerleme

İlk katta Pit başlangıç ağırlığı 4, Balcony 1 ve Bridge 0,25 olur. Sonraki seçimlerde az kullanılan arena önceliklidir. İlk ana oda özel kural almaz. Sonra katın özel kural olasılığı rota ilerlemesiyle çarpılır. Gauntlet dalga havuzu kısa karşılaşmadan uzuna sıralanmalıdır. İlk katta üç ana savaş sırasıyla 23, 46 ve 66 düşman içerir. Sonraki katlar 4 ve 5 arenaya uzar.

İlk ve son arena arasındaki **Trans_OathFork** iki sabit kural sunar. Seçim anında diğer yol iki uçtan kapanır. Yollar bir sonraki arenadan önce birleşir. Seçilen kural yalnızca o savaşta kat çarpanlarının üzerine uygulanır. Kavşak kuralları rastgele oda havuzuna girmez.

| Kural | Düşman için artış | Düşman için azalış | Zafer bonusu |
| --- | --- | --- | --- |
| Cam Dişler | Hasar %20 | Can %15 | 4 ruh cevheri |
| Taş Muhafızlar | Can %20 | Hız %15 | 2 ruh cevheri ve yüksek nadir kart ağırlığı |
| Hücum | Hız %15 | Can %10 | 4 ruh cevheri |
| Ağır Darbe | Hasar %15 | Hız %10 | 2 ruh cevheri ve yüksek nadir kart ağırlığı |
| Boş Zırh | Can %20 | Hasar %15 | 4 ruh cevheri |
| Sürü | Hız %15 | Hasar %10 | 2 ruh cevheri ve yüksek nadir kart ağırlığı |

| Oyuncu kuralı | Kazanç | Bedel | Zafer bonusu |
| --- | --- | --- | --- |
| Kan Vergisi | Her 3 kılıç isabetinde 5 can | Alınan hasar %12 artar | 4 ruh cevheri |
| Keskin Göz | Her 2 kritik isabette 1 irade | İrade dolum süresi %25 uzar | 2 ruh cevheri ve yüksek nadir kart ağırlığı |
| Çapraz İkmal | Pompalı isabeti 2 ok, her 5 arbalet isabeti 1 fişek verir | Toplanan mühimmat %30 azalır | 4 ruh cevheri |
| Kan Bağı | Son isabetten farklı silahla iki kez isabet kaydedince 5 can | Küre düşme şansı %30 azalır | 2 ruh cevheri ve yüksek nadir kart ağırlığı |
| Artçı Darbe | Atılmadan sonraki ilk silah isabetine %30 ek hasar, birikmez | İrade dolum süresi %20 uzar | 4 ruh cevheri |
| Son Nefes | Can yarının altındayken %25 ek hasar | İyileşme %15 azalır | 2 ruh cevheri ve yüksek nadir kart ağırlığı |

**TowerOathFork.Pairs** 12 farklı eşleşmeyi döndürür. Altısında iki oyuncu kuralı, altısında bir oyuncu ve bir düşman kuralı yarışır. Ardışık eşleşmelerde ortak kural yoktur. **MetaProfileData.nextTowerOath** yeni kule koşusu başlarken ilerler. Kayıttan devam etmek sırayı ilerletmez. **RunState.TowerOath** başlangıç sırasını **RunSaveData** içinde saklar. Her kat bir sonraki eşleşmeyi kullanır. Eski kayıtlar sıfırdan başlar.

Önizleme, kavşağa girişte eldeki silahı, kartları ve etkin setleri okur. Örneğin Kısa Ömürlü Kor kartı Kan Bağı için silah değiştirirken hasar avantajı sağlar. Teklif değerleri sabit kalır. **TowerPlayerPact** savaş başladığında silahların kendi isabet olaylarına bağlanır. Gecikmeli isabeti üreten silah sayılır. Pompalının tek atışındaki saçmalar tek bildirim verir. İyileşme, mühimmat ve hasar mevcut sınırları kullanır. Savaş bittiğinde, sıfırlandığında, oda devre dışı kaldığında veya kuleden çıkıldığında geçici çarpanlar ve sayaçlar temizlenir. Yeniden denemede aynı kural sıfır sayaçla başlar.

**TowerBannerToastView** girişte iki teklifin şartlarını gösterir. **TowerRoomModifierController** seçim olayına abone olur ve kazançları oda temizlendiğinde uygular. Nadir kart bonusu olan seçeneklerde nadir ağırlık çarpanı 1,10 ve yadigâr ağırlık çarpanı 0,15 olur. Diğer seçeneklerde normal kat ilerlemesi geçerlidir.

**CompletedArenas** konumun ana rota üzerindeki ilerlemesini, **BranchDepth** ana yola olan bağlantı mesafesini belirtir. İlk ana savaştan sonra altın anahtar işaretli tek bir yan sınav oluşturulur. T kavşağı üretme denemesi üç yan odalı katlarda ilk katta %50, sonrasında %75 olasılıklıdır. Geometri uygun değilse bağımsız bağlantılar denenir. Yan sınav ve hizmet odaları isteğe bağlıdır. Gizli oda önce arena duvarlarında, yer bulunamazsa uygun geçişlerde denenir.

### Demo katının hareket rotaları

`TowerPrefabBuilder.BuildCourts` dört savaş odasının her biri için üç düzen üretir. `TowerInteriorVariant` bunlardan birini etkinleştirir. Dış ölçüler, soketler ve kat üretim kuralları bütün düzenlerde sabit kalır. Geometri mevcut Level materyallerini ve metre bazlı UV ölçeğini kullanır.

| Oda | Oyuncunun rota seçimi |
| --- | --- |
| Crypt Pit | Dış halkada hızlanma, çapraz dikilitaşların arasından geçme, çift set veya iki yönlü orta rampa |
| Bone Balcony | Karşılıklı galeriler, iki rampalı tek tribün veya kaydırılmış kanatlar arasında kancayla geçiş |
| Ossuary Bridge | 4 m yüksekliğindeki köprüden ateş etme veya alt geçitten baskıyı kırma. Rampalar iki yakayı zemine bağlar. |
| Bonus Trial | Dar alanda çapraz siperler, alçak setler veya merkez sütunları arasında sıçrama |
| Judge | Yan rampalardan kürsüye saldırma, ön sütunlarda görüş hattını kesme ve yan sıçrama plakalarıyla merkezden uzaklaşma |

Düz geçişte orta şerit açıktır. Dönüşlerde ışıklı işaretler çıkış tarafına doğru uzar. Tırmanışlarda yürüyüş hattı ile sıçrama plakası ayrılmıştır. Boss koridorunda daralan kemerler ve koyu zemin son karşılaşmayı haber verir.

`TowerPrefabBuilderTests.WalkableRoutes_ConnectDoorsAndGroundSpawnsInEveryLayout` her düzeni ayrı ayrı `RuntimeNavMeshBaker` ile hazırlar. Kapılara, kara düşmanı doğuş noktalarına ve seçili etkileşim noktalarına tam yol arar. Hava doğuşlarını ve fiziksel açıklıkları ayrıca `EncounterValidator` kontrol eder.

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
- **`TowerPrefabBuilderTests`:** 17 prefabın soket yönleri ve `Trans_ClimbRamp` / `Trans_ClimbSwitchback` (`+4 m`) yükselti doğrulaması; `BuildAll(false)` ile tahribatsız üretim + 300 seed katalog doğrulaması; 4 savaş arenasının (`Arena_Pit`, `Arena_Balcony`, `Arena_Bridge`, `Side_BonusArena`) `EncounterValidator` üzerinden 0 hata ile geçmesi; `Entrance`, `Side_PurificationShrine`, `Side_Armory` ve `Arena_Boss_Judge` (`BossEncounter`) bağlantıları.
- **`TowerDirectorTests`:** Yerleşim poz/rotasyon doğrulaması, giriş spawn çözümlemesi, `KefaretAltar` ilk kat kısıtı, `PurificationShrine` yerleşimi, önceki katın tamamen temizlenip yerine yenisinin kurulması ve arena `TowerRoomCardAltarSpawner` bağlanması.

---

## İlişkiler (Sinaptik Ağ Bağlantıları)
- [[RunRandomness]] ➔ `seeded_by` (`RunStream.TowerLayout`)
- [[ArafLabyrinthSystem]] ➔ `decoupled_from`
- [[CurseBlessingCards]] ➔ `spawns_altars_via` (`TowerRoomCardAltarSpawner`)
- [[ProjectFileMap]] ➔ `documented_in`
