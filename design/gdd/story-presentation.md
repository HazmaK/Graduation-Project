# Hikâye Sunumu (Story Presentation)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: Hikâye sunumu prefab/asset'i bulunamadı; ilgili savaş varlığı:
> `Graduation Project/Assets/_Project/Prefabs/Enemies/Boss_Judge.prefab:3940`.
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`;
> tasarım ve vault yolları proje kökündendir.

## 1. Overview

**EKSİK:** animasyonsuz 2D giriş çizimleri, açılış boss konuşması ve hapsedilme
sekansı. Kod ve varlıklarda Story/Dialogue/Cutscene karşılıkları tarandı;
mevcut Yargıç savaş başlangıcı anlatı sunmaz. (`Combat/Boss/JudgeBossAI.cs:240`;
niyet: `design/game-brief.md:7`)

## 2. Player Fantasy

Karakterin ailesi çocukken kötücül şeytanlar tarafından tutsak edilir; karakter
büyür, güçlenir ve öç almak için kuleye gider. Ana boss onu da kuleye hapseder.
(`design/game-brief.md:4`, `:9`)

## 3. Detailed Rules

### Mevcut parçalar

- Menü akışı istenen sahneyi Single yükler; menü solması bitince aktivasyona izin
  verir. Bu kodda çizim veya diyalog adımı yoktur. (`UI/Menu/Views/MenuLifecycle.cs:28`, `:46`)
- `JudgeBossAI.Engage` Trial savaşını ve boss HUD olaylarını başlatır;
  konuşma verisi veya satır ilerletme çağrısı içermez. (`Combat/Boss/JudgeBossAI.cs:240`)
- `BossEncounter` arena içindeki oyuncuyla savaşı başlatır; yenilgi sonrası
  kat özeti çağrılır. Anlatı kontrolü devretmez. (`Combat/Boss/BossEncounter.cs:98`, `:128`)
- Koşu evreleri Tower, FallingToAraf, InAraf, EscapingAraf ve TrueDeath'tir;
  intro veya hikâye finali evresi yoktur. (`Run/RunState.cs:9`)
- Ekran yerleşimleri bu belgenin kapsamı değildir; mevcut ana menü ve HUD
  düzenleri `design/ux/main-menu.md` ve `design/ux/hud.md` içindedir.

### Kaynaklardaki niyet

- Ailenin tutsak edilmesi, karakterin büyümesi, kuleye gelişi ve ana boss'a
  ulaşması animasyonsuz 2D çizimlerle aktarılır. (niyet, kodda yok)
  (`design/game-brief.md:4`, `:7`)
- Oyun ana boss'un karşısında başlar; boss karakterle alay eder ve onu
  sevdikleri gibi kuleye hapseder. (niyet, kodda yok) (`design/game-brief.md:8`)
- Oyuncu en alt katta kontrolü alır. (niyet, kodda yok)
  (`design/game-brief.md:41`)
- Kat sonlarında şeytanlaşmış sevdikleri kurtarılır; zirvede ana boss ölünce
  kötülük biter. (niyet, kodda yok) (`design/game-brief.md:11`)
- Yol haritası hikâye/diyaloğu eksik sayar; bitiş sunumu ve jenerik ister.
  (niyet, kodda yok) (`production/roadmap.md:35`, `:36`, `:107`)
- Vault aile boss'larıyla arındırma düelloları tarif eder; konuşma metni ve
  çizim akışı tanımlamaz. (niyet, kodda yok)
  (`documentation/retro-fps/CoreLoopAndPurgatory.md:54`)

## 4. Formulas

KARAR BEKLİYOR — kodda yok. Çizim süresi veya diyalog ilerleme formülü
kaynaklarda tanımlı değildir. (`design/game-brief.md:7`, `:8`)

## 5. Edge Cases

- Mevcut arena başlangıcı öğretici veya anlatı tamamlanmasını beklemez.
  (`Combat/Boss/BossEncounter.cs:98`)
- Yeni koşu yeni `RunState` üretir; anlatı görüldü bayrağı burada yoktur.
  (`Run/RunDirector.cs:85`, `Run/RunState.cs:78`)
- Atlanan/yarıda bırakılan çizimler, dil değişimi ve konuşmada pause için
  hikâye akışı bulunamadı. (`design/game-brief.md:38`; mevcut yükleme: `UI/Menu/Views/MenuLifecycle.cs:28`)

## 6. Dependencies

- **Bağımlı olduğu:** niyet düzeyinde `Aile boss'ları`, `Öğretici`, `Koşu yapısı` ve `Menü, pause, ayarlar, dil`;
  hapsedilme, kontrol devri ve kurtarma bağları. (`design/game-brief.md:8`, `:12`, `:41`)
- **Buna bağımlı:** `Koşu özeti, zafer ekranı, jenerik` (hikâye finali **EKSİK**),
  `Menü, pause, ayarlar, dil` (`BAŞLA` akışı **EKSİK**), `Öğretici` (alt kat kontrol devri **EKSİK**). (`design/game-brief.md:13`, `production/roadmap.md:107`)

## 7. Tuning Knobs

KARAR BEKLİYOR — kodda yok. Hikâye süresi, çizim sayısı ve konuşma ayarı
serialize edilmemiştir. Niyet sayısal değer vermez. (`design/game-brief.md:7`)
Kodda sabit (ayarlanamıyor): hikâyeye özel gameplay sayısı bulunamadı;
mevcut `Engage` doğrudan savaş/HUD başlatır. (`Combat/Boss/JudgeBossAI.cs:240`)

## 8. Acceptance Criteria

KARAR BEKLİYOR — kodda yok; aşağıdakiler yalnız kaynak niyetidir.

- Geçmiş animasyonsuz 2D çizimlerle aktarılır (niyet). (`design/game-brief.md:7`)
- Ana boss karakterle alay eder ve onu kuleye hapseder (niyet). (`design/game-brief.md:8`)
- Oyuncu en alt katta kontrol alır (niyet). (`design/game-brief.md:41`)

## Açık Konular

- **EKSİK:** çizimler, sunum oynatıcısı, konuşma verisi ve kontrol devri.
  (`design/game-brief.md:38`, `:43`)
- **SORU:** Açılıştaki ana boss kimdir? Brief kimliğini açık bırakır;
  Yargıç aile üyesidir, ana boss olduğuna dair karar yoktur; bkz. [family-bosses.md](family-bosses.md), [judge-boss.md](judge-boss.md). (`design/game-brief.md:68`, `:70`)
- **SORU:** Çizimlerin sayısı, metni ve geçiş tetikleri nedir?
  Kullanıcı yalnız sunum biçimini belirtmiştir; bkz. [menus-pause-settings.md](menus-pause-settings.md) (mevcut `BAŞLA` akışı doğrudan arena yükler). (`design/game-brief.md:7`)
- **SORU:** Boss'un kesin konuşma metni ve kontrolün alınma/verilme anı nedir?
  Brief niyet cümleleri içerir; uygulanabilir sekans yoktur; bkz. [tutorial.md](tutorial.md). (`design/game-brief.md:8`, `:41`)
- **SORU:** Giriş atlanabilir mi; yeni koşuda yeniden oynar mı?
  Kaynaklarda tekrar/atlama kuralı yoktur; bkz. [run-structure.md](run-structure.md). (`design/game-brief.md:38`)
- **SORU:** Araf anlatıya nasıl bağlanır? Brief bu bağı karar bekliyor sayar; bkz. [araf-labyrinth.md](araf-labyrinth.md).
  (`design/game-brief.md:30`)
