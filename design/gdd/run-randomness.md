# Seedli rastgelelik (Seeded Randomness)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Prefabs/Systems/RunDirector.prefab`, `Graduation Project/Assets/_Project/Data/Waves/WaveSetPool_Gauntlet.asset`
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> `Prefabs/` ve `Data/` yolları `Graduation Project/Assets/_Project/` altındadır.
> `documentation/` yolları depo köküne göredir. İnceleme statiktir; oyun/replay testi yapılmadı.

## 1. Overview

`RunRandom`, SplitMix64 ile başlatılan xoshiro128** üretecidir. Koşunun ana seed'inden
ayrı akışlar türetilir ve koşu boyunca aynı nesneler kullanılır.
(`Core/RunRandom.cs:24`, `Core/RunRandom.cs:33`, `Run/RunState.cs:122`)

Bu sistem tüm oynanışı deterministik yapmaz. Ghoul kararları, cephane düşüşü/eşitlik seçimi,
can küresi düşüşü, dalga doğuş noktası seçimi ve Yargıç saldırı/idle seçimleri global Unity
rastgeleliğini kullanır.
(`Combat/BasicEnemyAI.cs:767`, `Combat/EnemyAmmoDropper.cs:46`, `Combat/AmmoRewardUtility.cs:19`, `Combat/HealthOrbManager.cs:206`, `Combat/WaveSpawnDirector.cs:1652`, `Combat/Boss/JudgeBossAI.cs:87`)

## 2. Player Fantasy

Kuleye her girişte karşılaşma ve Araf yerleşimi değişebilir.
Seed'in tekrar kullanılması aynı seçim dizilerini incelemeyi amaçlar; tüm savaşın
tekrarlanması mevcut kodun garantisi değildir. Niyet: `documentation/retro-fps/RunRandomness.md:15`, `documentation/retro-fps/RunRandomness.md:55`.

## 3. Detailed Rules

- **Seed girişi:** Inspector `fixedSeed`; prefab değeri 0'dır. Sıfır TickCount,
  sıfır dışı tamsayı sabit seed seçer. (`Prefabs/Systems/RunDirector.prefab:55`, `Run/RunDirector.cs:90`)
- **Başlatma:** iki SplitMix64 sonucu dört 32 bit durum sözcüğüne bölünür.
  Tümü sıfırsa ilk sözcük 1 yapılır. (`Core/RunRandom.cs:33`)
- **Akış türetme:** ana seed'in işaretsiz bitleri üst 32 bite, akış kimliği alt 32 bite
  konur; karıştırılır ve yeni üreteç oluşturulur. (`Core/RunRandom.cs:45`)
- **Paylaşım:** `GetStream` aynı kimlik için aynı mutable nesneyi verir.
  Aynı akıştaki çağrılar birbirinin sonraki sonucunu etkiler. (`Run/RunState.cs:122`)
- Farklı akışlar ayrı durum sözcükleri taşır; birinden çekmek diğerini ilerletmez.
  (`Run/RunState.cs:125`, `Core/RunRandom.cs:27`)
- **Tamsayı aralığı:** alt sınır dahil, üst sınır hariç. Çarpım/rejection ile modulo
  yanlılığı önlenir. Boş/ters aralık alt sınırı verir, çekim yapmaz. (`Core/RunRandom.cs:72`)
- **Birim değer:** `Value01` bir property'dir; her okuma yeni çekimdir.
  24 bit çözünürlükle [0,1) verir. (`Core/RunRandom.cs:69`)
- **Float aralığı:** birim değerden doğrusal hesaplanır. Ters/eşit sınırda alt sınır
  döner; float yuvarlaması üst uca ulaşabilir. (`Core/RunRandom.cs:94`)
- **Chance:** pozitif olmayan veya NaN olasılık false; 1 ve üstü true.
  Bu sınır durumlarında çekim yapılmaz. Diğerinde `Value01 < p`. (`Core/RunRandom.cs:101`)
- **Ağırlık:** pozitif olmayan/NaN ağırlıklar atlanır. Geçerli ağırlık yoksa -1.
  Pozitif sonsuzlar varsa yalnız bunlar arasından eşit seçim yapılır. (`Core/RunRandom.cs:109`)
- **Shuffle:** ilk `count` öğede yerinde Fisher–Yates; sayı dizi boyuna sınırlandırılır.
  Null veya count ≤ 1 için işlem yapılmaz. (`Core/RunRandom.cs:143`)
