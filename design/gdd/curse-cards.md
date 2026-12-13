# Lanet/Lütuf Kartları (Curse Cards)

> **Durum**: Taslak
> **Kaynak**: tasarım onayı 2026-11-19
> **Yol kökü**: aşağıdaki dosya yolları `Graduation Project/Assets/_Project/Scripts/` altındadır.

## 1. Overview

Lanet/Lütuf kartları, Araf'ta temizlenen odalardan sonra sunulan, koşu boyunca geçerli
çift yönlü (lütuf ve lanet) kalıcı stat değişimleri sağlayan ilerleme sistemidir.
Oyuncunun risk-ödül dengesini ve yapı (build) kararlarını şekillendirir.

## 2. Player Fantasy

Her kart ruhani bir pazarlıktır: bir eksende muazzam bir lütuf elde edilirken, farklı
bir eksende bedeli anında hissedilen bir lanet üstlenilir. Seçimler rastgele güçlenme
değil, bilinçli ve radikal oyun tarzı dönüşümleridir.

## 3. Detailed Rules

- **Sunum Noktası:** Araf'ta temizlenen isteğe bağlı arena (`OptionalArena`) sonrasında
  (`Run/Labyrinth/ArafLabyrinthDirector.cs:544-550`) veya mühür odasında mühür
  alındığında (`Run/Labyrinth/ArafLabyrinthDirector.cs:563-599`) altarda sunulur.
  Sunak doğduktan sonra 0.75 sn (`armDelay`) içinde tetiklenir
  (`Run/Cards/ArafCardAltar.cs:12`, `:49`).
- **Teklif Sınırı:** Ziyaret başına üst tavan 6 tekliftir (`CardOfferRoller.MaxOffersCap = 6`,
  betik başlangıç varsayılanı 2; `Run/Cards/CardOfferRoller.cs:9`, `:15`).
  `ArafLabyrinthDirector` sınırı toplam mühür + isteğe bağlı arena sayısına ayarlar
  (`Run/Labyrinth/ArafLabyrinthDirector.cs:225`, `:557`); varsayılan Araf düzeninde
  (3 mühür + 3 isteğe bağlı arena) bu sınır 6 tekliftir
  (`Graduation Project/Assets/Scenes/Araf.unity:356`; `Graduation Project/Assets/_Project/Data/Araf/ArafTuning_Default.asset:30`, `:40`).
- **Teklif Akışı:** Her teklifte en fazla 2 farklı, daha önce görülmemiş ve sahip
  olunmamış kart sunulur (tek aday kalırsa 1 kart sunulur; `Run/Cards/CardOfferRoller.cs:44-49`,
  `Run/Cards/CardOffer.cs:19`). Oyuncu 0.4 sn ölçeklenmemiş koruma süresi sonrası
  birini seçer veya teklifi reddeder (`UI/HUD/Logic/CardOfferGate.cs:21`).
- **Kapasite:** Envanter azami 16 kart barındırabilir (`Run/Cards/CardInventory.cs:10`);
  stat sayfası toplamda azami 64 modifier destekler (`Core/Stats/StatSheet.cs:9`).
- **Nadirlik ve Ağırlıklar:**
  - Sıradan (Common): Ağırlık 10
  - Nadir (Rare): Ağırlık 5
  - Kadim (Relic): Ağırlık 1.5 (`Run/Cards/CardCatalog.cs:11-13`; `Graduation Project/Assets/_Project/Data/Araf/Cards/CardCatalog_Default.asset:31-33`)
