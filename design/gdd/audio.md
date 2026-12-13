# Ses (Audio)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Prefabs/Systems/CombatSystems.prefab` (C),
> `Graduation Project/Assets/_Project/Prefabs/Araf/Araf_SealBeacon.prefab` (B),
> `Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity` (T),
> `Graduation Project/Assets/Scenes/Araf.unity` (A),
> `Graduation Project/Assets/_Project/Data/UI/MenuTheme_KanVeKemik.asset` (MT).
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> `Combat/CombatAudio.cs` (CA). Diğer yollar proje kökünden yazılır.

## 1. Overview

Dövüş ve hareket sesleri havuzlu `CombatAudio` üzerinden çalınır. Boş özel klip
alanları başlangıçta sentezlenen klipleri kullanır; mevcut prefab bu alanları
boş bırakır. Araf sesleri ve menü ses alıcısı ayrı kaynaklardır.
(`CA:167`, `CA:190`, `C:51`, `Run/Araf/ArafAtmosphereDirector.cs:79`,
`Run/Labyrinth/ArafSealBeacon.cs:47`, `UI/Menu/Views/MenuAudioPlayer.cs:40`)

## 2. Player Fantasy

Ağır vuruş, kritik ve savuşturma işitsel karşılık bulur. Gotik atmosfer ile
vuruş tokluğu birlikte amaçlanır. (`documentation/retro-fps/HitstopAndAudioFeedback.md:17`,
`documentation/retro-fps/EnvironmentAndAudioAtmosphere.md:18`, `:88`)

## 3. Detailed Rules

**Havuz ve yaşam döngüsü:**

- `Instance` gerekirse sahnede arar veya nesne oluşturur; sahne yüklenirken
  de kontrol edilir. Uygulama kapanırken yeniden oluşturulmaz. (`CA:25`, `CA:35`, `CA:43`)
- Awake, 6 adet 2D ve 12 adet 3D kaynak kurar; sentezi önceden yapar.
  Nesneler her çalmada oluşturulmaz. (`CA:148`, `CA:167`, `CA:190`)
- Boş ses önce halka sırasından aranır. Hepsi çalıyorsa sıradaki ses kesilir;
  kritik/parry için ayrı öncelik yoktur. (`CA:454`, `CA:468`, `CA:430`, `CA:443`)
- 2D kaynakta spatialBlend 0, 3D kaynakta 1; minimum mesafe 1 m, maksimum
  mesafe 500 m, logarithmic rolloff, Doppler 0. (`CA:181`)
- Özel klip atanmışsa o kullanılır; atanmadıysa statik sentez önbelleği kullanılır.
  Hareket ve kill confirm klipleri doğrudan sentezlenir. (`CA:192`, `CA:200`, `CA:412`)
- Master dövüş kazancı prefab'da 0.95'tir. `pitchVariation` prefab'da 0.8
  (betik varsayılanı 0.06); test sahnesi bunu 0.06 ile ezer. Varyasyonlu yol
  toplam sapmayı her durumda en fazla 0.06 yapar. (`C:69`, `C:70`, `CA:125`, `T:19426`, `CA:408`)

**Olaylar:** tablo mevcut çalma yollarını gösterir; hasar kuralları ilgili silah
ve düşman GDD'lerindedir. (`CA:222`, `CA:336`)

