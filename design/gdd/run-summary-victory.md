# Koşu Özeti, Zafer Ekranı ve Jenerik (Run Summary, Victory and Credits)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Data/UI/HudConfig_Default.asset`,
> `Graduation Project/Assets/_Project/Prefabs/UI/CombatHud/CombatHud.prefab`,
> `Graduation Project/Assets/_Project/Prefabs/Systems/RunDirector.prefab`.
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> `V/` = `UI/HUD/Views/`, `M/` = `UI/HUD/Logic/`; diğer yollar proje kökündendir.

## 1. Overview

Kat sonunda ve gerçek ölümde koşu istatistikleri gösterilir. Kat özeti sonraki katın
indeksini artırabilir; yeni kat yüklemez. Zafer evresi ve jenerik **EKSİK**.
(`Run/RunEvents.cs:35`, `:47`, `Run/RunState.cs:9`, `V/TrueDeathView.cs:59`)

Bu belge akış ve veri kurallarını kapsar. Ekran düzeni için `design/ux/hud.md`,
menü ve ortak ayarlar için `design/ux/main-menu.md` esas alınır.

## 2. Player Fantasy

Oyuncu ailesini kurtarmak için kat kat yükselir. En üst katta ana boss'u öldürünce
kötülük biter; bu bitiş mevcut uygulamada sunulmaz. (`design/game-brief.md:11`, `:13`)

## 3. Detailed Rules

**Katın bitişi:** `BossEncounter` boss ölümünü bir kez işler; ikmali ve bariyerleri
kapatır, retry kaydını bırakır. Tower dışında veya bilinen oyuncu ölü ise kat özeti
çağrılmaz. (`Combat/Boss/BossEncounter.cs:128`)

- Koşu yoksa, evre Tower değilse veya özet zaten açıksa yeni özet üretilmez.
  (`Run/RunEvents.cs:35`)
- Açılışta mevcut koşunun anlık görüntüsü alınır; kat numarası indeksin bir fazlasıdır.
  Sayaçlar kat başına değil, koşu boyunca birikir. (`Run/RunState.cs:112`)
- Kart üyeliği özel diziye kopyalanır; kart tanımlarının kendileri klonlanmaz.
  (`Run/RunSummary.cs:10`, `:50`)
- Veriler: kat, toplam süre, Araf süresi, toplam/kule/Araf öldürmeleri, kritik ve gib
  öldürmeleri, alınan hasar, Araf hakkı ve kartlar. (`Run/RunSummary.cs:12`)
- Görünüm 8 istatistik satırı ve bir kart satırı üretir; gib sayısı tutulmasına rağmen
  bu satırlarda gösterilmez. (`M/RunSummaryModel.cs:31`, `:75`, `Run/RunSummary.cs:27`)
- Kart satırı sayı ve yerelleştirilmiş adları içerir; kart yoksa uzun çizgi gösterilir.
  (`M/RunSummaryModel.cs:118`)

**Kayıt:** `RunRecordRecorder`, düşman ölümü ve oyuncu hasarı olaylarını dinler.
Ölüm konumundan bölge hesaplamaz; o andaki koşu evresini kullanır.
(`Run/RunRecordRecorder.cs:27`, `:65`)

- FallingToAraf, InAraf ve EscapingAraf öldürmeleri Araf'a; diğerleri kuleye yazılır.
  Kritik ve gib bayrakları birbirinden bağımsızdır. (`Run/RunRecordRecorder.cs:70`, `Run/RunRecord.cs:22`)
- Pozitif ve sonlu hasar birikir; iyileştirme düşülmez. (`Run/RunRecord.cs:31`)
- Toplam süre ölçeklenmemiş zamandır; simülasyon kilitliyken ilerlemez. Gerçek ölümde
  durur. Araf süresi giriş ve çıkış evrelerini de içerir.
  (`Run/RunDirector.cs:176`, `Run/RunState.cs:101`, `Run/RunRecord.cs:37`)

**Özet açıkken:** hitstop iptal edilir, özel pause servisi devralır; zaman ölçeği 0,
ses duraklatılmış, imleç serbest ve görünür olur. Normal HUD gizlenir.
(`V/FloorSummaryView.cs:111`, `:118`, `:135`)

- Esc normal pause açamaz; açık özet pause uygunluğunu kaldırır. (`Run/PauseRuntime.cs:142`)
- Açılış solması 400 ms'dir. Asset'te `deathArmSeconds` yoktur; betik başlangıç
  değeri 0.6 sn kullanılır. (`Graduation Project/Assets/_Project/Data/UI/HudConfig_Default.asset:27`,
  `Core/Presentation/HudConfig.cs:27`, `V/FloorSummaryView.cs:128`)
- Onay için solma bitmeli, okuma süresi dolmalı ve Enter, Space, gamepad güney tuşu,
  sol fare ayrı ayrı bırakılmış görülmelidir. Olmayan cihaz bırakılmış sayılır.
  (`V/FloorSummaryView.cs:256`, `:273`)
