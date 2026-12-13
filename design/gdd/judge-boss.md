# Boss Çerçevesi ve Yargıç (Boss Framework / The Judge)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Data/Boss/JudgeBossConfig.asset`,
> `Prefabs/Enemies/Boss_Judge.prefab`, `Prefabs/Enemies/Sword_Judge.prefab`,
> `Prefabs/Enemies/Judge_ArenaAmmoCache.prefab`; sahne: `Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity`.
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> `Data/`, `Prefabs/`, `Resources/` yollarının kökü `Graduation Project/Assets/_Project/`;
> `documentation/` ve `Graduation Project/` yollarının kökü proje dizinidir.

## 1. Overview

Karşılaşma, arena girişi, iki ayrı can havuzu, saldırı döngüsü, cephane ikmali ve
Araf dönüşünden oluşur. `BossEncounter` karşılaşmayı; `JudgeBossLoop` kararları;
`JudgeBossAI` hareket ve hasarı yürütür. (`Combat/Boss/BossEncounter.cs:98`, `Combat/Boss/JudgeBossLoop.cs:419`, `Combat/Boss/JudgeBossAI.cs:318`)
Gauntlet'te boss, trigger ve cephane noktaları bağlıdır. Bu belge statik incelemedir;
oynanış, fizik ve zamanlamalar Play Mode'da doğrulanmadı. (`Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity:47685`)

## 2. Player Fantasy

Oyuncu uzaktaki kılıç baskısını savuşturur, ardından yaklaşan Yargıç'ın açıklarını
kullanır. Doğru karşılık boss'u sersemletir ve cephane fırsatı açar.
(`documentation/retro-fps/JudgeBossPrototype.md:34`, `documentation/retro-fps/JudgeBossPrototype.md:54`, `documentation/retro-fps/JudgeBossPrototype.md:62`)

## 3. Detailed Rules

- **Başlangıç:** yaşayan oyuncu arena trigger'ına girince başlar; içeride doğan oyuncu
  bounds kontrolüyle de algılanır. Checkpoint kaydedilir, retry kaydı açılır, atanmış
  bariyerler ve ikmal etkinleşir. (`Combat/Boss/BossEncounter.cs:71`, `Combat/Boss/BossEncounter.cs:87`, `Combat/Boss/BossEncounter.cs:98`)
- **Fazlar:** Dormant → Trial → Transition → Execution → Kneeling → Dead.
  Trial veya Execution canının tükenmesi sonraki fazı başlatır. (`Combat/Boss/JudgeBossLoop.cs:6`, `Combat/Boss/JudgeBossLoop.cs:396`)
- **Can:** Trial 4500, Execution 5500; ikinci havuz yeni ve tam açılır. Taşan hasar
  ikinci havuza aktarılmaz. (`Data/Boss/JudgeBossConfig.asset:75`, `Combat/Boss/JudgeBossAI.cs:531`, `Combat/Boss/JudgeBossAI.cs:782`)
- **Trial hareketi:** arena tabanı üzerinde 4.5 m hover; 12 m tercih edilen mesafeye
  yaklaşır/uzaklaşır, 0.8 m toleransta durur. (`Combat/Boss/JudgeBossAI.cs:369`, `Combat/Boss/JudgeBossAI.cs:397`, `Data/Boss/JudgeBossConfig.asset:77`, `Data/Boss/JudgeBossConfig.asset:85`, `Prefabs/Enemies/Boss_Judge.prefab:3972`)
- **Saldırı döngüsü:** Idle → Windup → Active → Recover → Idle. Kabul edilen stun
  mevcut saldırıyı keser. (`Combat/Boss/JudgeBossLoop.cs:380`, `Combat/Boss/JudgeBossLoop.cs:498`)
- **Trial seçimi:** Verdict/Volley/Guillotine/Scale ağırlıklı seçilir. Scale yalnız
  mesafe ≤14 m ise adaydır; normal seçim önceki saldırıyı eler. Görüş kapalıysa
  doğrudan Guillotine seçilir ve tekrar yasağı aşılır. (`Combat/Boss/JudgeBossLoop.cs:629`, `Combat/Boss/JudgeBossLoop.cs:656`, `Data/Boss/JudgeBossConfig.asset:60`)
- **Verdict:** tek kılıç, fırlatma anındaki oyuncu göğüs konumuna nişan alır.
  **Volley:** yatay hatta dizilen kılıçlar oyuncunun yatay yönü çevresine yayılır;
  hattın yüksekliği oyuncunun altındaki zemini izler. (`Combat/Boss/JudgeBossAI.cs:592`, `Combat/Boss/JudgeBossAI.cs:600`, `Combat/Boss/JudgeBossAI.cs:866`)
