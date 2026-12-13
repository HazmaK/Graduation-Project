# Menü, Pause, Ayarlar ve Dil (Menus, Pause, Settings and Language)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Prefabs/UI/MainMenu/MainMenuSystems.prefab`,
> `Prefabs/UI/Pause/PauseMenu.prefab`, `Prefabs/UI/Shared/SettingsPanel.prefab`,
> `Data/UI/MenuTheme_KanVeKemik.asset`, `Data/UI/StringTable_MainMenu_tr.asset`,
> `Data/UI/StringTable_CombatHud_tr.asset`, `Resources/Localization/LocalizationCatalog.asset`.
> Kısaltılmış asset yolları `Graduation Project/Assets/_Project/` altındadır.
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> T = `Graduation Project/Assets/_Project/Data/UI/MenuTheme_KanVeKemik.asset`;
> SP = `Graduation Project/Assets/_Project/Prefabs/UI/Shared/SettingsPanel.prefab`;
> PM = `Graduation Project/Assets/_Project/Prefabs/UI/Pause/PauseMenu.prefab`;
> MS = `Graduation Project/Assets/_Project/Prefabs/UI/MainMenu/MainMenuSystems.prefab`;
> ST = `Graduation Project/Assets/_Project/Data/UI/StringTable_MainMenu_tr.asset`.
> Ayarların ilk açılış değerleri prefab'da tutulmaz; `GameSettingsData.Defaults` üretir.
> (`Core/Settings/GameSettingsData.cs:95-105`) Vault/design yolları proje köküne göredir.

## 1. Overview

Ana menü koşuyu başlatır; oyun içi pause devam, yeni koşu, ayarlar ve ana menüye
dönüş sağlar. İki menü aynı ayar görünümünü kullanır.
(`UI/Menu/Logic/MainMenuStateMachine.cs:64-78`, `UI/Pause/Views/PauseMenuController.cs:87-104`, `UI/Menu/Views/MainMenuController.cs:72-79`)
Ekran düzeni `design/ux/main-menu.md`, oyun HUD'u `design/ux/hud.md` kapsamındadır.
Bu belge mevcut akışı ve değerleri kaydeder; UX taahhütlerini uygulanmış saymaz.

## 2. Player Fantasy

Oyuncu koyu arka plan, kemik mühür ve meşale ışığı içinden koşuya girer.
Savaşta oyunu güvenle durdurup devam eder veya koşudan ayrılır.
(`documentation/retro-fps/MainMenuAndSettings.md:23-24`, `documentation/retro-fps/PauseMenu.md:25-29`)

## 3. Detailed Rules

**Ana menü:** BAŞLA, AYARLAR, ÇIKIŞ. İlk giriş 0.6 sn, buton basma kilidi 0.08 sn;
ilk odak BAŞLA'dır. (`UI/Menu/Logic/MainMenuStateMachine.cs:35-48`, `T:44-47`, `ST:19-27`)
BAŞLA `TestLevel_Gauntlet` hedefine gider; sahne asenkron Single yüklenir,
aktivasyon 0.6 sn çıkış karartmasını bekler. (`MS:65`, `T:49`, `UI/Menu/Views/MainMenuController.cs:163-168`, `UI/Menu/Views/MenuLifecycle.cs:28-50`)
İlk giriş ve yüklemede girdi kapalıdır. AYARLAR açılınca Dil satırı seçilir;
ÇIKIŞ onayında HAYIR seçilir. Ana kökte Esc/geri etkisizdir.
(`UI/Menu/Logic/MainMenuStateMachine.cs:27`, `:64-65`, `:89-93`)
Yükleme başarısızsa köke, BAŞLA odağına ve hata metnine dönülür.
EVET ile çıkışta ayarlar diske yazılır. (`UI/Menu/Logic/MainMenuStateMachine.cs:112-118`, `UI/Menu/Views/MenuLifecycle.cs:58-66`)

**Pause açılması:** Esc veya gamepad Start; yalnız oyun sahnesinde canlı oyuncuyla,
yükleme/geçiş/true death/kart teklifi/kat özeti açık değilken.
Run varsa faz Tower veya InAraf olmalıdır. (`Run/PauseRuntime.cs:142-172`)
Pause kökü sırasıyla DEVAM, YENİ KOŞU (NEW RUN), AYARLAR, ANA MENÜ'dür;
açılış odağı DEVAM'dır. (`PM:345-349`, `UI/Pause/Views/PauseMenuController.cs:100-103`, `UI/Pause/Logic/PauseMenuStateMachine.cs:47-53`, `ST:124-145`)

