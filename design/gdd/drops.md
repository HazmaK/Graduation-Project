# Can Küresi ve Cephane Düşüşü (Health Orbs and Ammo Drops)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Prefabs/Systems/CombatSystems.prefab`;
> `Prefabs/Enemies/Enemy_Ghoul_Stalker.prefab`, `Enemy_FlyingEye_Watcher.prefab`,
> `Enemy_Penitent_Kefaretci.prefab`; `Prefabs/Araf/Rooms/Room_Ossuary.prefab`.
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> `HOM` = `Combat/HealthOrbManager.cs`, `HO` = `Combat/HealthOrb.cs`,
> `AP` = `Combat/AmmoPickup.cs`, `EHD/EAD` = `Combat/EnemyHealthDropper.cs` / `EnemyAmmoDropper.cs`.
> `Prefabs/` yolları `Graduation Project/Assets/_Project/` altındadır.
> `CS` = CombatSystems prefab'ı; `Gh/Eye/Pen` = yukarıdaki düşman prefab'ları.

## 1. Overview

Ölümde can küresi ve cephane ayrı hesaplanır. Can düşüşü oyuncunun can oranına,
kritik/yakın dövüş bilgisine ve önceki başarısız düşüşlere bakar. Cephane en az dolu
türü seçer; yakın dövüş öldürmesi cephane zarını atlar. (HOM:169; EAD:42)
Küre havuzlanır; ölüm cephanesi prosedürel oluşturulur. (HOM:245; EAD:85)
Bu belgedeki davranışlar kod/YAML incelemesidir; oynanarak doğrulanmadı.

## 2. Player Fantasy

Oyuncu bekleyerek değil, saldırarak kaynak kazanır. Yakın dövüşe girmek can ve
cephane ekonomisinin ana ödülüdür; uzaktan öldürme daha seyrek kaynak verir.
(`documentation/retro-fps/HealthOrbAndDropSystem.md:66`, `:101`; depo kökü)

## 3. Detailed Rules

- **Ölüm kimliği:** kılıcın `TakeDamage` çağrısı `MeleeDamageScope.Begin/End` ile
  sarılır; hasar miktarı yakın dövüş ölçütü değildir. (`Weapons/ExecutionerBladeWeapon.cs:584`)
- **Can zarı:** temel 0.12. Can oranı ≤0.30 ise +0.18; ≥0.80 ise −0.12.
  Oyuncu yoksa veya ölüyse bu can düzeltmeleri uygulanmaz. (CS:143, :144, :145, :146, :147; HOM:176)
- Kritik +0.08, yakın dövüş +0.55; birlikte eklenebilir. Önceki başarısızlık sayısı
  4'e ulaşınca ilk pity artışı +0.08 olur. (CS:148, :149, :150, :151; HOM:193)
- Başarısız istek pity sayacını artırır, başarılı istek sıfırlar. Sayaç yönetici
  genelindedir; düşman başına değildir. (HOM:105, :209, :215)
- Şans önce 0–0.90'a kısılır, sonra `StatId.OrbDropChance` uygulanır. İkinci clamp
  yoktur; son şans pozitif ve zar ≤ şans ise düşer. (CS:152, :153; HOM:202, :205, :207)
- **Kademe:** Ghoul 1, Göz 2 (betik varsayılanı 1), Kefaretçi 1.
  Üçünde de garantili can düşüşü kapalıdır. (Gh:1125; Eye:534; Pen:1861; EHD:16)
- Başarılı kademe 1 düşüşü 10 HP küredir. Yakın dövüşte ayrıca %50 ikinci küre zarı
  atılır. Kademe ≥2, 20 HP verir; yakın dövüşte iki adet verir. (CS:154, :155, :156; HOM:217)
- Yakın dövüş can düşüşünü garanti etmez. Garantili mod açılırsa zar/pity atlanır:
  kademeye göre bir küre, yakın dövüşte ayrıca bir standart küre. (EHD:48; HOM:207)
- Sağlık dropper'ı gelen kritik bayrağını hatırlanan bayrakla birleştirir;
  işlem sonunda hatırlananı siler. (EHD:45, :63)
