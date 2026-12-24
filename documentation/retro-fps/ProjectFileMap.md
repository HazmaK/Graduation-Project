---
project: "retro-fps"
type: "ProjectFileMap"
updated: "2026-12-21"
tags:
  - project
  - architecture
  - file-map
  - "retro-fps"
---

# Project File Map (Proje Dosya Haritası)

> [!info] Tek Kaynak Klasör Haritası
> Bu doküman `graduation project` (PURGATOR / Retro FPS) deposunun ve Unity 6 (`6000.5.5f1`) projesinin güncel, düzenlenmiş klasör ve varlık haritasıdır. Tüm görsel/ses/model/materyal/doku varlıkları `Assets/_Project/Art/` altında, tüm ScriptableObject ve ayar verileri `Assets/_Project/Data/` altında, tüm prefab'lar `Assets/_Project/Prefabs/` altında, tüm C# modülleri ise `.asmdef` sınırlarıyla `Assets/_Project/Scripts/` altında toplanmıştır.

---

## 1. Repo Kökü (`c:\Users\karac\Desktop\graduation project`)

```text
graduation project/
├── project.yaml                  # CCGS tek kaynak proje konfigürasyonu (Unity 6000.5.5f1, komutlar)
├── GEMINI.md / CLAUDE.md / AGENTS.md / .cursorrules  # AI geliştirici anayasaları ve kurallar
├── AssetCreation/                # Harici DCC kaynak dosyaları (Unity dışındaki ham üretim)
│   ├── Araf/                     # Blender/Python uçurum & çevre üretim scriptleri (build_cliffs.py)
│   ├── ConceptArt/               # Silah konsept görselleri ve mockup'lar (20 PNG)
│   ├── PurgatorModeling/         # Maya proje dosyası ve sahneleri (workspace.mel, scenes/Shotgun.mb)
│   └── Textures/                 # Kaynak PSD doku çalışma dosyaları (3 PSD)
├── design/                       # Oyun tasarımı (GDD & UX spesifikasyonları)
│   ├── game-brief.md             # Ana oyun özeti
│   ├── accessibility-requirements.md
│   ├── gdd/                      # 33 sistem GDD dokümanı + systems-index.md + open-questions.md
│   ├── ux/                       # hud.md, main-menu.md, interaction-patterns.md
│   ├── registry/                 # entities.yaml
│   └── references/ghoul/         # Ghoul turnaround referansları
├── docs/                         # CCGS çerçeve dokümanları ve Unity motor referansı
│   ├── engine-reference/unity/   # Unity 6.5 API / breaking-changes / deprecated-apis referansı
│   └── architecture/ & registry/ # Mimari kayıt şablonları
├── documentation/retro-fps/      # Obsidian Vault — aktif mimari hafıza (bu dosya dahil)
├── production/                   # Üretim yönetimi, yol haritası, QA kanıtları
│   ├── roadmap.md                # Haftalık üretim planı ve hata tablosu
│   ├── milestones/               # Midterm / milestone sunum dokümanları (.docx)
│   ├── qa/evidence/              # Otomatik ve manuel QA ekran görüntüleri ve raporları
│   ├── screenshots/              # Silah / salınım ince ayar görselleri
│   ├── session-state/active.md   # Aktif oturum kontrol noktası (session memory)
│   └── ui/                       # Combat HUD, Main Menu, Pause, Localization planları
└── Graduation Project/           # Unity 6 (6000.5.5f1) ana proje klasörü
```

---

## 2. Unity Projesi (`Graduation Project/Assets/`)

```text
Assets/
├── InputSystem_Actions.inputactions   # New Input System aksiyon haritası (global)
├── Scenes/                            # Build Settings'e kayıtlı 5 ana sahne
│   ├── MainMenu.unity                 # [Index 0] Ana menü
│   ├── SampleScene.unity              # [Index 1] Test / geliştirme sahnesi
│   ├── TestLevel_Gauntlet.unity       # [Index 2] Gauntlet & Yargıç (Judge) boss arenası (+ lightmap klasörü)
│   ├── ProceduralTower.unity          # Prosedürel Kule sahnesi (TowerDirector + RuntimeNavMeshBaker)
│   ├── Araf.unity                     # [Index 3] Modüler Araf labirenti ve yüzen adalar
│   └── mert_level.unity               # [Index 4] Ekip sandbox / seviye sahnesi
├── Settings/                          # URP Pipeline, Renderer ve default post-process profilleri (7 .asset)
├── TextMesh Pro/                      # TMP kaynakları ve font atlasları
└── _Project/                          # Oyunun tüm özel kod, sanat, veri ve prefab'ları
```

---

## 3. `Assets/_Project/` Detaylı Harita

