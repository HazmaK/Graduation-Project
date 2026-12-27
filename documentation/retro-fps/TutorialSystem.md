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

# TutorialSystem (2 Katmanlı Eğitim & Keşif İpucu Sistemi)

> [!abstract] SINAV AVLUSU (4 ODALI PROVING GROUNDS) + KEŞFETTİKÇE ÖĞRETEN İPUÇLARI
> Oyuncuya temel hareket, İrade (Will), silah sinerjileri ve Karşı Hüküm (Parry) kas hafızasını oynanabilir 4 odalı `Tutorial.unity` sahnesinde kazandıran; Kule ve Araf'taki derin roguelite sistemlerini ise ilk karşılaşıldığında tek seferlik bağlamsal ipuçlarıyla öğreten sıfır-GC eğitim mimarisi.

---

## 1. TASARIM KARARLARI
1. **6 Odalı Oynanabilir Savaş & Akrobasi Akışı (`Assets/Scenes/Tutorial.unity`, tüm tabanlar `Y >= 1 m`):**
   - **Oda 1 (Hareket & İrade, `Z = 0..34`, `Y = 4 m`, çukur `Y = 1 m`):** Alçak kemer altında **Kayma (`C/Ctrl`)**, 5.2 m kırık köprü üstünden **Atılma (`Space + Shift`)** ve güvenli geri dönüş rampası, `TowerJumpPad` ile `+4 m` (`Y = 8 m`) üst galeriye çıkış.
   - **Oda 2 (Arbalet Galerisi `[1]`, `Z = 34..64`, `Y = 8 m`):** 2 gerçek Ghoul Stalker ➔ **Kor Kazığı (`RMB`) + Süper Patlama** ile temizleyip `Room2_ExitGate`'i açma (parry/tekniksiz 2 dalga güvenlik açılımı + aynı kare ölüm senkronizasyonu).
   - **Oda 3 (Cellat Meydanı `[2]`, `Z = 64..98`, `Y = 8 m`, `h = 11 m`):** 3 aşamalı yakın dövüş arenası: (A) 2 Ghoul'a **Hücum (`Lunge`)**, (B) `TowerJumpPad` / yükseltilmiş balkondan çukur içindeki 2 Ghoul'a **Lunge + Meteor Slam Kombosu**, (C) çıkıştaki çatlak **`BladeSecretWall`** köz mührünü Kılıç `RMB` ile parçalayıp 4. odaya geçme.
   - **Oda 4 (Avcı Köprüsü `[3]`, `Z = 98..130`, `Y = 8 m`, çukur `Y = 5 m` + çift rampa + tavan `TowerHookAnchor` + `Y = 9.5 m` platform):** 1 Uçan Göz + 1 Ghoul ➔ **Et Kancası (`Meat Hook`)** ile çekilip Gotik Pompalı ile yakından patlatarak `Room4_ExitGate`'i açma.
   - **Oda 5 (Karşı Hüküm & Can Küresi, `Z = 130..156`, `Y = 8 m`):** Girişte can `75`'e çekilir; tek kontrollü `Enemy_FlyingEye_Watcher` doğar. Başarılı `Q` / Orta Tık parry + öldürme kapıyı açar ve 2 garantili `HealthOrb` düşürür *(parry yapmadan 2 kesimde güvenlik açılımı)*.
   - **Oda 6 (Serbest Arena & Kule Kapısı, `Z = 156..184`, `Y = 8 m`):** 2 `CombatDummy`, `TowerJumpPad`, `TowerHookAnchor`, kalıcı cephane ve `[E]` etkileşimli **Kule Kapısı (`TutorialPortalInteractable`)** ➔ `tutorialCompleted = true` kaydedilip doğrudan **`ProceduralTower`** yüklenir.
   - **Kalıcı Görev Yazıları:** Oyuncu istenen görevi tamamlamadan istasyon tetikleyicisinden geri çıksa bile ekrandaki görev yazısı kaybolmaz; yalnızca görev tamamlandığında yeşil parlama + sesle kapanır veya yeni bir tamamlanmamış istasyona geçilir.
2. **İlk Yeni Oyunda Soru + Ayrı `EĞİTİM` Butonu:** `MetaProfileData.TutorialPrompted == false` iken ilk `BAŞLA` / `ConfirmNewGame` akışında `MainMenuState.TutorialPrompt` diyaloğu açılır. Ana menüde ayrıca mevcut koşu kaydını (`RunSaveRuntime`) silmeden eğitime girilebilen bağımsız **`EĞİTİM / TUTORIAL`** butonu bulunur.
3. **Kırılabilir Gizli Duvarlar (`BladeSecretWall`) Kulede Yazıyla Söylenmez:** 2. odadaki köz mührü oyuncuya görsel dili organik olarak öğretir; Kuledeki `Side_EmberVault` duvarları için metin ipucu gösterilmez.
4. **Araf Kulede Keşfedilir (Eğitimde Ölüm Yok):** `Tutorial.unity` sahnesinde `RunDirector` yoktur. `TutorialDirector`, `PlayerHealth.PreventDeath = true` ile canı en az `1`'de tutar ve çatışma dışı güvenli can yenilemesi + minimum cephane koruması sağlar.

