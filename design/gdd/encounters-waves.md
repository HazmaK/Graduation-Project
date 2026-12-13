# Karşılaşma ve Dalga Direktörü (Encounters and Waves)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity`;
> `Graduation Project/Assets/_Project/Data/Waves/WaveSet_Gauntlet_R1_Crypt.asset`,
> `WaveSet_Gauntlet_R2_BoneHall.asset`, `WaveSet_Gauntlet_R3_Ossuary.asset`, `WaveSetPool_Gauntlet.asset`.
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> `WSD` = `Combat/WaveSpawnDirector.cs`, `EA` = `Combat/EncounterArea.cs`.
> `Data/`, `Prefabs/` yolları `Graduation Project/Assets/_Project/` altındadır.
> `G` = `Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity`.
> `C/B/O` = yukarıdaki Crypt/BoneHall/Ossuary asset'lerinin tam `Data/Waves/` yolları.

## 1. Overview

Oda girişini, düşman akışlarını, dalga geçişini ve bariyerleri yönetir. Alan muhafız
eşiğini izler; direktör doğuşu, ödülü ve yeniden denemeyi üstlenir. (EA:254, WSD:831, :1195, :1495)
Bu belge Gauntlet ayarlarını esas alır. Çalışma zamanı ve kabul testleri bu çalışma
kapsamında oynanarak doğrulanmadı; aşağıdaki koşullar koddan çıkarılmıştır.

## 2. Player Fantasy

Oyuncu bir odaya girer, çıkış kapanır ve dalgaları temizleyerek yolu açar.
Doğuş işareti, yeni tehdide karşı konum değiştirme fırsatı verir.
(`documentation/retro-fps/WaveAndEncounterArchitecture.md:17`, `:90`; depo kökü)

## 3. Detailed Rules

- **Veri önceliği:** geçerli havuz seçimi → atanmış WaveSet → satır içi dalgalar.
  Havuz seçimi `Awake` içinde yapılır; retry aynı seçimi kullanır. (WSD:412, :424, :437, :1495)
- **Gauntlet havuzu:** Crypt, BoneHall, Ossuary; ağırlıklar 1/1/1, tekrar önleme açık.
  Torba bitince yeniden dolar. (`Data/Waves/WaveSetPool_Gauntlet.asset:17`, :19, :21, :23; `Combat/WaveSetPool.cs:137`)
- **Başlatma:** yalnız Play Mode ve `Inactive` durumunda kabul edilir. Yeni karşılaşma
  checkpoint kaydeder ve DDA geçmişini sıfırlar. (WSD:794, :804)
- **Alan girişi:** `Player` etiketi veya üst nesnede `PlayerMovement` yeterlidir.
  Muhafız yoksa giriş dalgaları başlatır. (EA:323, :361)
- **Muhafız:** gereken ölüm eşiği geçilince, oyuncu içeride olmalı şartı denetlenir.
  Gecikme başladıktan sonra içeride olma yeniden denetlenmez. (EA:254, :270, :304)
- Gauntlet referans alanında muhafız otomatik taraması kapalı, elle liste boş;
  içeride olma şartı açık, başlangıç gecikmesi 0.5 sn (betik varsayılanı 1 sn).
  (G:23473, :23474, :23476, :23478; EA:43)
- **Durumlar:** `Inactive → Warmup → WaveSpawningAndCombat → WaveCooldown`;
  sonraki dalga yoksa `EncounterCleared`. Son dalga da cooldown'dan geçer.
  (`Combat/WaveData.cs:6`; WSD:855, :876, :1173)
- Isınma 1.5 sn, dalgalar arası bekleme 2 sn. Sayaçlar `Time.deltaTime` kullanır;
  simülasyon engelliyken direktör ilerlemez. (G:23384, :23388; WSD:857, :861, :870)
- **Bariyer:** başlangıçta aktifleşir; açma/kapama `GameObject.SetActive` ile yapılır.
  Bu yol bir kapı animasyonu veya kilit arayüzü çağırmaz. (WSD:831, :1899)
- **Dalga saati:** dalga öncesi gecikme bitene kadar ilerlemez. Grup gecikmeleri
  bu saati kullanır; telegraph süresi 0.65 sn'dir. (WSD:966, :972, :1027; G:23425)
- **Akış:** ilk geçerli grup kendi gecikmesiyle başlar. Paralel olmayan sonraki grup,
  öncekinin tüm düşmanları çıkarıp etkin doğuş aralığını doldurmasını bekler.
  Paralel grup kendi gecikmesini kullanır. (WSD:949, :1017)
