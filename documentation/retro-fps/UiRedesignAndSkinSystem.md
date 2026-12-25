---
project: "retro-fps"
type: "SystemArchitecture"
tags:
  - project
  - memory
  - "retro-fps"
  - ui
  - skin
  - hud
  - menu
  - tarot
---

# UiRedesignAndSkinSystem (Dengeli Gotik UI & Değiştirilebilir Skin Mimarisi)

> [!abstract] TEK MERKEZLİ, ASSET DEĞİŞİMİNE AÇIK FİNAL KALİTE UI SİSTEMİ
> PURGATOR'un tüm UGUI ekranları (**Ana Menü, 3 Sekmeli Ayarlar, Duraklatma, Savaş HUD'u, Boss Barı, Bildirimler, Kemerli Tarot Kart Seçimi, Canlı İstatistik Kenar Çubuğu, Kefaret Sunağı, Lanet Arındırma Sunağı, Kat Özeti ve Gerçek Ölüm**) tek merkezli bir `UiSkinCatalog` ScriptableObject'i arkasına alınmıştır.
> - **Görsel Yön:** "Kan ve Kemik — Dengeli Gotik" (Menü ve modallarda zengin pirinç/obsidyen oymalı çerçeveler, savaş HUD'unda sade ve yüksek kontrastlı plakalar + keskin gotik barlar).
> - **Kaynak Paket:** `2D Pixel Quest Vol3_ The UI-GUI` (166 seçili PNG → `Assets/_Project/Art/Textures/UI/PixelQuest/`).
> - **Son Güncelleme:** 2026-12-25

---

## 1. ASSET DEĞİŞİMİ VE TEK TIKLA YENİDEN KURULUM (WORKFLOW)

İleride herhangi bir panel çerçevesi, buton, can barı, kart çerçevesi, ikon veya imleç değiştiğinde **hiçbir C# kodu düzenlenmez**:

1. `Assets/_Project/Data/UI/UiSkinCatalog_Default.asset` dosyasını Unity Inspector'da açın (veya yeni bir `UiSkinCatalog` oluşturup `MenuTheme_KanVeKemik.asset` → `skin` alanına atayın).
2. Değiştirmek istediğiniz Sprite/Texture2D slotuna yeni görseli sürükleyip bırakın.
3. Unity üst menüsünden **`RetroFPS/Rebuild All UI (Fonts + Menus + HUD)`** komutunu çalıştırın.
   - `UiPixelQuestImporter.EnsureSkinCatalog(false)` elle atanmış dolu slotları **ezmez** (non-destructive), yalnızca boş/eksik slotları varsayılan paketle doldurur.
   - Paket varsayılanlarına tamamen sıfırlamak için **`RetroFPS/Import Pixel Quest UI Skin`** komutu çalıştırılır (`forceReimport: true`).

```mermaid
flowchart LR
    PACK["2D Pixel Quest Vol3\n(Harici PNG Paketi)"] -->|UiPixelQuestImporter\nPoint + Clamp + 9-Slice| ART["Assets/_Project/Art/Textures/UI/PixelQuest/"]
    ART -->|Non-Destructive Wiring| SKIN["UiSkinCatalog_Default.asset"]
    SKIN --> MT["MenuTheme_KanVeKemik.asset"]
    MT --> HT["HudTheme_KanVeKemik.asset"]
    MT & HT --> B1["MainMenuBuilder"]
    MT & HT --> B2["SharedSettingsPanelBuilder"]
    MT & HT --> B3["PauseMenuBuilder"]
    MT & HT --> B4["CombatHudBuilder"]
```

---

## 2. ÇEKİRDEK BİLEŞENLER

| Katman | Dosya | Sorumluluk |
| :--- | :--- | :--- |
| **Skin Data** | `Scripts/UI/Menu/Data/UiSkinCatalog.cs` | Paneller, buton durumları (`Idle/Hover/Pressed`), başlık/sancaklar, bar/slider/switch parçaları, mücevherler, slotlar, tarot kart arka/ön/flip kareleri, 36 kart illüstrasyonu, 48 yetenek ikonu, silah/nesne ikonları ve özel imleç dokuları. Sıfır-GC yardımcı metodlar (`GetCardFace`, `GetCardFlipFrames`, `GetCardIllustration`, `GetArchetypeGem`, `GetSkillIcon`). |
| **Theme Tokens** | `MenuTheme.cs`, `HudTheme.cs` | `skin` bağlantısı + anlamsal renk belirteçleri (`BrassBorder`, `GoldAccent`, `BoonColor`, `CurseColor`, `SurfaceElevated`, `DamageBuffer`, `OverhealFill`, `RelicReady`). |
| **Pixel Cursor** | `Scripts/UI/Menu/Views/UiCursorController.cs` | New Input System (`Mouse.current`) tabanlı, sıfır-GC özel pixel imleç yöneticisi (`MainMenuSystems` ve `CombatHud` üzerinde). Yalnızca `Cursor.visible && Cursor.lockState != Locked` iken 2x nearest-neighbor piksel imleci uygular; savaşta kilitlenince otomatik temizler. |
| **Asset Importer** | `Scripts/Editor/UiPixelQuestImporter.cs` | 166 seçili PNG'yi kopyalar, `Point / No Mips / RGBA32 / Clamp / FullRect` ve dinamik olarak clamped 9-slice `spriteBorder` uygular, imleçleri 2× nearest-neighbor büyüterek `TextureImporterType.Cursor` (`isReadable = true`) ayarlar. |

---

## 3. EKRAN BAZLI MİMARİ ÖZET

### 3.1 Ana Menü, 3 Sekmeli Paylaşılan Ayarlar & Duraklatma
- **`MenuFocusVisual`:** `buttonFrame` atandığında `ButtonA-Idle` → `ButtonA2-Hoover` (kızıl elmas mücevherli) → `ButtonA1-Pressed` sprite geçişi yapar; `buttonFrame == null` olan satırlarda klasik mühür + alt çizgi + odak bandı çalışmaya devam eder.
- **`MenuCycleRow`:** İki seçenekli (`Açık/Kapalı`) satırlarda (`ReduceMotion`, `PostProcessing`) metnin yanında piksel-art `SwitchA_OFF` / `SwitchA_ON` görseli gösterir; ok düğmeleri `F-UI_MenuIcons_A1/A2` ikonlarını kullanır.
- **`SettingsPanelView` (3 Sekme — `SettingsPanel.prefab`):**
  - **GENEL (`Tab 0`):** Dil, Zorluk, Fare Hassasiyeti.
  - **SES (`Tab 1`):** Ana, Müzik, Efekt, Arayüz ses slider'ları (`SlideTrack` + `BarFillGold` + `SliderHandle`).
  - **GÖRÜNTÜ (`Tab 2`):** Pencere Modu, Çözünürlük, Hareketi Azalt, Görüntü İşleme, Parlaklık, Ekran Efektleri.
  - Klavye `Q/E`, Gamepad `LB/RB` veya fare tıklamasıyla sekme geçişi; `SelectTabFor(Selectable)` ile `RevertPrompt` sonrası `WindowMode`/`Resolution` odağı otomatik olarak Görüntü sekmesini açar. Tüm metinler ≥ `24px`.
- **`PauseMenu` (`PauseMenu.prefab`):** `PanelOrnateIron` (`F-UI_Panel_P_1`) gotik karar paneli + `TitleBarCrimson` `PURGATOR` başlığı + `ButtonA` aksiyonları + paylaşılan 3 sekmeli `SettingsPanel`.

### 3.2 Savaş HUD'u (`CombatHud.prefab`)
- **Sol Alt (`HealthHudView`, `AbilityHudView`, `ActiveRelicHudView`):**
  - Can çubuğunda **hasar kayıp gecikme izi (`damageBufferFill`, 0.18s tutma + 1.35/s akış; `ReduceMotion`'da anlık)** ve altın **Overheal barı (`overhealFill`)**, solunda kızıl can mücevheri.
  - Birleşik **İrade (`İRADE`)** 2..6 adet `F-UI_Gems` elmas mücevher soketi (`GemDiamondEmpty` + `GemDiamondRed`), **Karşı Hüküm (`HÜKÜM`)** demir yuvalı bıçak göstergesi.
  - Aktif Yadigar `[F]` bronz slot çerçevesi + altın yük barı + Kemik Anahtar ikonu (`IconBoneKey`).
- **Sağ Alt (`WeaponAmmoHudView`, `WeaponBuffHudView`):**
  - Tam renkli piksel silah ikonları (`IconWeaponCrossbow`, `IconWeaponBlade`, `IconWeaponShotgun`), `[1][2][3]` aktif silah şeridi (`slotBadges`), mavi/altın cephane çubuğu ve üstünde çerçeveli Kor buff rozeti.
- **Sağ Üst, Üst Orta & Sol Üst:**
  - `BossBarView` (`YARGIÇ`): hasar gecikme izi (`damageBufferFill`) + sekizgen kızıl faz taşları.
  - `ActiveCardsHudView`: her aktif kart satırında arketip elmas mücevheri.
  - `BountyToastView`: sol üstte `VictoryStar` amblemli görev tamamlama bildirimi.
  - `HudBannerView` / `TowerBannerToastView` / `CardAcquiredBannerView` ve birleşik `[E]` Dünya İstemleri.

### 3.3 Kemerli Tarot Kart Seçimi & Canlı İstatistik Kenar Çubuğu
- **`CardOfferChoiceView` & `CardOfferView`:**
  - 4 Arketip için birebir renk eşlemeli gotik kemerli tarot kartı (`Executioner` → Kızıl, `Verdict` → Mavi, `Tempest` → Sarı/Amber, `BloodOath` → Mor).
  - `0.34s` süreli **kart arkası → ön yüz çevirme (`CardB_BackFlip` → `Blank CardFlip` + `scaleX` kosinüs/sinüs eğrisi)**; `ReduceMotion` açıkken anında açılır.
  - Kemer penceresinde `card.Id` üzerinden deterministik (FNV-1a, sıfır-GC) eşlenen 36 piksel illüstrasyon + arketip elması; altta yüksek kontrastlı obsidyen zemin üzerinde ayrı **Lütuf (Yeşil)** ve **Lanet (Kızıl)** kutuları.
- **`RunStatsSidebarView`:** `PanelOrnateIron` kenar çubuğunda 12 altın yetenek ikonlu istatistik satırı + 4 arketip elması.

### 3.4 Sunaklar, Kat Özeti & Gerçek Ölüm
- **`AltarPanelView` (4 Sekme):** `PanelOrnateGold` gövde, sekme sprite değişimi (`ButtonTabActive`/`Idle`), satırlarda kategori bazlı ikon slotları (Altın/Kızıl yetenek, Silah ikonu, Tamamlanan görevde `VictoryStar`) ve erişilebilirlik durumuna göre satın alma butonu kontrastı.
- **`PurificationShrineView`:** `PanelOrnateIron` gövde, tutulan kart satırlarında arketip mücevherleri, 3 belirgin ayin butonu.
- **`FloorSummaryView` & `TrueDeathView`:** Kat özetinde `PanelOrnateGold` + `VictoryStar` amblemi; Gerçek Ölüm ekranında iki yanda kızıl heraldik sancaklar (`BannerTapestry`), `PanelOrnateIron` istatistik plakası ve `GemOctagonRed` Ruh Cevheri vurgusu.

---

## 4. DOĞRULAMA & TESTLER
- `Tests/EditMode/UiSkinCatalogTests.cs`: Skin katalog yardımcıları, modulo sarma, `UiCursorController.ResolveTargetTexture` ve tema belirteçleri.
- `Tests/EditMode/SettingsPanelTabTests.cs`: 3 sekmeli `SettingsPanelView` satır görünürlüğü, dinamik navigasyon, `SelectTabFor`, `MenuFocusVisual` çerçeve geçişi ve `MenuCycleRow` switch görseli.
- `Tests/EditMode/UiRedesignViewsTests.cs`: `HealthHudView`/`BossBarView` damage buffer + `ReduceMotion`, `CardOfferChoiceView` tarot flip animasyonu, `AltarPanelView` sekme/ikon skin'leri ve `PurificationShrineView` arketip mücevherleri.
- Güncellenen sözleşme testi: `Tests/EditMode/PausePrefabTests.cs` (`PostFxUpgradePreservesRowsFitsPanelAndIsIdempotent` per-tab doğrulama).

---

## İlişkiler (Sinaptik Ağ Bağlantıları)
- [[MainMenuAndSettings]] ➔ `skins_and_tabs_settings`
- [[CombatHudArchitecture]] ➔ `skins_combat_hud_and_modals`
- [[PauseMenu]] ➔ `skins_pause_menu`
- [[CurseBlessingCards]] ➔ `renders_tarot_card_offer`
- ⬅️ [[ProjectOverview]] ➔ `features_ui` *(gelen)*