- **Durma:** timeScale=0, ses pause=true, imleç serbest/görünür olur. Önceki
  fixedDeltaTime korunur; normal devam yakalanmış durumu geri yükler.
  (`Core/Gameplay/PauseService.cs:63-79`, `:161-164`)
- **Girdi dönüşü:** devam karesi tüketilir; oyun aksiyonları bırakılana kadar
  gameplay girişi bastırılır. (`Core/Gameplay/PauseService.cs:30-31`, `:43-50`, `:166-171`)
- **Geri:** Esc/B/sağ tık alt panelden bir üst bağlama çıkar; kökte devam eder.
  Start, kilitsiz açık bağlamdan doğrudan devam eder ve ekran önizlemesini geri alır.
  (`Run/PauseRuntime.cs:183-202`, `UI/Pause/Logic/PauseMenuStateMachine.cs:109-115`, `:157-163`)
- **Sahiplik:** ölüm/geçiş uygunluğu bozarsa bekleyen komut iptal edilir, pause
  kapanır; ekran önizlemesi geri alınır. (`UI/Pause/Logic/PauseMenuStateMachine.cs:57-65`, `:133-139`, `UI/Pause/Views/PauseMenuController.cs:208-214`, `Run/PauseRuntime.cs:223-233`)
- **ANA MENÜ:** HAYIR varsayılanlı onay; EVET tek ayrılma isteği üretir.
  Karartma sonunda MainMenu asenkron Single yüklenir. Kat özeti açıkken de
  pause olmadan Ana Menü'ye çıkış sağlanır.
  (`UI/Pause/Logic/PauseMenuStateMachine.cs:76-92`, `Run/PauseRuntime.cs:259-289`, `:292-328`)
- **NEW RUN:** aynı onay kartı, varsayılan HAYIR. Kabulde kayıtlı towerSceneName
  yeniden yüklenir; Araf içinden de kuleye döner. Director yoksa aktif sahne
  yeniden yüklenir. (`UI/Pause/Logic/PauseMenuStateMachine.cs:77-92`, `Run/PauseRuntime.cs:259-263`, `Run/RunDirector.cs:220-231`)
- **Yeni durum:** yeni RunDirector yeni RunState kurar; eski koşu sürdürülmez.
  (`Run/RunDirector.cs:91`, `UI/Pause/Logic/PauseMenuStateMachine.cs:28-33`)
- **Hata:** ayrılma başarısızsa pause sahipliği geri gelir; ilgili butona odaklanıp
  yeniden onay ister. (`Run/PauseRuntime.cs:337-350`, `UI/Pause/Logic/PauseMenuStateMachine.cs:141-148`)

**Ayar listesi:** Dil, Zorluk, Ana Ses, Müzik, Ses Efektleri, Arayüz Sesi,
Fare Hassasiyeti, Pencere Modu, Çözünürlük, Hareketi Azalt, Görüntü İşleme,
Parlaklık, Ekran Efektleri; GERİ son öğedir. (`SP:7185-7221`, `ST:37-166`, `UI/Menu/Views/SettingsPanelView.cs:193-213`)

