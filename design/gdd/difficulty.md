# Zorluk Ayarı (Difficulty)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Resources/Difficulty/DifficultyPresetTable.asset`,
> `DifficultyPreset_Easy.asset`, `DifficultyPreset_Normal.asset`, `DifficultyPreset_Hard.asset`;
> `Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity` (DDA).
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> `GD` = `Combat/Difficulty/GameDifficulty.cs`, `DDA` = `Combat/EncounterDifficultyModel.cs`,
> `WSD` = `Combat/WaveSpawnDirector.cs`; `G` = yukarıdaki Gauntlet sahnesi.
> `E` = `Resources/Difficulty/DifficultyPreset_Easy.asset`,
> `N` = `Resources/Difficulty/DifficultyPreset_Normal.asset`,
> `H` = `Resources/Difficulty/DifficultyPreset_Hard.asset`; E/N/H ortak satır gösterimidir.
> `Resources/`, `Prefabs/` yolları `Graduation Project/Assets/_Project/` altındadır.

## 1. Overview

Oyuncunun seçtiği Easy/Normal/Hard ayarı, hasar, düşman canı/hızı/saldırı aralığı,
saldırı jetonları ve dalga doğuş aralığını değiştirir. Normal çarpanları kimliktir.
(`Combat/Difficulty/DifficultyModifiers.cs:22`; E:15; N:15; H:15)
Ayrı DDA modeli karşılaşma içindeki can, alınan hasar ve ölüm geçmişini kullanır.
Seçilen seviye ile DDA birlikte çalışır. (DDA:102, :133; WSD:1006)
Bu belge kod ve asset incelemesidir; kabul koşulları oynanarak doğrulanmadı.

## 2. Player Fantasy

Oyuncu aynı savaş döngüsünün baskısını kendi seçer. Zorluk, elit ve Araf av
ölçeklerini kaldırmadan onlarla birleşir; Normal temel oyunu korur.
(`documentation/retro-fps/DifficultySystem.md:8`; depo kökü)

## 3. Detailed Rules

- **Seçim:** Easy=0, Normal=1, Hard=2. Menü seçilen indeksi ayar servisine gönderir.
  (`Core/Settings/DifficultySetting.cs:7`; `UI/Menu/Views/SettingsPanelView.cs:228`)
- Servis geçersiz enum'u reddeder, aynı seçimi yok sayar; değişiklikte ayarı yazar
  ve `Changed` yayınlar. (`Core/Settings/SettingsService.cs:121`, :168)
- Tercih anahtarı `difficulty`'dir. İlk açılış varsayılanı Normal; yüklenen geçersiz
  değer varsayılana döner. (`Core/Settings/UnitySettingsAdapters.cs:84`, :114;
  `Core/Settings/GameSettingsData.cs:77`, :100, :119)
- İlk Play Mode erişimi `Difficulty/DifficultyPresetTable` kaynağını yükler,
  ayar değişimine abone olur ve kayıtlı seviyeyi uygular. (GD:31)
- Tablo Easy/Normal/Hard asset'lerini eşler. Tablo yoksa uyarı + kimlik değerleri;
  tek preset yoksa sessiz kimlik dönüşü vardır. Seviye etiketi yine seçilen olarak
  kalır. (`Resources/Difficulty/DifficultyPresetTable.asset:15`; GD:57;
  `Combat/Difficulty/DifficultyPresetTable.cs:18`)

**Seçilen zorluk tablosu**; E/N/H:15–22. Çarpanların betik varsayılanı 1,
jeton ofsetlerinin 0'dır; Easy/Hard farklı değerleri asset override'ıdır.
(`Combat/Difficulty/DifficultyPreset.cs:11`, :23)

| Değer | Easy | Normal | Hard | Kaynak (E/N/H ayrı ayrı) |
|---|---|---|---|---|
| Oyuncunun aldığı hasar | 0.60 | 1 | 1.30 | E:15; N:15; H:15 |
| Düşman azami canı | 0.80 | 1 | 1.20 | E:16; N:16; H:16 |
| Düşman hareket hızı | 0.90 | 1 | 1.10 | E:17; N:17; H:17 |
| Düşman saldırı beklemesi | 1.30 | 1 | 0.85 | E:18; N:18; H:18 |
| Melee jeton ofseti | −1 | 0 | +1 | E:19; N:19; H:19 |
| Slam jeton ofseti | 0 | 0 | 0 | E:20; N:20; H:20 |
| RangedHeavy jeton ofseti | −1 | 0 | +1 | E:21; N:21; H:21 |
| Dalga doğuş aralığı | 1.25 | 1 | 0.85 | E:22; N:22; H:22 |