| Olay | Ses yolu / önemli davranış | Kaynak |
|---|---|---|
| Arbalest birincil / alternatif | 2D; kazanç 0.90 / 1 | `CA:260` |
| Pompalı | 2D; kazanç 1 | `CA:222` |
| Boş tetik / cephane toplama | 2D; 0.85 / 0.95 | `CA:246` |
| Kanca fırlatma | 2D; 0.95 | `CA:228` |
| Kanca tutunma | Konumda 3D ve 2D katman; Kefaretçi blok fallback'i olarak da kullanılır | `CA:235`, `Combat/PenitentAI.cs:649` |
| Kılıç savurma | 2D; dışarıdan pitch çarpanı alır | `CA:272` |
| Kılıç saplama / bitirici | Aynı klip; 1 / 1.20 kazanç | `CA:279` |
| Kılıç atılması | Kanca fırlatma klibini kullanır; Meteor Slam başlangıcı da çağırır | `CA:293`, `Weapons/ExecutionerBladeWeapon.cs:522` |
| Kılıç çakılması | Gib klibi; 3D ve 2D katman; Kefaretçi slam de çağırır | `CA:300`, `Combat/PenitentAI.cs:475` |
| Kritik kırılma (Crit Crunch) | 2D; mermi dilimleme ve Blood Harvest çağırır | `CA:311`, `Weapons/ExecutionerBladeWeapon.cs:326`, `:510` |
| Normal / kritik hitmarker | 2D tık / kritik kırılma | `CA:318` |
| Et darbesi / kritik | Hedef konumunda 3D | `CA:336` |
| Parçalanma / kafa kopma | Konumda 3D; kafa kopma kazancı 1.15 | `CA:353` |
| Parça zemine çarpma | Konumda 3D; 0.65 | `CA:373` |
| Oyuncu hasarı | 2D acı; düşük canda ek kalp atışı | `CA:386` |
| Can toplama | 2D; 0.95 | `CA:399` |
| Zıplama / dash / kayma | 2D; 0.55 / 0.75 / 0.65 | `CA:412` |
| İniş | Şiddetle kazanç ve pitch değişir | `CA:413` |
| Ayak sesi / silah değiştirme | 2D; 0.25 / 0.60 | `CA:421`, `:422` |
| Ölüm onayı | Kritik ve normal ayrı sentez; 2D 0.85 | `CA:423` |
| Parry / düşman glint | Konumda klip; özel veya sentez | `Player/PlayerParryController.cs:246`, `Combat/BasicEnemyAI.cs:1021` |
| Kefaretçi kalkan blok | `blockSound` atanırsa konumda klip, boşsa kanca tutunma fallback'i; 0.08 sn aralık | `Combat/PenitentAI.cs:645`, `Graduation Project/Assets/_Project/Prefabs/Enemies/Enemy_Penitent_Kefaretci.prefab:1760` |

- **Tekrar sınırı:** hitmarker 45 ms, et darbesi 30 ms, parça çarpması 50 ms.
  Sayaçlar hedef başına değil, servis genelindedir; `Time.unscaledTime` kullanır.
  (`CA:321`, `CA:339`, `CA:376`)
- **Kalp atışı:** sürekli düşük can döngüsü değildir. Hasar geri bildirimi düşük
  can bildirdiğinde bir kez eklenir. Varsayılan HUD eşiği dahilî %30'dur.
  (`Player/PlayerDamageFeedback.cs:210`, `CA:392`, `Core/Presentation/HudLowStateRules.cs:8`,
  `Graduation Project/Assets/_Project/Data/UI/HudConfig_Default.asset:15`)
- **Pause:** CombatAudio yeni çalmayı reddeder; kaynaklar listener pause'a uyar.
  Menü ses kaynağı pause'u yok sayar. Pause mevcut ses/zaman durumunu saklayıp
  devamda geri yükler. (`CA:180`, `CA:427`, `CA:440`, `UI/Menu/Views/MenuAudioPlayer.cs:18`,
  `Core/Gameplay/PauseService.cs:63`, `:79`, `:163`)

**Ayarlar ve ayrı ses kaynakları:**

- Kayıt yoksa Master/Music/SFX/UI değerleri 1 / 0.7 / 1 / 0.8'dir; prefab
  değerleri değildir. Ayarlar 0–1'e sınırlanır ve PlayerPrefs'e yazılır.
  (`Core/Settings/GameSettingsData.cs:102`, `:111`, `Core/Settings/UnitySettingsAdapters.cs:90`)
- Master doğrudan `AudioListener.volume` olur. CombatAudio, yeni sesin kazancına
  SFX'i çarpar; çalmakta olan sesleri yeniden hesaplayan ayar aboneliği yoktur.
  (`Core/Settings/UnitySettingsAdapters.cs:158`, `CA:434`, `CA:446`)
- UI kaynağı ayar değişikliğinde `UiVolume` alır. Focus, Confirm, Back, SliderStep,
  VolumePreview, DialogOpen, StartRun ve Error olayları vardır; iki menü prefab'ında
  bütün klip slotları boştur, dolayısıyla şu an sessizdir.
  (`UI/Menu/Views/MenuAudioPlayer.cs:25`, `:35`, `UI/Menu/Logic/MenuEvents.cs:7`,
  `Graduation Project/Assets/_Project/Prefabs/UI/MainMenu/MainMenuSystems.prefab:206`,
  `Graduation Project/Assets/_Project/Prefabs/UI/Pause/PauseMenu.prefab:487`)
