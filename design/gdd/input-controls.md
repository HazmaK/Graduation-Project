# Girdi ve Kontroller (Input and Controls)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Prefabs/Player/Player.prefab` (P),
> `Graduation Project/Assets/InputSystem_Actions.inputactions` (IA).
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> `Player/PlayerLook.cs` (PL), `Player/PlayerMovement.cs` (PM),
> `Weapons/WeaponController.cs` (WC). Diğer yollar proje kökünden yazılır.

## 1. Overview

Oynanış klavye ve fareyi doğrudan okur. New Input System etkindir;
`InputSystem_Actions` içindeki Player haritası bu oynanış okumalarını yönetmez.
Menü aynı asset'in UI eylemlerini kullanır. (`PM:378`, `PL:210`, `WC:411`,
`Graduation Project/ProjectSettings/ProjectSettings.asset:929`,
`Graduation Project/Assets/_Project/Prefabs/UI/MainMenu/MainMenuSystems.prefab:81`)

## 2. Player Fantasy

Oyuncu hava hareketi ve ani savunma girdileriyle hızlı çatışmayı sürdürür.
Karşı Hüküm eldeki silahtan bağımsızdır; bakış ham fare hareketini izler.
(`documentation/retro-fps/PlayerSubsystemArchitecture.md:18`, `:75`, `:93`)

## 3. Detailed Rules

**Oynanış tuşları:** basış, aksi yazılmadıkça ilk kareyi ifade eder.
(`PM:391`, `PM:401`, `WC:413`)

| İşlem | Girdi / davranış | Kaynak |
|---|---|---|
| Hareket | WASD basılı; karşıt yönler birbirini götürür | `PM:381` |
| Bakış | Fare delta; imleç kilitli olmalı | `PL:206` |
| Zıplama | Space basış | `PM:391` |
| Dash | Sol Shift basış; sağ Shift okunmaz | `PM:401` |
| Çömelme / kayma | Sol Ctrl veya C; yerde basış | `PM:407` |
| Çömelmeden kalkma | İki çömelme tuşu da bırakılır | `PM:421` |
| Kancayı koparma | Çekilirken Space basış | `PM:762` |
| Birincil saldırı | Sol fare | `WC:411` |
| Alternatif saldırı | Sağ fare basış | `WC:421` |
| Karşı Hüküm | Q veya orta fare basış | `Player/PlayerParryController.cs:108` |
| Tekrarlı Arbalet | 1 | `WC:306` |
| İnfazcı Kılıcı | 2 | `WC:311` |
| Gotik Pompalı + Meat Hook | 3 | `WC:316` |
| Silah döngüsü | Tekerlek yukarı sonraki, aşağı önceki | `WC:324` |
| Duraklatma | Esc veya gamepad Start | `Run/PauseRuntime.cs:154`, `:199` |

- **Basılı ateş:** yalnızca Tekrarlı Arbalet tam otomatiktir. Kılıç ve pompalı
  her birincil saldırıda yeni basış ister. (`Weapons/RepeaterArbalestWeapon.cs:52`,
  `Weapons/ExecutionerBladeWeapon.cs:150`, `Weapons/GothicShotgunWeapon.cs:48`, `WC:411`)
- **Kayma:** tuşu bırakmak kaymayı kesmez; normal çömelmeyi bitirir.
  Ayrıntı: Oyuncu hareketi (`player-movement.md`). (`PM:420`)
- **Silah ve ateş kilidi:** hızlı kılıç etkinse saldırı ile birlikte `1/2/3` ve
  tekerlekle silah değiştirme de engellenir; pause girdi kilidi saldırıyı da
  durdurur. (`WC:220`, `:302`, `:341`, `:382`)
- **İmleç:** kilit açıkken sol tık `PlayerLook` içinde (`DefaultExecutionOrder(-100)`),
  sol veya sağ tık ise `WeaponController` içinde imleci kilitler; bu tık saldırı
  okumaya da ulaşabilir. Yalnızca yeniden kilitlemek için ayrılmış güvenli tık yoktur.
  (`PL:196`, `WC:394`)
