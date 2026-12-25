---
project: "retro-fps"
type: "SystemArchitecture"
tags:
  - project
  - memory
  - "retro-fps"
  - ui
  - hud
  - combat
  - presentation
---

# CombatHudArchitecture (Savaş HUD Mimarisi)

> [!abstract] KAN VE KEMİK SAVAŞ HUD'U, UGUI
> Savaş HUD'u UGUI ve `RetroFPS.HUD` assembly'sinde kuruludur. HUD yalnızca gösterir ve istek gönderir. Oyun durumunu (can, dalga, Araf, run) oyun sistemleri sahiplenir.
> - **Spec:** `design/ux/hud.md`
> - **Erişilebilirlik:** Standart seviye
> - **Son Güncelleme:** 2026-11-14

---

## 1. GENEL BAKIŞ
- **Teknoloji:** UGUI (Canvas, TextMeshPro, `RetroFPS.HUD` asmdef, kök namespace `RetroFPS.UI.HUD`). Yeni Input System kullanılır.
- **Görsel yön:** "Kan ve Kemik". Koyu, %90 opak plakalar, `HudTheme` paleti ve yazı referansları. Ana menü ile aynı tema ve metin tablosu kullanılır.
- **Köşe düzeni:**
  - Sol alt: can, atılma/Karşı Hüküm (Counter-Verdict), kanca.
  - Sağ alt: silah ve cephane.
  - Sağ üst: dalga ve Araf bilgisi.
  - Üst orta: duyuru (banner).
- **OnGUI'de kalanlar:** nişangah, hasar sayıları, vinyet. Bu öğeler UGUI'ye taşınmamıştır.

## 2. MİMARİ AKIŞ

### Counter-Verdict HUD sözleşmesi (2026-11-15, P2)
- Hücre görünürlüğü `PlayerParryController.CounterEnabled` ile belirlenir; yetenek varsayılan olarak açıktır. `IsParrying` yaklaşık 0,18 saniyelik saldırı penceresini, `IsOnCooldown` yalnızca boşa giden saldırıdan sonraki yaklaşık 0,35 saniyelik toparlanmayı gösterir. Doluluk toparlanırken `1 - CooldownNormalized`, hazırken 1 olur.
- `HudBindings`, `OnParrySuccess(bool)` olayını mevcut başarı göstergesine iletir. `OnParryTriggered` için ayrı HUD aboneliği gerekmez; pencere mevcut önbellekli durum sorgusuyla çizilir.
- `hud.parry.label` anahtarı ve `Parry` hiyerarşisi/serialized referansları korunur. Türkçe `HÜKÜM`, İngilizce `PARRY` kullanılır; tam `KARŞI HÜKÜM` 20 px yazıyla ayrılan tek satıra sığmaz. Hasar popup'ı `PARRY` olarak kalır.
- Tema alanı `counterVerdict`, `[FormerlySerializedAs("shield")]` ile eski referansı korur. Builder yeni `HUD_CounterVerdict` bıçak maskesini üretir; 128 px hücre içinde ikon 18 px, etiket kutusu 106 px olur.
- Prefab ve ikon üretimi için Unity menüsünden `RetroFPS/Build Combat HUD` yeniden çalıştırılmalıdır. P2 sırasında Unity, builder ve testler çalıştırılmadı; TMP yerleşimi yeniden üretimden sonra EditMode testleriyle doğrulanmalıdır.

```mermaid
flowchart LR
    PP["Player.prefab"] --> HB["HudBindings<br/>(oyuncu tarafı kaynak referansları)"]
    HB --> HV["Views<br/>(HealthHudView, AbilityHudView,<br/>WeaponAmmoHudView, EncounterRunHudView,<br/>HudBannerView, BossBarView)"]
    PH["PlayerHealth.OnHealthChanged"] --> HV
    PM["PlayerMovement.OnDashChargesChanged"] --> HV
    WC["WeaponController.OnWeaponSwitched"] --> HV
    PAI["PlayerAmmoInventory.OnAmmoChanged"] --> HV
    WSD["WaveSpawnDirector.ActiveDirector<br/>/ OnActiveDirectorChanged"] --> HV
    RE["RunEvents<br/>(OnRunChanged, OnArafChargeChanged, OnTrueDeath)"] --> HV
    RE -->|OnTrueDeath| TDV["TrueDeathView"]
    TDV -->|"HudRequests.RequestNewRun"| RRH["RunRestartHandler"]
    RRH -->|"RunDirector.RestartRun()"| RD["RunDirector"]
```