- Aynı UI olayının tekrar aralığı 0.05 sn; her olayın sayacı ayrıdır.
  Yerleşimler: `design/ux/main-menu.md`, `design/ux/hud.md`.
  (`MT:56`, `UI/Menu/Logic/UiAudioThrottle.cs:8`, `:19`)
- EncounterArea ve WaveSpawnDirector kendi 2D kaynaklarıyla isteğe bağlı klip
  çalar; CombatAudio SFX çarpanından geçmez. OccultSpawnTelegraph kendi 3D
  kaynağını kullanır: linear rolloff, 4–45 m. (`Combat/EncounterArea.cs:156`, `:284`,
  `Combat/WaveSpawnDirector.cs:489`, `:1913`, `Combat/OccultSpawnTelegraph.cs:102`)
- Araf mühür işaretçisi klip varsa döngüye girer; 3D, kazanç 0.8, mesafe 4–60 m.
  Silence sonrası 1 sn `Time.unscaledDeltaTime` ile sıfıra iner ve nesne kapanır.
  (`Run/Labyrinth/ArafSealBeacon.cs:47`, `:66`, `:70`, `B:49`, `B:57`, `B:145`)
- Araf uyanış seviyesi Araf içindeyken yükselirse sting bir kez çalar; sahnede
  klip ve kaynak bağlıdır, kaynak kazancı 0.9'dur. Bu iki Araf yolu SFX ayarını
  okumaz. (`Run/Araf/ArafAtmosphereDirector.cs:75`, `Run/Labyrinth/ArafSealBeacon.cs:49`,
  `A:180`, `A:196`)
- Araf'ın WAV dosyaları `Graduation Project/Assets/_Project/Art/Audio/Araf/Sfx_Araf_SealBeacon.wav`
  ve `Graduation Project/Assets/_Project/Art/Audio/Araf/Sfx_Araf_AwakeningSting.wav`
  dosyalarıdır; builder bunları sentezleyip içe aktarır.
  (`Editor/ArafSceneBuilder.cs:40`, `:1216`, `B:47`, `A:181`)
- **EKSİK:** müzik oynatıcısı/geçişi ve AudioMixer bağlantısı bulunmadı. Music
  kaydedilir; mevcut uygulayıcı yalnızca Master'ı uygular. Kaynakların mixer
  çıkışları boştur. (`Core/Settings/SettingsService.cs:56`,
  `Core/Settings/UnitySettingsAdapters.cs:158`, `CA:172`, `B:45`, `A:192`)

### Kaynaklardaki niyet

- Menü, savaş, Araf ve boss için dört müzik ve geçişleri istenir
  (niyet, kodda yok). (`production/roadmap.md:113`, `:177`)
- Master/Müzik/SFX/UI AudioMixer bağlantısı istenir (niyet, kodda yok).
  (`production/roadmap.md:176`)
- Vault sentetik dövüş geri bildirimini anlatır; ayrıca müzik akışı tanımlamaz.
  (`documentation/retro-fps/HitstopAndAudioFeedback.md:44`,
  `documentation/retro-fps/EnvironmentAndAudioAtmosphere.md:22`)

## 4. Formulas

- **Dövüş kazancı:** `v = clamp01(e × c × s)`; `e` olay kazancı, `c=0.95`
  prefab kazancı, `s` SFX ayarı. Arbalest birincil, SFX=1 → `0.90×0.95=0.855`.
  Master `m=0.5` ise listener sonrası kazanç `0.4275` olur; uzaklık etkisi hariçtir.
  (`CA:263`, `CA:434`, `CA:446`, `C:69`, `Core/Settings/UnitySettingsAdapters.cs:158`)
- **Varyasyonlu pitch:** `r=min(0.06,max(0,p+ek))`; pitch `1+U(−r,r)`.
  `p=0.8`, ek=0.05 → `r=0.06`, pitch 0.94–1.06; sahnedeki p=0.06 da aynı sonucu verir.
  Sabit Random.Range kullanan atışlar bu alanı okumaz. (`CA:408`, `CA:263`, `C:70`, `T:19427`)
- **İniş:** `i=clamp01(şiddet)`, kazanç `lerp(0.25,0.95,i)`, pitch
  `lerp(1.15,0.75,i)`. `i=0.5` → 0.60 kazanç, 0.95 pitch. (`CA:416`)
