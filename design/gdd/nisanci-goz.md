# Nişancı Göz (Flying Eye)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Prefabs/Enemies/Enemy_FlyingEye_Watcher.prefab` (P),
> `Graduation Project/Assets/_Project/Prefabs/Player/Player.prefab` (PP; yansıma).
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> F = `Combat/FlyingEyeAI.cs`, M = `Combat/EnemyProjectile.cs`. P/PP yukarıdaki yollardır.
> `Data/`, `Resources/` yolları `Graduation Project/Assets/_Project/`; `documentation/` proje köküdür.

## 1. Overview

Uçarak mesafe koruyan menzilli düşman. Hafif/hafif/ağır atış sırasını kullanır;
yalnız ağır hazırlık RangedHeavy token tutar. Mermiler ortak havuzdan çıkar.
(`Combat/FlyingEyeAttackPlanner.cs:18`, `F:904`, `F:959`)

## 2. Player Fantasy

Oyuncu hareketle öngörülü atıştan kaçar, şarj sırasında Göz'ü cezalandırır.
Ağır küreyi geri göndermek normal Göz'ü öldürür; eliti yere indirip yakın dövüşe açar.
(`documentation/retro-fps/FlyingEyeNisanci.md:51`, `documentation/retro-fps/EnemyAIAndSpawning.md:78`)

## 3. Detailed Rules

- **Durumlar:** Idle, Patrol, Combat, Windup, Reposition, Stagger, Dead.
  (`F:9`)
- **Saldırı önceliği:** Combat'ta av gecikmesi ve jink işlenir. Görüş, menzil ve
  cooldown uygunsa mesafe düzeltmesinden önce hazırlık başlar. (`F:735`, `F:762`)
- **Mesafe:** görüş varken 5 m altında geri çekilir; 12 m üstünde yaklaşır;
  arada strafe yapar. Mesafe eşiği 9.5+2.5'tir. (`F:775`, `P:401`, `P:492`)
- **Görüş kaybı:** XZ yer rotası güncel oyuncu konumuna çizilir. İlk kayıpta
  NavMesh varsa arama süresi 6 sn olur; av modunda vazgeçilmez.
  (`F:805`, `F:815`, `F:817`, `P:420`)
- **Atış sırası:** iki başarılı hafif launch'tan sonra ağır istenir. Ağır token
  reddedilirse hafif atılır, ağır isteği korunur. İptal edilen hazırlık sayılmaz.
  (`Combat/FlyingEyeAttackPlanner.cs:21`, `P:430`, `F:904`, `F:956`)
- **Hazırlık:** hareket, knockback ve jink sıfırlanır. Hover düzeltmesi durur;
  oyuncuya bakış sürer. (`F:909`, `F:609`, `F:939`)
- **Nişan:** oyuncu konumu ve önbellekteki CharacterController hızı kullanılır.
  Controller yoksa tahmin hızı sıfırdır. (`F:917`)
- **Kilit:** ağır yön launch'tan 0.15 sn önce kilitlenir; hafif yön launch anında
  hesaplanır. Ağır token launch'ta bırakılır; mermi ömrüne bağlı değildir.
  (`F:941`, `F:955`, `F:962`, `P:452`)
- **Görüş sınırı:** Windup LoS'u tekrar sınamaz. Transform kaybı, uygun stagger,
  Stun veya yeniden BeginHunt hazırlığı keser. (`F:937`, `F:602`, `F:1150`, `F:1184`, `F:361`)
- **Launch sonrası:** cooldown atanır, 12 m yarıçapa sürü alarmı yayınlanır;
  teğet Reposition başlar, yön rastgele seçilir, hover hedefi yenilenir. Yan
  çarpışma teğet yönünü ters çevirir. (`F:964`, `F:965`, `F:968`, `F:977`)
- **Jink:** yalnız önceden Combat'tayken alınan, stagger yaratmayan hasar ve
  bitmiş jink cooldown'u bunu başlatır. (`F:1143`, `F:1159`)
- **Hasar tepkisi:** kritik veya eşik üstü hasar Stagger üretir; uzun mevcut
  stagger korunur. Yerde olmayan her hasar tam üç boyutlu normalden itki verir.
  (`F:1148`, `F:1150`, `F:1155`)
- **Açık Stun:** hazırlığı keser; normal uçuşta süreyi değiştirir, grounded iken
  uzun mevcut süreyi korur. Saldırı cooldown'unu en az süre+ek toparlanma yapar.
  (`F:1180`, `F:1187`, `F:1189`)