- **Oyuncu hasarı:** dash ve parry reddinden sonra `DamageTaken` stat'ı ve zorluk
  çarpılır. Savuşturulamaz hasar da dash dokunulmazlığına uyar.
  (`Player/PlayerHealth.cs:147`, :154, :160, :185)
- Düşman taban hasarı bu preset ile yeniden yazılmaz; oyuncunun aldığı hasar
  değişir. Ghoul, Göz ve Kefaretçi hasarı kendi elit ölçeğini kullanır.
  (`Combat/BasicEnemyAI.cs:231`; `Combat/FlyingEyeAI.cs:335`; `Combat/PenitentAI.cs:760`; `Player/PlayerHealth.cs:160`)
- **Düşman zamanı:** Ghoul/Göz/Kefaretçi doğuşta zorluğu önbelleğe alır.
  Ayar değişikliği canlı düşmanların can/hız/bekleme değerlerini hemen yenilemez.
  (`Combat/BasicEnemyAI.cs:242`, :394, :1570; `Combat/FlyingEyeAI.cs:317`, :455, :1284; `Combat/PenitentAI.cs:765`, :783)
- Ghoul/Göz beklemesi av profili × seçilen zorlukla birleşir. Kefaretçi saldırı
  döngüsüne yalnız seçilen zorluk bekleme ölçeği aktarılır.
  (`Combat/BasicEnemyAI.cs:238`; `Combat/FlyingEyeAI.cs:311`; `Combat/PenitentAI.cs:772`)
- **Anlık etkiler:** oyuncunun hasar okuması ve jeton ofsetleri yeni ayarı kullanır.
  Kullanımdaki saldırı jetonları iptal edilmez; kapasite doluysa yeni istek bekler.
  (GD:63; `Player/PlayerHealth.cs:160`; `Combat/EnemyAttackTokens.cs:48`)
- Doğuş yeni aralığı hesaplar; zaten planlanan `NextTime` geriye dönük değişmez.
  Yeni yayın veya sıralı akış başlangıcında yeniden hesaplanır. (WSD:1006, :1024, :1060)
- **DDA açık:** Gauntlet'te can oranı <0.35 ise aralık ×1.5; en az bir önceki
  karşılaşma ölümü varsa ayrıca ×1.2. Ölüm sayısı arttıkça çarpan katlanmaz.
  (G:23434, :23435, :23436, :23437; DDA:133)
- Rahat dalga: bitiş canı ≥0.80 ve dalga hasarı/azami can ≤0.25.
  Bonus +1 artar, en fazla 3 olur. Düşük can bonusu sıfırlar; ara sonuç 1 azaltır.
  (G:23438, :23439, :23440, :23441; DDA:110, :114, :122)
- Bonus sonraki dalganın en kalabalık geçerli grubuna eklenir; eşitlikte ilk grup
  seçilir. Bu adet eklemesidir; tehdit bütçesini büyütmez. (WSD:900, :906, :1106)
- Yeni karşılaşma tüm geçmişi sıfırlar. Retry ölüm sayısını artırır, bonusu ve
  hasar birikimini sıfırlar; ölüm merhameti korunur. (DDA:74, :92; WSD:806, :1469)
- DDA `OnDamageTaken` miktarını kaydeder; iyileşme bunu geri almaz. Ön bekleme ve
  cooldown sırasında hasar kaydedilebilir; yeni dalga başlangıcı birikimi sıfırlar.
  (`Player/PlayerHealth.cs:175`; WSD:887, :917, :1429; DDA:86)

## 4. Formulas

- **Alınan hasar:** `D = DamageTakenStat(d) × z`; d ham hasar, z preset çarpanı.
  Stat etkisiz ve d=20 iken Easy/Normal/Hard → 12/20/26 hasar.
  (`Player/PlayerHealth.cs:160`; E:15; N:15; H:15)