---

## 2. MİMARİ VE DOSYA HARİTASI

| Katman | Dosyalar | Sorumluluk |
| :--- | :--- | :--- |
| **`RetroFPS.Core`** | `Scripts/Core/Tutorial/`: `TutorialHintId.cs`, `TutorialHintCatalog.cs`, `TutorialEvents.cs`, `TutorialFlowState.cs` | 7 keşif ipucu bitmask tanımları, statik olay/yönlendirme otobüsü (`SubsystemRegistration` sıfırlamalı), 4 odalı saf C# durum makinesi. |
| **`RetroFPS.Core` (Kalıcılık)** | `MetaProfileData.cs`, `GameSettingsData.cs`, `SettingsContracts.cs`, `SettingsService.cs`, `UnitySettingsAdapters.cs` | `tutorialPrompted`, `tutorialCompleted`, `seenTutorialHintsMask` (`purgator_profile.json`, şema v2 uyumlu); `ShowTutorialHints` ayarı (PlayerPrefs `showTutorialHints`, varsayılan `true`). |
| **`RetroFPS.Gameplay`** | `Scripts/Run/Tutorial/`: `TutorialDirector.cs`, `TutorialHintDirector.cs`, `TutorialStationTrigger.cs`, `TutorialPortalInteractable.cs`; minimal kancalar: `PlayerHealth.PreventDeath`, `ArbalestImpalerBolt.OnImpalerDetonated`, `PauseRuntime.cs` | 4 odalı sahne akışı, ölümsüz güvenli eğitim, 7 keşif ipucu için `DontDestroyOnLoad` olay dinleyici, Pause'tan `Eğitimi Geç → Kuleye Gir`. |
| **`RetroFPS.Menu` & `RetroFPS.Pause`** | `MainMenuStateMachine.cs`, `MainMenuController.cs`, `SettingsPanelView.cs`, `PauseMenuController.cs` | `TutorialPrompt` diyaloğu, bağımsız `EĞİTİM` butonu, Ayarlar `GENEL` sekmesinde `İPUÇLARI` anahtarı + `İPUÇLARINI SIFIRLA`, Pause'ta `pause.skip_tutorial` dinamik etiketi. |
| **`RetroFPS.HUD`** | `Scripts/UI/HUD/Views/TutorialHintToastView.cs` | Sıfır-GC 8 yuvalı halka kuyruklu keşif ipucu & istasyon rehberi plakası (`sortingOrder = 160`, alt-orta `y = 24`, `ReduceMotion` ve unscaled time uyumlu, `CardOfferView` kartlarını kapatmaz). |
| **`RetroFPS.Editor`** | `TutorialSceneBuilder.cs`, `MainMenuBuilder.cs`, `SharedSettingsPanelBuilder.cs`, `PauseMenuBuilder.cs`, `CombatHudBuilder.cs`, `TowerPrefabBuilder.cs` | `RetroFPS/Tutorial/Build Tutorial Scene` menüsü, Build Settings kaydı ve tüm TR/EN `StringTable` anahtarları. |
| **`RetroFPS.Tests.EditMode`** | `TutorialCoreAndHintsTests.cs`, `TutorialGameplayTests.cs`, `TutorialUiAndSceneTests.cs`, `MainMenuStateMachineTests.cs`, `PausePrefabTests.cs`, `SettingsPanelTabTests.cs` | Core bitmask/ayar, 4 oda akışı, 7 keşif ipucu tekilleştirme, menü durum makinesi ve HUD/StringTable kapsama testleri. |

---

## 3. 7 KEŞİF İPUCU (`TutorialHintId`)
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

---

## İlişkiler (Sinaptik Ağ Bağlantıları)
- [[ProjectOverview]] ➔ `part_of_onboarding`
- [[MainMenuAndSettings]] ➔ `extends_menu_and_settings`
- [[PauseMenu]] ➔ `supports_tutorial_skip`
- [[CombatHudArchitecture]] ➔ `renders_hints_via` (`TutorialHintToastView`)
- [[TowerProceduralSystem]] ➔ `transitions_into`
- [[CoreLoopAndPurgatory]] ➔ `defers_araf_discovery_to_tower`