- **Parti:** her fırsatta en fazla `BatchSize` düşman çıkar. Her biri ayrı kapasite
  ve nokta ister; tek parti tüm düşmanların aynı anda çıkacağını garanti etmez. (WSD:1033)
- **Tehdit maliyeti:** pozitif giriş override'ı → prefab `IThreatCost` → 1.
  Ghoul/Göz/Kefaretçi maliyeti 1/2/3. (WSD:765;
  `Prefabs/Enemies/Enemy_Ghoul_Stalker.prefab:1034`, `Prefabs/Enemies/Enemy_FlyingEye_Watcher.prefab:393`, `Prefabs/Enemies/Enemy_Penitent_Kefaretci.prefab:1716`)
- **Kapasite:** pozitif tehdit bütçesi adet tavanının yerine geçer. Kullanılan tehdit
  sıfıra yakınsa bütçeyi aşan tek düşmana izin verilir. (WSD:1106, :1110)
- Dalga kapasitesi mevcut dalganın canlıları + tüm bekleyen telegraph'ları sayar.
  Önceki dalganın canlıları yalnız genel tavana girer. Gauntlet genel tavanı 0;
  bu, genel tavanı devre dışı bırakır. (WSD:1104, :1108, :1113; G:23389)

**Geçiş koşulları** (`kuyruk boş` = sıradaki doğuş ve bekleyen telegraph yok):

| Mod | Koşul | Kaynak |
|---|---|---|
| StrictKillAll | Kuyruk boş, tüm takip edilen canlılar yok, dalga öldürme hedefi tamam | WSD:1133 |
| RemainingEnemyThreshold | Kuyruk boş; genel canlı sayısı eşikte veya dalga öldürme hedefi tamam | WSD:1136 |
| PercentageKilled | Mevcut dalga öldürme oranı eşikte; doğuşun bitmesi gerekmez | WSD:1139 |
| TimeLimit | Pozitif süre dolmuş; tümünü öldürme yedeği yok | WSD:1143 |
| PercentageOrTimeLimit | Yüzde veya pozitif süre dolmuş veya kuyruk ve canlılar boş | WSD:1146 |
| Son dalga | Ayardaki moddan bağımsız StrictKillAll | WSD:1126 |

- Erken geçiş doğmamış akışları iptal eder. `carryOverRemainingEnemies=false`
  yalnız o dalgayı değil, takip edilen bütün canlıları kaldırır. (WSD:1177, :1185, :1204)
- Öldürme düşmanın doğduğu dalgaya yazılır; eski düşman yeni dalganın yüzdesini artırmaz. (WSD:1837)
- **Nokta:** önce bölge, sonra mesafe, sonra cooldown gevşer. Bu normal kademeler
  fiziksel boşluğu korur. Rezervasyon her kademede zorunludur. (WSD:1530, :1560, :1573)
- Normal mesafe 7–70 m (betik varsayılanı 6–35 m). Arkaya ağırlık vermek kameranın
  görüş alanını dışlamaz; yatay yön kullanılır. (G:23420; WSD:150, :153, :1637, :1668)
- 2 sn engellenmeden sonra acil seçim açılır; tip, rezervasyon ve statik geometri
  korunur. Kalıcı olarak doğurulamayan akış düşürülür. (G:23398; WSD:1039, :1075, :1677)
- Nokta telegraph'tan önce seçilir ve işaretlenir; telegraph kapasiteyi önceden tutar.
  Reset öncesinin callback'i nesil kontrolüyle reddedilir. (WSD:1036, :1050, :1766, :1781)
- Kuyruk boş ve en fazla 2 canlı varken her 3.5 sn'de hayatta kalanlar alarma geçirilir. (G:23390; WSD:981)
- Kurtarma: oda zemininin 8 m altı veya 3 m toleranslı oda dışında 6 sn.
  Yalnız mevcut dalganın kaybı yeniden kuyruğa girer; bildirilmemiş ölüm öldürme sayılır.
  (G:23400; WSD:1259, :1274, :1280, :1319)
- **Yeniden deneme:** yerel retry ilk dalgaya döner. Araf dönüşü savaştaki dalgayı
  baştan, cooldown'daki ölümde sonraki dalgayı açar; hazırlık 2.5 sn. (WSD:1453, :1495; G:23444)

