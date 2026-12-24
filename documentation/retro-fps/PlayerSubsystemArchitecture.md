---
project: "retro-fps"
type: "PlayerArchitecture"
tags:
  - project
  - memory
  - "retro-fps"
  - player
  - health
  - parry
  - camera
  - hud
---

# PlayerSubsystemArchitecture (Oyuncu Alt Sistemleri Mimarisi)

> [!abstract] HIZLI TEMPOLU RETRO HAREKET VE TAKTİKSEL KORUMA
> Quake 1 / ULTRAKILL esintili hava fiziği, dinamik kamera, can ve hasar geribildirimi ile Karşı Hüküm (Counter-Verdict) savuşturma ve hızlı kılıç vuruşu.

---

## 1. OYUNCU BİLEŞENLERİ VE SORUMLULUKLARI

```mermaid
flowchart LR
    subgraph INPUT["Input System"]
        MoveAction["Move (WASD)"]
        LookAction["Look (Mouse)"]
        JumpAction["Jump (Space)"]
        CrouchAction["Crouch / Slide (Ctrl/C)"]
        DashAction["Dash (Shift)"]
        ParryAction["Karşı Hüküm (Q / MMB)"]
    end

    subgraph CONTROLLERS["Oyuncu Motoru"]
        PM["PlayerMovement\nCharacterController"]
        PE["PlayerEnergy\nEnergyPool (Will / İRADE)"]
        PL["PlayerLook\nCamera Root"]
        PH["PlayerHealth\nIDamageable"]
        PP["PlayerParryController\nKarşı Hüküm"]
        PDF["PlayerDamageFeedback\nIMGUI Vinyet & Flinch"]
        PCF["PlayerCameraFeel\nSpring Punch / Bob"]
        HUD["PlayerDebugHUD\nHız & State"]
    end

    MoveAction & JumpAction & CrouchAction & DashAction --> PM
    LookAction --> PL
    ParryAction --> PP
    
    PM <-->|TryConsume / OnEnergyChanged| PE
    PM -->|Hız ve Durum Verisi| PL
    PM -.->|OnJumped / OnLanded / OnDashStarted / OnSlideStarted| PCF
    PCF -->|Position/RotationOffset| PL
    PM -->|Hız ve State| HUD
    PM -->|I-Frame Durumu| PH
    PH -.->|OnDamageTaken| PDF
    PH -.->|OnDamageTaken| PL
```

---

## 2. KİLİT SİSTEMLER VE BİLEŞENLER

### 1. `PlayerHealth.cs` (Can ve Ölüm Sistemi)
- **Konum:** `Assets/_Project/Scripts/Player/PlayerHealth.cs`
- **Uyguladığı Arayüz:** `IDamageable`
- **I-Frame Kontrolü:** `PlayerMovement.IsDashing` aktifse hasar sıfırlanır; oyuncu atılma esnasında hasar almaz.
- **Can Küresi İyileşmesi (Heal API):** `Heal(amount, allowOverheal, overhealCap)` metodu ile can yeniler; `OnHealed` olayını tetikler. Can tavandaysa küre israf edilmez.
- **Overheal Sönümlenmesi (Decay):** 100 HP üzeri aşırı can durumunda saniyede 3.5 birim hızla yumuşakça 100 HP'ye geri iner (Retro Quake/DOOM standardı).
- **Otomatik Can Yenileme (Regen): KAPALI (2026-11-11).** `enableAutoHeal = false` (varsayılan). Açılırsa 4.5 saniye hasar alınmadığında saniyede 12 birim can tazeler. Kaynak kıtlığı ekonomisi gereği can yalnızca küre ve infazla kazanılır, bkz. [[HealthOrbAndDropSystem]]. Overheal sönümü bu ayardan bağımsız olarak çalışmaya devam eder.
- **Ölüm Durumu:** Can 0 olunca `OnDied` olayını tetikler, kontrolleri ve silahları kilitler, imleci serbest bırakır.