- **Yedek yol:** koşu yoksa `RunEvents`, TickCount tabanlı akışları tembel kurar.
  Koşu varsa doğrudan koşunun önbelleğine gider. (`Run/RunEvents.cs:96`)
- **Karşılaşma seçimi:** `WaveSpawnDirector` Awake sırasında bir kez set seçer;
  `_runtimeWaveSet` retry için saklanır. (`Combat/WaveSpawnDirector.cs:413`)
- **Tekrarsız torba:** havuz etkinleşince, seed değişince veya torba tükenince yenilenir.
  Seçilmiş girdiler torba yenilenene kadar dışlanır. (`Combat/WaveSetPool.cs:88`, `Combat/WaveSetPool.cs:104`, `Combat/WaveSetPool.cs:138`)
- Gauntlet havuzunda üç girdi vardır; her birinin ağırlığı 1, tekrar önleme açıktır.
  (`Data/Waves/WaveSetPool_Gauntlet.asset:17`, `Data/Waves/WaveSetPool_Gauntlet.asset:19`)

**Akış kimlikleri ve mevcut kullanım:**

| Akış | Kimlik | Kullanım / kaynak |
|---|---|---|
| Encounter | 1 | Dalga seti; `Core/RunRandom.cs:7`, `Combat/WaveSpawnDirector.cs:427` |
| Loot | 2 | Tanımlı; belirtilen can küresi/cephane düşüşü ve ödül yolları bunu kullanmaz; `Core/RunRandom.cs:9`, `Combat/EnemyAmmoDropper.cs:46`, `Combat/AmmoRewardUtility.cs:19`, `Combat/HealthOrbManager.cs:206` |
| Araf | 3 | Eski genel kimlik; güncel yerleşim ayrı akış kullanır; `Core/RunRandom.cs:11`, `Run/Labyrinth/ArafLabyrinthDirector.cs:126` |
| Cosmetic | 4 | Araf molozu; `Core/RunRandom.cs:13`, `Run/Araf/ArafFloatingDebris.cs:58` |
| ArafLayout | 5 | Dünya üretimi ve mühür eşitlikleri; `Core/RunRandom.cs:15`, `Run/Labyrinth/ArafLabyrinthDirector.cs:126`, `Run/Labyrinth/ArafLabyrinthDirector.cs:162` |
| ArafRooms | 6 | Roller, oda seçimi, arena doğuş noktaları; `Core/RunRandom.cs:17`, `Run/Labyrinth/ArafLabyrinthDirector.cs:174`, `Run/Labyrinth/ArafLabyrinthDirector.cs:507` |
| ArafCards | 7 | Kart teklifleri; `Core/RunRandom.cs:19`, `Run/RunState.cs:87` |
| ArafThreat | 8 | Devriye, dönüş ve ada tehdidi; `Core/RunRandom.cs:21`, `Run/Araf/ArafThreatDirector.cs:164`, `Run/Araf/ArafThreatDirector.cs:229`, `Run/Araf/ArafThreatDirector.cs:290` |

Oda rolleri ve içerikleri üretim başında global yuva sırasıyla belirlenir.
Arena doğuş seçimleri aynı ArafRooms nesnesini daha sonra tüketir.
(`Run/Labyrinth/ArafLabyrinthDirector.cs:217`, `Run/Labyrinth/ArafLabyrinthDirector.cs:226`, `Run/Labyrinth/ArafLabyrinthDirector.cs:507`)

## 4. Formulas

- **Türetilen giriş:** `c=((ulong)(uint)s<<32)|(uint)r`; `s` ana seed, `r` akış kimliğidir.
  Seed 1 ve ArafCards 7 için karıştırma öncesi `c=4294967303`.
  (`Core/RunRandom.cs:47`, `Core/RunRandom.cs:19`)
- **Birim değer:** `u=(x>>8)/16777216`; `x=NextUInt()`.
  Üst 24 bit 8388608 ise `u=0.5`. Bu aritmetik örneğidir, sabit RNG çıktısı değildir.
  (`Core/RunRandom.cs:69`)
- **Float:** `v=a+(b-a)×u`; `a/b` alt/üst sınır, `u` birim değerdir.
  Araf boşluk sınırları 2/3.5 m ve örnek `u=0.5` için `v=2.75 m`.
  (`Core/RunRandom.cs:97`, `Run/Labyrinth/ArafWorldSettings.cs:18`)