- **İrtifa:** zemine göre hesaplanır. Zemin kaybolursa son yükseklik korunur;
  çok alçak zemini kabul etmek kesintisiz geçerli zemin vuruşu ister.
  (`F:1038`, `F:1046`, `Combat/FlyingEyeAltitude.cs:9`)
- **Zayıf bölge:** head/pupil adlı çocuk collider'lar kritik kurulur.
  (`F:501`)
- **Yansıma:** hız/hasar mevcut değerlerle çarpılır; yaş sıfırlanır. Mermi oyuncu
  katmanını dışlar ve düşman vurabilir. (`M:270`, `M:278`, `M:360`)
- **Dost ateşi:** yansımamış mermi atıcıyı ve IEncounterEnemy hedeflerini geçer.
  Oyuncunun ilk çakışması ve ilerleme boyunca küre taraması sınanır. (`M:336`, `M:343`, `M:358`)
- **Kendi hafifi:** atıcıya yansıyan hafif doğrudan kritik hasar olur. Kendi ağırı
  normal Göz'ü kesin öldürür; elitte azami canın belirli oranını düşürür, hayatta
  kalırsa grounded stun uygular. (`F:1372`, `F:1383`)
- **Başka hedef:** atıcı dışındaki düşman normal kritik hasar alır. Ağır yansıma,
  hasardan önce IGuardBreakable.BreakGuard çağırır. (`M:396`, `M:400`, `M:406`)
- **Havuz:** inaktif küreler yeniden kullanılır; kapasite yetmezse yeni küre
  oluşturulur. Uçuş ayarları prefab mermisinden değil launch ayarından gelir.
  (`Combat/EyeProjectilePool.cs:25`, `:44`, `M:179`, `F:863`)
- **Ölüm/doğuş:** ölüm düşüşleri ve öldürme/ölüm olaylarını üretir. Respawn avı,
  elitliği, planner'ı, grounded durumunu ve cooldown'u sıfırlar. Direktör otomatik
  yeniden doğuşu kapatır. (`F:1204`, `F:1275`, `F:1279`, `F:1332`)

## 4. Formulas

- **Öngörü:** r hedef-konum farkı, v hedef hızı, s mermi hızıdır.
  `(v·v-s²)t²+2(r·v)t+r·r=0` en erken pozitif t için çözülür;
  `p=min(t,üstSüre)×clamp01(katsayı)`, yön `normalize(r+v×p)` olur.
  10 m öndeki hedef yana 4 m/sn giderken hafif s=16: t≈0.6455,
  `p=min(0.6455,0.6)×0.6=0.36 sn`, yan nişan farkı 1.44 m.
  (`Combat/ProjectileLead.cs:17`, `:39`, `P:422`, `P:435`)
- **Uçuş:** `V=3.8×elitHız×avHız×zorlukHız`; Normal profilsiz strafe
  `3.8×0.9=3.42`, Reposition `3.8×2.4=9.12 m/sn`. (`F:309`, `F:796`, `F:977`, `P:394`, `P:456`, `P:458`)
- **Cooldown:** `C=taban×avCooldown×zorlukCooldown`; Normal U2 ağır
  `2.2×0.8×1=1.76 sn`. Hazırlık 1.1 sn kalır. (`F:311`, `P:440`, `P:451`,
  `Data/Araf/AI/AggressionProfile_Araf_U2.asset:27`, `Resources/Difficulty/DifficultyPreset_Normal.asset:18`)
- **Yansıma:** `hız'=hız×1.7`, `hasar'=hasar×2.5`; hafif 27.2 m/sn / 45,
  ağır 15.3 m/sn / 87.5 olur. Atıcıya özgü ağır cezası bu hasarı değiştirebilir.
  (`M:270`, `P:422`, `P:440`, `PP:958`, `F:1383`)
- **Elit cezası:** `D=0.45×etkinAzamiCan`; Normal Araf eliti
  `90×1.25=112.5` azami candan `112.5×0.45=50.625` kaybeder;
  hayattaysa 3 sn grounded olur. (`F:310`, `F:1383`, `P:390`, `P:463`, `P:464`,
  `Graduation Project/Assets/Scenes/Araf.unity:387`)
- **Hover:** `Y=zeminY+clamp(hedef+sin(zaman×frekans)×genlik,min,max)`.
  Zemin 10, başlangıç hedefi 2.6, bob sıfırsa Y=12.6 m; düzeltme hızı
  `3.8×2=7.6 m/sn`. (`F:1045`, `P:396`, `P:399`, `P:500`)