| Ayar | İlk açılış | Mevcut sınır / adım | Kaynak |
|---|---|---|---|
| Dil | Sistem Türkçe ise tr, diğerinde en | Türkçe / English | `Core/Settings/UnitySettingsAdapters.cs:9-11`, `UI/Menu/Views/SettingsPanelView.cs:50` |
| Zorluk | Normal | Kolay / Normal / Zor | `Core/Settings/GameSettingsData.cs:77`, `UI/Menu/Views/SettingsPanelView.cs:92-93` |
| Ana Ses | %100 | %0–100, %5 adım | `Core/Settings/GameSettingsData.cs:102`, `UI/Menu/Views/SettingsPanelView.cs:233-242` |
| Müzik | %70 | %0–100, %5 adım | `Core/Settings/GameSettingsData.cs:102`, `UI/Menu/Views/SettingsPanelView.cs:234-242` |
| Ses Efektleri | %100 | %0–100, %5 adım | `Core/Settings/GameSettingsData.cs:102`, `ST:44`, `UI/Menu/Views/SettingsPanelView.cs:235-242` |
| Arayüz Sesi | %80 | %0–100, %5 adım | `Core/Settings/GameSettingsData.cs:102`, `ST:47`, `UI/Menu/Views/SettingsPanelView.cs:236-242` |
| Fare Hassasiyeti | %50 | %0–100, %5 adım | `Core/Settings/GameSettingsData.cs:102`, `UI/Menu/Views/SettingsPanelView.cs:244-248` |
| Pencere Modu | Borderless | Fullscreen / Borderless / Windowed | `Core/Settings/GameSettingsData.cs:103`, `Core/Settings/UnitySettingsAdapters.cs:125-129` |
| Çözünürlük | Masaüstü boyutu | Desteklenen tekil boyutlar; normal filtre ≥1280×720 | `Core/Settings/GameSettingsData.cs:103-104`, `Core/Settings/ResolutionOptions.cs:28-38` |
| Hareketi Azalt | Kapalı | Kapalı / Açık | `Core/Settings/GameSettingsData.cs:104`, `UI/Menu/Views/SettingsPanelView.cs:267-270` |
| Görüntü İşleme | Açık | Kapalı / Açık | `Core/Settings/GameSettingsData.cs:76`, `UI/Menu/Views/SettingsPanelView.cs:273-276` |
| Parlaklık | 0 | Veri −1…1, adım 0.1; etiket −50…+50, adım 5 | `Core/Settings/GameSettingsData.cs:76`, `UI/Menu/Views/SettingsPanelView.cs:94-96`, `:278-282` |
| Ekran Efektleri | %100 | %0–100, %10 adım | `Core/Settings/GameSettingsData.cs:76`, `UI/Menu/Views/SettingsPanelView.cs:284-288`, `SP:12195-12201` |

**Uygulama ve saklama:** ayarlar sahneden önce yüklenir; gameplay doğrudan
başlatılsa da çalışır. (`Core/GameResolutionManager.cs:10-14`, `Core/Settings/GameSettings.cs:29-39`)
Ekran dışı değişiklikler hemen uygulanır, PlayerPrefs belleğine yazılır ve Changed
yayılır. Diske Save; ekran onayında, ayarlardan çıkışta, pause dönüşünde/ayrılmada
veya oyundan çıkışta çağrılır. (`Core/Settings/SettingsService.cs:142-148`, `:168-172`, `UI/Menu/Views/MainMenuController.cs:178`, `UI/Pause/Views/PauseMenuController.cs:222-227`, `:271`, `UI/Menu/Views/MenuLifecycle.cs:62`)
PlayerPrefs anahtarları: `masterVolume`, `musicVolume`, `sfxVolume`, `uiVolume`,
`mouseSensitivity`, `windowMode`, `resolution` (WxH), `reduceMotion`, `postProcessing`,
`brightness`, `screenEffects`, `language` (tr/en), `difficulty`.
(`Core/Settings/UnitySettingsAdapters.cs:88-114`)
Her çözünürlük/mod isteği geçici uygulanır; 10 sn onay sayacı açılır. Varsayılan
Geri al; süre bitimi ve Geri işlemi önceki onaylı görüntüyü geri getirir.
(`T:51`, `UI/Menu/Logic/MainMenuStateMachine.cs:96-105`, `:128-132`, `UI/Pause/Views/PauseMenuController.cs:216-220`, `Core/Settings/SettingsService.cs:130-158`)
Bekleyen ekran değişikliği diğer ayarların kaydına karışmaz.
(`Core/Settings/SettingsService.cs:168-172`)

**Dil:** iki dilli ScriptableObject StringTable kullanılır. `value` Türkçe,
`en` İngilizce; `_tr` dosya adı tek dil anlamına gelmez.
(`UI/Menu/Data/StringTable.cs:14-21`)
Menü/pause tablosu 50 girdidir; HUD tablosu ayrı kaynaktır ve Resources catalog
üzerinden gameplay sağlayıcısına bağlanır. (`ST:16-166`, `UI/Menu/Logic/LocalizationBootstrap.cs:16-24`, `Graduation Project/Assets/_Project/Resources/Localization/LocalizationCatalog.asset:15`)
Geçerli kayıtlı dil sistem dilini geçersiz kılar; aynı dili seçmek Changed yaymaz.
Dil değişimi canlıdır ve ekran geri alma diyaloğu açmaz.
(`Core/Settings/UnitySettingsAdapters.cs:80`, `Core/Settings/LanguageSetting.cs:22-23`, `Core/Settings/SettingsService.cs:109-117`, `UI/Menu/Views/SettingsPanelView.cs:223-226`)
Eksik İngilizce çeviri Türkçeye, eksik anahtar anahtar metnine düşer; uyarı anahtar
başına önbelleklenir. (`UI/Menu/Data/StringTable.cs:75-83`)