- **Çekiliş Algoritması:** Ağırlıklı rezervuar örnekleme: aday ağırlığı
  `w = katalogAğırlığı × nadirlikÇarpanı`; `toplam += w`; eğer `Value01 × toplam < w`
  ise aday seçilir. Çarpanlarla aday çıkmazsa `(1, 1, 1)` yedek çekilişe düşer
  (`Run/Cards/CardOfferRoller.cs:54-71`).
  - Varsayılan Araf çarpanları `(common/rare/relic)`: isteğe bağlı arena uyanış
    `0→(1,0,0)`, `1→(1,0.5,0)`, `2→(1,1,0)`, `3→(0.5,1.5,0.5)`; mühür sırası
    `1.→(1,0,0)`, `2.→(1,1,0)`, `3.→(0.5,1.5,1)` (`Graduation Project/Assets/_Project/Data/Araf/ArafTuning_Default.asset:41-63`).
  - Nötr çarpanlarla `(1, 1, 1)` havuzda 7 Sıradan / 5 Nadir / 3 Kadim kartla slot
    başına olasılıklar (toplam ağırlık 99.5): ≈ %70.4 Sıradan / ≈ %25.1 Nadir / ≈ %4.5 Kadim;
    4 slot için en az bir Kadim görme olasılığı ≈ %17. Varsayılan Araf'ta erken sunaklar
    yalnız Sıradan veya Sıradan/Nadir açar ve ziyaret başına en fazla 6 teklif (12 slot) vardır.
- **Görsel Bildirim:** Teklif ekranında nadirlik etiketi ve renkli kenarlık yer alır
  (`UI/HUD/Views/CardOfferChoiceView.cs:14-16`, `:48-58`):
  - Sıradan: Kemik
  - Nadir: Mor
  - Kadim: Altın
- **Tasarım Kuralı:** Her kartın anlamlı bir lütfu ve farklı bir eksende anlamlı bir
  laneti vardır. Kadim kartlar uç ve oyun tarzı belirleyicidir ancak hiçbir Sıradan
  karttan kesin üstün değildir.

### Kart Tablosu (Card set v2 — catalog order)

| # | id | TR name | EN name | Rarity | Modifiers (stat op value [cond]) |
|---|---|---|---|---|---|
| 1 | blood_debt | Kan Borcu | Blood Debt | Common | DamageDealt AddPercent +0.30; MaxHealth AddPercent -0.25 |
| 2 | starving_steel | Aç Çelik | Starving Steel | Rare | MeleeDamage AddPercent +0.45; HarvestHeal Multiply 1.75; OrbDropChance Multiply 0 |
| 3 | last_breath | Son Nefes | Last Breath | Rare | DamageDealt AddPercent +0.50 [BelowHalf]; MoveSpeed AddPercent +0.20 [BelowHalf]; HealReceived AddPercent -0.35 |
| 4 | bone_wings | Kemik Kanatlar | Bone Wings | Common | DashRechargeTime Multiply 0.8; MoveSpeed AddPercent +0.12; DamageTaken AddPercent +0.25 |
| 5 | brimming_chalice | Dolu Kadeh | Brimming Chalice | Common | OverhealCap AddFlat +50; FireRate AddPercent +0.35 [Overhealed]; MoveSpeed AddPercent -0.15 [BelowHalf] |
| 6 | glutton_barrel | Obur Namlu | Glutton's Barrel | Common | FireRate AddPercent +0.40; AmmoPickupAmount AddPercent -0.50 |
| 7 | iron_hide | Demir Post | Iron Hide | Common | DamageTaken AddPercent -0.20; MoveSpeed AddPercent -0.10 |
| 8 | carrion_crow | Leş Kargası | Carrion Crow | Common | AmmoPickupAmount AddPercent +0.75; OrbDropChance Multiply 0.75 |
| 9 | pilgrims_flask | Hacı Matarası | Pilgrim's Flask | Common | HealReceived AddPercent +0.35; OrbDropChance Multiply 1.5; FireRate AddPercent -0.12 |
| 10 | gilded_vein | Yaldızlı Damar | Gilded Vein | Rare | OverhealCap AddFlat +75; DamageTaken AddPercent -0.25 [Overhealed]; MaxHealth AddPercent -0.20 |
| 11 | executioners_oath | Cellat Yemini | Executioner's Oath | Rare | MeleeDamage AddPercent +0.75; DashRechargeTime Multiply 0.8; DamageDealt AddPercent -0.20 |
| 12 | bell_tower | Çan Kulesi | Bell Tower | Rare | FireRate AddPercent +0.50; DamageTaken AddPercent -0.10; MoveSpeed AddPercent -0.15; DashRechargeTime Multiply 1.2 |
| 13 | judges_scale | Yargıç Terazisi | Judge's Scale | Relic | DamageDealt AddPercent +0.60; DamageTaken AddPercent +0.40 |
| 14 | hollow_saint | Oyuk Aziz | Hollow Saint | Relic | DashRechargeTime Multiply 0.625; MoveSpeed AddPercent +0.25; MaxHealth AddPercent -0.25 |
| 15 | red_hour | Kızıl Saat | Red Hour | Relic | FireRate AddPercent +0.50; MeleeDamage AddPercent +0.50; MoveSpeed AddPercent +0.15; HealReceived AddPercent -0.25; OrbDropChance Multiply 0.5 |