## 5. Edge Cases

- Pozitif kesişim çözümü yoksa veya hız/lead/süre sıfırsa doğrudan nişan alınır.
  (`Combat/ProjectileLead.cs:15`, `:38`)
- Derin zemini kabul sayacı kaçırılan ışında sıfırlanır; yakın zemin hemen kabul
  edilir. (`Combat/FlyingEyeAltitude.cs:12`, `:22`)
- View yoksa AI sürer; firePoint yoksa View veya ileri ofset kullanılır. (`F:860`)
- Yansıyan merminin ilk düşman çakışması için overlap yedeği yok; sıfır mesafeli
  sweep isabetleri atlanır. (`M:343`, `M:371`)
- Negatif TakeDamage can artırır. Deflect kendi içinde zaten yansıdı kontrolü
  yapmadığından dışarıdan tekrar çağrılırsa çarpanlar yeniden uygulanır. (`F:1140`, `M:272`)

## 6. Dependencies

- **Bağımlı olduğu:** `Düşman YZ çekirdeği`, `Zorluk ayarı`, `Dövüş çekirdeği` (hasar),
  `Oyuncu hareketi` (tahmin hızı), `Oyuncu canı, overheal, ölüm`, `Karşı Hüküm` (yansıma), `Can küresi ve cephane düşüşü` (ölüm düşüşleri), `Oyun hissi`, `Ses`. (`F:904`, `F:317`, `F:917`, `M:324`, `F:1204`, `F:1279`)
- **Buna bağımlı:** `Kefaretçi` (ağır yansıma kalkan kırar), `Karşı Hüküm` (mermi yansıtma), `Karşılaşma ve dalga direktörü`, `Araf labirenti` (arena/ada doğuşları). (`M:400`, `Data/Araf/ArafArenaWaves_Default.asset:15`, `Araf.unity:293`)

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.
P değerleri F varsayılanlarıyla aynıdır; ortak gezinme Düşman YZ çekirdeği'ndedir.
(`F:39`, `F:52`, `F:87`, `F:129`, `P:408`)

