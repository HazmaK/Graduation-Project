---
project: "retro-fps"
type: "SystemArchitecture"
tags:
  - project
  - memory
  - "retro-fps"
  - dev-tools
  - debug
---

# DeveloperPanel (F9 Geliştirici Paneli)

> [!info] SADECE GELİŞTİRME ORTAMI (`#if UNITY_EDITOR || DEVELOPMENT_BUILD`)
> Tüm panel kodu ve oynanış kancaları `#if UNITY_EDITOR || DEVELOPMENT_BUILD` ile korunur; Release build'lerden tamamen derleme aşamasında silinir. Sahne veya `Player.prefab` değişikliği gerektirmez.

## 1. Mimari ve Dosya Yerleşimi

- **Core Bayrakları (`RetroFPS.Core`):** `Assets/_Project/Scripts/Core/Dev/DevCheatsState.cs`
  - `IsPanelOpen`, `GodMode`, `InfiniteAmmo`, `InstantDash`, `OneHitKill`, `FreezeTimeWhenOpen` (varsayılan `true`), `TimeScaleOverride`, `SpeedMultiplier`, `DevStatSourceId = 9001`.
- **Duraklatma & İmleç Kapısı (`RetroFPS.Gameplay`):** `Assets/_Project/Scripts/Dev/DevPanelPauseOverlay.cs`
  - `IPauseService` uygular; panel açıkken `GameplayInputBlocked = true`, imleç serbest, `SimulationBlocked = DevCheatsState.FreezeTimeWhenOpen`.
  - `PauseRuntime.CanPause` / `TryPause`, `DevCheatsState.IsPanelOpen == true` iken duraklatmayı engeller (`Esc` önce Dev Panel'i kapatır).
- **Aksiyon Katmanı (`RetroFPS.Gameplay`):** `Assets/_Project/Scripts/Dev/DevPanelActions.cs`
  - Oyuncu, Kart, Düşman/Encounter, Işınlanma/Akış ve Meta/Shards işlemlerini yürütür.
- **Otomatik Başlatma & IMGUI (`RetroFPS.Gameplay`):** `Assets/_Project/Scripts/Dev/DevPanelController.cs`
  - `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` ile `DontDestroyOnLoad` `[DevPanel_F9]` nesnesini oluşturur.
  - Kapalıyken sıcak yolda 0 GC (`Keyboard.current.f9Key.wasPressedThisFrame`).
  - Açıkken 1080p ölçekli 5 sekmeli IMGUI arayüzü çizer.

## 2. Sekmeler

1. **Oyuncu:** God Mode, Sınırsız Cephane, Sınırsız Dash, Tek Atış (One-Hit), `+25/+50/Full HP`, `+50 Overheal`, `-25 HP`, Kendini Öldür, Dirilt, Cephane Doldur, Hız Çarpanı (`1x–2.5x`), Zaman Hızı (`0.25x–2x`), Tüm Hileleri Sıfırla.
2. **Kartlar:** `CardCatalog_Default.asset` (21 kart) arama/filtreli ekleme, aktif kart kaldırma/temizleme, Kart Teklifi açma, `+5 Reroll`.
3. **Düşmanlar:** Ghoul (`x1/x3`), Flying Eye/Bat (`x1/x3`), Penitent (`x1/x2`) spawn, **Normal Düşmanları Öldür** (yalnızca sahnede aktif/spawn olmuş normal `IEncounterEnemy` düşmanlarını öldürür; bossları ve havuzdaki/spawn olmamış düşmanları korur), **Kat Bossunu Öldür** (`JudgeBossAI.DevForceKill` — Düşmanlar ve Işınlan & Akış sekmelerinde ayrı buton), Tüm Düşmanları Sersemlet (5s), Aktif Dalgayı Atla, Encounter Başlat.
4. **Işınlan & Akış:** Boss Arenasına Işınlan (`BossEncounter.DevRetryCheckpoint`), Boss Başlat/Sıfırla, Kefaret Sunağına Işınlan / Menüsünü Aç, Araf'a Gir, Araf Mühürlerini Tamamla & Portalı Aç, Araf'tan Kaç, Yeni Koşu, sahnedeki tüm `EncounterArea` checkpoint'lerine tek tık ışınlanma.
5. **Puan & Meta:** Soul Shards (`+100/+500/+2000/+10000`), Tüm Meta Yükseltmeleri Maxla, Tüm 6 Kilitli Kartı Aç, Tüm 6 Silah Rününü Aç, Hızlı Rün Kuşanma (Slot 0/1/2), Meta Profili Sıfırla (çift onaylı).

## 3. Doğrulama
- EditMode testleri: `Assets/_Project/Tests/EditMode/DevPanelActionsTests.cs`.
- Hem `UNITY_EDITOR;DEVELOPMENT_BUILD` hem de Release (strippped) derlemeleri 0 hata ile geçer.

## İlişkiler
- ⬅️ [[CodebaseDependencyGraph]] ➔ `documents_dev_tools`