- **Cephane:** normal öldürmede şans 0.35; kritik bayrağı sonucu değiştirmez.
  Yakın dövüş veya garantili mod zarı atlar. (Gh:1140; Eye:549; Pen:1876; EAD:42)
- Tek tür çıkar: normal öldürmede 2 fişek veya 6 ok; yakın dövüşte 6 fişek veya
  20 ok. Üç düşmanda aynıdır. (Gh:1143; Eye:552; Pen:1879; EAD:73)
- Tür seçimi mutlak adet değil doluluk oranıdır. Eşitlikte rastgele seçim;
  envanter yoksa düşman dropper'ı fişek seçer. (EAD:52, :58, :70)
- Paylaşılan `AmmoRewardUtility`, envanter yokluğunda da rastgele seçer.
  Bu nedenle dalga ödülü ve düşman ölümü yedek seçimi aynı değildir. (`Combat/AmmoRewardUtility.cs:10`)
- Can düşüşü ölüm noktasının 0.8 m, cephane 0.6 m üstünden başlar.
  Cephane `DropToGround` ile düşmeye başlar. (Gh:1127, :1141; Eye:536, :550; Pen:1863, :1877; EAD:85)
- **Otomatik toplama:** tuş gerekmez. Küre yalnız `Hovering` durumunda çekime
  başlar; oyuncu canlı ve canı eksik olmalıdır, overheal istisnadır. (HO:262, :288)
- Küre menzili 6 m, dash sırasında ×1.6 = 9.6 m; göğüs hedefi kullanılır.
  Toplama yarıçapı 0.90 m. (HO:36, :39, :42, :279, :282)
- Çekim başladıktan sonra menzil yeniden aranmaz. Oyuncu ölürse küre hover'a
  döner. Can toplama öncesi dolmuşsa ve overheal kapalıysa tüketilmez. (HO:295, :325)
- Küre önce yay çizer, inerken zemini tekrar arar. Zemin yoksa ömrü bitene kadar
  düşer. Toplam ömrü 10 sn, son 3 sn uyarı verir; çekim de ömrü tüketir. (HO:67, :70, :194, :243)
- Cephane menzili 5.5 m, toplama yarıçapı 0.95 m; dash genişletmesi yoktur.
  Düşerken çekilebilir; çekim başladıktan sonra doluluk bayrağı sıfırlanmaz. (AP:22, :23, :131, :140)
- Cephane ömrü normalde 15 sn. Ossuary yerleşik paketleri 600 sn (betik varsayılanı
  15 sn), miktarları 8/6/10 (betik varsayılanı 4). (`Prefabs/Araf/Rooms/Room_Ossuary.prefab:129`, :138, :422, :897; AP:19, :32)
- Toplanan cephane `AmmoPickupAmount` stat'ından geçer, yuvarlanır; pozitif temel
  miktar için en az 1 istenir. Kabul edilen miktarı envanter sınırlar. (AP:215, :217)
- Can `HealReceived` stat'ından geçer ve etkin azami cana kısılır. Sıradan kürede
  overheal kapalı; runtime yedek küre değeri 15 HP, genellikle yükle değiştirilir. (HO:26, :29, :164; `Player/PlayerHealth.cs:213`)
- **Ayrı kaynaklar:** dalga ödülü doğrudan küre çıkarır; kılıç hasadı doğrudan
  iyileştirir, ölüm gerektirmez. Bunlar normal düşüş zarına bağlı değildir.
  (`Combat/WaveSpawnDirector.cs:1386`; `Weapons/ExecutionerBladeWeapon.cs:472`, :506; `Weapons/BloodHarvestTracker.cs:24`)

## 4. Formulas

- **Can şansı:** `p = Stat(clamp(b + h + c + m + pity, min, max))`.
  b temel; h can düzeltmesi; c kritik; m yakın dövüş; Stat `OrbDropChance`.
  `pity = 0.08 × (f−4+1)` yalnız f≥4; f önceki başarısızlık sayısıdır.
  Orta can, normal ölüm, f=4 → 0.12+0.08=0.20. (HOM:174, :197, :202; CS:143, :150)