- **Düşman canı:** `HP = b × e × z`; b prefab canı, e elit, z zorluk can çarpanı.
  Ghoul b=150, elit etkisiz: 120/150/180 HP. (`Combat/BasicEnemyAI.cs:232`;
  `Prefabs/Enemies/Enemy_Ghoul_Stalker.prefab:1031`; E:16; N:16; H:16)
- **Hız:** `v = b × e × a × z`; a av hızı. Göz b=3.8, e=a=1:
  Easy/Normal/Hard → 3.42/3.8/4.18 m/sn. Ghoul flank hızında e kullanılmaz.
  (`Combat/FlyingEyeAI.cs:309`; `Prefabs/Enemies/Enemy_FlyingEye_Watcher.prefab:394`;
  `Combat/BasicEnemyAI.cs:236`; E:17; N:17; H:17)
- **Jeton:** `C = max(1, (L>0 ? L : B)+O)`; L çağıranın limiti, B kanal tabanı,
  O ofset. Melee L=3 → Easy/Normal/Hard 2/3/4 kapasite.
  (`Combat/EnemyAttackTokens.cs:35`; E:19; N:19; H:19)
- **Kefaretçi beklemesi:** `t = max(0, b × z × (1+j×r))`; b taban bekleme,
  z zorluk, j jitter ayarı, r örneklenen jitter. b=3.5 sn, j=0.2, r=0,
  Normal z=1 → 3.5 sn; Hard z=0.85 → 2.975 sn. (`Combat/PenitentAttackLoop.cs:209`;
  `Prefabs/Enemies/Enemy_Penitent_Kefaretci.prefab:1740`; N:18; H:18)
- **DDA aralığı:** `M = (h<0.35 ? 1.5 : 1) × (ölüm>0 ? 1.2 : 1)`.
  h can oranı. %30 can ve üç ölüm → 1.8; bir ölümde de 1.8. (DDA:133; G:23435)
- **Doğuş:** `I' = I × M × Z`; I grup aralığı, M DDA, Z preset aralığı.
  Crypt ilk grup 2.5 sn; düşük can, önceki ölüm, Normal → 4.5 sn;
  Hard → 2.5×1.8×0.85=3.825 sn. (WSD:1006;
  `Data/Waves/WaveSet_Gauntlet_R1_Crypt.asset:31`; G:23436, :23437; N:22; H:22)
- **Bonus:** rahat dalga `min(3, b+1)`, düşük can 0, diğer `max(0,b−1)`.
  b=2, bitiş canı %90, hasar 20/100 → sonraki bonus 3 düşman. (DDA:108, :110, :122; G:23438)

## 5. Edge Cases

- Koşu ortasında ayar değişikliği, yeni hasar ve doğuşu değiştirirken mevcut
  düşmanların eski stat'larını bırakır. Aynı arenada iki preset kuşağı olabilir.
  (GD:52; `Combat/BasicEnemyAI.cs:242`; WSD:1008)
- Varsayılan struct `DifficultyModifiers` kimliktir; `default(GameSettingsData)`
  ise enum sıfırı nedeniyle Easy'dir. İlk açılışın `Defaults()` yolu farklıdır.
  (`Combat/Difficulty/DifficultyModifiers.cs:40`; `Core/Settings/GameSettingsData.cs:34`, :77, :100)
- NaN/Infinity çarpan 1 olur, negatif 0'a kısılır. Runtime'da 0 geçerlidir;
  editor `OnValidate` sınırları ikinci runtime kontrolü değildir.
  (`Combat/Difficulty/DifficultyModifiers.cs:62`; `Combat/Difficulty/DifficultyPreset.cs:38`)
- DDA hasarı net can kaybı değildir; ölümcül vuruşta kalan candan fazla hasar da
  kayda girebilir. (`Player/PlayerHealth.cs:160`, :175; DDA:86)
- DDA kapalıysa bonus 0, aralık çarpanı 1 döner. (DDA:104, :129, :135)

## 6. Dependencies