- **Bakış hassasiyeti:** prefab tabanı 0.1, alt ölçek 0.25, üst ölçek 4;
  kullanıcı ayarı ilk açılışta 0.5'tir. Değişiklik olayla önbelleğe alınır.
  (`P:848`, `P:849`, `P:850`, `Core/Settings/GameSettingsData.cs:102`, `PL:64`)
- **Invert Y:** prefab'da kapalıdır. Inspector alanı vardır; kullanıcı ayar
  modelinde ve ortak ayar panelinde karşılığı yoktur. (`P:851`, `PL:28`,
  `Core/Settings/GameSettingsData.cs:21`, `UI/Menu/Views/SettingsPanelView.cs:244`)
- **Dikey sınır:** −89° ile +89°. Yatay dönüş biriktirilir. (`P:852`, `P:853`, `PL:212`)
- **Kayıt:** `mouseSensitivity` PlayerPrefs anahtarıyla yüklenir/yazılır;
  ayar servisi değeri 0–1'e sınırlar. (`Core/Settings/UnitySettingsAdapters.cs:77`,
  `:94`, `Core/Settings/SettingsService.cs:68`, `Core/Settings/GameSettingsData.cs:122`)
- **Menü:** UI Navigate haritası WASD, oklar, gamepad stick ve D-pad içerir;
  Submit/Cancel cihaz kullanım etiketleridir. Space onay için, Tab ileri ve
  Shift+Tab geri gezinme için ayrıca okunur; fare üzerine gelme odağı taşır.
  Pause menüsünde yönlendirici başlangıçta devre dışıdır, yalnızca menü görünürken
  açılır. Ekran yerleşimi: `design/ux/main-menu.md`. (`IA:575`, `IA:676`, `IA:740`,
  `IA:841`, `IA:852`, `UI/Menu/Views/MenuInputRouter.cs:59`, `:66`,
  `Graduation Project/Assets/_Project/Prefabs/UI/Pause/PauseMenu.prefab:366`,
  `UI/Pause/Views/PauseMenuController.cs:275`)
- **Geri:** ana menüde UI Cancel ve sağ tık; pause içinde Esc, gamepad doğu
  düğmesi veya sağ tık geri isteğidir. Pause sırasında Start doğrudan devam ister.
  (`UI/Menu/Views/MenuInputRouter.cs:28`, `Run/PauseRuntime.cs:156`, `:188`)
- **Duraklatma engelleri:** ölüm, kart seçimi, kat özeti, sahne yükleme ve Araf
  geçişinde açılmaz; Tower ve InAraf uygun fazlardır. (`Run/PauseRuntime.cs:145`)
- **Devam koruması:** aynı karede oynanış açılmaz; fare (sol/sağ/orta), Space,
  Enter, Q, LeftShift, LeftCtrl, C, R, 1/2/3 ile gamepad yüz/tetik/omuz tuşları
  ve pause tetik tuşu bırakılana kadar girdi kilidi sürer.
  (`Run/PauseRuntime.cs:160`, `Core/Gameplay/PauseService.cs:30`, `:43`, `:57`, `:166`)
- **Kart seçimi:** A/D veya sol/sağ ok, D-pad ya da yatay sol stick ile seçim;
  Enter, Space veya gamepad güney düğmesi onaylar. Açılışta stick basılı kilidi ve
  arming koruması uygulanır. (`UI/HUD/Views/CardOfferView.cs:67`, `:122`, `:152`)
- **Kat özeti:** aynı yön ve onay girdileri okunur; elle yön değiştirme yedek
  yolu EventSystem yokken çalışır. Onay öncesi Enter/Space/güney düğmesi/sol tık
  bırakılması ve arming/fade tamamlanması beklenir.
  (`UI/HUD/Views/FloorSummaryView.cs:258`, `:271`, `:294`, `:308`, `:317`)
