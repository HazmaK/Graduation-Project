# Koşu yapısı (Run Structure)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Prefabs/Systems/RunDirector.prefab`, `Graduation Project/Assets/_Project/Data/UI/HudConfig_Default.asset`
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> `Prefabs/`, `Data/`, `Resources/` yolları `Graduation Project/Assets/_Project/` altındadır.
> `documentation/` yolları depo köküne göredir. İnceleme statiktir; kabul testleri çalıştırılmadı.

## 1. Overview

Kulede ölüm, hazır Araf sahnesi ve kullanılmamış hak varsa ikinci şansa dönüşür.
Araf'tan çıkış aynı koşuyu sürdürür; gerçek ölüm yeniden başlatma onayını bekler.
(`Run/RunDirector.cs:290`, `Run/RunDirector.cs:368`, `Run/RunDirector.cs:433`)

Kat temizleme özeti vardır. Continue kat indeksini artırır; bu çağrı yeni kat yüklemez.
(`Run/RunEvents.cs:35`, `Run/RunEvents.cs:47`)

## 2. Player Fantasy

Oyuncu kule savaşında kaybettiği koşuyu Araf'tan kaçarak kurtarmaya çalışır.
İkinci ölüm bu hakkı yenilemez; yeniden kuleye başlamak gerekir.
Niyet kaynağı: `documentation/retro-fps/CoreLoopAndPurgatory.md:57`, `documentation/retro-fps/CoreLoopAndPurgatory.md:65`.

## 3. Detailed Rules

- **Başlangıç:** `Tower`, kat indeksi 0, Araf hakkı kullanılmamış durumdadır.
  Yeni kayıt, stat katmanı, kart envanteri ve teklif üreticisi kurulur. (`Run/RunState.cs:78`)
  Yönetici `[DefaultExecutionOrder(-500)]` ile çalışır, stat katmanını bağlar ve prefab'da
  boş olan `towerSceneName` alanını etkin sahne adıyla doldurur.
  (`Run/RunDirector.cs:17`, `Run/RunDirector.cs:93`, `Run/RunDirector.cs:100`, `Prefabs/Systems/RunDirector.prefab:53`)
- **Seed:** prefab `fixedSeed=0`; bu değer `Environment.TickCount` seçtirir.
  Sıfır dışı değer doğrudan kullanılır. (`Prefabs/Systems/RunDirector.prefab:55`, `Run/RunDirector.cs:90`)
- **Ölüm sahipliği:** yönetici `ExternalDeathControl=true` yapar ve ölüm olayını dinler.
  Yok edilirken sahipliği bırakır. (`Run/RunDirector.cs:110`, `Run/RunDirector.cs:121`, `Run/RunDirector.cs:151`)
- **Ön yükleme:** `Araf` additive yüklenir; içerik kökü girişe kadar kapalıdır.
  (`Prefabs/Systems/RunDirector.prefab:52`, `Run/RunDirector.cs:251`, `Run/RunDirector.cs:282`)
- **İlk uygun ölüm:** yalnızca Tower + kullanılmamış hak + hazır sahne Araf'a götürür.
  Diğer ölüm yolu `TrueDeath` olur. (`Run/RunDirector.cs:294`)
- **Giriş sırası:** `FallingToAraf`; ölüm konumu ve yatay dönüş kaydedilir;
  devam edebilir karşılaşma askıya alınır; hak tüketilir. (`Run/RunDirector.cs:311`)
- Hak koşu boyunca tek kullanımlıdır. Tekrar tüketme çağrısı yeni olay üretmez.
  (`Run/RunState.cs:72`, `Run/RunState.cs:93`)
- Yavaşlama ve kararma sonrası Araf içeriği açılır, aktif sahne Araf olur.
  Yara uygulanır, girişte diriltilir; aydınlanma sonrası `InAraf` yayımlanır.
  (`Run/RunDirector.cs:327`, `Run/RunDirector.cs:333`, `Run/RunDirector.cs:344`, `Run/RunDirector.cs:354`)
- **Kaçış kabulü:** yalnızca `InAraf`, geçiş ve sahneden ayrılma dışında.
  (`Run/RunDirector.cs:368`)