- **Beklenen kademe 1 canı:** yakın dövüşte `p × H × (1+e)`; H=10, e=0.50.
  Orta can, kritik/pity/perk yok: p=0.12+0.55=0.67 → 10.05 HP/ölüm.
  Aynı durumda normal silah ölümü 0.12×10=1.2 HP. Toplama kaybı hariçtir. (HOM:193, :217; CS:143, :149, :154, :156)
- **Kademe 2 yakın dövüş:** `p × 2 × H` = 0.67×2×20=26.8 HP.
  Bu, garantili mod değil; başarılı düşüşün iki küre vermesidir. (HOM:222; CS:155)
- **Alınan can:** `yeniHP = min(tavan, eskiHP + HealReceived(miktar))`.
  Azami 100, can 95, stat etkisiz, 10 HP küre → 100 HP; gerçek kazanç 5.
  (`Player/PlayerHealth.cs:213`, :221; CS:154)
- **Küre çekimi:** `v' = min(V, v+a×dt)`, yer değiştirme `v'×dt`.
  v=5, a=28, V=32, dt=0.1 sn → 7.8 m/sn ve 0.78 m. (HO:45, :48, :51, :315)
- **Cephane beklentisi:** seçilen tür fişekse normal öldürmede `0.35×2=0.7`;
  yakın dövüşte 6. Tür seçimi ve envanter sınırı toplam kazancı değiştirir. (EAD:44, :73; Gh:1140, :1143, :1145)

## 5. Edge Cases

- Havuz tükenince aktif ilk küre `Despawn` edilir ve doğrudan döndürülür; Despawn
  onu kuyruğa da ekler. Sonraki istek aynı aktif küreyi yeniden alabilir. (HOM:260, :276; HO:347)
- Sıfır/negatif iyileştirme yükü sıfır iyileştirme değil, 15 HP yedeği kullanır. (HO:26, :164)
- Perk son şansı 0.90 üstüne taşıyabilir; şans ≥1 ise zar kesin geçer. (HOM:202, :207)
- Çekimde duvar/çizgisel görüş kontrolü yoktur; iki pickup da geometriden geçebilir. (HO:317; AP:143)
- Geç dolan cephane, hiç eklenmese de paketi tüketir. Ölü oyuncu kontrolü cephane
  yolunda yoktur; can küresinde vardır. (AP:124, :238; HO:297)
- Küre sayısı istenen iyileşmeyi gösterir; gerçek kazanç tavanda daha düşük olabilir. (HO:341; `Player/PlayerHealth.cs:222`)
- Garantili can düşüşü pity'yi ne artırır ne sıfırlar; yönetici zarına uğramaz. (EHD:48)

## 6. Dependencies

- **Bağımlı olduğu:** `Oyuncu canı, overheal, ölüm`, `Oyuncu hareketi` (dash menzili), `Silah çekirdeği`
  (cephane envanteri), `Stat katmanı`, `Oyun hissi`, `Ses`. (HO:272, :282, :325, :334; AP:131, :215)
- **Buna bağımlı:** `Ghoul Stalker`, `Nişancı Göz`, `Kefaretçi` (ölüm düşüşleri),
  `Karşılaşma ve dalga direktörü` (garantili ödül), `Tekrarlı Arbalet` ve `Gotik Pompalı + Meat Hook`
  (rezerv besleme), `İnfazcı Kılıcı` (ayrı hasat ekonomisi), `Boss çerçevesi + Yargıç` (cephane ödülü).
  (`Combat/BasicEnemyAI.cs:1449`, `Combat/FlyingEyeAI.cs:1217`, `Combat/PenitentAI.cs:694`;
  `Combat/WaveSpawnDirector.cs:1372`; `Weapons/ExecutionerBladeWeapon.cs:503`; `Combat/AmmoRewardUtility.cs:23`)

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.
Runtime satırları prefab atanmaması nedeniyle betik değeridir; ayrı küre asset'i yoktur. (CS:141; HOM:149)