- **Guillotine:** her darbe kendi uygulanma anında oyuncu konumunu kilitler; düşüş
  gecikmesinden sonra işaretli silindirde bir kez hasar verir. Dikey sınır oyuncu
  Transform konumuyla sınanır. (`Combat/Boss/JudgeBossAI.cs:614`, `Combat/Boss/JudgeGuillotineStrike.cs:100`)
- **Scale:** hazırlık kolu zararsızdır. Hazırlanan dünya açısından hızlanarak döner;
  boss XZ'sini izler, örneklenen zemin yüksekliğini korur, tekrar vurabilir.
  (`Combat/Boss/JudgeScaleSweep.cs:47`, `Combat/Boss/JudgeScaleSweep.cs:115`, `Combat/Boss/JudgeScaleSweep.cs:154`)
- **Repulse:** yalnız Trial. Mesafe <6 m iken yakınlık birikir; dışarıda aynı hızla
  azalır. 1.2 sn dolunca, cooldown bittiyse ilk Idle anında öncelikle seçilir;
  ilk engage beklemesini de kesebilir. (`Combat/Boss/JudgeBossLoop.cs:427`, `Combat/Boss/JudgeBossLoop.cs:541`, `Data/Boss/JudgeBossConfig.asset:29`)
- Repulse, zemin ile boss pivotu +3 m arasında ve 7.5 m yarıçapta 20 taban hasar
  uygular; yatay 16, yukarı 3 m/sn itki ister. (`Combat/Boss/JudgeBossAI.cs:678`, `Data/Boss/JudgeBossConfig.asset:34`)
- **Execution hareketi:** Idle/Recover sırasında >4.2 m (`ReapRange × 0.7`) mesafede yaklaşır
  veya <2.2 m ayrılık mesafesini korumak için geri çekilir. Boss/oyuncu altındaki yüksek zemini izler;
  uygun alçak engelde önce yükselir. Hareket CharacterController ile çözülür.
  (`Combat/Boss/JudgeBossAI.cs:375`, `Combat/Boss/JudgeBossAI.cs:400`, `Combat/Boss/JudgeBossAI.cs:418`, `Data/Boss/JudgeBossConfig.asset:54`, `Data/Boss/JudgeBossConfig.asset:97`, `Prefabs/Enemies/Boss_Judge.prefab:3973`)
- **Execution seçimi:** mesafe >9 m ve yol açıksa Thrust; önceki saldırı Thrust ise
  aday yoktur. Yol kapalıysa Guillotine zorlanır. Yakında Reap/ExecutionStrike;
  can oranı <0.5 veya yol kapalıysa Guillotine havuza eklenir.
  (`Combat/Boss/JudgeBossLoop.cs:626`, `Combat/Boss/JudgeBossLoop.cs:671`, `Data/Boss/JudgeBossConfig.asset:61`)
- **Watchdog:** Execution Idle toplamı 4 sn'ye varınca Guillotine zorlanır;
  stun/toparlanma bu sayaca dahil değildir. (`Combat/Boss/JudgeBossLoop.cs:435`, `Combat/Boss/JudgeBossLoop.cs:598`, `Data/Boss/JudgeBossConfig.asset:81`)
- **Reap:** Active süresinin ortasında yatay menzil ve koni sınanır; dikey mesafe
  sınaması yoktur. (`Combat/Boss/JudgeBossAI.cs:327`, `Combat/Boss/JudgeBossAI.cs:713`, `Prefabs/Enemies/Boss_Judge.prefab:3981`)
- **ExecutionStrike:** öndeki küre sorgusu hasar verir; şok hattı çember kenarından
  çıkar. Çember hasarı başarılıysa aynı hattın oyuncu hasarı kapanır. Hat engel veya
  yol sınırında durur, aksi halde bir kez vurur. (`Combat/Boss/JudgeBossAI.cs:636`, `Combat/Boss/JudgeShockLine.cs:99`)
- **Thrust:** yön uygulama anında kilitlenir; yol bütçesi ve oyuncuya durma mesafesi
  ilerlemeyi sınırlar. İlerleme dursa da Active boyunca isabet sorgusu sürer.
  (`Combat/Boss/JudgeBossAI.cs:589`, `Combat/Boss/JudgeBossAI.cs:386`, `Combat/Boss/JudgeBossAI.cs:450`)