- **Dönüş sırası:** `EscapingAraf`, kararma, aktif Tower sahnesi, Araf içeriğini kapatma,
  yarayı kaldırma, karşılaşmaya dönüş, aydınlanma, `Tower` ve kaçış olayı.
  (`Run/RunDirector.cs:374`, `Run/RunDirector.cs:397`, `Run/RunDirector.cs:418`)
- **Dalga dönüşü:** savaşta ölünen dalga baştan oynanır; bitmiş dalgalar korunur.
  Karşılaşma içi öldürme sayısı o dalganın başlangıcına alınır. (`Combat/WaveSpawnDirector.cs:1453`)
- Cooldown'da ölüm sonraki dalgayı; warmup'ta ölüm indeks 0'ı seçer.
  Dirilme kayıtlı checkpoint'te olur, retry warmup başlar.
  (`Combat/WaveSpawnDirector.cs:1459`, `Combat/WaveSpawnDirector.cs:1477`)
- **Boss dönüşü:** checkpoint'te dirilme, boss sıfırlama, bariyer kapatma ve warmup.
  (`Combat/Boss/BossEncounter.cs:155`)
- Devam edebilir karşılaşma yoksa `towerFallbackRespawn`; o da yoksa ölüm konumu kullanılır.
  Prefab'da yedek nokta boştur. (`Run/RunDirector.cs:402`, `Prefabs/Systems/RunDirector.prefab:54`)
- **Gerçek ölüm:** bekleyen karşılaşma silinir, evre değişir ve ölüm olayı yayımlanır.
  Bu metot sahneyi yüklemez. (`Run/RunDirector.cs:433`)
- **Yeniden başlatma:** odaklı düğme, fare tıklaması, Enter, Space veya gamepad güney tuşu.
  Fade bitmeli, okuma süresi dolmalı ve onay girdilerinin bırakılması gözlenmelidir.
  (`UI/HUD/Views/TrueDeathView.cs:98`, `UI/HUD/Views/TrueDeathView.cs:131`, `UI/HUD/Logic/TrueDeathGate.cs:27`)
- Onaydan 0.08 sn sonra tek istek çıkar. Tower sahnesi `Single` yüklenir;
  yeni yönetici yeni `RunState` kurar. (`UI/HUD/Logic/TrueDeathGate.cs:44`, `Run/RunDirector.cs:208`, `Run/RunDirector.cs:90`)
  `reduceMotion` fade süresini `0 sn` yapar, ancak okuma süresi ve `0.08 sn` onay kilidi korunur.
  (`UI/HUD/Views/TrueDeathView.cs:67`, `UI/HUD/Views/TrueDeathView.cs:113`)
- Pause üzerinden restart yalnızca yerleşmiş Tower/InAraf evrelerinde ve yükleme dışında kabul edilir.
  (`Run/RunDirector.cs:70`, `Run/RunDirector.cs:220`)
- **Kat sonu:** boss ölümü bariyerleri ve retry sahipliğini bırakır; Tower ve canlı oyuncu
  koşullarında kat temizleme ister. (`Combat/Boss/BossEncounter.cs:128`)
- Özet açma koşulları: koşu mevcut, evre Tower, başka kat özeti kapalı.
  (`Run/RunEvents.cs:35`)
- Özet simülasyonu ve sesi durdurur, hitstop'u iptal eder; kapanınca önceki ortamı geri alır.
  (`UI/HUD/Views/FloorSummaryView.cs:103`, `UI/HUD/Views/FloorSummaryView.cs:237`)
  Onay için fade bitimi, okuma süresi (`0.6 sn`) ve girdilerin (`Enter`/`Space`/güney tuşu/sol tık)
  bırakılması beklenir; `TrueDeath` açılırsa açık kat özeti kapatılır.
  (`UI/HUD/Views/FloorSummaryView.cs:128`, `UI/HUD/Views/FloorSummaryView.cs:256`, `Run/RunEvents.cs:194`)
- Continue açık özet sahipliğini kapatır, indeksi bir artırır ve `OnFloorContinued` gönderir.
  Kayıt sıfırlanmaz. (`Run/RunEvents.cs:47`, `Run/RunState.cs:140`)