| Değer | Prefab / runtime | Önerilen aralık | Etkisi / kaynak |
|---|---|---|---|
| Havuz | 24 | 24–32 | Eşzamanlı küre; CS:142 |
| Temel şans | 0.12 | 0.10–0.14 | Silah getirisi; CS:143 |
| Düşük can eşiği / bonus | 0.30 / 0.18 | 0.25–0.35 / 0.15–0.21 | Acil kaynak; CS:144 |
| Yüksek can eşiği / ceza | 0.80 / 0.12 | 0.75–0.85 / 0.10–0.14 | Birikim; CS:146 |
| Kritik / yakın dövüş bonusu | 0.08 / 0.55 | 0.06–0.10 / 0.50–0.60 | Risk ödülü; CS:148 |
| Pity eşiği / adımı | 4 / 0.08 | 3–5 / 0.06–0.10 | Kurak seri; CS:150 |
| Şans alt/üst sınırı | 0/0.90 | 0–0.02 / 0.85–0.95 | Perk öncesi sınır; CS:152 |
| Standart / ağır can | 10/20 HP | 8–12 / 18–22 | Can ekonomisi; CS:154 |
| Standart melee ek küre | 0.50 | 0.40–0.60 | Çift küre sıklığı; CS:156 |
| Kademe Ghoul/Göz/Kefaretçi | 1/2/1 (betik 1) | 1–2 | Küre türü; Gh:1125, Eye:534, Pen:1861 |
| Garantili can / cephane | kapalı / kapalı | kapalı–açık | Zar atlama; Gh:1126, :1142; Eye:535, :551; Pen:1862, :1878 |
| Can/cephane doğuş yüksekliği | 0.8/0.6 m | 0.6–1 / 0.4–0.8 | Yere iniş; Gh:1127, :1141 |
| Cephane şansı | 0.35 | 0.30–0.40 | Normal ölüm; Gh:1140 |
| Silah fişek/ok | 2/6 | 2–3 / 5–7 | Normal miktar; Gh:1143 |
| Melee fişek/ok | 6/20 | 5–7 / 18–22 | Yakın dövüş getirisi; Gh:1145 |
| Küre menzili / dash çarpanı | runtime 6 m / 1.6 | 5–7 / 1.4–1.8 | Toplamaya erişim; HO:36 |
| Küre toplama yarıçapı | runtime 0.90 m | 0.8–1 | Temas toleransı; HO:42 |
| Küre ilk hız / ivme / tavan | runtime 5/28/32 | 4–6 / 24–32 / 28–36 | Çekim süresi; HO:45 |
| Küre ömrü / uyarı | runtime 10/3 sn | 8–12 / 2–4 | Kaynak tutma; HO:67 |
| Küre hover / zemin taraması | runtime 0.55/200 m | 0.45–0.65 / 160–220 | İniş ve erişim; HO:55, :73 |
| Küre overheal / tavan | runtime kapalı / 125 HP | kapalı–açık / 115–130 | Fazla can; HO:29 |
| Cephane menzil / toplama | 5.5/0.95 m | 5–6 / 0.85–1.05 | Erişim; AP:22; Ossuary prefab:130 |
| Cephane hız / ivme | 8/24 | 7–9 / 20–28 | Çekim süresi; AP:24; Ossuary prefab:132 |
| Cephane ömrü | runtime 15 sn; Ossuary 600 (betik 15) | 12–18 / 480–720 sn | Saklama; AP:32; Ossuary prefab:138 |
| Ossuary paket miktarları | 8/6/10 (betik 4) | 7–9 / 5–7 / 9–11 | Yerleşik kaynak; Ossuary prefab:129, :422, :897 |
| Cephane düşüş ivmesi / tavanı | 22/30 | 18–26 / 26–34 | Havadan iniş; AP:35 |

Tablodaki `Ossuary prefab` = `Prefabs/Araf/Rooms/Room_Ossuary.prefab`.
Kodda sabit (ayarlanamıyor): küre yatay fırlatma 1.2–2.5, yukarı 3.2–4.8 m/sn,
yerçekimi 14 m/sn² (HO:178, :238); ek küre saçılması 0.35 m (HOM:237);
garantili melee ek küre yüksekliği 0.2 m (EHD:55); cephane eşitlik ayrımı 0.5
(EAD:70); iki toplama hedefi oyuncunun 1 m üstüdür (HO:279; AP:132).