- **Devam:** özeti kapatır, `FloorIndex++` yapar ve devam olayını yayınlar.
  Bu olayın oyun içindeki tüketicisi özeti kapatır; kat yükleyicisi bulunamadı.
  (`Run/RunEvents.cs:47`, `V/FloorSummaryView.cs:144`, `:200`)
- **Ana Menü:** ortak ayrılma akışını kullanır. Ayrılma başarısızsa panel açık ve
  duraklatılmış kalır; düğmeler yeniden açılır. (`V/FloorSummaryView.cs:209`, `:225`)
- Dil değişirse aynı anlık görüntü yeniden biçimlenir. Reduce Motion solmayı kaldırır,
  onay kapısını kaldırmaz. (`V/FloorSummaryView.cs:154`, `:165`)

**Ölüm kartı:** yalnız gerçek ölüm olayı açar; aynı koşu anlık görüntüsünü metin
bloğuna çevirir. Kat özeti gerçek ölüm gelince kapanır.
(`V/TrueDeathView.cs:58`, `:65`, `V/FloorSummaryView.cs:147`)

- Aynı bırakma/okuma koşulları uygulanır; onaydan 0.08 sn sonra tek yeni koşu
  isteği çıkar. (`M/TrueDeathGate.cs:27`, `:37`, `:44`, `V/TrueDeathView.cs:152`)
- İstek `RunRestartHandler` üzerinden `RunDirector.RestartRun` çağırır; kule sahnesi
  Single yüklenir. (`Run/RunRestartHandler.cs:18`, `Run/RunDirector.cs:210`)
- HUD prefab'ında ölüm istatistik metni ve kat özeti bağlantıları vardır.
  (`Graduation Project/Assets/_Project/Prefabs/UI/CombatHud/CombatHud.prefab:10606`, `:10640`)

### Kaynaklardaki niyet

- En üst kattaki ana boss'un ölümü kötülüğü bitirir. (niyet, kodda yok)
  (`design/game-brief.md:13`, `:57`)
- Zafer ekranı ve jenerik koşunun sonunu sunar. (niyet, kodda yok)
  (`production/roadmap.md:107`, `:170`)
- Vault kat özeti uygulamasını ve sonraki katın eksikliğini ayrıca kaydeder.
  (`documentation/retro-fps/CoreLoopAndPurgatory.md:149`, `:154`)

## 4. Formulas

- `K = Kk + Ka`: K toplam, Kk kule, Ka Araf öldürmesidir. Örneğin 3 kule ve
  2 Araf ölümü → 5 toplam. (`Run/RunRecord.cs:7`, `:11`, `:22`)
- `kat = FloorIndex + 1`: başlangıç indeksi 0 → ekranda 1; Devam sonrası indeks 1.
  (`Run/RunState.cs:81`, `:116`, `:140`)
- `gösterilenHasar = Round(hasar, AwayFromZero)`; birim HP'dir. 20.5 HP → 21.
  Negatif veya sonlu olmayan giriş → 0. (`M/RunSummaryModel.cs:53`)
- Süre önce aşağı yuvarlanır; dakika/saniyeye ayrılır. 60.9 sn → `01:00`;
  3600 sn → `1:00:00`. (`M/RunSummaryModel.cs:40`)
- Zafer puanı ve jenerik süresi: KARAR BEKLİYOR — kodda yok. (`Run/RunState.cs:9`)

## 5. Edge Cases

- Tekrarlanan kat bitişi açık paneli ve anlık görüntüyü yenilemez. (`Run/RunEvents.cs:37`)
- Panel katmanı atanmamışsa görünüm açılmaz; olay tarafındaki açık bayrağı ayrı
  tutulur. (`V/FloorSummaryView.cs:105`, `Run/RunEvents.cs:39`)
- Yeni koşu atanınca son özet ve açık bayrağı sıfırlanır. (`Run/RunEvents.cs:80`)
- `RunRecordRecorder` gerçek ölüm evresinde gelen geç düşman olayını filtrelemez;
  olay kule sayacına gider. (`Run/RunRecordRecorder.cs:65`)
- Reduce Motion ölüm kartının onay sonrası 0.08 sn kilidini korur.
  (`V/TrueDeathView.cs:112`, `M/TrueDeathGate.cs:44`)

## 6. Dependencies

- **Bağımlı olduğu:** `Koşu yapısı`, `Boss çerçevesi + Yargıç`, `Dövüş çekirdeği`, `Oyuncu canı, overheal, ölüm`,
  `Lanet/lütuf kartları`, `Girdi ve kontroller` (`TrueDeath` onayı), `Menü, pause, ayarlar, dil` (pause kilidi/akış),
  `Aile boss'ları` ve `Hikâye sunumu` (bitiş ve kurtarma bağlantısı **EKSİK**; mevcut akış yalnız kat özeti üretir).
  (`Run/RunRecordRecorder.cs:27`, `Combat/Boss/BossEncounter.cs:128`, `Run/RunState.cs:112`, `Run/RunEvents.cs:35`, `Run/RunState.cs:9`)