- **Bağlama:** `CombatHud.prefab`, `Player.prefab`'ın iç çocuğudur. `HudBindings` oyuncu kaynaklarını HUD'a enjekte eder.
- **Yaşam döngüsü:** Awake önbellek ve doğrulama, OnEnable abonelik, OnDisable abonelik iptali. Start ve yeniden etkinleştirmede tam anlık görüntü alınır.
- **Sahne:** HUD yalnızca oyuncu bulunan kule sahnelerinde (`TestLevel_Gauntlet`, `SampleScene`) yaşar. Araf'a ayrı bir HUD eklenmez, ana menüde HUD yoktur.

## 3. BİLEŞEN TABLOSU

| Katman | Dosya | Sorumluluk |
|---|---|---|
| Core/Presentation | `HudRequests.cs` | HUD'dan oyuna giden istekler. Örn. `NewRunRequested`. |
| Core/Presentation | `HudConfig.cs` | Yalnızca skaler sunum ayarları. `lowHealthPercent = 0.30`. Gameplay ve HUD aynı asset'i paylaşır. |
| Core/Presentation | `HudLowStateRules.cs` | Düşük can kuralı. `PlayerDamageFeedback` de aynı kuralı okur. |
| Core/Presentation | `HudNumberCache.cs` | Sayı stringlerinin önbelleği. Sıfır GC için. |
| HUD/Logic | `HealthDisplayModel.cs` | Can gösterimi için POCO model. |
| HUD/Logic | `CooldownDisplayCache.cs` | Bekleme süresi değerlerinin önbelleği. |
| HUD/Logic | `HudBannerQueue.cs` | Üst orta duyuru kuyruğu. |
| HUD/Logic | `TrueDeathGate.cs` | Gerçek Ölüm kartının açılma koşulu. |
| HUD/Data | `HudTheme.cs` | ScriptableObject. Renk, font ve tema belirteçleri. |
| HUD/Views | `HudBindings.cs` | Oyuncu kaynaklarını (PlayerHealth, PlayerMovement, PlayerParryController, WeaponController, PlayerAmmoInventory) ve paylaşılan config'i tutar. Abonelikleri yönetir. |
| HUD/Views | `HudLayout.cs` | Köşe ve konum düzeni. |
| HUD/Views | `HealthHudView.cs` | Sol alt can göstergesi. |
| HUD/Views | `AbilityHudView.cs` | Atılma, Karşı Hüküm (Counter-Verdict) ve kanca göstergeleri. |
| HUD/Views | `WeaponAmmoHudView.cs` | Sağ alt silah ve cephane. |
| HUD/Views | `EncounterRunHudView.cs` | Sağ üst dalga ve Araf bilgisi. |
| Core/Presentation | `BossEvents.cs` | `RetroFPS.Combat`: boss events and read-only current-phase snapshot; subsystem registration clears state and listeners. |
| HUD/Views | `BossBarView.cs` | Top-centre localized boss name, phase health fill and two reached-phase pips; hidden until engaged. |
| HUD/Views | `HudBannerView.cs` | Üst orta duyuru gösterimi. |
| HUD/Views | `TrueDeathView.cs` | Gerçek Ölüm kartı. Onay sonrası `NewRunRequested` gönderir. |
| HUD/Views | `HudEventSystemGuard.cs` | Sahnede tek etkin EventSystem olmasını sağlar. |
| Gameplay | `RunRestartHandler` | `HudRequests.NewRunRequested` olayını dinler ve `RunDirector.RestartRun()` çağırır. |

## 3.1 DİL DEĞİŞİMİ VE SUNUM BAĞIMLILIKLARI (2026-11-14)
- **HUD önbellekleri:** Görünümler dil değişiminde önbelleklerini `HudBindings` üzerinden yeniler. `HudBindings` mevcut `Changed` aboneliğini kullanır; dil gerçekten değiştiğinde her metin sahibi görünümün yenileme metodunu bir kez çağırır, ardından güncel veriyi yeniden çizer. Gizli alt öğeler de kapsanır.
- **Yenileme sınırı:** Tahsis yalnızca dil değişiminde ve ayrık olaylarda yapılır; her karede önbellek yeniden kurulmaz. Zamanlayıcılar, bekleme süreleri, duyuru kuyruğu ve Gerçek Ölüm kartı sıfırlanmaz.
- **Hasar sayıları:** `DamageNumberSystem` metinleri `DamagePopupTextCache` ile üretir ve Core `ILocalizedStringProvider` üzerinden okur. Yalnızca mühimmat kelimeleri değişir (OK ↔ BOLTS, SAÇMA ↔ SHELLS). `CRIT!`, `PARRY` ve `HP` iki dilde aynıdır. Aktif havuzdaki sayılar yeni dile göre yeniden etiketlenir; konum, hız ve zamanlayıcılar korunur.
- **Araf geçişi:** `ArafTransition` ara yazılarını (`ARAF` / `KAÇIŞ`) `RunDirector`'ın gönderdiği anlamsal Enter/Escape kimlikleriyle çözer. Dil değişimi asenkron geçişleri, yavaş hareketi veya iptali yeniden başlatmaz.