- **Savuşturma:** Verdict, Volley, Reap, Thrust savuşturulabilir. Guillotine, Scale,
  ExecutionStrike/şok hattı ve Repulse savuşturulamaz; dash dokunulmazlığı korunur.
  (`Combat/Boss/JudgeBossLoop.cs:687`, `Combat/Boss/JudgeBossAI.cs:666`, `Combat/Boss/JudgeBossAI.cs:691`, `Combat/Boss/JudgeScaleSweep.cs:147`, `Combat/Boss/JudgeGuillotineStrike.cs:130`, `Combat/Boss/JudgeShockLine.cs:122`, `Player/PlayerHealth.cs:185`)
- Q/orta fare `Karşı Hüküm` darbesi mermiyi yansıtır; normal kılıç savuruşu mermiyi keser.
  (`Player/PlayerParryController.cs:108`, `Player/PlayerParryController.cs:131`, `Weapons/ExecutionerBladeWeapon.cs:322`)
- **Stun:** boss yakın dövüş hasarı sırasında eşzamanlı parry veya bu boss'un kendi
  yansıtılan kılıcının kendi hiyerarşisine çarpması kabul edilir. Diğer kaynaklar,
  mevcut stun ve bağışıklık reddeder. Kabul, cephane isteği ve alçalma başlatır.
  (`Combat/Boss/JudgeBossAI.cs:544`, `Combat/Boss/JudgeBossAI.cs:551`, `Combat/Boss/JudgeBossLoop.cs:380`, `Combat/Boss/JudgeBossAI.cs:801`)
- Stun bitince 6 sn bağışıklık başlar; normal Idle boşluğu eşzamanlı işler.
  (`Combat/Boss/JudgeBossLoop.cs:463`, `Data/Boss/JudgeBossConfig.asset:67`)
- **Transition:** 3 sn hasar almaz; tehlikeler/kılıçlar temizlenir, cephane istenir,
  halka gizlenir, büyük kılıç açılır ve oyuncu itilir. Kanca/lunge önce durdurulur;
  dash/slam itkiyi erteler, geçiş bitince bekleyen geçiş itkisi silinir.
  (`Combat/Boss/JudgeBossLoop.cs:358`, `Combat/Boss/JudgeBossAI.cs:764`, `Combat/Boss/JudgeBossAI.cs:821`, `Data/Boss/JudgeBossConfig.asset:66`)
- **Last Word:** Execution canı <%25 ve mesafe ≤9 m ise Reap → Reap → ExecutionStrike.
  Zincirden sonraki seçim normaldir; kesilen zincir de bu seçimi tüketir.
  (`Combat/Boss/JudgeBossLoop.cs:608`, `Combat/Boss/JudgeBossLoop.cs:521`, `Data/Boss/JudgeBossConfig.asset:63`)
- **Kneeling:** tehlikeler/kılıçlar ve telgraf kapanır. 0.6 sn korumadan sonraki ek
  `TakeDamage` olayı öldürür; özel silah/girdi gerekmez. (`Combat/Boss/JudgeBossAI.cs:524`, `Combat/Boss/JudgeBossAI.cs:786`, `Data/Boss/JudgeBossConfig.asset:52`)
- **Zafer:** collider/render kapanır, ölüm geri bildirimi ve olayları yayınlanır;
  ikmal/bariyerler kapanır, retry bırakılır. Run yoksa veya Tower fazındaysa ve
  oyuncu ölmemişse kat temizlendi olayı yayınlanır. (`Combat/Boss/JudgeBossAI.cs:987`, `Combat/Boss/BossEncounter.cs:128`)
- **İkmal:** ilk paket ilk dağıtımda gelir; paket kaybolduktan/toplandıktan sonra
  18 sn dolum başlar. Paket ömrü sınırsızdır. Ödül düşük envanter doluluk oranını
  seçer; eşitlikte rastgele seçer. Güvenli yer bulunamazsa ödül üretilmez.
  (`Combat/Boss/ArenaAmmoCache.cs:43`, `Combat/AmmoRewardUtility.cs:10`, `Combat/Boss/ArenaAmmoRewards.cs:65`, `Prefabs/Enemies/Judge_ArenaAmmoCache.prefab:51`)
- **Araf dönüşü:** oyuncu checkpoint'te dirilir, boss/ikmal sıfırlanır; 2.5 sn retry
  ısınmasından sonra engage olur. Ayrı engage gecikmesi tekrar işler.
  (`Combat/Boss/BossEncounter.cs:143`, `Combat/Boss/BossEncounter.cs:155`, `Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity:47695`, `Combat/Boss/JudgeBossLoop.cs:369`)

## 4. Formulas

