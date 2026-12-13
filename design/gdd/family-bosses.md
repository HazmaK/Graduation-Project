# Aile Boss'ları (Family Bosses)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Prefabs/Enemies/Boss_Judge.prefab`,
> `Graduation Project/Assets/_Project/Data/Boss/JudgeBossConfig.asset`;
> karşılaşma bağlantısı `Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity:47695`.
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`;
> tasarım, vault ve varlık yolları proje kökündendir.

## 1. Overview

Kat sonunda şeytanlaşmış bir sevdiği yenip kurtarma fikri tasarım niyetidir.
Kodda Yargıç ve ona özel karşılaşma vardır. Aile kadrosu, kat-boss eşlemesi ve
kurtarma durumu **EKSİK**. (`design/game-brief.md:12`, `Combat/Boss/BossEncounter.cs:14`)

## 2. Player Fantasy

Oyuncu her katın sonunda şeytanlaşmış bir sevdiğiyle savaşır ve onu şeytani
güçlerden kurtarır. Katları aşarak zirvedeki ana boss'a ulaşır.
(`design/game-brief.md:11`, `:13`)

## 3. Detailed Rules

### Mevcut parçalar

- `BossEncounter` doğrudan `JudgeBossAI` referansı taşır; veri tabanlı aile kadrosu
  veya kat eşlemesi içermez. (`Combat/Boss/BossEncounter.cs:14`)
- Yargıç prefab'ı `JudgeBossConfig` kullanır; saldırı ve faz ayrıntıları Yargıç
  GDD'sinin kapsamındadır. (`Graduation Project/Assets/_Project/Prefabs/Enemies/Boss_Judge.prefab:3940`,
  `Combat/Boss/JudgeBossConfig.cs:5`)
- Savaş, arena tetikleyicisine girilince veya oyuncu zaten arena içindeyken
  başlar; canlı oyuncu gerekir. (`Combat/Boss/BossEncounter.cs:71`, `:82`, `:98`)
- Başlangıçta checkpoint kaydedilir, bariyerler kapanır ve boss savaşa alınır.
  (`Combat/Boss/BossEncounter.cs:103`)
- Boss ölümü bir kez işlenir; bariyerler açılır, retry bırakılır, özel olay
  çağrılır; uygun Tower koşusunda kat özeti açılır. (`Combat/Boss/BossEncounter.cs:128`)
- Gauntlet'teki `onBossDefeated` kalıcı çağrı listesi boştur; kurtarılan aile
  üyesi nesnesi veya hikâye çağrısı bağlı değildir.
  (`Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity:47696`)
- Bu boş olay kat özetini engellemez; özet çağrısı betikte doğrudandır.
  (`Combat/Boss/BossEncounter.cs:136`)
- Devam kat indeksini artırır; boss listesi seçmez ve yeni kat yüklemez.
  (`Run/RunEvents.cs:47`, `Run/RunState.cs:140`)
- Araf askısında boss sıfırlanır; aile kurtarıldı kaydı tutulmaz.
  (`Combat/Boss/BossEncounter.cs:143`)

### Kaynaklardaki niyet

- Her kat sonunda şeytanlaşmış bir sevdiği yenilerek kurtarılır.
  (niyet, kodda yok) (`design/game-brief.md:12`)
- Vault her bölüm sonunda kuleye hapsedilmiş aile ferdiyle arındırma düellosu
  tarif eder. (niyet, kodda yok) (`documentation/retro-fps/CoreLoopAndPurgatory.md:54`)
- Yargıç şeytanlaşmış aile üyesidir; hangi üye olduğu kararsızdır. Bu kimlik
  tasarım kararıdır, kodda aile ilişkisi olarak saklanmaz. (`design/game-brief.md:68`)
- Diğer aile boss'ları brief'te eksiktir. (niyet, kodda yok) (`design/game-brief.md:71`)
- Yol haritasının jüri kapsamı Yargıç'ı tutup diğer aile boss'larını yalnız lore
  metninde anmayı önerir. (niyet, kodda yok) (`production/roadmap.md:106`, `:125`)

## 4. Formulas

Aile boss sayısı, kat eşlemesi ve kurtarma ödülü: KARAR BEKLİYOR — kodda yok.
Mevcut `FloorIndex++` bir kadro formülü değildir. (`Run/RunState.cs:140`,
`design/game-brief.md:69`)

## 5. Edge Cases

- Aynı boss ölüm olayı tekrar gelirse ikinci kez işlenmez. (`Combat/Boss/BossEncounter.cs:130`)
- Oyuncu ölü veya koşu Tower dışında ise boss ölümünden kat özeti çağrılmaz;
  kurtarma için ayrı yol yoktur. (`Combat/Boss/BossEncounter.cs:137`)
- Bitmiş boss karşılaşması Araf dönüşünde yeniden denenebilir sayılmaz.
  (`Combat/Boss/BossEncounter.cs:37`)
- Son kat ayrımı bulunmadığından mevcut devam işlemi zaferi tetiklemez.
  (`Run/RunEvents.cs:47`, `Run/RunState.cs:9`)

## 6. Dependencies

- **Bağımlı olduğu:** `Boss çerçevesi + Yargıç`, `Dövüş çekirdeği`, `Oyuncu canı, overheal, ölüm`, `Koşu yapısı` ve
  `Araf labirenti` mevcut tek karşılaşmanın bağımlılıklarıdır.
  (`Combat/Boss/BossEncounter.cs:12`, `:14`, `:37`, `:143`)
- **Buna bağımlı:** `Hikâye sunumu` ve `Koşu özeti, zafer ekranı, jenerik`;
  kurtarma ve nihai bitiş bağlantıları **EKSİK**. (`design/game-brief.md:12`, `:13`)

## 7. Tuning Knobs

Aile kadrosu için KARAR BEKLİYOR — kodda yok. Yargıç'ın savaş ayarları
`judge-boss.md` kapsamındadır; aile kimliği için ayarlanabilir veri yoktur.
(`Combat/Boss/BossEncounter.cs:14`, `Combat/Boss/JudgeBossConfig.cs:5`)
Kodda sabit (ayarlanamıyor): aileye özel ödül veya kadro sayısı bulunamadı.
Mevcut kat ilerlemesi yalnız indeks artışıdır. (`Run/RunState.cs:140`)

## 8. Acceptance Criteria

KARAR BEKLİYOR — kodda yok; aile sistemine ilişkin ölçütler yalnız niyettir.

- Her katın sonunda şeytanlaşmış bir sevdiğiyle savaşılır (niyet). (`design/game-brief.md:12`)
- Kazanılan aile düellosu sevdiğini şeytani güçlerden kurtarır (niyet). (`design/game-brief.md:12`)
- Yargıç aile üyelerinden biri olarak sunulur (niyet; üye kararsız). (`design/game-brief.md:68`)

## Açık Konular

- **EKSİK:** aile kadrosu, kat eşlemesi, kurtarma verisi/görseli ve kurtarma ödülü.
  (`design/game-brief.md:69`, `:71`; mevcut bitiş: `Combat/Boss/BossEncounter.cs:128`)
- **Çelişki:** vault her bölüm sonunda aile düellosu der
  (`documentation/retro-fps/CoreLoopAndPurgatory.md:54`); kod tek Yargıç tipine
  bağlıdır, bölüm bazlı kadro seçmez. (`Combat/Boss/BossEncounter.cs:14`)
- **SORU:** Yargıç hangi aile üyesi? Kullanıcı kararı henüz yoktur; bkz. [judge-boss.md](judge-boss.md). (`design/game-brief.md:68`)
- **SORU:** Kaç kat ve hangi aile üyeleri olacak? Boss sırası buna bağlıdır; bkz. [run-structure.md](run-structure.md), [run-summary-victory.md](run-summary-victory.md).
  (`design/game-brief.md:69`, `:71`)
- **SORU:** Diğer aile boss'ları oynanacak mı, yalnız lore'da mı anılacak?
  Seçenekler (kaynaklardan): kat sonu savaşları / yalnız lore; bkz. [story-presentation.md](story-presentation.md).
  (`design/game-brief.md:12`, `production/roadmap.md:125`)
- **SORU:** Kurtarma ne zaman ve nasıl gösterilecek; ödülü var mı?
  Mevcut ölüm olayı yalnız kat özetine bağlanır. (`Combat/Boss/BossEncounter.cs:128`)