- **Gerçek ölüm:** `EventSystem` seçimi `restartButton` üzerindeyken (ve `0.6 sn` betik
  varsayılanlı arming süresi, fade ile Enter/Space/güney/sol tık bırakma kilidi sonrası)
  Enter, Space, gamepad güney düğmesi veya düğme tıklaması onaylar; onaydan `0.08 sn`
  sonra tek yeni koşu isteği çıkar; HUD akışı `design/ux/hud.md` içindedir.
  (`UI/HUD/Views/TrueDeathView.cs:39`, `:61`, `:137`, `:146`, `:152`,
  `UI/HUD/Logic/TrueDeathGate.cs:17`, `:37`, `:44`)
- **Eski ölüm yolu:** `ExternalDeathControl` kapalıysa R/Space/Enter yeniden
  başlatabilir. R genel yeniden doldurma tuşu değildir. (`Player/PlayerHealth.cs:332`)
- **Geliştirici tuşları:** F2 debug HUD; prefab'da etkin, başlangıçta HUD gizli.
  B, bağlı yönetici Inactive ise karşılaşmayı başlatır; iki tuş da oynanış
  girdisi kilitliyken okunmaz. F3 eski RunHUD debug panelini açar.
  (`Player/PlayerDebugHUD.cs:280`, `:282`, `:288`, `P:878`, `P:879`, `UI/RunHUD.cs:118`)

### Kaynaklardaki niyet

- Ayrı KONTROLLER ekranı planlıdır; mevcut menüde yoktur (niyet, kodda yok).
  (`documentation/retro-fps/MainMenuAndSettings.md:119`)
- Tam yeniden atama ve her basılı girdi için toggle alternatifi taahhüt edilir
  (niyet, kodda yok). (`design/accessibility-requirements.md:86`, `:89`)

## 4. Formulas

- **Hareket yönü:** `u = normalize(D−A, W−S)`; tuşlar basılıysa 1, değilse 0.
  W+D → `(0.7071, 0.7071)`, uzunluk 1; çapraz girdi daha büyük değildir. (`PM:381`)
- **Hassasiyet:** `s ≤ 0.5` için `k = a^(1−2s)`, aksi halde `k = b^(2s−1)`.
  `s` kullanıcı ayarı, `a=0.25`, `b=4`; `s=0.5 → k=1`.
  (`Core/Settings/SensitivityMapping.cs:9`, `:15`, `P:849`, `P:850`)
- **Dönüş:** `Δyaw = fareX × 0.1 × k`; normal Y'de `Δpitch = −fareY × 0.1 × k`.
  Ham delta `(100, 50)`, `s=0.5` → `(+10°, −5°)`; sınırda pitch kırpılır.
  (`PL:210`, `PL:214`, `P:848`)
- **Tekerlek:** `sonraki=(slot+1)%3`, `önceki=(slot+2)%3`.
  Slot 2'den yukarı → slot 0. Eşik ±0.5'tir. (`WC:325`, `:330`, `:332`)

## 5. Edge Cases

- Klavye yoksa silah seçimi fonksiyonu tekerleği de okumadan döner. (`WC:303`)
- Klavye yoksa hareket girdi okuması erken döner; o noktada eski vektörü
  sıfırlayan satır yoktur. Cihaz koparma sonucu elle doğrulanmadı. (`PM:378`)