- **Bağımlı olduğu:** `Menü, pause, ayarlar, dil` (ayarlar kalıcılığı), `Oyuncu canı, overheal, ölüm` ve `Karşılaşma ve dalga direktörü` (DDA ölçümü). (`UI/Menu/Views/SettingsPanelView.cs:228`; GD:37; WSD:1429)
- **Buna bağımlı:** `Menü, pause, ayarlar, dil`, `Oyuncu canı, overheal, ölüm`, `Ghoul Stalker`, `Nişancı Göz`, `Kefaretçi`,
  `Düşman YZ çekirdeği` (saldırı jetonları), `Karşılaşma ve dalga direktörü`, `Araf labirenti` (arena dalgası ve boşluk düşüşü).
  (`Player/PlayerHealth.cs:160`; `Player/PlayerHealth.cs:189`; `Combat/BasicEnemyAI.cs:245`; `Combat/FlyingEyeAI.cs:320`;
  `Combat/PenitentAI.cs:768`; GD:66; WSD:1008)
- **Birleştiği:** `Stat katmanı` ve `Araf labirenti`; seçilen çarpanlar bu katmanların
  ilgili etkileriyle birlikte uygulanır. (`Player/PlayerHealth.cs:160`; `Combat/BasicEnemyAI.cs:233`, :238)

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.
Preset satırları Easy/Normal/Hard sırasındadır. Normal kimlik referansıdır;
betik varsayılanı tüm çarpanlarda 1, tüm ofsetlerde 0. (`Combat/Difficulty/DifficultyPreset.cs:11`)

| Değer | Asset / sahne | Önerilen aralık (E/N/H) | Etkisi / kaynak |
|---|---|---|---|
| Alınan hasar | 0.60/1/1.30 (betik 1) | 0.55–0.65 / 1 / 1.20–1.40 | Hata bedeli; E/N/H:15 |
| Düşman canı | 0.80/1/1.20 (betik 1) | 0.75–0.85 / 1 / 1.15–1.25 | Öldürme süresi; E/N/H:16 |
| Düşman hızı | 0.90/1/1.10 (betik 1) | 0.85–0.95 / 1 / 1.05–1.15 | Takip baskısı; E/N/H:17 |
| Saldırı beklemesi | 1.30/1/0.85 (betik 1) | 1.20–1.40 / 1 / 0.80–0.90 | Saldırı sıklığı; E/N/H:18 |
| Melee ofseti | −1/0/+1 (betik 0) | −1–0 / 0 / 0–1 | Yakın saldırı sayısı; E/N/H:19 |
| Slam ofseti | 0/0/0 | 0 / 0 / 0–1 | Slam çakışması; E/N/H:20 |
| RangedHeavy ofseti | −1/0/+1 (betik 0) | −1–0 / 0 / 0–1 | Ağır mermi baskısı; E/N/H:21 |
| Doğuş aralığı | 1.25/1/0.85 (betik 1) | 1.15–1.35 / 1 / 0.80–0.90 | Düşman gelişi; E/N/H:22 |
| DDA etkin | açık | kapalı–açık | Uyarlama; G:23434 |
| DDA düşük can eşiği | 0.35 | 0.30–0.40 | Yardımın başlama anı; G:23435 |
| DDA düşük can çarpanı | 1.5 | 1.3–1.7 | Doğuşu seyreltme; G:23436 |
| DDA ölüm sonrası çarpanı | 1.2 | 1.1–1.3 | Retry yardımı; G:23437 |
| Rahat can eşiği | 0.80 | 0.75–0.85 | Ek düşman kararı; G:23438 |
| Rahat hasar oranı | 0.25 | 0.20–0.30 | Rahatlığın ölçümü; G:23439 |
| Bonus artışı / tavanı | 1/3 | 0–1 / 2–4 | Sonraki dalga adedi; G:23440 |

Kodda sabit (ayarlanamıyor): Melee/Slam/RangedHeavy kanal tabanı 2/1/2 ve asgari
kapasite 1 (`Combat/EnemyAttackTokens.cs:8`, :38); ara DDA sonuçta bonus −1 (DDA:122).
Editor can/doğuş aralığı asgari çarpanı 0.05'tir; diğer çarpanlar en az 0'dır.
(`Combat/Difficulty/DifficultyPreset.cs:40-44`)