## 4. Formulas

- **Ses/hassasiyet:** `v = k×0.05`; k slider'ın 0–20 tamsayı adımıdır.
  Müzik varsayılanı k=14 → v=0.70 → %70.
  (`SP:1994-1996`, `UI/Menu/Views/SettingsPanelView.cs:216-220`, `:240`, `Core/Settings/GameSettingsData.cs:102`)
- **Bakış ölçeği:** s≤0.5 için `m=0.25^(1−2s)`, aksi durumda `m=4^(2s−1)`.
  s=0.5 → m=1; PlayerLook prefab tabanı 0.1 ile etkili katsayı 0.1 olur.
  (`Core/Settings/SensitivityMapping.cs:9-18`, `Player/PlayerLook.cs:72-73`, `:210`, `Graduation Project/Assets/_Project/Prefabs/Player/Player.prefab:848-850`)
- **Parlaklık:** `b=0.1k−1`, etiket `5k−50`; k=10 → b=0, etiket 0.
  Ekran efektleri `e=0.1j`; j=10 → %100.
  (`UI/Menu/Views/SettingsPanelView.cs:94-96`, `:208-213`, `:278-287`)
- **UI ses kazancı:** Master × UiVolume; ilk açılışta 1×0.8=0.8.
  Kaynak atanmışsa geçerlidir. (`Core/Settings/UnitySettingsAdapters.cs:158`, `UI/Menu/Views/MenuAudioPlayer.cs:35-40`, `Core/Settings/GameSettingsData.cs:102`)

## 5. Edge Cases

- Onay basması sürerken süre biterse Geri al kazanır.
  (`UI/Menu/Logic/MainMenuStateMachine.cs:51-55`, `UI/Pause/Logic/PauseMenuStateMachine.cs:62-65`)
- Panel devre dışı kalınca bekleyen görüntü geri alınır.
  (`UI/Menu/Views/SettingsPanelView.cs:138-143`)
- Çözünürlük listesi boş kalırsa masaüstü boyutu, küçük olsa bile kullanılır;
  geçersiz masaüstü için yedek 1920×1080'dir. (`Core/Settings/ResolutionOptions.cs:26-38`)
- Kaydedilmiş boyut desteklenmiyorsa piksel uzaklığı en küçük boyut seçilir;
  eşitlikte sıralı listedeki ilk değer kazanır. (`Core/Settings/SettingsService.cs:35-41`, `Core/Settings/ResolutionOptions.cs:43-56`)
- NaN/Infinity ayarlar varsayılana döner; sonlu ses/hassasiyet 0–1, parlaklık
  −1…1 aralığına sıkıştırılır. (`Core/Settings/GameSettingsData.cs:109-136`)
- ReduceMotion açıkken panel geçişi anlık, fade en fazla 0.1 sn olur;
  0.08 sn buton kilidi korunur. (`UI/Menu/Logic/MenuTween.cs:27-29`, `UI/Menu/Logic/MainMenuStateMachine.cs:35-38`, `T:47-48`)
- UI ses kaynağı listener pause'u yok sayar; atanmamış klip sessiz kalır.
  (`UI/Menu/Views/MenuAudioPlayer.cs:18-20`, `:36-40`)

## 6. Dependencies

- **Bağımlı olduğu:** `Koşu yapısı` (pause uygunluğu, yeni koşu ve sahne hedefi),
  `Zorluk ayarı` (panel seçimi ayar servisine iletilir), `Girdi ve kontroller` (`Pause` / menü girişi),
  `Lanet/lütuf kartları` ve `Koşu özeti, zafer ekranı, jenerik` (seçim/özet anında duraklatma engeli),
  `Hikâye sunumu` (başlat akışı niyeti).
  (`Run/PauseRuntime.cs:142-146`, `:259-270`, `Run/RunDirector.cs:220-231`, `UI/Menu/Views/SettingsPanelView.cs:228-231`)