- Özetin Main Menu düğmesi ortak sahneden ayrılma yolunu kullanır; çıkış başarısızsa
  özet açık ve simülasyon durmuş kalır. (`UI/HUD/Views/FloorSummaryView.cs:209`, `UI/HUD/Views/FloorSummaryView.cs:225`)
- **İstatistik:** Tower/Araf, kritik ve gib öldürmeleri ile alınan hasar birikir.
  Araf süresine giriş/çıkış geçişleri de dahildir. (`Run/RunRecord.cs:22`, `Run/RunRecord.cs:37`)
- Özet kümülatiftir; kart üyeliği kopyalanır. Sonraki envanter değişimi bu üyeliği değiştirmez.
  (`Run/RunState.cs:112`)

## 4. Formulas

- **Gösterilen kat:** `K=i+1`; `i` sıfır tabanlı kat indeksidir.
  Başlangıç `0+1=1`; bir Continue sonrası `1+1=2`. (`Run/RunState.cs:116`, `Run/RunState.cs:140`)
- **Koşu süresi:** `T'=T+dt`; `dt` pozitif, sonlu, unscaled süredir.
  TrueDeath veya simülasyon engeli varsa ekleme yoktur. 10 sn oyun + 5 sn pause = 10 sn.
  (`Run/RunState.cs:101`, `Run/RunDirector.cs:182`)
- **Araf süresi:** `A'=A+dt`, yalnızca FallingToAraf/InAraf/EscapingAraf'ta.
  Ölçülen evre süreleri 1.1 + 20 + 1.1 sn ise toplam 22.2 sn'dir.
  Geçişlerin tamamı (kararma ve aydınlanma) sayılır; yalnızca kararmayla sınırlı değildir. (`Run/RunRecord.cs:37`, `Run/RunDirector.cs:311`, `Run/RunDirector.cs:380`)
- **Toplam öldürme:** `N=TowerKills+ArafKills`; 12 + 7 = 19.
  Bunlar kayıt girdisi örneğidir, düşman hedefi değildir. (`Run/RunRecord.cs:11`)
- **Geçiş fizik adımı:** `dtFixed=0.02×s`; `s=0.35` ile 0.007 sn.
  Geçiş sonunda 0.02 sn'ye döner. (`Run/ArafTransition.cs:146`, `Prefabs/Systems/RunDirector.prefab:71`)

## 5. Edge Cases

- Ön yükleme bitmeden ölüm kullanılmamış hakla bile TrueDeath olabilir. (`Run/RunDirector.cs:294`)
- Geçersiz sahne, yükleme hatası veya eksik `ArafLevel` Araf yolunu kapatır.
  (`Run/RunDirector.cs:234`)
- Geçişte/sahneden ayrılırken ölüm ve uygunsuz evrede portal bildirimi yok sayılır.
  (`Run/RunDirector.cs:292`, `Run/RunDirector.cs:370`)
- Kaçış iptalinde yara ve yavaşlama temizlenir; catch evreyi Tower'a atamaz.
  (`Run/RunDirector.cs:421`)
- TrueDeath kartları/kaydı hemen silmez. Zaman durur; sonraki combat olaylarına kayıt filtresi yoktur.
  (`Run/RunDirector.cs:433`, `Run/RunState.cs:103`, `Run/RunRecordRecorder.cs:65`)
- Legacy `RunHUD` duvar saati kullandığı için pause süresini de sayar.
  Kat etiketinde ham indeks kullanır; özet ise indekse bir ekler.
  (`UI/RunHUD.cs:163`, `UI/RunHUD.cs:168`, `Run/RunState.cs:116`)

## 6. Dependencies

- **Bağımlı olduğu:** `Oyuncu canı, overheal, ölüm` (dirilme / TrueDeath), `Stat katmanı` (yara),
  `Araf labirenti` (giriş/portal), `Karşılaşma ve dalga direktörü` ve `Boss çerçevesi + Yargıç` (askıya alma/checkpoint/kat temizleme),
  `Menü, pause, ayarlar, dil` (yeni koşu ve sahne akışı).
  (`Run/RunDirector.cs:324`, `Run/RunDirector.cs:344`, `Run/RunDirector.cs:397`)