| Değer | Prefab / kaynak | Önerilen aralık | Etkisi |
|---|---|---|---|
| Can / tehdit / yeniden doğuş | 90 / 2 / açık, 4 sn (`P:390`) | 80–100 / 1.8–2.2 / açık-kapalı, 3–5 | Dayanıklılık / dalga |
| Uçuş / dönüş | 3.8 m/sn / 8 (`P:394`) | 3.4–4.2 / 7–9 | Hareket / Slerp |
| Başlangıç / min / max hover | 2.6 / 1.8 / 3.6 m (`P:396`) | 2.4–2.8 / 1.6–2 / 3.4–3.8 | Dikey hedef |
| Bob genlik / frekans | 0.22 m / 2 rad/sn (`P:399`) | 0.18–0.26 / 1.8–2.2 | Nişan takibi |
| Tercih / minimum / yaklaşma payı | 9.5 / 5 / 2.5 m (`P:401`, `P:492`) | 9–10 / 4.5–5.5 / 2–3 | Kiting eşikleri |
| Algı / FOV / yakınlık | 22 m / 125° / 3.5 m (`P:403`) | 20–24 / 115–135 / 3–4 | Fark etme |
| Takip kaybı / süre / mesh arama | 26 m / 4 / 6 sn (`P:406`, `P:420`) | 24–28 / 3.5–4.5 / 5–7 | Takibi bırakma |
| Atış menzili | 20 m (`P:421`) | 18–22 | Ateşe başlama |
| Hafif hız / hasar | 16 m/sn / 18 (`P:422`) | 14–18 / 16–20 | Kaçınma / bedel |
| Hafif hazırlık / cooldown | 0.45 / 1.6 sn (`P:424`) | 0.4–0.5 / 1.4–1.8 | Tepki / sıklık |
| Ağır öncesi hafif / prewarm | 2 / 6 (`P:430`) | 2–3 / 6–10 | Ritim / ortak havuz rezervi |
| Hafif yarıçap / ölçek / ömür | 0.35 m / 0.4 / 5 sn (`P:432`) | 0.3–0.4 / 0.35–0.45 / 4–6 | Temas / görünürlük / menzil |
| Hafif lead / süre sınırı | 0.6 / 0.6 sn (`P:435`) | 0.5–0.7 / 0.5–0.7 | Öngörü |
| Hafif yansıma dönüş / açı | 360°/sn / 75° (`P:437`) | 320–400 / 65–85 | Atıcıya yönelme |
| Ağır hazırlık / hız / hasar | 1.1 sn / 9 m/sn / 35 (`P:440`) | 1–1.2 / 8–10 / 32–38 | Tepki / kaçınma |
| Ağır yarıçap / ölçek / ömür | 0.6 m / 0.9 / 7 sn (`P:443`) | 0.55–0.65 / 0.8–1 / 6–8 | Temas / görünürlük / menzil |
| Ağır lead / süre sınırı | 0.9 / 0.8 sn (`P:446`) | 0.8–1 / 0.7–0.9 | Öngörü |
| Ağır yansıma dönüş / açı | 360°/sn / 180° (`P:448`) | 320–400 / 160–180 | Atıcıyı bulma |
| Ağır cooldown / kilit / iptal cooldown | 2.2 / 0.15 / 1 sn (`P:451`) | 2–2.4 / 0.12–0.18 / 0.9–1.1 | Sıklık / son an kaçışı |
| Nişan yüksekliği / yedek namlu | 1 / 0.65 m (`P:454`) | 0.9–1.1 / 0.55–0.75 | Hedef / çıkış noktası |
| Strafe / Reposition süre / çarpan | 0.9 / 0.55 sn / 2.4 (`P:456`) | 0.8–1 / 0.5–0.6 / 2.2–2.6 | Atış sonrası kaçış |
| Hover yeni hedef alt payı | 0.3 m (`P:459`) | 0.2–0.4 | Yeni irtifa dağılımı |
| Jink süre / hız / cooldown | 0.3 sn / 2 / 1.2 sn (`P:460`) | 0.25–0.35 / 1.8–2.2 / 1–1.4 | Hasar sonrası kaçış |
| Elit ağır ceza oranı | 0.45 (`P:463`) | 0.4–0.5 | Parry ödülü |
| Grounded süre / yükseklik / ek bekleme | 3 sn / 0.7 m / 0.6 sn (`P:464`) | 2.5–3.5 / 0.6–0.8 / 0.5–0.7 | Yakın dövüş fırsatı |
| Normal ağır öldürme payı | 1 (`P:467`) | 1–2 | Kesin öldürme |
| Stagger eşik / süre | 30 / 0.3 sn (`P:470`) | 27–33 / 0.25–0.35 | Saldırı kesme |
| Hasar itki katsayısı / min / max | 0.12 / 2 / 9 m/sn (`P:472`) | 0.1–0.14 / 1.8–2.2 / 8–10 | Vuruş tepkisi |
| Stun itkisi / sönüm | 24.5 m/sn / 7/sn (`P:478`, `P:484`) | 22–27 / 6.5–7.5 | Parry savrulması |
| Devriye / alarm yarıçapı | 7 / 12 m (`P:479`) | 6–8 / 11–13 | Dolaşma / sürü |
| Oyuncu arama | 0.5 sn (`P:483`) | 0.4–0.6 | Geç hedef bulma |
| İlk / devriye boş bekleme | 1–2.5 / 1.5–3 sn (`P:485`) | 0.9–2.8 / 1.3–3.3 | Devriye ritmi |
| Devriye süre / varış / hız | 4–7 sn / 1 m / 0.6 (`P:487`) | 3.5–7.5 / 0.8–1.2 / 0.5–0.7 | Devriye yürütme |
| Görüş kaybı boş bekleme / geri hız | 2 sn / 0.9 (`P:490`) | 1.5–2.5 / 0.8–1 | Vazgeçme / geri kaçış |
| Strafe yön süresi / kritik çarpanı | 1.2–2.4 sn / 2 (`P:493`) | 1–2.6 / 1.8–2.2 | Yön ritmi / kafa ödülü |
| Zemin ışını ofset / uzunluk | 0.5 / 25 m (`P:495`) | 0.4–0.6 / 22–28 | Zemin bulma |
| Boşluk eşiği / kabul süresi | 2.5 m / 2 sn (`P:497`) | 2–3 / 1.8–2.2 | Çukura iniş |
| Profilsiz av gecikmesi / hover hızı | 0.35 sn / 2 (`P:499`) | 0.3–0.4 / 1.8–2.2 | Av başlangıcı / dikey düzeltme |
| Görüş ileri / hedef yüksekliği | 0.5 / 1.1 m (`P:501`) | 0.4–0.6 / 1–1.2 | Algı ışını |
| Yansıma hız / hasar | 1.7 / 2.5 (`PP:958`) | 1.5–1.9 / 2.2–2.8 | Parry ödülü |
| Ağır kalkan kırma | Asset yok; M varsayılanı 3 sn (`M:41`) | 2.5–3.5 | Kefaretçi açıklığı |