- **Ağırlık:** `P(i)=w_i/Σw`; pozitif, sonlu adaylar için.
  Gauntlet'in dolu torbasında `1/(1+1+1)=1/3`; bir seçim sonrası kalanların her biri 1/2.
  (`Core/RunRandom.cs:132`, `Combat/WaveSetPool.cs:119`, `Data/Waves/WaveSetPool_Gauntlet.asset:20`)
- **Tamsayı:** kabul edilmiş örnekte `v=a+high32(x×(b-a))`.
  `[4,7)` platform sayısı aralığında `x=2³¹` için `v=4+1=5`.
  (`Core/RunRandom.cs:77`, `Run/Labyrinth/ArafWorldGenerator.cs:29`)

## 5. Edge Cases

- Inspector'dan sabit seed 0 istenemez; 0 otomatik seçimin işaretidir. (`Run/RunDirector.cs:90`)
- Negatif seed bitleri uint olarak korunur; negatif değer reddedilmez. (`Core/RunRandom.cs:47`)
- Ön bellekte kimlik doğrulaması yoktur. 0–8 dışındaki indeks dizi hatası verebilir.
  (`Run/RunState.cs:25`, `Run/RunState.cs:124`, `Run/RunEvents.cs:104`)
- Aynı seed, farklı arena giriş sırası/oyuncu konumu ile aynı spawn planını garanti etmez.
  Güvenlik yeniden planlaması ek çekimler yapar. (`Run/Labyrinth/ArafArena.cs:165`, `Run/Labyrinth/ArafArena.cs:196`)
- Kart dizisi katalog sırası, görülen kimlikler, envanter ve nadirlik çarpanına bağlıdır.
  (`Run/Cards/CardOfferRoller.cs:62`, `Run/Cards/CardOfferRoller.cs:75`)
- Havuz koşu nesnesini değil seed'i izler. Asset etkin kalırsa aynı seed'li yeni koşu
  yarım torbayı devralabilir; bu statik yaşam döngüsü riskidir. (`Combat/WaveSetPool.cs:88`, `Combat/WaveSetPool.cs:104`)
- Çekim yöntemleri scratch bellek ayırmaz; ilk akış ve havuz tamponlarının oluşturulması ayırır.
  (`Core/RunRandom.cs:52`, `Run/RunState.cs:125`, `Combat/WaveSetPool.cs:168`)

## 6. Dependencies

- **Bağımlı olduğu:** Koşu yapısı (seed ve nesne ömrü).
  (`Run/RunDirector.cs:90`, `Run/RunState.cs:122`, `Run/RunEvents.cs:96`)
- **Buna bağımlı:** Karşılaşma ve dalga direktörü, Araf labirenti, Lanet/lütuf kartları,
  Atmosfer ve retro render (Araf kozmetik enkazı).
  (`Combat/WaveSpawnDirector.cs:427`, `Run/Labyrinth/ArafLabyrinthDirector.cs:126`, `Run/RunState.cs:87`, `Run/Araf/ArafFloatingDebris.cs:58`)

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.

| Değer | Prefab/asset | Önerilen aralık | Etkisi / kaynak |
|---|---|---|---|
| fixedSeed | 0 | Denge aralığı yok; 0 veya seçilmiş sıfır dışı tamsayı | Otomatik/sabit koşu; `Prefabs/Systems/RunDirector.prefab:55` |
| Set ağırlıkları | 1 / 1 / 1 | Girdi başına 0.8–1.2 | Sıradaki setin olasılığı; `Data/Waves/WaveSetPool_Gauntlet.asset:20`, `Data/Waves/WaveSetPool_Gauntlet.asset:22`, `Data/Waves/WaveSetPool_Gauntlet.asset:24` |
| Tekrar önleme | Açık | Açık/kapalı; sürekli aralık yok | Torba dışlaması; `Data/Waves/WaveSetPool_Gauntlet.asset:17` |

Kodda sabit (ayarlanamıyor):

- Akış kimlikleri 1–8, önbellek 9 yuva. Bunlar denge değeri değildir.
  (`Core/RunRandom.cs:7`, `Run/RunState.cs:25`)
- Dört 32 bit durum, 24 bit birim değer; xoshiro çıkışı ×5, rotasyon 7, ×9;
  durum kaydırması 9, rotasyon 11. (`Core/RunRandom.cs:27`, `Core/RunRandom.cs:56`, `Core/RunRandom.cs:69`)
- Algoritma sabitleri oynanış ayarı değildir; değişmeleri aynı seed'in dizisini değiştirir.
  SplitMix64 karıştırması `Core/RunRandom.cs:163` içinde tanımlıdır.

## 8. Acceptance Criteria