- **Buna bağımlı:** `Seed'li rastgelelik` (koşu seed'i), `Girdi ve kontroller` (TrueDeath girişi),
  `Lanet/lütuf kartları` (envanter), `Araf labirenti` (ikinci şans yaşam döngüsü),
  `Koşu özeti, zafer ekranı, jenerik` (kümülatif kayıt), `Menü, pause, ayarlar, dil` (pause uygunluğu ve sahne hedefi),
  `Atmosfer ve retro render`, `Kalıcı ilerleme (ruh cevheri)` (niyet), `Aile boss'ları` (kat ilerleyişi **EKSİK**), `Hikâye sunumu` (niyet).
  (`Run/RunState.cs:78`, `Run/RunState.cs:112`, `Run/RunState.cs:122`)

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.

| Değer | Prefab/asset | Önerilen aralık | Etkisi / kaynak |
|---|---|---|---|
| Kararma | 0.6 sn | 0.5–0.7 | Geçiş kesintisi; `Prefabs/Systems/RunDirector.prefab:69` |
| Aydınlanma | 0.5 sn | 0.4–0.6 | Kontrole dönüş sunumu; `Prefabs/Systems/RunDirector.prefab:70` |
| Giriş zaman ölçeği | 0.35 | 0.30–0.40 | Ölüm yavaşlaması; `Prefabs/Systems/RunDirector.prefab:71` |
| Ölüm/özet fade | 400 ms | 300–500 | Özetin görünmesi; `Data/UI/HudConfig_Default.asset:27`, `Core/Presentation/HudConfig.cs:26` |
| Okuma/kurma beklemesi | YAML alanı yok; oynama değeri doğrulanamadı (betik varsayılanı 0.6 sn) | Doğrulanmış değer sonrası 0.5–0.8 sn | Erken onayı engeller; `Core/Presentation/HudConfig.cs:27`, `UI/HUD/Views/TrueDeathView.cs:61` |
| Sabit seed | 0 | Denge aralığı yok; 0 veya seçilen sıfır dışı tamsayı | Tekrar üretim; `Prefabs/Systems/RunDirector.prefab:55` |

Kodda sabit (ayarlanamıyor):

- Başlangıç indeks 0, artış +1, tek Araf hakkı. (`Run/RunState.cs:81`, `Run/RunState.cs:93`, `Run/RunState.cs:140`)
- Restart istek kilidi 0.08 sn. (`UI/HUD/Logic/TrueDeathGate.cs:44`)
- Slow-mo sınırı 0.05–1; fizik temeli 0.02 sn. (`Run/ArafTransition.cs:146`)
- Debug öldürme 9999 hasar; oyuncu dengesi için normal yol değildir. (`Run/RunDirector.cs:460`)

## 8. Acceptance Criteria

Normal zorluk; aşağıdakiler mevcut davranış için geçer/kalır kontrolleridir, test sonucu değildir.

- Yeni koşu Tower, indeks 0 ve kullanılmamış hakla başlar. (`Run/RunState.cs:78`)
- Hazır Araf ile ilk Tower ölümü bir hak tüketir ve InAraf'a ulaşır. (`Run/RunDirector.cs:294`, `Run/RunDirector.cs:325`)
- Kaçıştan sonraki Tower ölümü ikinci Araf girişi üretmez; TrueDeath olur. (`Run/RunState.cs:72`, `Run/RunDirector.cs:290`)
- Örneğin dalga indeksi 1'de ölüm sonrası aynı indeks yeniden başlar; indeks 0 tekrarlanmaz. (`Combat/WaveSpawnDirector.cs:1453`)
- TrueDeath olayı tek başına sahne yüklemez; geçerli restart onayı Tower'ı Single yükler. (`Run/RunDirector.cs:433`, `Run/RunDirector.cs:216`)
- Açık özette bir Continue indeksi tam +1 artırır; ikinci çağrı artırmaz. (`Run/RunEvents.cs:47`)
- 5 sn simülasyon engeli `ElapsedSeconds` değerine 0 sn ekler. (`Run/RunDirector.cs:184`)
- TrueDeath sonrası pozitif 1 sn girdisi `ElapsedSeconds` değerini artırmaz. (`Run/RunState.cs:103`)

## Açık Konular

- **SORU:** Kule kaç kat olacak ve son zafer ne zaman oluşacak? Kat sayısı kararsız;
  **EKSİK:** sonraki kat yükleme/asansör/zafer evresi bu akışta yok; bkz. [family-bosses.md](family-bosses.md), [judge-boss.md](judge-boss.md), [story-presentation.md](story-presentation.md), [run-summary-victory.md](run-summary-victory.md). (`Run/RunEvents.cs:47`, `Run/RunState.cs:9`; niyet: `documentation/retro-fps/CoreLoopAndPurgatory.md:25`)
- **SORU:** Kalıcı ruh ve sunak ilerlemesi kapsamda mı? **EKSİK:** koşu/restart kodunda kalıcı
  ekonomi bulunmuyor; bkz. [meta-progression.md](meta-progression.md). (`documentation/retro-fps/CoreLoopAndPurgatory.md:67`, `Run/RunState.cs:78`, `Run/RunDirector.cs:208`)
- **SORU:** Ön yükleme sırasında ilk ölüm hakkı kaybettirmeli mi? Hazır olmayan Araf doğrudan TrueDeath verir. (`Run/RunDirector.cs:294`)
- **SORU:** Ölüm ekranının okuma süresi oynarken kaç saniye? `deathArmSeconds` asset YAML'ında yok;
  0.6 sn yalnız betik başlangıç değeridir; bkz. [input-controls.md](input-controls.md). (`Data/UI/HudConfig_Default.asset:27`, `Core/Presentation/HudConfig.cs:27`)
- **EKSİK:** Aile boss'larıyla tam kule tırmanışı bu akışta yok; mevcut boss bağlantısı kat temizleme bildirir; bkz. [family-bosses.md](family-bosses.md).
  (`documentation/retro-fps/CoreLoopAndPurgatory.md:54`, `Combat/Boss/BossEncounter.cs:128`, `Run/RunEvents.cs:47`)
- **SORU:** Araf dönüşünde küresel sisin geri yüklenmesini bu akış mı sahiplenecek? Atmosfer sınıfı yalnız karışımı durdurur; bkz. [atmosphere-rendering.md](atmosphere-rendering.md). (`Run/Araf/ArafAtmosphereDirector.cs:69-73`)
- **Çelişki:** vault gerçek ölümde Single yükleme diyor; kod onayı bekliyor.
  (`documentation/retro-fps/CoreLoopAndPurgatory.md:76`, `Run/RunDirector.cs:433`, `Run/RunDirector.cs:208`)
- **Çelişki:** vault R/Space/Enter diyor; güncel görünüm Enter/Space/güney tuşunu okuyor, R okumuyor.
  (`documentation/retro-fps/CoreLoopAndPurgatory.md:100`, `UI/HUD/Views/TrueDeathView.cs:136`)
- **Çelişki:** vault eski doğrulamada ilk dalgaya dönüş diyor; kod kalınan dalgayı koruyor.
  Aynı notun güncel kuralı kodla uyumlu. (`documentation/retro-fps/CoreLoopAndPurgatory.md:117`, `documentation/retro-fps/CoreLoopAndPurgatory.md:62`, `Combat/WaveSpawnDirector.cs:1453`)
- **Çelişki:** vault legacy HUD'u sıfır-GC diye tanımlar; Update yolunda dize tahsisleri var.
  (`documentation/retro-fps/CoreLoopAndPurgatory.md:122`, `UI/RunHUD.cs:155`, `UI/RunHUD.cs:189`)
- **Kural sapması:** legacy HUD Update yolunda `ToString()` ile dize ayırır.
  (`UI/RunHUD.cs:155`, `UI/RunHUD.cs:164`, `UI/RunHUD.cs:189`)
- **Kural sapması:** hak sayısı, başlangıç katı ve geçiş fizik sabitleri kodda gömülü.
  (`Run/RunState.cs:81`, `Run/RunState.cs:93`, `Run/ArafTransition.cs:148`)