- **Mühür sesi:** `v(t)=vBaşlangıç×(1−clamp01(t/f))`; `f=1 sn`.
  Başlangıç 0.8 ise 0.5 sn'de 0.4; 1 sn'de durur. (`B:49`, `B:145`, `Run/Labyrinth/ArafSealBeacon.cs:70`)
- Müzik geçiş formülleri: **KARAR BEKLİYOR — kodda yok**. (`production/roadmap.md:177`)

## 5. Edge Cases

- Null klip sessizce atlanır; ses havuzu boş klibe ayrılmaz. (`CA:427`, `CA:440`)
- Eşzamanlı başka hedef vuruşu servis genelindeki tekrar sınırına takılabilir.
  Kritik hitmarker da aynı zaman damgasını kullanır. (`CA:322`, `CA:340`)
- Kazanç çarpımı 1'i aşarsa kırpılır; bitiricinin 1.20 isteği prefab kazancıyla
  1.14 üretir, gerçek kaynak kazancı 1 olur. (`CA:290`, `CA:446`, `C:69`)
- Mühür klibi yoksa Silence nesneyi hemen kapatır; süre beklemez.
  (`Run/Labyrinth/ArafSealBeacon.cs:94`)

## 6. Dependencies

- **Bağımlı olduğu:** `Menü, pause, ayarlar, dil` (ortak ses ayarları ve pause sahipliği), `Araf labirenti` (Araf olayları ve fısıltı/uyanış kaynakları) ve ses
  asset'leri. (`CA:434`, `CA:440`, `Run/Araf/ArafAtmosphereDirector.cs:33`, `A:181`)
- **Buna bağımlı:** `Silah çekirdeği`, `Tekrarlı Arbalet`, `İnfazcı Kılıcı`, `Gotik Pompalı + Meat Hook`,
  `Karşı Hüküm`, `Oyuncu canı, overheal, ölüm`, `Oyun hissi`, `Karşılaşma ve dalga direktörü`,
  `Ghoul Stalker`, `Nişancı Göz`, `Kefaretçi`, `Boss çerçevesi + Yargıç`, `Can küresi ve cephane düşüşü`, `Araf labirenti`, `Öğretici` (niyet).
  (`Weapons/WeaponController.cs:360`, `Weapons/RepeaterArbalestWeapon.cs:190`,
  `Weapons/ExecutionerBladeWeapon.cs:255`, `Weapons/GothicShotgunWeapon.cs:175`,
  `Player/PlayerParryController.cs:246`, `Player/PlayerDamageFeedback.cs:212`,
  `CA:412`, `Combat/OccultSpawnTelegraph.cs:102`, `Combat/PenitentAI.cs:475`,
  `Combat/FlyingEyeAI.cs:555`, `Combat/Boss/JudgeBossAI.cs:536`,
  `Run/Labyrinth/ArafSealBeacon.cs:47`)

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.

| Değer | Prefab / asset / başlangıç | Önerilen aralık | Etkisi / kaynak |
|---|---|---|---|
| Dövüş kazancı | 0.95 | 0.8–1 | Dövüş seviyesi; `C:69` |
| Pitch variation | 0.8 (betik varsayılanı 0.06); sahnede 0.06 | 0.02–0.06 | Sapma; toplamı kırpılır; `C:70`, `T:19427`, `CA:408` |
| Master | Prefab yok; 1 | 0.8–1 | Tüm listener çıkışı; `Core/Settings/GameSettingsData.cs:102` |
| Music | Prefab yok; 0.7 | 0.6–0.8 | Şu an tüketicisi yok; `Core/Settings/GameSettingsData.cs:102` |
| SFX | Prefab yok; 1 | 0.8–1 | CombatAudio; `Core/Settings/GameSettingsData.cs:102`, `CA:434` |
| UI | Prefab yok; 0.8 | 0.65–0.9 | UI klipleri; `Core/Settings/GameSettingsData.cs:102`, `UI/Menu/Views/MenuAudioPlayer.cs:35` |
| UI tekrar aralığı | 0.05 sn | 0.04–0.08 | Aynı olay tekrar sıklığı; `MT:56` |
| Mühür kazancı | 0.8 | 0.65–0.9 | Konumsal ipucu; `B:49` |
| Mühür mesafeleri | 4 / 60 m | 3–5 / 50–70 | Duyulma bölgesi; `B:57` |
| Mühür sönümü | 1 sn | 0.75–1.25 | Toplama sonrası ses; `B:145` |
| Uyanış sting kazancı | 0.9 | 0.75–1 | Seviye artış vurgusu; `A:196` |