- **Buna bağımlı:** `Girdi ve kontroller`, `Zorluk ayarı`, `Oyuncu hareketi`, `Oyuncu canı, overheal, ölüm`,
  `Karşı Hüküm`, `Koşu yapısı`, `Atmosfer ve retro render`, `Oyun hissi`, `Ses`, `Koşu özeti, zafer ekranı, jenerik`,
  `Öğretici` (niyet), `HUD` ve gameplay metinleri; hassasiyet, görsel/ses ayarları, pause saati ve yerelleştirme bu sistemden okunur.
  (`Player/PlayerLook.cs:66-73`, `Rendering/PostFx/PostFxDirector.cs:142-148`, `:193-201`, `Run/PauseRuntime.cs:204`, `UI/Menu/Logic/LocalizationBootstrap.cs:16-24`)

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.
Kullanıcı ayarı sınırları yukarıdaki tabloda koddan alınmıştır; aşağıdaki öneriler
başlangıç değerini/temayı denemek içindir. Ayar varsayılanlarının prefab karşılığı yoktur.

| Değer | Prefab/asset veya kod varsayılanı | Önerilen aralık | Etkisi / kaynak |
|---|---|---|---|
| İlk giriş / koşu çıkış fade | 0.6 / 0.6 sn | 0.5–0.7 / 0.5–0.7 | Giriş kilidi; `T:44`, `T:49` |
| Panel / diyalog geçişi | 0.2 / 0.2 sn | 0.15–0.25 | Tepki süresi; `T:45-46` |
| Basma kilidi | 0.08 sn | 0.06–0.10 | Tekrarlı komut; `T:47` |
| Azaltılmış fade | 0.1 sn | 0.05–0.10 | Hareket azaltma; `T:48` |
| Ana menü ekran onay süresi | 10 sn | 10–12 | Geri alma penceresi; `T:51`; pause ayrı sabittir |
| UI ses aralığı | 0.05 sn | 0.05–0.08 | Aynı sesin sıklığı; `T:56` |
| Ana ses / müzik başlangıcı | %100 / %70 (kod) | %90–100 / %60–75 | Başlangıç kazancı; `Core/Settings/GameSettingsData.cs:102` |
| Efekt / UI sesi başlangıcı | %100 / %80 (kod) | %90–100 / %70–85 | Başlangıç kazancı; `Core/Settings/GameSettingsData.cs:102` |
| Hassasiyet başlangıcı | %50 (kod) | %45–55 | Bakış ölçeği; `Core/Settings/GameSettingsData.cs:102` |
| Parlaklık başlangıcı | 0 (kod) | −0.1–0.1 | EV düzeltmesi; `Core/Settings/GameSettingsData.cs:76` |
| Ekran efektleri başlangıcı | %100 (kod) | %90–100 | Bozulma şiddeti; `Core/Settings/GameSettingsData.cs:76` |

Kodda sabit (ayarlanamıyor): ses/hassasiyet adımı 0.05; parlaklık/efekt adımı 0.1;
pause ekran onayı 10 sn. (`UI/Menu/Views/SettingsPanelView.cs:240-247`, `:281-287`, `UI/Pause/Views/PauseMenuController.cs:218`)
Basılı tutma: 0.5 sn arada sıfırlama, her 0.6 sn bir hızlanma, en fazla ×4 adım;
prefab alanı yoktur. (`UI/Menu/Views/MenuSlider.cs:11`, `UI/Menu/Logic/HoldAccelerator.cs:14-28`)

## 8. Acceptance Criteria

- Normal'de kayıt yokken sesler 100/70/100/80, hassasiyet 50, mod Borderless,
  PostProcessing açık, parlaklık 0, ScreenEffects 100 olur. (`Core/Settings/GameSettingsData.cs:76-77`, `:102-105`)
- BAŞLA tek onayla TestLevel_Gauntlet yükler; yüklemede tekrar komut kabul edilmez.
  (`MS:65`, `UI/Menu/Logic/MainMenuStateMachine.cs:27`, `:66-69`, `UI/Menu/Views/MenuLifecycle.cs:30-38`)
- Canlı Tower oyuncusunda Esc pause açar: timeScale=0, ses durmuş, imleç görünür.
  Kart teklifi veya kat özeti açıkken aynı istek reddedilir.
  (`Run/PauseRuntime.cs:41-43`, `:142-147`, `:208-213`, `Core/Gameplay/PauseService.cs:161-164`)
- NEW RUN onayında HAYIR seçilidir; EVET sonrası Araf'tan kayıtlı kule hedefine
  tek Single yükleme başlar. (`UI/Pause/Logic/PauseMenuStateMachine.cs:77-91`, `Run/RunDirector.cs:220-230`)