- **Faz canı:** `H' = max(0, H − max(0, D))`; H mevcut can, D gelen hasar.
  Trial'da 4500 − 100 = 4400. (`Combat/Boss/JudgeBossAI.cs:531`, `Data/Boss/JudgeBossConfig.asset:75`)
- **Seçim:** `P = w / Σw`; w uygun saldırı ağırlığı. İlk görünür Trial seçiminde
  Scale uygunsa Verdict: 3/(3+2+2+1.5) ≈ %35.29. Sonraki seçim önceki saldırıyı eler.
  (`Combat/Boss/JudgeBossLoop.cs:636`, `Data/Boss/JudgeBossConfig.asset:68`)
- **Volley:** `aᵢ = (i/(n−1)−0.5) × yay`; i sıfırdan başlayan sıra, n kılıç sayısı.
  n=5, yay=50° → −25, −12.5, 0, 12.5, 25°. (`Combat/Boss/JudgeBossAI.cs:604`, `Data/Boss/JudgeBossConfig.asset:88`)
- **Yansıma:** `v'=v×1.7`, `D'=D×2.5`; v fırlatma hızı, D taban hasar.
  26 → 44.2 m/sn, 20 → 50 hasar. (`Combat/EnemyProjectile.cs:275`, `Combat/Boss/JudgeBossAI.cs:916`, `Data/Boss/JudgeBossConfig.asset:86`, `Prefabs/Player/Player.prefab:958`)
- **Guillotine isabeti:** `tᵢ = hazırlık + i×aralık + düşüş`; i darbe sırası.
  Hazırlık başlangıcından 0.5+i×0.45+0.9 → 1.4 / 1.85 / 2.3 sn.
  (`Combat/Boss/JudgeBossLoop.cs:502`, `Combat/Boss/JudgeBossLoop.cs:509`, `Combat/Boss/JudgeGuillotineStrike.cs:107`, `Data/Boss/JudgeBossConfig.asset:22`, `Data/Boss/JudgeBossConfig.asset:92`)
- **Alınan hasar:** `D = Stat(DamageTaken, taban) × zorluk`; etkisiz statlarla
  Normal'de kılıç 20×1=20 hasar. (`Player/PlayerHealth.cs:160`, `Player/PlayerHealth.cs:189`, `Resources/Difficulty/DifficultyPreset_Normal.asset:15`, `Data/Boss/JudgeBossConfig.asset:87`)

## 5. Edge Cases

- Kneeling dalı hasar miktarı kırpılmadan önce çalışır; koruma bitince sıfır/negatif
  hasar olayı da bitirir. (`Combat/Boss/JudgeBossAI.cs:524`)
- Stun bağışıklığında başarılı parry hasarı engelleyebilir; stun kabul edilmezse
  cephane ödülü istenmez. (`Player/PlayerHealth.cs:154`, `Combat/Boss/JudgeBossLoop.cs:382`, `Combat/Boss/JudgeBossAI.cs:804`)
- Saldırı kesilmesi Scale'i kapatır; önceden çıkan Guillotine/hat/kılıçlar saldırı
  sonlandırmada topluca silinmez. Faz/reset temizliği ayrıdır. (`Combat/Boss/JudgeBossAI.cs:752`, `Combat/Boss/JudgeBossAI.cs:770`, `Combat/Boss/JudgeBossAI.cs:923`)
- Dolu erişilebilirlik tamponu yolu kapalı sayar; dolu kılıç tamponu ve meşgul
  hazard örnekleri üretimi atlar. Config yoksa AI kapanır. (`Combat/Boss/JudgeBossAI.cs:462`, `Combat/Boss/JudgeBossAI.cs:618`, `Combat/Boss/JudgeBossAI.cs:643`, `Combat/Boss/JudgeBossAI.cs:892`, `Combat/Boss/JudgeBossAI.cs:911`, `Combat/Boss/JudgeBossAI.cs:188`)
- Boss can/hız/süreleri config'ten doğrudan okunur; düşman zorluk çarpanları bu
  yollara uygulanmaz. Oyuncuya hasar zorluktan geçer. (`Combat/Boss/JudgeBossAI.cs:186`, `Combat/Boss/JudgeBossAI.cs:373`, `Combat/Boss/JudgeBossConfig.cs:485`, `Player/PlayerHealth.cs:189`)

## 6. Dependencies