- Fare yoksa bakış ve saldırı çalışmaz. Gamepad sağ stick oynanış bakışına
  bağlanmaz. (`PL:208`, `WC:384`; asset'teki farklı bağ: `IA:226`)
- Asset Player/Move ok tuşları içerir; gerçek hareket yalnızca WASD okur.
  Asset'te E/Interact olması etkileşim mekaniği kanıtı değildir. (`IA:127`, `IA:435`, `PM:383`)
- Devam sonrası ateş için iki fare tuşunun bırakılması ayrıca beklenir.
  (`WC:386`)

## 6. Dependencies

- **Bağımlı olduğu:** New Input System; Menü, pause, ayarlar, dil (ortak ayar servisi
  ve pause sahipliği); Koşu yapısı (faz uygunluğu). (`PL:2`, `PL:66`, `Run/PauseRuntime.cs:145`)
- **Buna bağımlı:** Oyuncu hareketi, Silah çekirdeği, Karşı Hüküm, Oyuncu canı,
  overheal, ölüm, Lanet/lütuf kartları, Koşu yapısı, Koşu özeti, zafer ekranı,
  jenerik ve Menü, pause, ayarlar, dil. (`PM:391`, `WC:415`,
  `Player/PlayerParryController.cs:108`, `Player/PlayerHealth.cs:338`,
  `UI/HUD/Views/CardOfferView.cs:168`, `UI/HUD/Views/FloorSummaryView.cs:317`,
  `UI/Menu/Views/MenuInputRouter.cs:59`)

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.

| Değer | Prefab / kayıt yoksa başlangıç | Önerilen aralık | Etkisi / kaynak |
|---|---|---|---|
| Fare tabanı | 0.1 | 0.08–0.12 | Dönüş; `P:848` |
| Alt ölçek | 0.25 | 0.2–0.35 | En düşük hassasiyet; `P:849` |
| Üst ölçek | 4 | 3–5 | En yüksek hassasiyet; `P:850` |
| Kullanıcı hassasiyeti | Prefab yok; 0.5 | 0.35–0.65 | Kişisel ayar; `Core/Settings/GameSettingsData.cs:102` |
| Invert Y | Kapalı | Kapalı / açık | Dikey yön; `P:851` |
| Pitch alt / üst | −89° / +89° | −89…−85 / 85…89 | Bakış sınırı; `P:852`, `P:853` |

Kodda sabit (ayarlanamıyor): tuş eşlemeleri, tekerlek eşiği 0.5 ve 3 slot
(`PM:383`, `WC:306`, `WC:325`); kart stick eşiği 0.5
(`UI/HUD/Views/CardOfferView.cs:160`). Hassasiyet paneli adımı 0.05'tir.
(`UI/Menu/Views/SettingsPanelView.cs:247`)

## 8. Acceptance Criteria

Normal zorluk; aşağıdakiler mevcut davranış için geçme/kalma ölçütleridir.

- W+D yön vektörünün uzunluğu 1 olur; W+S ileri ekseni 0 olur. (`PM:383`, `PM:388`)
- Hassasiyet 0.5 iken 100 birim yatay fare girdisi 10° döndürür. (`PL:210`, `P:848`)
- Invert kapalıyken +50 dikey delta pitch'i 5° azaltır. (`PL:213`, `P:851`)
- 1/2/3 sırasıyla Tekrarlı Arbalet/İnfazcı Kılıcı/Gotik Pompalı + Meat Hook seçer. (`WC:306`)
- Sağ tık basılı tutularak ikinci alternatif saldırı tetiklenmez. (`WC:421`)
- Esc veya Start uygun fazda pause açar; pause sırasında Start devam eder.
  (`Run/PauseRuntime.cs:188`, `:199`)
- Kart seçiminde Enter/Space/güney düğmesi aynı onay yoluna ulaşır.
  (`UI/HUD/Views/CardOfferView.cs:168`)

## Açık Konular

- **EKSİK:** oynanış gamepad desteği ve yeniden atama yok; Player asset bağları
  gerçek hareket/ateş yoluna bağlı değil. (`PM:378`, `PL:208`, `WC:384`, `IA:94`)
- **SORU:** tam gamepad oynanışı ve KONTROLLER ekranı hangi teslim kapsamına girer?
  Gerekçe: yeniden atama ve cihaz geçişi taahhütleri açık. (`design/accessibility-requirements.md:86`, `:87`)
- **SORU:** Invert Y kullanıcı menüsüne alınacak mı? Şu an yalnızca prefab alanıdır.
  (`PL:28`, `Core/Settings/GameSettingsData.cs:25`)
- **SORU:** basılı ateş/çömelme için toggle alternatifleri ne zaman karara bağlanır?
  Gerekçe: kaynak bunları ister, mevcut okuma basılı durum kullanır.
  (`design/accessibility-requirements.md:89`, `PM:407`, `WC:412`)
- **Kural sapması:** oynanış tekerlek eşiği ve slot sayısı kodda sabittir. (`WC:325`, `WC:327`)