- Ekran isteği onaysız 10 sn kalırsa önceki mod/boyut geri gelir; müzik gibi
  eşzamanlı değişiklik korunur. (`T:51`, `Core/Settings/SettingsService.cs:152-172`)
- tr→en değişimi mevcut paneli kapatmadan metni yeniler; aynı en seçimi yeni
  Changed yaymaz. (`UI/Menu/Views/LocalizedText.cs:32-61`, `Core/Settings/SettingsService.cs:109-117`)
- Ayarlardan çıkıp uygulama yeniden açıldığında onaylı değerler PlayerPrefs'ten
  geri okunur. (`UI/Menu/Views/MainMenuController.cs:178`, `Core/Settings/SettingsService.cs:162-165`, `Core/Settings/UnitySettingsAdapters.cs:50-84`)

## Açık Konular

- **EKSİK:** müzik ayarını tüketen bir oynatma kaynağı bulunmadı; değer saklanır. UI klip yuvaları da boştur. (`Core/Settings/UnitySettingsAdapters.cs:91`, `MS:206-214`, `PM:487-495`, `documentation/retro-fps/MainMenuAndSettings.md:120`)
- **Çelişki:** vault pause tablosu için 43 giriş der; asset'te PostFx ve zorluk ekleriyle 50 giriş vardır. (`documentation/retro-fps/PauseMenu.md:84`, `ST:16-166`)
- **Çelişki:** vault ayar görünümünü 9 satır diye listeler; prefab 13 ayar ve GERİ bağlar. (`documentation/retro-fps/MainMenuAndSettings.md:96`, `SP:7185-7221`)
- **Çelişki:** vault amacı Araf geçişinde de duraklatmayı söyler, kendi engel listesi ve kod geçişi reddeder. (`documentation/retro-fps/PauseMenu.md:25`, `:57-58`, `Run/PauseRuntime.cs:142-146`)
- **SORU:** Müzik ve menü sesleri hangi içerikle tamamlanacak? Çalışan saklama servisine rağmen duyulur sonuç eksiktir; bkz. [audio.md](audio.md). (`MS:206-214`, `PM:487-495`, `production/roadmap.md:175-178`)
- **SORU:** “Pause anywhere” hedefi geçiş, kart ve kat özeti engellerini kapsayacak mı? Mevcut uygunluk bunları reddeder; bkz. [run-structure.md](run-structure.md), [curse-cards.md](curse-cards.md), [run-summary-victory.md](run-summary-victory.md). (`documentation/retro-fps/PauseMenu.md:25`, `Run/PauseRuntime.cs:142-146`)
- **SORU:** Ana menüden `BAŞLA` akışı doğrudan `TestLevel_Gauntlet` arenasına mı girmeli, yoksa önce 2D hikâye girişi ve öğretici odaya mı bağlanmalı? Bkz. [story-presentation.md](story-presentation.md), [tutorial.md](tutorial.md). (`UI/Menu/Views/MainMenuController.cs:163-168`, `Run/RunDirector.cs:220-231`)
- **SORU:** `ReduceMotion` ayarı kamera sarsıntısı, FOV zıplaması, kafa sallanması ve dünya meşalelerini de kapatmalı mı? Şu an menü ve PostFx/hasar nabızlarını etkiler; bkz. [game-feel.md](game-feel.md), [atmosphere-rendering.md](atmosphere-rendering.md). (`UI/Menu/Views/MenuAmbientMotion.cs:24-39`)
- **SORU:** Parlaklık etiketi −50…+50 olarak mı kalacak? Veri −1…1 EV düzeltmesine gider; etiket birimi görünümde ayrı ölçeklidir. (`UI/Menu/Views/SettingsPanelView.cs:94-96`, `:281`, `Rendering/PostFx/PostFxMixer.cs:166`)
- **Kural sapması:** ses/hassasiyet ve görsel ayar adımları, çözünürlük alt sınırı ve slider hızlanması kodda sabittir. (`UI/Menu/Views/SettingsPanelView.cs:240-247`, `:281-287`, `Core/Settings/ResolutionOptions.cs:33`, `UI/Menu/Logic/HoldAccelerator.cs:14`)
- **Kural sapması:** ana menü ekran onayı `theme.RevertSeconds` kullanırken pause 10 sn sabitini kullanır; tema değişikliği iki menüye aynı uygulanmaz. (`UI/Menu/Views/MainMenuController.cs:235`, `UI/Pause/Views/PauseMenuController.cs:218`)