## 8. Acceptance Criteria

Normal, perk/elit/av etkisi yok; aksi yazılan karşılaştırmalar belirtilen preset'tedir.

- İlk kayıt yokken ayar Normal olur; enum değeri 1'dir. (`Core/Settings/GameSettingsData.cs:77`; `Core/Settings/DifficultySetting.cs:9`)
- Engellenmeyen 20 ham hasar Normal'de 20, Easy'de 12, Hard'da 26 can götürür. (`Player/PlayerHealth.cs:160`; E/N/H:15)
- Yeni Ghoul Normal'de 150 HP, Hard'da 180 HP doğar. (`Combat/BasicEnemyAI.cs:232`; `Prefabs/Enemies/Enemy_Ghoul_Stalker.prefab:1031`; N/H:16)
- Varsayılan kanal limitleri Normal'de 2/1/2; Easy'de 1/1/1; Hard'da 3/1/3'tür. (`Combat/EnemyAttackTokens.cs:8`, :38; E/N/H:19)
- DDA'da can oranı 0.35 iken düşük can çarpanı yok; 0.34 iken 1.5'tir. (DDA:138; G:23435)
- Bir ve üç ölümde ölüm çarpanı aynı 1.2'dir; düşük canla toplam 1.8 olur. (DDA:139; G:23437)
- Can %80, hasar oranı %25 iken rahat dalga sayılır; bonus 2'den 3'e çıkar, 3'ü aşmaz. (DDA:110; G:23438)
- Retry bonusu 0'a indirir; yeni karşılaşma ölüm sayısını da 0 yapar. (DDA:74, :92)
- Tablo/preset yoksa tüm çarpanlar 1 ve ofsetler 0 olur. (GD:60; `Combat/Difficulty/DifficultyPresetTable.cs:22`)

## Açık Konular

- **SORU:** Canlı düşmanların eski preset'i koruması amaçlı mı? Menü değişikliği
  oyuncu hasarına hemen, düşman stat'larına sonraki doğuşta yansır. (GD:52; `Combat/BasicEnemyAI.cs:242`)
- **SORU:** Rahat dalganın bonusu tehdit yerine adet olarak kalsın mı? En kalabalık
  grubun türü, eklenen baskının maliyetini belirler. (WSD:900, :1106)
- **SORU:** Kefaretçi av profili saldırı beklemesini kullanmalı mı? Şu an yalnız
  seçilen zorluk ve kendi jitter'ı etkilidir; bkz. [kefaretci.md](kefaretci.md). (`Combat/PenitentAI.cs:772`; `Combat/PenitentAttackLoop.cs:209`)
- **SORU:** `Boss çerçevesi + Yargıç` can/hız/saldırı süreleri seçilen zorluğa göre ölçeklenmeli mi? Kod düşman zorluk çarpanlarını Yargıç'a uygulamıyor; bkz. [judge-boss.md](judge-boss.md). (`Combat/Boss/JudgeBossAI.cs:186`, `Combat/Boss/JudgeBossAI.cs:373`)
- **Çelişki:** vault beklemeyi taban × av profili × zorluk diye geneller
  (`documentation/retro-fps/DifficultySystem.md:31`); Kefaretçi profil beklemesini
  döngüye aktarmaz. (`Combat/PenitentAI.cs:772`; `Combat/PenitentAttackLoop.cs:209`)
- **EKSİK:** Kefaretçi için bu belgelenen profil bekleme birleşimi yok;
  hareket profilinin uygulanması ayrı yoldadır. (`Combat/PenitentAI.cs:370`, :772)
- **Kural sapması:** kanal tabanları ve DDA bonus azaltımı oynanış sabitleridir;
  Inspector/asset üzerinden ayarlanmaz. (`Combat/EnemyAttackTokens.cs:8`; DDA:122)
- **Kural sapması:** vault sıcak yolu yalnız önbellek okuması sayar
  (`documentation/retro-fps/DifficultySystem.md:39`); ilk erişim sıcak yola denk
  gelirse Resources/ayar başlatımı çalışır. Bu risk önceden başlatmaya bağlıdır. (GD:21, :31)