Av profilleri başlangıç/min/max hover'ı 3/2/4 m yapar; öneri 2.8–3.2 / 1.8–2.2 /
3.8–4.2 m (betik varsayılanları da 3/2/4). (`F:371`, `Data/Araf/AI/AggressionProfile_Araf_U0.asset:28`,
`Data/Araf/AI/AggressionProfile_Araf_U1.asset:28`, `Data/Araf/AI/AggressionProfile_Araf_U2.asset:28`,
`Data/Araf/AI/AggressionProfile_Araf_U3.asset:28`, `Combat/EnemyAggressionProfile.cs:36`)
Kodda sabit (ayarlanamıyor): temasla Deflect varsayılan çarpanları 1.7/2.5;
PP'den bağımsızdır. Uçuş değerleri sabit değildir, launch'ta atanır. (`M:270`, `M:329`, `M:179`)

## 8. Acceptance Criteria

Statik kaynaklardan türetildi; çalışma testi yapılmadı. Normal, elit/profil/perk yok.

- Boş ağır kotasında başarılı launch sırası hafif/hafif/ağır olur. Ağır kota
  doluysa üçüncü hafiftir; sonraki boş kotada ağır gelir. (`Combat/FlyingEyeAttackPlanner.cs:21`, `P:430`)
- Hafif 18, ağır 35 ham hasarla çıkar; hızları 16 ve 9 m/sn'dir. (`F:863`, `P:422`, `P:440`)
- Ağır hazırlık 1.1 sn, kilit eşiği kalan 0.15 sn'dir; launch sonrası token
  kullanımı azalır. Kare zamanlaması eşik geçişini etkiler. (`F:937`, `F:962`, `P:440`, `P:452`)
- Yansıyan hafif atıcısına 45 kritik hasar verir; yansıyan ağır normal atıcıyı
  kalan canından bağımsız öldürür. (`M:276`, `F:1377`, `F:1383`, `PP:959`)
- Normal Araf eliti 112.5 tam candayken kendi ağırından 50.625 kaybeder ve 3 sn
  grounded olur. (`F:1383`, `P:463`, `P:464`, `Graduation Project/Assets/Scenes/Araf.unity:387`)

## Açık Konular

- **SORU:** Windup sırasında siper arkasına geçmek atışı kesmeli mi? LoS yeniden
  sınanmıyor. (`F:937`)
- **SORU:** elit yansıma cezası azami canın %45'i olarak kalsın mı? Mermi hasarından
  bağımsızdır. (`F:1383`, `P:463`)
- **Çelişki:** vault ağırların Ghoul ile aynı havuzu kullandığını söyler; kod
  bağımsız RangedHeavy kullanır. (`documentation/retro-fps/FlyingEyeNisanci.md:69`, `:224`, `F:904`)
- **Çelişki:** vault ideal aralığı 9.5±2.5 diye verir; kod 5–12 m arasında
  strafe yapar. (`documentation/retro-fps/FlyingEyeNisanci.md:79`, `F:775`, `P:402`, `P:492`)
- **Çelişki:** vault planner kurucusunu varsayılan 2 argümanıyla gösterir; kurucu
  argüman ister, 2 AI alanındadır. (`documentation/retro-fps/FlyingEyeNisanci.md:63`, `Combat/FlyingEyeAttackPlanner.cs:9`, `F:87`)
- **EKSİK:** ağır şarja özel ses yoktur. Av dönüş çarpanını Göz tüketmez.
  (`documentation/retro-fps/FlyingEyeNisanci.md:229`, `F:901`, `F:937`, `F:356`, `F:1065`)
- **Kural sapması:** algıda hedef collider dizisi tahsis edilir; havuz tükenirse
  Update→launch primitive/bileşen oluşturur. (`F:1114`, `Combat/EyeProjectilePool.cs:44`, `:69`)
- **Kural sapması:** mermi Update çarpışması GetComponentInParent çağırır;
  launch ayarları public değiştirilebilir alanlardır. (`M:308`, `M:402`, `Core/Interfaces/EnemyProjectileSettings.cs:9`)
- **Kural sapması:** yeni atıcı launch'ında component araması/önbellek büyümesi,
  eksik parry önbelleğinde keşif dizisi tahsisi olabilir. (`M:214`, `M:148`)