Kodda sabit (ayarlanamıyor): 6/12 ses havuzu (`CA:148`); 1/500 m, logarithmic
rolloff, Doppler 0 (`CA:182`); 45/30/50 ms tekrar sınırları (`CA:322`, `CA:340`,
`CA:377`); olay kazançları ve 0.06 pitch tavanı (`CA:225`, `CA:408`, `CA:412`).
Müzik geçiş ayarları: **KARAR BEKLİYOR — kodda yok**. (`production/roadmap.md:177`)

## 8. Acceptance Criteria

Normal zorluk; mevcut davranış ölçütleridir, elle test sonucu değildir.

- Awake sonrası havuz 6 adet 2D ve 12 adet 3D kaynaktır. (`CA:148`, `CA:167`)
- Master=1, SFX=1 iken birincil `Tekrarlı Arbalet` kaynak kazancı 0.855 olur. (`CA:263`, `CA:446`, `C:69`)
- SFX=0 iken yeni CombatAudio seslerinin kaynak kazancı 0 olur. (`CA:434`, `CA:446`)
- 45 ms dolmadan gelen ikinci hitmarker yeni ses başlatmaz. (`CA:322`)
- Pause sırasında CombatAudio yeni ses başlatmaz; UI alıcısı pause'u yok sayar.
  Mevcut boş UI slotları işitilebilir ses üretmez. (`CA:440`, `UI/Menu/Views/MenuAudioPlayer.cs:18`, `:40`)
- Mühür sesi Silence sonrası 1 sn'de durur ve nesne kapanır. (`B:145`, `Run/Labyrinth/ArafSealBeacon.cs:77`)
- Araf içindeki artan uyanış seviyesi bağlı sting'i çalar. (`Run/Araf/ArafAtmosphereDirector.cs:78`, `A:181`)
- Müzik: **KARAR BEKLİYOR — kodda yok**; dört bağlama ait müzik ve geçişleri
  bulunur (niyet). (`production/roadmap.md:113`, `:177`)

## Açık Konular

- **Çelişki:** vault pitchVariation varsayılanını 0.06 yazar; betik ve test sahnesi
  bunu doğrular, kaynak prefab ise 0.8 saklar. (`documentation/retro-fps/HitstopAndAudioFeedback.md:54`,
  `CA:125`, `C:70`, `T:19427`)
- **Çelişki:** yol haritası içe aktarılmış klip sayısını 0 verir; Araf sahnesi ve
  mühür prefab'ı iki farklı WAV'a bağlıdır. (`production/roadmap.md:51`, `A:181`,
  `B:47`, `Editor/ArafSceneBuilder.cs:41`)
- **EKSİK / SORU:** müziklerin üreticisi ve dört bağlam arasındaki geçiş koşulları
  nedir? Gerekçe: müzik planı var, oynatıcı/akış kuralı yok; bkz. [menus-pause-settings.md](menus-pause-settings.md). (`production/roadmap.md:177`, `:217`)
- **EKSİK / SORU:** SFX ayarı ayrı karşılaşma ve Araf kaynaklarını da kapsayacak mı?
  Gerekçe: mevcut sesler aynı ayara tepki vermiyor; bkz. [encounters-waves.md](encounters-waves.md), [araf-labyrinth.md](araf-labyrinth.md). (`Combat/OccultSpawnTelegraph.cs:106`,
  `Run/Labyrinth/ArafSealBeacon.cs:49`, `CA:434`)
- **EKSİK / SORU:** boş menü olay slotlarına hangi klipler atanacak?
  Gerekçe: olaylar işleniyor, işitilebilir karşılık yok; bkz. [menus-pause-settings.md](menus-pause-settings.md). (`UI/Menu/Views/MenuAudioPlayer.cs:40`,
  `Graduation Project/Assets/_Project/Prefabs/UI/MainMenu/MainMenuSystems.prefab:206`)
- **Kural sapması:** havuz sayısı, mesafeler, olay kazançları ve tekrar zamanları
  kodda sabittir; Inspector'dan ayarlanamaz. (`CA:148`, `CA:182`, `CA:225`, `CA:322`)