### 3.1. `Art/` — Tüm Görsel, Model, Materyal, Doku, Shader ve Ses Varlıkları
```text
Assets/_Project/Art/
├── Audio/
│   └── Araf/                     # Sfx_Araf_SealBeacon.wav, Sfx_Araf_AwakeningSting.wav (2 .wav)
├── Materials/                    # TÜM proje materyalleri tek çatı altında
│   ├── Araf/                     # Mat_Araf_* (duvar, zemin, tavan, sütun, uçurum, kart parıltısı vb. — 19 .mat)
│   ├── Boss/                     # Mat_Judge_* (Yargıç boss & kılıç materyalleri — 7 .mat)
│   ├── Enemies/                  # Mat_Ghoul_*, Mat_Eye_* (9 .mat)
│   │   ├── FlyingEye/            # Mat_Eye_ChargeOrb, Mat_Eye_AimLine (2 .mat)
│   │   └── Penitent/             # Mat_Penitent_* (6 .mat)
│   ├── Level/                    # Mat_L_*, Mat_ArenaGate (14 .mat)
│   ├── UI/                       # MenuEmbers, MenuSmoke, MenuGlow (3 .mat)
│   └── Weapons/                  # Wep_*, lambert1 (sword1), lambert2 (Shotgun), Mat_Crossbow, Mat_Crossbow_Bolt
├── Models/                       # TÜM 3D modeller (.fbx)
│   ├── Araf/Cliffs/              # Araf_Cliff_{Small,Medium,Large}.fbx (3 .fbx)
│   ├── Level/                    # Level_Blackout.fbx (1 .fbx)
│   └── Weapons/                  # Shotgun.fbx, sword1.fbx + Crossbow/{crossbow,crossbow_bolt}.fbx
├── Shaders/                      # Aktif özel shader'lar (1 .shader)
└── Textures/                     # TÜM proje dokuları (.png)
    ├── Araf/                     # Tex_Araf_Sky.png (panoramik gökyüzü)
    │   └── Cliff/                # Uçurum PBR dokuları (4 .png)
    ├── Environment/              # Stone_*, Patterned_stone_* (20 .png) + Tex_L_{BossFloor,Plat,Trim}.png (3 .png)
    ├── UI/
    │   ├── CombatHud/            # HUD ikon ve çerçeve görselleri (14 .png)
    │   └── MainMenu/             # Ana menü katmanlı arka plan ve ikon görselleri (12 .png)
    └── Weapons/                  # metal+wood.png, sword1_lambert1_*.png + Crossbow/*.png (PBR)
```

### 3.2. `Data/` — Yalnızca ScriptableObject ve Yapılandırma Verileri
```text
Assets/_Project/Data/
├── Araf/                         # ArafModuleCatalog_Default, LabyrinthKit_Araf, ArafRoomTable_Default,
│   │                             # ArafTuning_Default, ArafArenaWaves_Default (5 .asset)
│   ├── AI/                       # AggressionProfile_Araf_U0..U3 (4 .asset)
│   ├── Cards/                    # CardCatalog_Default + Lanet/Lütuf kartları (16 .asset)
│   └── Rooms/                    # ArafRoom_* oda tanımları (4 .asset)
├── Boss/                         # JudgeBossConfig.asset (1 .asset)
├── Level/                        # New Terrain.asset (mert_level arazi verisi — 1 .asset)
├── Rendering/
│   ├── Lighting/                 # New Lighting Settings.lighting (TestLevel_Gauntlet ışık ayarı)
│   └── PostFx/                   # PostFxConfig_Default + 6 Volume profili (Base, Araf, Boss, BossPhase2, LowHealth, Death)
├── Tower/                        # TowerModuleCatalog_Default.asset (prosedürel kule modül kataloğu)
├── UI/                           # MenuTheme_KanVeKemik, HudTheme_KanVeKemik, HudConfig_Default,
│                                 # StringTable_{MainMenu,CombatHud}_tr, MainMenu_DynamicFallback (6 .asset)
└── Waves/                        # WaveSet_Gauntlet_*, WaveSet_Room02_*, WaveSetPool_Gauntlet (6 .asset)
```

### 3.3. `Prefabs/` — Tüm Sahne ve Sistem Prefab'ları
```text
Assets/_Project/Prefabs/
├── Araf/                         # Araf_HubPortal, Araf_SealBeacon, Araf_SealLightPillar, CardAltar (4 .prefab)
│   ├── Kit/                      # Eski/yardımcı Araf yapı kiti (11 .prefab)
│   ├── Rooms/                    # Araf oda şablon prefab'ları (4 .prefab)
│   └── Dungeon/                  # Modüler Araf zindan sistemi
│       ├── Corridors/            # 7 modüler koridor prefab'ı
│       ├── Exterior/             # 9 dış mekân / ada / uçurum prefab'ı
│       ├── Hub/                  # 1 merkez hub prefab'ı
│       ├── Kit/                  # 3 zindan kit prefab'ı
│       ├── Rooms/                # 4 modüler oda prefab'ı
│       └── Meshes/               # Modüler zindan mesh asset'leri (55 .asset + Exterior/ 12 .asset)
├── Enemies/                      # Enemy_Ghoul_Stalker, Enemy_FlyingEye_Watcher, Enemy_Penitent_Kefaretci,
│                                 # Boss_Judge, Sword_Judge, Judge_ArenaAmmoCache (6 .prefab)
├── Level/                        # Seviye kapı/prop prefab'ları (2 .prefab)
├── Player/                       # Player.prefab (iç içe CombatHud, PauseMenu, PostFx_Rig içerir)
├── Rendering/                    # PostFx_Rig.prefab
├── Systems/                      # CombatSystems.prefab, RunDirector.prefab
├── Tower/                        # 15 modüler kule prefab'ı (Entrance, Transitions, Arenas, SideRooms, Boss, Kit)
└── UI/
    ├── CombatHud/                # CombatHud.prefab
    ├── MainMenu/                 # Ana menü ve satır prefab'ları (8 .prefab)
    ├── Pause/                    # PauseMenu.prefab
    └── Shared/                   # SettingsPanel.prefab (Ana Menü + Duraklatma ortak paneli)
```