Düzeltmeler sonrası en kötü çiftler (tümü GDD sınırları içinde):
- **MaxHP:** blood_debt + hollow_saint → 0.50x
- **Dash:** bone_wings + hollow_saint → 0.50x
- **MoveSpeed:** bell_tower + brimming_chalice [BelowHalf] → 0.70x
- **HealReceived:** last_breath + red_hour → 0.40x
- **HarvestHeal:** starving_steel + pilgrims_flask → 1.75 × 1.35 = 2.36x
- **Melee:** judges_scale + executioners_oath → 2.45x
- **Kasıtlı sinerji:** carrion_crow, glutton_barrel lanetini iptal eder (net cephane +%25).

## 4. Formulas

Kart modifier'ları stat katmanı formülünü aynen işletir (ayrıntılar için bkz.
`design/gdd/stat-layer.md` Bölüm 4):

`sonuç = max(0, (taban + Σflat) × max(0, 1 + Σpercent) × Πmultiply)`

- Seçilen kartın modifier'ları `StatSheet.BeginBatch()` / `EndBatch()` arasında
  kaynak kimliği olarak sayısal sıra numarası (`_count + 1`, 1–16) verilerek eklenir
  (`Run/Cards/CardInventory.cs:58-67`).
- Koşullu modifier'lar (`BelowHalf`, `Overhealed`), `IStatContext` üzerinden canlı
  değerlendirilir.

## 5. Edge Cases

- Havuzda elenmemiş (görülmemiş/sahip olunmamış) kart kalmadığında teklif üretilmez.
- 16 kart envanter sınırı veya 64 modifier sınırı dolduğunda yeni kart eklenemez.
- `MaxHealth` eksilten kartlar (`AddPercent -0.25`) birikse dahi yüzde toplamı çarpanı
  negatife düşürmez; ancak taban canın kritik seviyenin altına inmemesi gerekir.
- Teklif reddedildiğinde sunulan 2 kart görülmüş olarak işaretlenir ve bir sonraki
  teklife gelmez.

## 6. Dependencies

- **Bağımlı olduğu:** `Stat katmanı`, `Araf labirenti` (`Run/Labyrinth/ArafLabyrinthDirector.cs`),
  `Koşu yapısı` (`RunState`), `Seed'li rastgelelik`, `Girdi ve kontroller` (`UI/HUD/Views/CardOfferView.cs:168`).
- **Buna bağımlı:** `Stat katmanı` (değiştirici kaydı), `Araf labirenti` (sunak seçimi), `Koşu özeti, zafer ekranı, jenerik` (kart özeti), `Menü, pause, ayarlar, dil` (seçim anında duraklatma istisnası) ve kart seçim UI ekranı; `Stat katmanı` üzerinden dolaylı olarak `Oyuncu canı, overheal, ölüm`, `Oyuncu hareketi`, `İnfazcı Kılıcı` ve `Silah çekirdeği`.