- **Bağımlı olduğu:** `Dövüş çekirdeği`, `Oyuncu canı, overheal, ölüm`, `Oyuncu hareketi`, `Karşı Hüküm`,
  `Silah çekirdeği`, `Can küresi ve cephane düşüşü`, `Oyun hissi`, `Ses`, `Araf labirenti`; hasar, itki, ikmal ve retry.
  (`Combat/Boss/JudgeBossAI.cs:12`, `Combat/Boss/BossEncounter.cs:115`, `Combat/AmmoRewardUtility.cs:23`, `Combat/Boss/JudgeBossAI.cs:534`, `Combat/Boss/JudgeBossAI.cs:1001`)
- **Buna bağımlı:** `Koşu yapısı` (kat temizleme ve checkpoint), `Aile boss'ları` (mevcut boss uygulaması),
  `Koşu özeti, zafer ekranı, jenerik` (boss sonu özet tetiği), `İnfazcı Kılıcı` (Blood Harvest için stun durumu),
  `Karşı Hüküm` (savuşturulabilir saldırılar), `Atmosfer ve retro render`, `HUD` (faz canı).
  (`Combat/Boss/JudgeBossAI.cs:149`, `Combat/Boss/JudgeBossAI.cs:782`, `Combat/Boss/BossEncounter.cs:128`)

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.
Tabloda `/` ile verilen aralıklar aynı sıradaki değerler içindir.