## 4. KURALLAR
- **HUD oyun durumunu sahiplenmez.** Yalnızca olay dinler ve istek gönderir. Run, can ve sahne durumunu değiştirmez.
- **Sıfır GC.** Önbellekli sayı stringleri, char buffer ve `SetCharArray` kullanılır. Güncelleme döngülerinde tahsis yok.
- **Tek düşük can eşiği.** `HudConfig.lowHealthPercent = 0.30`. HUD ve `PlayerDamageFeedback` aynı değeri kullanır.
- **Ölüm kartı yalnızca Gerçek Ölüm'de açılır** (`RunEvents.OnTrueDeath`). `PlayerHealth.OnDied`, FallingToAraf ve InAraf kartı açmaz.
- **Araf'ta dalga bloğu gizlidir** ve duyuru kuyruğu temizlenir.
- **Yeniden başlatma tek yoldan.** HUD `NewRunRequested` gönderir, `RunRestartHandler` `RunDirector.RestartRun()` çağırır. Kaydedilmiş kule sahnesi yüklenir. Gerçek Ölüm için `RetryInterceptor` kullanılmaz.
- **Eski HUD'lar.** `Scripts/UI/AmmoHUD.cs` ve `Scripts/UI/RunHUD.cs` kaldırıldı ve yerlerini `UI/HUD/` altındaki UGUI CombatHud bileşenleri (`WeaponAmmoHudView`, `EncounterRunHudView`) aldı.
- **Debug HUD.** `PlayerDebugHUD` varsayılan olarak kapalıdır. F2 ile açılır ve seed, kat ve süreyi gösterir.

## 5. YENİDEN ÜRETME
- Unity Editor menüsü: **`RetroFPS/Build Combat HUD`**.
- Builder idempotenttir. Player ve RunDirector prefablarını ve `SampleScene`'i HUD'a bağlar.

## 6. BİLİNEN EKSİKLER
- **UI ölçekleme ertelendi.**
- **Renk körlüğü paleti yok.**
- **Ruh cevheri ve lanet eşyası HUD'u yok.**
- **Yer tutucu font ve sanat.**
- **TMP metin kutuları:** Ellipsis modunda satır yüksekliği font boyutunun 1.2 katından küçükse metin boş görünür. `CombatHudTextFitTests` bunu korur.

## İlişkiler (Sinaptik Ağ Bağlantıları)
- [[ProjectOverview]] ➔ `features_ui` *(gelen)*
- [[UiRedesignAndSkinSystem]] ➔ `skins_combat_hud_and_modals`
- [[MainMenuAndSettings]] ➔ `shares_theme_and_strings`
- [[CoreLoopAndPurgatory]] ➔ `reads_run_phase`
- [[WaveAndEncounterArchitecture]] ➔ `observes_director`
- [[PlayerSubsystemArchitecture]] ➔ `binds_player_sources`
- [[DualLoadoutAndWeapons]] ➔ `displays_weapons`

## 4. DURAKLATMA VE ZAMAN (2026-11-15)
- HUD sağlık, yetenek, cephane, Araf/dalga, banner zamanlamaları ve hitmarker efektleri `GamePause` birimsiz oyun saatini kullanır. Duraklatma süresince bu efektler donar ve devamda kaldıkları yerden sürer.
- Menü animasyonları ve duraklatma menüsünün kendi geri alma sayacı gerçek birimsiz zamanı kullanır.
- Duraklatma açıkken `CrosshairHUD`, `PlayerDamageFeedback` ve `PlayerDebugHUD` OnGUI çizimi bastırılır. UGUI HUD aktif ve görünür kalır. Duraklatma menüsü HUD'un üstünde çizilir (sıralama 200, HUD 100).
- Ayrıntı: [[PauseMenu]].

## Boss HUD integration (2026-11-14)
- `HudBindings` owns all four `BossEvents` subscriptions and restores engaged/name/health/phase snapshots on enable. `BossBarView` owns its dynamic name label exclusively and refreshes it through the existing language pass.
- `CombatHudBuilder` generates a 520 x 44 plate at safe-area top centre, y = -16 (bottom = 60), above banners at y = -76. Existing plate palette, blood-red accent fill and Turkish glyph validation are reused; `boss.judge.name` is THE JUDGE / YARGIÇ.
- Run `RetroFPS/Build Combat HUD` to regenerate prefab wiring and the string table, then run the HUD EditMode tests. No generated YAML is maintained by hand.