Normal zorluk ve aynı çağrı sırası; kontroller henüz çalıştırılmadı.

- Seed 4242 ve Encounter ile ayrı kurulan iki üretecin ilk 100 `NextUInt` sonucu aynıdır. (`Core/RunRandom.cs:33`, `Core/RunRandom.cs:45`)
- Bir koşuda ArafCards iki kez istenirse aynı nesne döner. (`Run/RunState.cs:125`)
- Cosmetic'ten 100 çekim, henüz çekilmemiş ArafCards'ın ilk çıktısını değiştirmez. (`Run/RunState.cs:125`)
- `Range(4,7)` her seferinde 4, 5 veya 6 verir; 7 vermez. (`Core/RunRandom.cs:72`)
- `Chance(0)` false, `Chance(1)` true; iki çağrı da sonraki RNG çıktısını değiştirmez. (`Core/RunRandom.cs:101`)
- `[0,-1]` ağırlıkları -1 döndürür; tek pozitif ağırlık yalnız kendi indeksini seçtirir. (`Core/RunRandom.cs:109`)
- Yeni dolu Gauntlet torbasının ilk üç seçimi üç farklı set içerir; dördüncü seçim yeni torbadandır. (`Combat/WaveSetPool.cs:119`, `Combat/WaveSetPool.cs:138`)

## Açık Konular

- **SORU:** Tekrar üretim hedefi yerleşim mi, bütün oynanış mı? **EKSİK:** AI, can/cephane
  düşüşü ve dalga doğuş noktaları aynı seed'e bağlanmıyor (ayrıca bkz. [drops.md](drops.md),
  [encounters-waves.md](encounters-waves.md)). (`Combat/BasicEnemyAI.cs:767`, `Combat/BasicEnemyAI.cs:923`, `Combat/EnemyAmmoDropper.cs:46`, `Combat/EnemyAmmoDropper.cs:70`, `Combat/HealthOrbManager.cs:206`, `Combat/WaveSpawnDirector.cs:1652`)
- **SORU:** Aynı seed ile yeni koşuda havuz sıfırlanmalı mı? Mevcut torba seed karşılaştırır,
  koşu kimliğini karşılaştırmaz. (`Combat/WaveSetPool.cs:104`)
- **SORU:** Oyuncuya seed girişi veya RNG durum kaydı gerekli mi? İncelenen akış Inspector
  seed'inden başlar; üreteçte save/restore API'si yok. (`Run/RunDirector.cs:39`, `Core/RunRandom.cs:25`)
- **Çelişki:** vault dört akış ve genel Araf yerleşimi diyor; kod sekiz kimlik ve ayrılmış
  Layout/Rooms/Cards/Threat kullanıyor. (`documentation/retro-fps/RunRandomness.md:35`, `Core/RunRandom.cs:7`, `Run/Labyrinth/ArafLabyrinthDirector.cs:126`)
- **Çelişki:** vault `Value01()` metodu diyor; kod `Value01` property'si sağlıyor.
  (`documentation/retro-fps/RunRandomness.md:26`, `Core/RunRandom.cs:69`)
- **Çelişki:** vault aynı seed → aynı koşu ve gameplay seedli/kozmetik Unity Random diyor;
  AI/drop Unity Random, Araf molozu seedli. (`documentation/retro-fps/RunRandomness.md:15`, `documentation/retro-fps/RunRandomness.md:40`, `Combat/EnemyAmmoDropper.cs:46`, `Run/Araf/ArafFloatingDebris.cs:58`)
- **Çelişki:** eski Araf notu oda sonucunu keşif sırasına bağlar; kod üretimde kurar.
  Faz 4 notu bunu düzeltir. (`documentation/retro-fps/ArafLabyrinthSystem.md:98`, `documentation/retro-fps/ArafLabyrinthSystem.md:251`, `Run/Labyrinth/ArafLabyrinthDirector.cs:226`)
- **SORU:** Paylaşılan Encounter çekiminde Awake sırası test sözleşmesinin parçası mı?
  Platformlar arası sıra doğrulanmadı. (`documentation/retro-fps/RunRandomness.md:59`, `Combat/WaveSpawnDirector.cs:413`)
- İlk akış erişimi `new` üretir; hot path'te ilk kez çağrılması sıfır tahsis açısından risktir.
  İncelenen çekim yöntemlerinde kural sapması saptanmadı; 0 B/kare ölçülmedi.
  (`Run/RunState.cs:125`, `Core/RunRandom.cs:48`, `Core/RunRandom.cs:52`)