**Gauntlet dalgaları:** Gh=Ghoul, E=Göz, P=Kefaretçi; H/A can küresi/cephane paketi
adedi. Adetler DDA/iptal öncesidir. Tümünde carryover açık; giriş tehdit override'ı 0.
(C:25, :38; B:25, :48; O:25, :48; tür GUID'leri ilgili düşman `.prefab.meta:2`)

| Set/dalga | Bileşim | Adet tavanı / bütçe | Ön bekleme | Geçiş | H/A | Kaynak |
|---|---|---|---|---|---|---|
| Crypt 1 | 5Gh | 5/0 | 1.2 sn | Kalan ≤2 | 1/1 | C:17, :30 |
| Crypt 2 | 7Gh+1P | 7/0 | 1.5 sn | %65 veya 37 sn | 1/1 | C:39, :52, :62 |
| Crypt 3 | 9Gh+1P | 8/0 | 1.5 sn | Tümü | 2/2 | C:71, :84, :94, :104 |
| BoneHall 1 | 5Gh+2E | 7/9 | 1.2 sn | %70 | 1/1 | B:17, :30, :40 |
| BoneHall 2 | 7Gh+3E | 9/11 | 1.5 sn | %70 veya 37 sn | 1/1 | B:49, :62, :72 |
| BoneHall 3 | 8Gh+3E+1P | 10/13 | 1.5 sn | %70 veya 40 sn | 2/1 | B:81, :94, :104, :114 |
| BoneHall 4 | 12Gh+4E+1P | 12/15 | 1.5 sn | Tümü | 2/2 | B:123, :136, :146, :156, :166 |
| Ossuary 1 | 7Gh+2E | 8/10 | 1.2 sn | Kalan ≤2 | 1/1 | O:17, :30, :40 |
| Ossuary 2 | 8Gh+3E | 9/12 | 1.5 sn | %70 veya 37 sn | 1/1 | O:49, :62, :72 |
| Ossuary 3 | 9Gh+3E+1P | 10/14 | 1.5 sn | %70 veya 38 sn | 2/1 | O:81, :94, :104, :114 |
| Ossuary 4 | 9Gh+4E+1P | 11/15 | 1.5 sn | %75 veya 40 sn | 2/2 | O:123, :136, :146, :156 |
| Ossuary 5 | 13Gh+4E+2P | 13/18 | 1.5 sn | Tümü | 3/3 | O:165, :178, :188, :198, :208 |

## 4. Formulas

- **Muhafız eşiği:** `K = max(1, ceil(N × r))`; N başlangıç muhafızı, r ölüm oranı.
  Örnek: 9 muhafız, r=0.25 → 3 ölüm. (EA:91; G:23475)
- **Tehdit:** `U ≈ 0 veya U + T ≤ B + 0.0001`; U kullanılan, T sıradaki maliyet,
  B bütçe. BoneHall ilk dalga B=9; U=8 iken Göz T=2 bekler, Ghoul T=1 sığar.
  (WSD:1110; B:20; yukarıdaki düşman prefab kaynakları)
- **Yüzde:** `ölüm / dalgaToplamı ≥ eşik`. BoneHall ilk dalga 5G+2E=7,
  eşik 0.70 → 5 ölüm. DDA eklemesi yok varsayılır. (WSD:1141; B:23, :30, :40)
- **Rezervasyon:** `telegraph + max(0, pay)` = 0.65+0.75=1.40 sn.
  Nokta cooldown'undan ayrı bir alt sınırdır. (WSD:1716; G:23399, :23425)
- **Etkin aralık:** `I × D × Z`; I grup aralığı, D DDA, Z seçilen zorluk.
  Crypt ilk grup I=2.5 sn; Normal, düşük can ve önceki ölümde 2.5×1.5×1.2×1=4.5 sn.
  (C:31; WSD:1006; `Combat/EncounterDifficultyModel.cs:133`; G:23436, :23437)

## 5. Edge Cases

- Son olmayan `TimeLimit` dalgasında süre ≤0 ise düşman kalmasa da geçiş olmaz. (WSD:1143)
- Eski dalganın bekleyen telegraph'ı yeni dalganın kapasitesini tüketebilir. (WSD:1108)
- Carryover kapalıyken cooldown'da tamamlanan telegraph, dalga indeksi henüz
  değişmediğinden yine düşman çıkarabilir. Oyun içinde doğrulanmadı. (WSD:1173, :1787)
- `IEncounterEnemy` taşımayan prefab aktifleşir ama tamamlama takibine girmez. (WSD:1810, :1823)
- Muhafızlar direktörün aktif düşman listesinden ayrıdır; retry onları yeniden kurmaz. (EA:240; WSD:1922)
- Aynı seed ile yeni koşu, ortak havuz torbasını ayrıca sıfırlamaz. (`Combat/WaveSetPool.cs:104`)

## 6. Dependencies

- **Bağımlı olduğu:** `Dövüş çekirdeği` (`IEncounterEnemy`, `IThreatCost`, `IAlertableEnemy`),
  `Düşman YZ çekirdeği`, `Ghoul Stalker`, `Nişancı Göz`, `Kefaretçi` (doğuş/ölüm/tehdit takibi),
  `Oyuncu canı, overheal, ölüm` (DDA ölçümü), `Zorluk ayarı`, `Seed'li rastgelelik`,
  `Can küresi ve cephane düşüşü` (garantili dalga ödülü), `Silah çekirdeği` (cephane garantisi), `Ses`.
  (WSD:765, :1158, :1006, :1429, :427, :1195, :1446)
- **Buna bağımlı:** `Koşu yapısı` (Araf geçişinde askıya alma/dönüş) ve `Zorluk ayarı` (DDA ölçümü).
  (WSD:1477, :1815, :1831)

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.

| Değer | Sahne/asset | Önerilen aralık | Etkisi / kaynak |
|---|---|---|---|
| Isınma / cooldown | 1.5 / 2 sn | 1–2 / 1.5–3 sn | Nefes arası; G:23384, :23388 |
| Genel canlı tavanı | 0 (kapalı) | 0 veya 16–24 | Taşan canlılar; G:23389 |
| Alarm eşiği / aralığı | 2 / 3.5 sn | 1–3 / 3–5 sn | Son düşman arayışı; G:23390 |
| Ön/yan/arka ağırlığı | 1/2.5/4 | 0.75–1.25 / 2–3 / 3–5 | Kuşatma; G:23395 |
| Ön/arka dot eşiği | 0.5 / −0.25 | 0.4–0.6 / −0.35–−0.15 | Yön sınıflama; G:23393 |
| Engellenme / ek rezervasyon | 2 / 0.75 sn | 1.5–3 / 0.5–1 sn | Acil seçim / üst üste doğuş; G:23398 |
| Kurtarma derinliği / dışarı süresi / pay | 8 m / 6 sn / 3 m | 6–10 / 5–8 / 2–4 | Kayıp düşman; G:23400 |
| Asgari/azami mesafe | 7/70 m (betik 6/35) | 6–9 / 60–80 m | İlk aday kümesi; G:23420 |
| Telegraph | 0.65 sn | 0.55–0.8 sn | Ön uyarı; G:23425 |
| Ödül canı / fişek / ok | 15 / 6 / 20 | 10–20 / 4–8 / 16–24 | Dalga ekonomisi; G:23429 |
| Ödül saçılma yarıçapı | 2.5 m | 2–3 m | Toplama mesafesi; G:23432 |
| Retry ısınması | 2.5 sn | 2–3.5 sn | Yeniden hazırlanma; G:23444 |
| Muhafız oranı / alan gecikmesi | 0.25 / 0.5 sn (betik 1 sn) | 0.2–0.35 / 0.3–0.8 sn | Tetik; G:23475, :23478 |
| Crypt ilk grup adet / aralık / parti | 5 / 2.5 sn / 3 | 4–6 / 2.2–2.8 / 2–3 | İlk baskı; C:30 |
| BoneHall ilk bütçe / yüzde | 9 / 0.70 | 8–10 / 0.65–0.75 | Kapasite / geçiş; B:20, :23 |
| Ossuary final bütçe | 18 | 16–20 | Son kapasite; O:168 |
| Dalga ön bekleme / süre eşiği | 1.2–1.5 / 37–42 sn | Her satırdaki değerin ±0.2 / ±3 sn | Tempo; yukarıdaki dalga tablosu |
| Dalga adet / bütçe / ödül sayıları | Yukarıdaki dalga tablosu | Her pozitif değere ±1; bütçe 0 kapalı kalır | Baskı/ekonomi; C/B/O kaynakları tabloda |
| Crypt final takviye gecikmesi / parti | 9 sn / 3 | 8–10 sn / 2–3 | Geç baskı; C:108, :109 |
| Göz ilk aralık / gecikme / parti | 3 sn / 1 sn / 2 | 2.7–3.3 / 0.8–1.2 / 1–2 | Hava baskısı; B:41, :44, :45 |

Kodda sabit (ayarlanamıyor): tehdit toleransı 0.0001 (WSD:1110), kurtarılan akış
aralığı 0.5 sn ve partisi 1 (WSD:1327), ödül halka açısı 360°, duvar payı 0.5 m,
asgari saçılma 0.3 m, aşağı tarama 5 m ve yerden kaldırma 0.6 m (WSD:1404).
Dalga bazlı diğer adet/bütçe/ödül ayarları ilgili C/B/O asset'lerinde bulunur;
tabloda bunların temsilî tempo düğmeleri yer alır, oda adı seti sabitlemez. (WSD:424)

## 8. Acceptance Criteria

Normal; DDA bonusu ve eski canlılar yok, noktalar uygun; bunlar test hedefleridir.

- Başlatma sonrası bariyerler aktif; ilk dalga 1.5 sn hazırlıktan sonra başlar. (G:23384; WSD:831, :861)
- Crypt ilk grupta 1.2 sn ön bekleme bitmeden telegraph başlamaz; ilk parti en fazla 3'tür. (C:18, :35; WSD:966, :1034)
- Bütçe 9 ve kullanılan tehdit 8 iken 2 maliyetli Göz alınmaz, 1 maliyetli Ghoul alınır. (WSD:1110)
- BoneHall ilk dalgada 4/7 ölüm geçirmez, 5/7 ölüm cooldown'a geçirir. (B:23; WSD:1141)
- Son dalgada 1 eski canlı kalırsa karşılaşma bitmez; hepsi bittiğinde 2 sn cooldown sonrası tamamlanır. (WSD:1126, :1174; G:23388)
- Aynı nokta işaretlenmesinden 1.40 sn dolmadan yeniden seçilmez. (WSD:1560, :1716; G:23399, :23425)
- Yerel retry dalga 1'e döner; Araf'ta savaş dalgası korunur. (WSD:1453, :1501)

## Açık Konular

- **SORU:** Erken geçişte doğmamış düşmanların iptali amaçlı mı? Yazılan adetler
  zorunlu öldürme toplamı değildir; DDA da toplamı değiştirebilir. (WSD:909, :1177)
- **SORU:** Genel tavanın 0 olması taşan dalgalarla kabul ediliyor mu? Eski canlılar
  dalga bütçesine girmez; toplam baskı artabilir. (G:23389; WSD:1104)
- **Çelişki:** vault bariyer/ödülü alana verir (`documentation/retro-fps/WaveAndEncounterArchitecture.md:77`);
  kod direktöre verir. (WSD:1195, :1899)
- **Çelişki:** vault noktayı telegraph sonrası alır (aynı not:40); kod önce seçer. (WSD:1036)
- **Çelişki:** vault frustum dışı doğuş vaat eder (aynı not:71); kod öne de pozitif ağırlık verir. (WSD:1669)
- **Çelişki:** vault telegraph 0.8–1.2 sn (aynı not:90); sahne 0.65 sn. (G:23425)
- **Çelişki:** vault rezervasyon parantezinde 0.75 sn (aynı not:209); kod toplamı 1.40 sn. (WSD:1716; G:23399, :23425)
- **Çelişki:** vault ilk odayı yalnız Ghoul diye tanımlar (aynı not:190); Crypt Kefaretçi içerir ve set havuzdan seçilir. (C:61; WSD:424)
- **Çelişki:** vault tüm kayıpları yeniden kuyruğa alır (aynı not:211); kod yalnız mevcut dalgayı alır. (WSD:1319)
- **Çelişki:** vault oyun rastgeleliğini seed'li ister (`documentation/retro-fps/RunRandomness.md:40`);
  nokta seçimi `UnityEngine.Random` kullanır; bkz. [run-randomness.md](run-randomness.md). (WSD:1628, :1652)
- **EKSİK:** alanın opsiyonel bitiş sandığı/can paketi yok; vault'ta var
  (`documentation/retro-fps/WaveAndEncounterArchitecture.md:78`), bitiş işleyicisi yalnız bayrak yazar. (EA:148)
- **EKSİK:** oda kimliğine göre sabit havuz çekiliş sırası yok; Awake sırası kullanılır.
  (`documentation/retro-fps/RunRandomness.md:59`; WSD:412)
- **Kural sapması:** Update'ten erişilen geçiş/kurtarma logları string üretir;
  doğuş `GetComponent` çağırır, havuz yetmezse Instantiate yapar. (WSD:924, :1201, :1276, :1807, :1810)
- **Kural sapması:** SpawnStream public değişkenler ve direktör writable property açar. (WSD:26, :45)
- **Kural sapması:** ödül yerleştirme doğrudan `Physics.Raycast` kullanır; yukarıdaki
  yerleştirme sabitleri Inspector'da ayarlanmaz. (WSD:1404, :1409, :1415)
- **Kural sapması:** referans direktör/alan sahne bileşenidir, prefab örneği değildir. (G:23381, :23463)