### 2. `PlayerParryController.cs` (Karşı Hüküm / Counter-Verdict)
- **Konum:** `Assets/_Project/Scripts/Player/PlayerParryController.cs`
- **Kalkan Kaldırıldı:** Spiked Buckler (sol el kalkanı, `enableShield`, prosedürel buckler, `customShieldModel` ve `leftHandSocket`) kaldırıldı. Yerine Karşı Hüküm geldi (2026-11-15). Awake'te kalan `FP_LeftHand_Socket` objeleri hiyerarşiden temizlenir.
- **Modülerlik Durumu (`enableCounter`):** `[SerializeField] private bool enableCounter = true;` varsayılan açıktır. `CounterEnabled` kapalıyken tüm sorgular pasif döner ve zamanlayıcı sıfırlanır. Bileşen devre dışıyken de sorgular etkisizdir.
- **Girdi:** `Q` veya `Fare Orta Tuşu (MMB)`. Girdi her silahta çalışır; `WeaponController.TryPlayQuickBlade()` ile Executioner Blade'in hızlı savurma vuruşu oynatılır (bkz. [[DualLoadoutAndWeapons]]).
- **Saldırı Penceresi:** `counterActiveWindow` 0.18 saniye. Pencere içinde gelen saldırılar savuşturulur.
- **Boşa Vuruş Toparlanması:** Pencere içinde savuşturma olmazsa `counterWhiffRecovery` 0.35 saniye kilitlenme (`IsOnCooldown`) başlar. Ayrı bir cooldown yoktur.
- **Başarı Davranışı:** Herhangi bir savuşturma, sonraki vuruşu hemen kullanılabilir yapar ve pencereyi kapatmaz; böylece tek vuruşta birden fazla mermi yansıtılabilir.
- **Kabul Açısı:** `counterAngle` 110 derece koni (bakış yönü etrafında).
- **Duraklatma:** Oyun duraklatıldığında saldırı penceresi sıfırlanır.
- **Çift Katmanlı Koruma:**
  1. *Menzilli Mermi Yansıtma (Deflection):* `EnemyProjectile` mermilerini koni içinde yakalar, yönünü crosshair yönüne çevirir, hızını 1.7x ve hasarını 2.5x artırarak geri fırlatır (mermi elektro maviye döner).
  2. *Yakın Dövüş Savuşturması (Melee Stun):* Önden gelen düşman darbesi pencere içinde savuşturulursa darbe bloke edilir ve saldırgan 2.2 saniye sersemler (`IStunnable.Stun`).
- **Hızlı Savurma Etkisi:** Karşı Hüküm vuruşu Executioner Blade'in `QuickSwipe()` metodunu çağırır; 25 hasar (`quickSwipeDamage`) ile blade konisine vurur. Kombo ilerlemez ve mermi kesmez.
- **Durum Mantığı:** Zamanlama kuralları saf C# sınıfı `CounterVerdictTimer` içindedir ve EditMode testleriyle (`CounterVerdictTimerTests`, `PlayerParryControllerTests`) doğrulanır.
- **Dış API:** `OnParryTriggered`, `OnParrySuccess(bool)`, `IsParrying`, `IsOnCooldown`, `CooldownRemaining`, `CooldownNormalized`, `TryParryMelee`, `IsFacingTarget`, `GetAimDirection`, `NotifyProjectileParried`.