## 8. Acceptance Criteria

Normal, stat değiştiricileri etkisiz; rastgele koşullarda zar kontrol edilerek denenir.

- Can oranı 0.30, kritik/melee/pity yokken şans 0.30; oran 0.80 iken şans 0 olur. (HOM:180; CS:143)
- Orta canda dört başarısızlıktan sonraki normal istek şansı 0.20 olur. (HOM:197; CS:150)
- Başarılı Göz melee zarı iki adet 20 HP küre verir; Ghoul için ikinci küre ayrı %50 zardır. (HOM:222, :232; CS:155)
- Melee öldürme cephane zarına takılmaz; fişek seçilirse 6, ok seçilirse 20 çıkar. (EAD:44, :74; Gh:1145)
- Azami 100, can 95 iken standart küre toplama sonucu 100 HP olur. (`Player/PlayerHealth.cs:221`; CS:154)
- Canı tam oyuncu sıradan hover küresini çekmez; dash'te menzil 9.6 m olur. (HO:276, :285)
- Alınmayan küre 10 sn sonunda havuza döner; sıradan cephane 15 sn sonunda silinir. (HO:201; AP:116)
- Ossuary yerleşik paketleri 15 sn'de silinmez; ömürleri 600 sn'dir. (`Prefabs/Araf/Rooms/Room_Ossuary.prefab:138`; AP:116)

## Açık Konular

- **SORU:** Havuz tükenince aktif kürenin sıradaki istekte yeniden taşınması hata
  olarak ele alınacak mı? Aynı örnek kuyruğa eklenip aktif döndürülüyor. (HOM:260, :276)
- **SORU:** Kefaretçi kademe 1 kalsın mı? Ghoul ile aynı can küresini verir; Göz kademe 2'dir. (Pen:1861; Eye:534)
- **SORU:** Geç dolan envanterin paketi kayıpsız tutması mı bekleniyor? Kod boş kazançta da tüketir. (AP:238)
- **Çelişki:** vault manyetik ivmeyi katlanarak tanımlar (`documentation/retro-fps/HealthOrbAndDropSystem.md:117`);
  kod hızı doğrusal artırıp tavanda keser. (HO:315)
- **Çelişki:** vault düşüşü tek can kaynağı sayar (aynı not:101); kod dalga ödülü,
  doğrudan hasat ve sunak iyileşmesi de verir. (`Combat/WaveSpawnDirector.cs:1386`;
  `Weapons/ExecutionerBladeWeapon.cs:506`; `Run/Labyrinth/ArafRoom.cs:236`)
- **Çelişki:** vault sıfır GC vaat eder (aynı not:18); yönetici yokluğu/acil havuz
  üretimi nesne ve bileşen oluşturur. (HOM:24, :149, :271)
- **Çelişki:** oyun rastgeleliği seed'li olmalı (`documentation/retro-fps/RunRandomness.md:40`);
  düşüş ve ek küre zarları Unity random kullanır; bkz. [run-randomness.md](run-randomness.md). (HOM:206, :232; EAD:46, :70)
- **EKSİK:** düşüşlerde seed'li Loot akışı ve manyetik harekette duvar kontrolü yok. (HOM:206; EAD:46; HO:317; AP:143)
- **Kural sapması:** küre/cephane fizik taraması `Physics.Raycast` kullanır. (HO:182, :245; AP:180)
- **Kural sapması:** `AmmoPickup.Update → ResolvePlayer` referans yokken `GetComponent` çağırır. (AP:122, :87)
- **Kural sapması:** ölüm/ödül cephanesi prefab havuzu yerine primitive, bileşen ve
  biçimlendirilmiş ad üretir; küre de prefab yokken prosedüre döner. (AP:245; HOM:149)
- **Kural sapması:** dropper writable property açar; fırlatma, saçılma ve göğüs ofseti
  gibi oynanış değerleri kodda sabittir. (EHD:26; HO:178, :279; HOM:237)