### 3.4. `Resources/` — Runtime `Resources.Load` Varlıkları
```text
Assets/_Project/Resources/
├── Difficulty/                   # DifficultyPresetTable.asset + 3 zorluk profili (4 .asset)
└── Localization/                 # LocalizationCatalog.asset (EN/TR dil kataloğu)
```

### 3.5. `Scripts/` — Assembly Definition (`.asmdef`) Tabanlı Modüler C# Mimarisi
```text
Assets/_Project/Scripts/
├── RetroFPS.Gameplay.asmdef      # Ana oynanış derlemesi
├── Core/                         # [RetroFPS.Core.asmdef] Sıfır bağımlılıklı çekirdek katman
│   ├── Gameplay/                 # Temel yardımcılar ve sabitler (3 .cs)
│   ├── Interfaces/               # IDamageable, IStunnable, IEncounterEnemy, IGuardBreakable vb. (10 .cs)
│   ├── Localization/             # Dil sağlayıcı arayüzleri ve sözlükler (2 .cs)
│   ├── Presentation/             # Paylaşılan görünüm sözleşmeleri (4 .cs)
│   ├── Settings/                 # Oyun ayarları ve kalıcılık (9 .cs)
│   └── Stats/                    # StatSheet, StatModifier, PlayerStats (5 .cs)
├── Combat/                       # Düşman AI, saldırı token'ları, VFX, hasar, drop'lar (56 .cs)
│   ├── Boss/                     # Yargıç (Judge) boss state machine ve tehlikeleri (11 .cs)
│   ├── Difficulty/               # Zorluk ölçekleme ve yöneticisi (4 .cs)
│   └── Navigation/               # Runtime NavMesh ve yol bulma (8 .cs)
├── Environment/                  # Çevre efektleri ve gym builder yardımcıları (2 .cs)
├── Player/                       # Hareket, kamera, can, Karşı Hüküm parry (7 .cs)
│   └── Feel/                     # Spring, PlayerCameraFeel (2 .cs)
├── Weapons/                      # WeaponBase, Arbalest, Executioner Blade, Gothic Shotgun (13 .cs)
├── Rendering/PostFx/             # [RetroFPS.PostFx.asmdef] PostFxMixer, PostFxDirector, PostFxConfig (3 .cs)
├── Run/                          # Koşu yaşam döngüsü ve RunDirector (11 .cs)
│   ├── Araf/                     # Araf atmosfer, düşüş, tehdit ve portal sistemleri (14 .cs)
│   ├── Cards/                    # Lanet/Lütuf kartları, sunak ve envanter (8 .cs)
│   └── Labyrinth/                # Labirent üretimi ve direktörü (28 .cs)
│       └── Dungeon/              # Modüler soket tabanlı zindan üreticisi (7 .cs)
├── Tower/                        # [RetroFPS.Run.Tower] Prosedürel kule üretimi, soketler ve TowerDirector (8 .cs)
├── UI/                           # CrosshairHUD (1 .cs)
│   ├── HUD/                      # [RetroFPS.HUD.asmdef] Data (1), Logic (8), Views (16)
│   ├── Menu/                     # [RetroFPS.Menu.asmdef] Data (3), Logic (8), Views (12)
│   └── Pause/                    # [RetroFPS.Pause.asmdef] Logic (1), Views (2)
└── Editor/                       # [RetroFPS.Editor.asmdef] Sahne/Prefab/HUD/Boss/Araf builder'ları (21 .cs)
```

### 3.6. `Tests/` — Otomatik Birim ve Prefab Testleri
```text
Assets/_Project/Tests/EditMode/   # [RetroFPS.Tests.EditMode.asmdef] 86 test dosyası (1174 test vakası)
├── Navigation/                   # NavMesh & yol bulma testleri (2 .cs)
└── PostFx/                       # PostFxMixer testleri (1 .cs)
```

---

## İlişkiler (Sinaptik Ağ Bağlantıları)
- ⬅️ [[START_HERE_AI_CONSTITUTION]] ➔ `defines_project_layout`
- [[CodebaseDependencyGraph]] ➔ `maps_script_dependencies`
- [[CollaborationAndGitWorkflow]] ➔ `enforces_prefab_and_folder_workflow`