### 3. `PlayerLook.cs` (Kamera ve Sarsıntı Motoru)
- **Konum:** `Assets/_Project/Scripts/Player/PlayerLook.cs`
- **Strafe Dönüş Eğimi (Camera Tilt):** Yanal hıza bağlı olarak kamera Z ekseninde `tiltAngle = 2°` (en fazla 1.5x) yatar; slide sırasında +4°.
- **Hıza Bağlı Dinamik FOV:** Yatay hız 11 → 24 m/s aralığında FOV 65'ten 78'e açılır; `DoFovKick` kick'leri birleşir ([-12, 22]).
- **Trauma Tabanlı Sarsıntı:** Hasar alındığında artan `Trauma` katsayısı karesel sönümlenerek (`trauma^2`) Perlin noise ile sarsıntı üretir (unscaled zaman; hitstop'ta da akar).
- **Ham Bakış:** Mouse smoothing kaldırıldı; `[DefaultExecutionOrder(-100)]` ile pitch `Update`'te, nihai kamera pozu `LateUpdate`'te yazılır. `CameraHolder` transform'unun tek yazarı `PlayerLook`'tur.

### 3.1 `Feel/PlayerCameraFeel.cs` & `Feel/Spring.cs` (Kamera Hissi)
- **Konum:** `Assets/_Project/Scripts/Player/Feel/`
- `PlayerCameraFeel` (`[DefaultExecutionOrder(100)]`, yoksa `PlayerLook` tarafından otomatik eklenir) `PlayerMovement` olaylarını dinleyerek view punch, iniş çökmesi, head bob, dash roll ve ayak sesleri üretir; `Spring` tahsissiz sönümlü osilatördür. Ayrıntı: [[GameFeelArchitecture]].

### 4. `PlayerDamageFeedback.cs` (Hasar ve Darbe Algısı)
- **Konum:** `Assets/_Project/Scripts/Player/PlayerDamageFeedback.cs`
- **Kırmızı Vinyet Parlaması:** Darbe anında ekran kenarlarında anlık kan kırmızısı parlama oluşturur. URP Volume/Vignette **kullanılmaz**; runtime üretilen vinyet dokusu `OnGUI` (IMGUI) ile çizilir (ortam karartması ve düşük can nabzı da aynı yoldan).
- **PostFx Entegrasyonu:** `OnGUI` vinyetleri olduğu gibi kalır; buna ek olarak hasar, parry, dash, düşük can ve ölüm durumları için URP Volume tabanlı tepkiler [[PostFxArchitecture]] üzerinden uygulanır.
- **Zümrüt Yeşili İyileşme Parlaması:** `TriggerHealFlash` ile can küresi toplandığında ekran kenarlarında ferahlatıcı yeşil parlama oluşturur.
- **Darbe Yönü Sarsıntısı:** Hasarın geldiği yönün tersine doğru kameraya küçük bir geri itme darbesi uygular.

### 5. `PlayerDebugHUD.cs` (Performans ve Hız Göstergesi)
- **Konum:** `Assets/_Project/Scripts/Player/PlayerDebugHUD.cs`
- **Anlık Telemetri:** Oyuncunun yatay hızını (u/s), mevcut hareket durumunu (Grounded, Air, Sliding, Dashing) ve anlık FPS değerini sıfır bellek tahsisli pre-cached string'ler ile ekrana yansıtır.

### 6. `PlayerEnergy.cs` & `EnergyPool` (Birleşik İrade / Will Kaynağı)
- **Konum:** `Assets/_Project/Scripts/Core/Energy/EnergyPool.cs` (Saf C# POCO, sıfır GC) ve `Assets/_Project/Scripts/Player/PlayerEnergy.cs` (`MonoBehaviour`).
- **Birleşik Ekonomi:** Dash ve üç silahın tüm Sağ Tık (Alt-Fire) yetenekleri tek bir pip tabanlı **İrade (Will)** havuzundan (`BaseMax = 3`, aralık `[2, 6]`, sıralı dolum `1.7f` sn/pip) beslenir.
- **Stat Entegrasyonu:** Maksimum kapasite `StatId.MaxEnergy` (`12`, aralık `[2, 6]`) ile, dolum süresi ise `StatId.DashRechargeTime` (`4`) ile ölçeklenir.
- **`PlayerMovement` & HUD Köprüsü:** `PlayerMovement` bileşeni `Awake()`'te `PlayerEnergy`'yi önbellekler (yoksa ekler), `TryDash()` üzerinden `1` İrade harcar ve `OnEnergyChanged` olayını `OnDashChargesChanged` üzerinden `HudBindings` / `AbilityHudView` (`2..6` dinamik pip, `İRADE {0}/{1}` / `WILL {0}/{1}`) tarafına iletir.
- **Meta & Kart Etkileri:** `Wind Step` Lv1 dolumu `-12%` azaltır, Lv2 başarılı parry'de `+1` İrade iade eder, Lv3 `+1` Maks. İrade (`4` pip) verir. `mercury_step` (`+1` Maks. İrade) ve `hollow_saint` (`+1` Maks. İrade, `DashRechargeTime * 0.75`) `StatId.MaxEnergy` kullanır.

---

## 3. BAŞKA BİR AI İÇİN GELİŞTİRME SÖZLEŞMESİ
1. Oyuncunun canını veya parry özelliklerini değiştirmek için `PlayerHealth` ve `PlayerParryController`'ın public property'lerini kullanın.
2. `PlayerLook` kamerası hiyerarşide daima `PlayerMovement` nesnesinin alt objesi (CameraRoot) olmalıdır.
3. `CameraHolder` pozisyon/rotasyonunu `PlayerLook` dışında yazmayın; yeni kamera efektleri `PlayerCameraFeel` / `AddViewPunch` / `AddTrauma` / `DoFovKick` üzerinden eklenir ([[GameFeelArchitecture]]).

---

## İlişkiler (Sinaptik Ağ Bağlantıları)
- [[CodebaseDependencyGraph]] ➔ `implements_player_core`
- [[CombatAndDamageInterfaces]] ➔ `implements_IDamageable_and_IStunnable`
- [[PlayerMovementArchitecture]] ➔ `consumes_movement_physics`
- [[WeaponArsenalArchitecture]] ➔ `holds_weapons`
- [[HitstopAndAudioFeedback]] ➔ `receives_damage_feedback`
- [[GameFeelArchitecture]] ➔ `composes_camera_feel`
- ⬅️ [[START_HERE_AI_CONSTITUTION]] ➔ `mandated_by_constitution` *(gelen)*
- ⬅️ [[ProjectOverview]] ➔ `utilizes_player` *(gelen)*