## 7. Tuning Knobs

Ağırlıklar, kart parametreleri ve sınır kontrolleri ÖNERİ niteliğindedir (güvenli
aralıklar `design/gdd/stat-layer.md` Bölüm 7'den alınmıştır):

| Değer | Kodda / Katalogda | Önerilen aralık | Etkisi |
|---|---|---|---|
| Sıradan Ağırlığı | 10 | Sabit | Sıradan kart frekansı |
| Nadir Ağırlığı | 5 | 3 – 6 | Nadir kart frekansı |
| Kadim Ağırlığı | 1.5 | 1.0 – 2.0 | Kadim kartların çıkma sıklığı |
| Ziyaret teklif tavanı (`MaxOffersCap`) | 6 (varsayılan 2; Araf'ta 6) | 1 – 3 | Araf ziyareti başına azami teklif (`Run/Cards/CardOfferRoller.cs:9`, `:15`) |
| Envanter Kapasitesi | 16 | 12 – 16 | Koşu başına azami kart sayısı |

Stat başına nihai değer için güvenli sınırlar (ÖNERİ - tabana oran):
- DamageDealt, MeleeDamage: [0.5×, 2.5×]
- FireRate: [0.5×, 2.0×]
- MoveSpeed: [0.7×, 1.5×]
- DashRechargeTime: [0.5×, 2.0×]
- DamageTaken: [0.5×, 2.0×]
- HealReceived, HarvestHeal: [0.25×, 2.5×]
- AmmoPickupAmount: [0.5×, 2.0×]
- MaxHealth, OverhealCap: [0.5×, 2.0×]
- OrbDropChance: [0×, 2.0×]

## 8. Acceptance Criteria

- 15 kart katalogda bu sırada ve eksiksiz tanımlıdır.
- Sıfır ağırlıklı kademe tekliflerde hiç gelmez.
- 2000 tohumlu çekişte 10'a 1.5 oranında Kadim payı 0.08 – 0.18 aralığındadır.
- Aynı tohum (seed) her zaman aynı kart tekliflerini üretir.
- Tüm 2'li kombinasyonlar Bölüm 7'deki güvenli sınırların içinde kalır.

## Açık Konular

- **EKSİK:** Nihai stat sınırları kodda uygulanmıyor (`design/gdd/stat-layer.md`
  Açık Konular'daki eksiklik; kart kombinasyonlarıyla stat'lar aşırı uçlara kayabilir).
- **Mekanik Çeşitliliği:** Kartlar yalnızca mevcut 12 stat'ı kullanmaktadır; yeni
  oynanış mekaniği kazandıran kartlar henüz tasarlanmamıştır.
- **Denge Doğrulaması:** Kartların sayısal dengesi ve oynanış hissi henüz elle
  oynanarak test edilmemiştir.
- **Hasar × atış hızı sınırsız:** tek tek stat'lar sınırda kalsa da çarpımları
  sınırlanmıyor. En güçlü kombinasyon Yargıç Terazisi + Çan Kulesi ≈ 2.4× silah
  çıktısı (/balance-check 2026-11-20). Oynanış testinden sonra değerlendirilecek.
- **Denge geçişi 2026-11-20:** Çan Kulesi alınan hasar -%20 → -%10 (Nadir için
  fazla güçlüydü); Yaldızlı Damar fazla can sınırı +50 → +75 (Dolu Kadeh'in
  gerisinde kalıyordu).
- **SORU:** Tek Araf ziyaretindeki kart teklif tavanı ziyaret başına 1–3 mü kalmalı, yoksa 6 sunağa kadar çıkabilmeli mi? Bu belgedeki denge aralığı ziyaret başına 1–3 teklif önerirken kodda 3 mühür + 3 isteğe bağlı arena ile 6 teklife kadar izin verilir; bkz. [araf-labyrinth.md](araf-labyrinth.md). (`Run/Labyrinth/ArafLabyrinthDirector.cs:548`)