| Değer | Prefab / asset | Önerilen aralık | Etkisi / kaynak |
|---|---|---|---|
| Trial / Execution canı | 4500 / 5500 | 4000–5000 / 5000–6000 | Faz uzunluğu; `Data/Boss/JudgeBossConfig.asset:75` |
| Verdict hazırlık/aktif/toparlanma | 0.6/0.1/0.6 sn | 0.5–0.7/0.08–0.12/0.5–0.7 | Tek atış ritmi; `Data/Boss/JudgeBossConfig.asset:15` |
| Volley hazırlık/aktif/toparlanma | 0.8/0.1/0.8 sn | 0.7–0.9/0.08–0.12/0.7–0.9 | Yaylı atış ritmi; `Data/Boss/JudgeBossConfig.asset:18` |
| Guillotine hazırlık/aralık/adet/toparlanma | 0.5/0.45 sn/3/0.6 sn | 0.45–0.6/0.4–0.5/2–3/0.5–0.7 | Kaçış ritmi; `Data/Boss/JudgeBossConfig.asset:22` |
| Scale hazırlık/aktif/toparlanma | 1/3/0.8 sn | 0.9–1.2/2.5–3.2/0.7–0.9 | Alan baskısı; `Data/Boss/JudgeBossConfig.asset:26` |
| Repulse tetik/şarj/cooldown | 6 m/1.2/3.5 sn | 5.5–6.5/1–1.4/3–4 | Yakın kamp baskısı; `Data/Boss/JudgeBossConfig.asset:29` |
| Repulse hazırlık/toparlanma | 0.7/0.6 sn | 0.6–0.8/0.5–0.7 | Kaçış fırsatı; `Data/Boss/JudgeBossConfig.asset:32` |
| Repulse yarıçap/hasar/yatay-yukarı itki/tavan payı | 7.5 m/20/16–3 m/sn/3 m | 7–8/18–22/14–18 ve 2.5–3.5/2.5–3.5 | Uzaklaştırma; `Data/Boss/JudgeBossConfig.asset:34` |
| Reap hazırlık/aktif/toparlanma | 0.55/0.2/0.6 sn | 0.5–0.65/0.18–0.24/0.5–0.7 | Yakın dövüş ritmi; `Data/Boss/JudgeBossConfig.asset:42` |
| ExecutionStrike hazırlık/aktif/toparlanma | 0.8/0.15/1.5 sn | 0.7–0.9/0.12–0.18/1.3–1.7 | Ağır saldırı açığı; `Data/Boss/JudgeBossConfig.asset:45` |
| Thrust hazırlık/aktif/toparlanma | 0.5/0.5/0.7 sn | 0.45–0.6/0.45–0.55/0.6–0.8 | Yaklaşma ritmi; `Data/Boss/JudgeBossConfig.asset:48` |
| Engage / diz çöküş koruması / stun inişi | 3/0.6/0.5 sn | 2.5–3.5/0.5–0.8/0.4–0.6 | Faz geçişleri; `Data/Boss/JudgeBossConfig.asset:51` |
| Thrust durma / Execution ayrılık | 2.5/2.2 m | 2.2–2.7/2–2.4 | Temas mesafesi; `Data/Boss/JudgeBossConfig.asset:53` |
| Trial / Execution Idle alt-üst | 1–1.6/0.6–1 sn | alt 0.9–1.1, üst 1.4–1.8 / alt 0.5–0.7, üst 0.9–1.1 | Saldırı sıklığı; `Data/Boss/JudgeBossConfig.asset:56` |
| Scale uygunluk / Thrust sınırı | 14/9 m | 13–15/8–10 | Saldırı havuzu; `Data/Boss/JudgeBossConfig.asset:60` |
| Guillotine / Last Word can eşiği | 0.5/0.25 | 0.45–0.55/0.2–0.3 | Son faz baskısı; `Data/Boss/JudgeBossConfig.asset:62` |
| Zincir boşluğu / son toparlanma | 0.25/2 sn | 0.2–0.3/1.8–2.2 | Zincir ritmi; `Data/Boss/JudgeBossConfig.asset:64` |
| Transition / stun bağışıklığı | 3/6 sn | 2.5–3.5/5–7 | Hasar ve stun fırsatı; `Data/Boss/JudgeBossConfig.asset:66` |
| Trial ağırlıkları V/V/G/S | 3/2/2/1.5 | 2.5–3.5/1.8–2.2/1.8–2.2/1.3–1.7 | Göreli sıklık; `Data/Boss/JudgeBossConfig.asset:68` |
| Execution ağırlıkları R/E/G | 3/2/1.5 | 2.5–3.5/1.8–2.2/1.3–1.7 | Göreli sıklık; `Data/Boss/JudgeBossConfig.asset:72` |
| Trial / Execution hover | 4.5/0.5 m | 4–5/0.4–0.6 | Dikey erişim; `Data/Boss/JudgeBossConfig.asset:77` |
| Tırmanış / aşılabilir engel / watchdog | 6 m/sn/2 m/4 sn | 5–7/1.8–2.2/3.5–4.5 | Takip sürekliliği; `Data/Boss/JudgeBossConfig.asset:79` |
| Trial / Execution hız / dönüş / mesafe | 3/7 m/sn/240°/sn/12 m | 2.5–3.5/6–8/210–270/11–13 | Konum baskısı; `Data/Boss/JudgeBossConfig.asset:82` |
| Kılıç hız/hasar; Volley adet/yay | 26 m/sn/20; 5/50° (mermi prefab'ı 14/18; fırlatma üzerine yazar) | 24–28/18–22; 4–6/45–55 | Mermi baskısı; `Data/Boss/JudgeBossConfig.asset:86`, `Prefabs/Enemies/Sword_Judge.prefab:221`, `Combat/Boss/JudgeBossAI.cs:916` |
| Guillotine hasar/yarıçap/düşüş/sütun | 30/2.2 m/0.9 sn/12 m | 27–33/2–2.4/0.8–1/11–13 | Kaçış alanı; `Data/Boss/JudgeBossConfig.asset:90`, `Data/Boss/JudgeBossConfig.asset:21` |
| Scale hasar/uzunluk/hız | 25/16 m/120°/sn | 22–28/15–17/110–130 | Süpürme baskısı; `Data/Boss/JudgeBossConfig.asset:93` |
| Reap hasar/menzil/yarım açı | 30/6 m/90° | 27–33/5.5–6.5/80–95 | Yakın tehdit; `Data/Boss/JudgeBossConfig.asset:96` |
| Execution çember hasarı/yarıçapı | 35/2.5 m | 32–38/2.2–2.7 | Darbe alanı; `Data/Boss/JudgeBossConfig.asset:99` |
| Şok hattı hasar/hız/yol | 20/18 m/sn/20 m | 18–22/16–20/18–22 | Uzak tehdit; `Data/Boss/JudgeBossConfig.asset:101` |
| Thrust hasar/hız/yol | 30/30 m/sn/15 m | 27–33/27–33/13–16 | Yaklaşma; `Data/Boss/JudgeBossConfig.asset:104` |
| Geçiş itkisi / yansıma-melee stun | 14 m/sn / 2–2.2 sn | 12–16 / 1.8–2.2 ve 2–2.4 | Karşılık ödülü; `Data/Boss/JudgeBossConfig.asset:107` |
| Kabul edilen stun / geçiş paketleri | 1/2 | 1–2/1–3 | Cephane; `Prefabs/Enemies/Boss_Judge.prefab:3966` |
| Thrust hit yarıçap/yükseklik; Reap hit oranı | 1.2/1 m; 0.5 | 1.1–1.3/0.9–1.1; 0.45–0.55 | İsabet hacmi/anı; `Prefabs/Enemies/Boss_Judge.prefab:3975`, `Prefabs/Enemies/Boss_Judge.prefab:3981` |
| Arena payı / irtifa hızı / zemin tarama yükseklik-mesafesi | 1.5 m/6 m/sn/3–40 m | 1.2–1.8/5–7/2.5–3.5 ve 35–45 | Hareket/sorgu sınırı; `Prefabs/Enemies/Boss_Judge.prefab:3968` |
| Trial tolerans / takip oranı / göğüs yüksekliği / engel payı | 0.8 m/0.7/1.1 m/0.1 m | 0.6–1/0.65–0.75/1–1.2/0.08–0.12 | Takip/nişan; `Prefabs/Enemies/Boss_Judge.prefab:3972`, `Prefabs/Enemies/Boss_Judge.prefab:3977` |
| Strike ön ofset / geçiş yukarı itki / Volley yükseklik-aralık | 2.5 m/3 m/sn/1.4–0.75 m | 2.2–2.7/2.5–3.5/1.3–1.5 ve 0.65–0.85 | Darbe/fırlatma konumu; `Prefabs/Enemies/Boss_Judge.prefab:3978`, `Prefabs/Enemies/Boss_Judge.prefab:3982` |
| Scale yarı yükseklik/genişlik/merkez; rehit/hızlanma | 0.35/0.3/0.45 m; 0.6/0.4 sn | 0.3–0.4/0.25–0.35/0.4–0.5; 0.5–0.7/0.35–0.45 | Zıplayarak kaçış; `Prefabs/Enemies/Boss_Judge.prefab:3588` |
| Şok yarı genişlik/yükseklik/derinlik; merkez yüksekliği | 2.5/0.35/0.4; 0.4 m | 2.2–2.7/0.3–0.4/0.35–0.45; 0.35–0.45 | Hat isabet hacmi; `Prefabs/Enemies/Boss_Judge.prefab:2011` |
| Ödül saçılma/iç pay/tarama yükseklik-mesafe/boşluk/deneme | 2.5/1.5/3–40/0.6 m/12 | 2.2–2.8/1.2–1.8/2.5–3.5 ve 35–45/0.5–0.7/10–14 | Güvenli paket yeri; `Prefabs/Enemies/Boss_Judge.prefab:4026` |
| Paket fişek/ok; ikmal dolum/yükseklik | 6/20; 18 sn/0.6 m | 5–7/18–22; 16–20/0.5–0.7 | Kaynak akışı; `Prefabs/Enemies/Judge_ArenaAmmoCache.prefab:51`, `Prefabs/Enemies/Boss_Judge.prefab:4024` |
| Kılıç çarpışma yarıçapı / ömür | 0.14 m (betik varsayılanı 0.35) / 5 sn | 0.12–0.16/4.5–5.5 | Yakalama/isabet; `Prefabs/Enemies/Sword_Judge.prefab:223`, `Combat/EnemyProjectile.cs:16` |
| Retry ısınması | 2.5 sn | 2–3 | Yeniden giriş; `Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity:47695` |

Kodda sabit (ayarlanamıyor): Last Word 3 bağlantı; eşit cephanede rastgele seçim
eşiği 0.5; ikmal paket ömrü 0 ile sınırsız yapılır. (`Combat/Boss/JudgeBossLoop.cs:321`, `Combat/AmmoRewardUtility.cs:19`, `Combat/Boss/ArenaAmmoCache.cs:60`)

## 8. Acceptance Criteria

Normal, etkisiz statlar ve duraklatılmamış simülasyon esas alınır; bunlar yürütülmüş test sonucu değildir.

- Trial'da 100 hasar sonrası can 4400 olur. (`Combat/Boss/JudgeBossAI.cs:531`, `Data/Boss/JudgeBossConfig.asset:75`)
- Trial tükenince 3 sn Transition hasarı değiştirmez; Execution 5500 canla açılır. (`Combat/Boss/JudgeBossLoop.cs:358`, `Combat/Boss/JudgeBossAI.cs:782`, `Data/Boss/JudgeBossConfig.asset:66`)
- İlk Volley 5 kılıcı 50° yayda fırlatır; her kılıç 26 m/sn ve 20 taban hasardadır. (`Combat/Boss/JudgeBossAI.cs:600`, `Combat/Boss/JudgeBossAI.cs:916`, `Data/Boss/JudgeBossConfig.asset:86`)
- Kabul edilen yansıma stun'ı 2 sn sürer ve 1 paket isteği üretir; bağışıklık 6 sn'dir. (`Combat/Boss/JudgeBossAI.cs:555`, `Combat/Boss/JudgeBossAI.cs:804`, `Data/Boss/JudgeBossConfig.asset:108`, `Prefabs/Enemies/Boss_Judge.prefab:3966`, `Data/Boss/JudgeBossConfig.asset:67`)
- Kneeling ilk 0.6 sn bitirilemez; sonrasındaki ek hasar olayı Dead yapar. (`Combat/Boss/JudgeBossAI.cs:524`, `Data/Boss/JudgeBossConfig.asset:52`)
- İkmal ilk dağıtımda hazırdır; toplandıktan sonra 18 sn dolumla yenilenir. (`Combat/Boss/ArenaAmmoCache.cs:43`, `Prefabs/Enemies/Judge_ArenaAmmoCache.prefab:51`)
- Execution Idle 4 sn'ye ulaştığında yeni saldırı Guillotine olur. (`Combat/Boss/JudgeBossLoop.cs:448`, `Data/Boss/JudgeBossConfig.asset:81`)

## Açık Konular

- **SORU:** Yargıç hangi şeytanlaşmış aile üyesidir? Kullanıcı kararı aile üyesini belirliyor; kimliği henüz seçilmedi (2026-11-27 kullanıcı kararı); bkz. [family-bosses.md](family-bosses.md), [story-presentation.md](story-presentation.md).
- **SORU:** Thrust güvenilir isabet vermeli mi? Durma mesafesi 2.5 m, hit yarıçapı 1.2 m; collider/irtifa etkisi oynanarak doğrulanmadı. (`Combat/Boss/JudgeBossAI.cs:390`, `Combat/Boss/JudgeBossAI.cs:725`, `Data/Boss/JudgeBossConfig.asset:53`, `Prefabs/Enemies/Boss_Judge.prefab:3975`)
- **SORU:** Yargıç can/hız/süreleri tüm zorluklarda aynı mı kalmalı? Kod düşman zorluk çarpanlarını bu değerlere uygulamıyor; bkz. [difficulty.md](difficulty.md). (`Combat/Boss/JudgeBossAI.cs:186`, `Combat/Boss/JudgeBossAI.cs:373`, `Combat/Boss/JudgeBossConfig.cs:485`)
- **Çelişki:** vault savuruş mermiyi yansıtır diyor (`documentation/retro-fps/JudgeBossPrototype.md:50`); kod `Cut()` çağırıyor, karşı hamle yansıtıyor. (`Weapons/ExecutionerBladeWeapon.cs:322`, `Player/PlayerParryController.cs:131`)
- **Çelişki:** vault YAML üretilmedi diyor (`documentation/retro-fps/JudgeBossPrototype.md:79`); config/prefab/sahne bağlantısı mevcut. Bu, runtime doğrulaması değildir. (`Data/Boss/JudgeBossConfig.asset:15`, `Prefabs/Enemies/Boss_Judge.prefab:3940`, `Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity:47685`)
- **EKSİK:** fiziksel arena kapatma bağlantısı: `barriers: []`; vault da borcu kaydediyor. (`Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity:47687`, `documentation/retro-fps/JudgeBossPrototype.md:77`)
- **EKSİK:** ek kalıcı zafer callback'i bağlı değil; yerleşik kat temizleme çağrısı var. (`Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity:47696`, `Combat/Boss/BossEncounter.cs:137`)
- **EKSİK:** önceden ısıtılmış kılıç havuzu; coroutine `Instantiate/Initialize` kullanıyor, TODO duruyor. (`Combat/Boss/JudgeBossAI.cs:898`, `Combat/Boss/JudgeBossAI.cs:913`)
- **EKSİK:** nihai sanat/animasyon ve arena fizik doğrulaması vault'ta bekliyor; bu inceleme bunları doğrulamaz. (`documentation/retro-fps/JudgeBossPrototype.md:78`)
- **Kural sapması:** boss Update hasar yolundaki melee parry `GetComponentInParent<IStunnable>()` çağırır. (`Combat/Boss/JudgeBossAI.cs:297`, `Combat/Boss/JudgeBossAI.cs:745`, `Player/PlayerParryController.cs:183`)
- **Kural sapması:** Update bounds başlangıcında oyuncu önbelleği yoksa `Engage → CachePlayer` dizi tahsis eder ve bileşen arar. (`Combat/Boss/BossEncounter.cs:87`, `Combat/Boss/JudgeBossAI.cs:244`, `Combat/Boss/JudgeBossAI.cs:229`)
- **Kural sapması:** Last Word bağlantı sayısı ve cephane eşitlik eşiği gameplay sabitleridir. (`Combat/Boss/JudgeBossLoop.cs:321`, `Combat/AmmoRewardUtility.cs:19`)