- **Buna bağımlı:** `Menü, pause, ayarlar, dil` (özet açıkken pause engeli); başka bağımlı oynanış sistemi yoktur.

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.

| Değer | Prefab/asset | Önerilen aralık | Etkisi |
|---|---|---|---|
| Açılış solması | 400 ms (`Graduation Project/Assets/_Project/Data/UI/HudConfig_Default.asset:27`) | 300–500 ms | Panelin görünme süresi |
| Onay öncesi okuma | Asset'te yok; betik 0.6 sn (`Core/Presentation/HudConfig.cs:27`) | 0.5–0.8 sn | Yanlışlıkla onayı önler |

Kodda sabit (ayarlanamıyor): ölüm onayı sonrası 0.08 sn kilit.
`deathConfirmMs` asset'te 80 olsa da `TrueDeathGate` bu ayarı okumaz.
(`M/TrueDeathGate.cs:44`, `Graduation Project/Assets/_Project/Data/UI/HudConfig_Default.asset:31`)
Zafer/jenerik ayarları: KARAR BEKLİYOR — kodda yok. (`Run/RunState.cs:9`)

## 8. Acceptance Criteria

Normal zorluk; bunlar test hedefidir, bu belgelemede Play Mode çalıştırılmadı.

- Başlangıç koşusunda boss ölünce kat 1 özeti bir kez açılır. (`Run/RunEvents.cs:35`, `Run/RunState.cs:116`)
- 3 kule + 2 Araf ölümü 5 toplam ve `3 / 2` olarak görünür. (`Run/RunRecord.cs:11`, `M/RunSummaryModel.cs:85`, `:90`)
- Panel açılınca zaman ölçeği 0 olur ve Esc pause açmaz. (`V/FloorSummaryView.cs:118`, `Run/PauseRuntime.cs:142`)
- 0.6 sn dolmadan Devam kabul edilmez; tüm onay girişleri bırakılınca ve solma
  bitince kabul edilir. (`V/FloorSummaryView.cs:128`, `:256`)
- Devam bir kez indeks artırır; aynı onay ikinci kez artırmaz. (`V/FloorSummaryView.cs:200`, `Run/RunEvents.cs:49`)
- Ölüm onayı tek istek üretir; 0.08 sn dolmadan istek çıkmaz. (`M/TrueDeathGate.cs:44`, `:48`)
- Zafer ve jenerik: KARAR BEKLİYOR — kodda yok; ana boss ölümüyle kötülüğün bittiği
  sunulur (niyet). (`design/game-brief.md:13`, `production/roadmap.md:107`)

## Açık Konular

- **Çelişki:** vault eski akışında gerçek ölümden R/Space/Enter dönüşü yazar
  (`documentation/retro-fps/CoreLoopAndPurgatory.md:100`); HUD kartı Enter/Space,
  gamepad güney tuşu veya düğmeyi kullanır, R okumaz. (`V/TrueDeathView.cs:136`)
- **Çelişki:** vault Faz 4'ü gelecek iş sayar (`documentation/retro-fps/CoreLoopAndPurgatory.md:128`);
  aynı notun `:150` satırı ve kod kat özetini uygular. (`Run/RunEvents.cs:35`)
- **Çelişki:** yol haritası koşu özetini yok sayar (`production/roadmap.md:35`);
  kodda kat ve ölüm özeti vardır. (`V/TrueDeathView.cs:65`, `V/FloorSummaryView.cs:103`)
- **EKSİK:** son kat sınırı, zafer evresi, zafer ekranı ve jenerik oynatıcısı.
  (`Run/RunState.cs:9`, `:140`; niyet: `production/roadmap.md:107`)
- **SORU:** Zafer hangi kat ve boss ölümünde tetiklenecek? Kat sayısı kararsız;
  mevcut Devam yalnız indeksi artırıyor; bkz. [family-bosses.md](family-bosses.md), [judge-boss.md](judge-boss.md), [run-structure.md](run-structure.md), [story-presentation.md](story-presentation.md). (`design/game-brief.md:69`, `Run/RunEvents.cs:47`)
- **SORU:** Jenerik içeriği ve bitişten menüye dönüş kuralı nedir? Kaynak yalnız
  ekranı istiyor. (`production/roadmap.md:170`)
- **SORU:** Gib sayısı gösterilecek mi? Veri var, satır yok. (`Run/RunSummary.cs:27`, `M/RunSummaryModel.cs:75`)
- **Kural sapması:** onay kilidi kodda sabit; asset ayarı bağlı değil.
  (`M/TrueDeathGate.cs:44`, `Core/Presentation/HudConfig.cs:31`)
