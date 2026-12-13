# Oyun Hissi (Game Feel)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Prefabs/Systems/CombatSystems.prefab`,
> `Prefabs/Player/Player.prefab`, `Prefabs/Enemies/Boss_Judge.prefab`;
> ses override'ı: `Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity:19426`.
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> `Prefabs/` yollarının kökü `Graduation Project/Assets/_Project/`;
> `documentation/` ve `Graduation Project/` yollarının kökü proje dizinidir.

## 1. Overview

Hitstop, kan/parçalanma, yüzey lekeleri, hasar sayıları, kamera yayları ve havuzlu
ses birlikte vuruş ve hareket geri bildirimi verir. (`Combat/HitstopManager.cs:64`,
`Combat/CombatVFXManager.cs:773`, `Combat/BloodDecalManager.cs:357`, `Combat/DamageNumberSystem.cs:262`, `Combat/CombatAudio.cs:425`, `Player/Feel/PlayerCameraFeel.cs:133`)
Değerler prefab ve Gauntlet override'larından okunmuştur. Görünüş, ses kalitesi ve
kare başına tahsisler çalışma zamanında ölçülmedi; kabul kriterleri test hedefidir.

## 2. Player Fantasy

Oyuncu ağır darbe, kritik isabet ve doğru savuşturma anını kısa zaman yavaşlaması,
ses ve görsel tepkiden ayırt eder. Parçalanma ve kan izleri isabetin sonucunu görünür
kılar. (`documentation/retro-fps/HitstopAndAudioFeedback.md:17`, `documentation/retro-fps/CombatVFXAndDecalSystem.md:46`)

## 3. Detailed Rules

- **Hitstop:** ilk istekte mevcut zaman ölçeği ve fizik adımı saklanır. Üst üste
  istekler süreyi toplamaz; uzun kalan süre ve düşük ölçek korunur. Süre dolunca
  saklanan saat geri yüklenir. (`Combat/HitstopManager.cs:64`, `Combat/HitstopManager.cs:92`)
- Sayaç unscaled delta ile ilerler. Pause yeni istekleri ve ilerlemeyi engeller;
  disable/destroy saat sahipliğine göre geri yükler. Sahne ayrılışı eski saat
  görüntüsünü taşımadan iptal edebilir. (`Combat/HitstopManager.cs:46`, `Combat/HitstopManager.cs:66`, `Combat/HitstopManager.cs:95`)
- **Et isabeti:** kan çıkar; kritik isabet kan adedini ikiye katlar ve kritik
  kıvılcım ekler. Et olmayan yüzeye duvar kıvılcımı/toz çıkar; kritikse kritik
  kıvılcımı da eklenebilir. (`Combat/CombatVFXManager.cs:773`)
- Kan önce darbenin arkasındaki duvara leke dener, olmazsa zemine dener. Kılıç
  slash impact API'si yalnız leke ekler; et parçacıkları hasar alan varlığa aittir.
  (`Combat/CombatVFXManager.cs:785`, `Combat/CombatVFXManager.cs:823`, `Combat/Boss/JudgeBossAI.cs:534`)
- **Gibs:** baş ve genel parça havuzları ayrı halka sıralarıyla kullanılır;
  yeniden kullanımda hızlar sıfırlanır. Aynı havuzdaki parçalar birbirleriyle
  çarpışmaz. (`Combat/CombatVFXManager.cs:632`, `Combat/CombatVFXManager.cs:871`, `Combat/CombatVFXManager.cs:905`)
- **Lekeler:** halka havuzu sonraki slotu ezer. Yukarı normal yataylaştırılır,
  duvar normali dikey yüzeye hizalanır; leke gerçek temas noktasından kaldırılır.
  (`Combat/BloodDecalManager.cs:357`)
- Leke ışınları trigger'ları yok sayar; damageable, karakter, gib bileşenleri ve
  belirli nesne adı önekleri elenir. Kalan en yakın yüzey kullanılır; her Rigidbody
  genel olarak elenmez. (`Combat/BloodDecalManager.cs:316`)
- **Hasar sayıları:** yeniden kullanılan girişlere yuvarlanmış tam sayı yazılır.
  Normal, kritik, yansıma, iyileşme ve cephane türleri vardır; dil değişince metin
  önbelleği yenilenir. (`Combat/DamageNumberSystem.cs:155`, `Combat/DamageNumberSystem.cs:262`, `Combat/DamageNumberSystem.cs:287`, `Combat/DamageNumberSystem.cs:309`)
- Sayılar scaled delta ile düşey hız/yerçekimi ve ömür işler. Kamera arkasında
  çizilmez; ömür sonuna doğru solar. Kritik büyüme yazı boyutunu değiştirmez,
  çizim dikdörtgenini büyütür. (`Combat/DamageNumberSystem.cs:325`, `Combat/DamageNumberSystem.cs:367`, `Combat/DamageNumberSystem.cs:404`)
- **Bakış:** New Input System fare deltası hassasiyet ve ayar ölçeğiyle çarpılır.
  Update güncel bakışı, LateUpdate kamera hissi/sarsıntıyla birleşen pozu yazar.
  `PlayerCameraFeel` yoksa Awake'te eklenir. (`Player/PlayerLook.cs:85`, `Player/PlayerLook.cs:204`, `Player/PlayerLook.cs:263`)
- **Trauma:** eklenen miktar birikir ve sınırlandırılır; azalırken karesi sarsıntı
  gücünü verir. Dönüş ve konum Perlin kanallarıyla oynatılır. (`Player/PlayerLook.cs:236`, `Player/PlayerLook.cs:341`)
- **FOV:** yatay hız görüş açısını genişletir. Aynı işaretli kick isteklerinden
  güçlüsü kalır; ters işaretli istek eskisini değiştirir. Kick ve görüş açısı üstel
  olarak toparlanır. (`Player/PlayerLook.cs:306`, `Player/PlayerLook.cs:346`)
- **Bob:** yerde, kaymadan, hız >1 m/sn iken çalışır. Faz gidilen yatay mesafeden
  ilerler; teleport sıçramasını bastırmak için hız×delta ile sınırlıdır. Stride
  başına iki ayak sesi sınırı vardır. (`Player/Feel/PlayerCameraFeel.cs:149`)
- Zıplama, iniş, dash ve kayma olayları yaylara itki ve hareket sesi verir.
  Hareket/bakış kapanınca kamera ofsetleri sıfırlanır. (`Player/Feel/PlayerCameraFeel.cs:100`, `Player/Feel/PlayerCameraFeel.cs:135`, `Player/Feel/PlayerCameraFeel.cs:193`)
- Yaylar, kamera trauma ve FOV pause uyumlu unscaled saat kullanır. Bob
  fazı/ağırlığı ve kamera eğimi (tilt) scaled saat kullanır; aynı saat
  değillerdir. (`Player/Feel/PlayerCameraFeel.cs:143`, `Player/Feel/PlayerCameraFeel.cs:155`, `Player/Feel/PlayerCameraFeel.cs:160`, `Player/PlayerLook.cs:238`, `Player/PlayerLook.cs:298`, `Player/PlayerLook.cs:349`)
- **Hasar hissi:** gerçek alınan hasar UI/acı flaşı ve flinch yoğunluğunu belirler.
  Reduced-motion hasar flinch'ini engeller; bu kontrol hasar UI akışını kesmez.
  Yönlü flinch kamera dönüşüne ek olarak +2.5×I FOV ve +0.40×I trauma ekler;
  düşük canda nabız vignette'i (0.20–0.58 alfa, reduced-motion'da sabit 0.39) ve
  iyileşmede 0.35 yeşil flaş çalışır.
  (`Player/PlayerHealth.cs:160`, `Player/PlayerHealth.cs:167`, `Player/PlayerDamageFeedback.cs:169`, `Player/PlayerDamageFeedback.cs:191`, `Player/PlayerLook.cs:334-335`, `Player/PlayerDamageFeedback.cs:219`, `Player/PlayerDamageFeedback.cs:299-301`)
- **Ses:** atanmış klip varsa o, yoksa Awake'te hazırlanan sentetik klip kullanılır.
  Ayrı 2D/3D havuzları önce boş sesi seçer; hepsi doluysa sıradaki sesi kesip kullanır.
  (`Combat/CombatAudio.cs:190`, `Combat/CombatAudio.cs:326`, `Combat/CombatAudio.cs:454`)
- Hitmarker/et/sekme sesleri yönetici genelinde unscaled zaman sınırına tabidir;
  farklı düşmanlardan eşzamanlı sesler birbirini bastırabilir. Pause çalmayı engeller,
  SFX ayarı ses düzeyini çarpar. (`Combat/CombatAudio.cs:318`, `Combat/CombatAudio.cs:336`, `Combat/CombatAudio.cs:373`, `Combat/CombatAudio.cs:425`)
- Kill-confirm sesi HUD'un düşman öldürüldü dinleyicisinden tetiklenir.
  (`UI/CrosshairHUD.cs:92`)

## 4. Formulas

- **Hitstop birleşmesi:** `R'=max(R,d)`, `s'=min(s,clamp01(q))`,
  `f'=max(0.000001,f₀×s'/s₀)`; R kalan süre, d yeni süre, q istenen ölçek,
  s₀/f₀ ilk saat. s₀=1, f₀=0.02 iken 0.05/0.03 ardından 0.10/0.02 isteği:
  kalan 0.10 sn, ölçek 0.02, fizik adımı 0.0004 sn. (`Combat/HitstopManager.cs:64`)
- **Trauma:** `T'=clamp01(T+a)`, azalma `max(0,T−3.5×dt)`, güç `T²`;
  a eklenen trauma, dt unscaled süre. Azalma öncesi T=0.5 → güç 0.25,
  pitch/yaw genlik sınırı 3.5×0.25=0.875°, konum eksen sınırı 0.045×0.25=0.01125 m.
  (`Player/PlayerLook.cs:238`, `Player/PlayerLook.cs:343`, `Prefabs/Player/Player.prefab:862`)
- **Hız FOV'u:** `hedef=lerp(65,78,clamp01((v−11)/(24−11)))+k`;
  v yatay hız, k kick. v=17.5 m/sn, k=4° → hedef 75.5°; mevcut FOV anında bu
  değere sıçramaz. (`Player/PlayerLook.cs:352`, `Prefabs/Player/Player.prefab:857`)
- **Üstel toparlanma:** `x'=lerp(x,hedef,1−exp(−r×dt))`; x mevcut değer,
  r toparlanma hızı. Kick 10°, r=6, dt=0.1 → 5.488°. (`Player/PlayerLook.cs:349`)
- **İniş:** `t=clamp01((I−4)/18)`; I çarpma hızı. I=13 → t=0.5;
  konum kick girdisi −0.22×0.5=−0.11 m, pitch −2.5×0.5=−1.25°.
  Bu girdiler yay tepkisidir; konum anında atanmaz. (`Player/Feel/PlayerCameraFeel.cs:186`, `Player/Feel/PlayerCameraFeel.cs:195`)
- **Sayı hareketi:** `vy'=vy−g×dt`, `p'=p+v'×dt`; p konum, g yerçekimi.
  vy=2.8, g=5.5, dt=0.1 → vy'=2.25 m/sn, yükseliş 0.225 m.
  (`Combat/DamageNumberSystem.cs:342`, `Prefabs/Systems/CombatSystems.prefab:110`)
- **Ses:** `V=clamp01(E×M×S)`; E olay sesi, M combat master, S ayar SFX düzeyi.
  Kill-confirm E=0.85, M=0.95, S=0.8 → V=0.646. (`Combat/CombatAudio.cs:423`, `Combat/CombatAudio.cs:446`, `Prefabs/Systems/CombatSystems.prefab:69`)
- **Hasar flinch'i:** `r=clamp01(D/30)`, `I=(0.7+0.6r)×m`; D gerçek hasar,
  m flinch çarpanı. Normal, etkisiz statlar, D=20 ve m=1 → I=1.10.
  (`Player/PlayerDamageFeedback.cs:169`, `Player/PlayerDamageFeedback.cs:193`, `Prefabs/Player/Player.prefab:1033`)

## 5. Edge Cases

- Sayı/gib/tracer halka slotları ömür bitmeden yeni isteğe verilebilir.
  (`Combat/DamageNumberSystem.cs:267`, `Combat/CombatVFXManager.cs:739`, `Combat/CombatVFXManager.cs:873`)
- `SpawnFleshGibs(count≤0)` varsayılan adedi kullanır; sıfır parçalanmayı kapatmaz.
  (`Combat/CombatVFXManager.cs:863`)
- Lekede zaman aşımı/solma döngüsü yoktur; sonraki damga slotu ezene kadar kalır.
  (`Combat/BloodDecalManager.cs:372`, `Combat/BloodDecalManager.cs:409`)
- Aynı işaretli FOV kick'leri toplanmaz; zıt işaret mevcut kick'i değiştirebilir.
  (`Player/PlayerLook.cs:308`)
- `HitstopManager` sahne bileşenidir; kopyası yalnız kendisini siler. Leke yöneticisi
  ilk erişimde yoksa oluşturulur. (`Combat/HitstopManager.cs:30`, `Combat/BloodDecalManager.cs:27`)

## 6. Dependencies

- **Bağımlı olduğu:** `Oyuncu hareketi` (olaylar), `Oyuncu canı, overheal, ölüm` (işlenmiş hasar),
  `Dövüş çekirdeği` (isabet/ölüm), `Menü, pause, ayarlar, dil` (ayarlar ve duraklatma), `Ses`.
  (`Player/Feel/PlayerCameraFeel.cs:100`, `Player/PlayerHealth.cs:167`, `UI/CrosshairHUD.cs:92`, `Combat/CombatAudio.cs:434`, `Combat/HitstopManager.cs:66`)
- **Buna bağımlı:** `Silah çekirdeği`, `Tekrarlı Arbalet`, `İnfazcı Kılıcı`, `Gotik Pompalı + Meat Hook`,
  `Karşı Hüküm`, `Düşman YZ çekirdeği`, `Ghoul Stalker`, `Nişancı Göz`, `Kefaretçi`, `Boss çerçevesi + Yargıç`,
  `Can küresi ve cephane düşüşü`, `Atmosfer ve retro render`, `Öğretici` (niyet); vuruş/hareket sonuçlarını
  geri bildirim API'lerine iletirler. (`Weapons/ExecutionerBladeWeapon.cs:324`, `Player/PlayerParryController.cs:133`, `Combat/Boss/JudgeBossAI.cs:534`, `Combat/Boss/JudgeBossAI.cs:1001`)

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.
“Çalışma anı varsayılanı”: incelenen Player/Gauntlet YAML'ında alan yok; `PlayerLook`
bileşeni ekler veya lazy singleton oluşur. (`Player/PlayerLook.cs:85`, `Combat/BloodDecalManager.cs:36`)

| Değer | Prefab / çalışma anı | Önerilen aralık | Etkisi / kaynak |
|---|---|---|---|
| Kan / damla adedi | açık / 20 | açık-kapalı / 16–24 | İsabet yoğunluğu; `Prefabs/Systems/CombatSystems.prefab:83` |
| Kritik kıvılcım / adet | açık / 28 (betik varsayılanı 26) | açık-kapalı / 24–32 | Kritik ayrımı; `Prefabs/Systems/CombatSystems.prefab:87`, `Combat/CombatVFXManager.cs:138` |
| Duvar kıvılcımı | açık | açık-kapalı | Çevre isabeti; `Prefabs/Systems/CombatSystems.prefab:90` |
| Gibs açık / varsayılan adet / kuvvet | açık / 5 (betik varsayılanı 6) / 7.5 | açık-kapalı / 4–6 / 6.5–8.5 | Ölüm yoğunluğu; `Prefabs/Systems/CombatSystems.prefab:93`, `Combat/CombatVFXManager.cs:147` |
| Leke kapasitesi | çalışma anı 64 | 48–80 | İz kalıcılığı; `Combat/BloodDecalManager.cs:45` |
| Sayılar açık / ömür / yükseliş / yerçekimi | açık / 0.7 sn / 2.8 / 5.5 | açık-kapalı / 0.6–0.8 / 2.4–3.2 / 5–6 | Okunabilirlik; `Prefabs/Systems/CombatSystems.prefab:108` |
| Fare hassasiyeti / ayar ölçeği alt-üst | 0.1 / 0.25–4 | 0.08–0.12 / alt 0.2–0.3, üst 3.5–4.5 | Bakış hızı; `Prefabs/Player/Player.prefab:848` |
| Pitch alt-üst / invertY | −89…89° / kapalı | alt −89…−85, üst 85–89 / açık-kapalı | Bakış sınırı; `Prefabs/Player/Player.prefab:851` |
| Tilt / toparlanma / slide tilt | 2° / 10 / 4° | 1.5–2.5 / 8–12 / 3–5 | Yanal hareket hissi; `Prefabs/Player/Player.prefab:854` |
| Temel / azami FOV | 65° / 78° | 62–68 / 75–81 | Hız hissi; `Prefabs/Player/Player.prefab:857` |
| FOV toparlanma / başlangıç-azami hız | 8 / 11–24 m/sn | 7–9 / 10–12 ve 22–26 | Genişleme eşiği; `Prefabs/Player/Player.prefab:859` |
| Shake açı / frekans / azalma / konum | 3.5° / 24 / 3.5 / 0.045 m | 3–4 / 20–28 / 3–4 / 0.035–0.05 | Sarsıntı gücü; `Prefabs/Player/Player.prefab:862` |
| Punch frekans / sönüm | çalışma anı 6.5 Hz / 0.55 | 6–7 / 0.5–0.65 | Darbe tepkisi; `Player/Feel/PlayerCameraFeel.cs:13` |
| İniş eşik / frekans / sönüm / dip sınırı | çalışma anı 4 m/sn / 4.5 Hz / 0.6 / 0.22 m | 3.5–4.5 / 4–5 / 0.55–0.7 / 0.18–0.24 | İniş sertliği; `Player/Feel/PlayerCameraFeel.cs:17` |
| Zıplama yükselişi / iniş pitch / slide dip | çalışma anı 0.03 m / 2.5° / 0.04 m | 0.02–0.04 / 2–3 / 0.03–0.05 | Olay tepkisi; `Player/Feel/PlayerCameraFeel.cs:21` |
| Bob açık / stride / dikey-yatay / fade | çalışma anı açık / 2.6 m / 0.022–0.012 m / 10 | açık-kapalı / 2.4–2.8 / 0.018–0.026 ve 0.008–0.016 / 8–12 | Adım hissi; `Player/Feel/PlayerCameraFeel.cs:26` |
| Dash roll kick | çalışma anı 3° | 2.5–3.5 | Yay hız itkisi; `Player/Feel/PlayerCameraFeel.cs:33`, `Player/Feel/PlayerCameraFeel.cs:215` |
| Acı vignette azalması / ambient / düşük can pulse | 2.4 / 0.12 / 6.5 | 2–2.8 / 0.08–0.15 / 5.5–7.5 | Hasar okuma; `Prefabs/Player/Player.prefab:1022` |
| Gösterge yarıçap / süre; flinch çarpanı | 100 px / 0.7 sn; 1 | 90–110 / 0.6–0.8; 0.8–1.1 | Hasar yönü; `Prefabs/Player/Player.prefab:1029` |
| Combat master ses | 0.95 | 0.85–1 | Olay sesleri; `Prefabs/Systems/CombatSystems.prefab:69` |
| Pitch variation | Gauntlet 0.06; prefab 0.8 (betik varsayılanı 0.06) | 0–0.06 | Yardımcı fonksiyon etkin değeri 0.06'da kırpar; `Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity:19426`, `Prefabs/Systems/CombatSystems.prefab:70`, `Combat/CombatAudio.cs:408` |
| Kılıç hafif / overhead hitstop süre-ölçek | 0.035/0.05; 0.10/0.02 | 0.03–0.04/0.04–0.06; 0.09–0.11/0.015–0.025 | Ağırlık; `Prefabs/Player/Player.prefab:1245` |
| Kılıç hafif / overhead pitch punch | −1.1° / −3° | −1.3…−0.9 / −3.3…−2.7 | Savuruş tepkisi; `Prefabs/Player/Player.prefab:1249` |
| Yargıç flash / kritik-ölüm hitstop / ölçek / gib adedi | 0.08 sn / 0.04–0.12 sn / 0.02 / 12 | 0.06–0.1 / 0.035–0.045 ve 0.10–0.14 / 0.015–0.025 / 10–14 | Boss darbesi; `Prefabs/Enemies/Boss_Judge.prefab:3989`, `Prefabs/Enemies/Boss_Judge.prefab:3996` |

Kodda sabit (ayarlanamıyor):

- Hitstop API varsayılanı 0.05 sn / 0.03; fizik adımı tabanı 0.000001 sn. (`Combat/HitstopManager.cs:64`, `Combat/HitstopManager.cs:77`)
- Ghoul kritik/stun/ölüm hitstop süre-ölçekleri 0.04/0.04, 0.08/0.02, 0.07/0.03'tür. (`Combat/BasicEnemyAI.cs:1388`, `Combat/BasicEnemyAI.cs:1428`, `Combat/BasicEnemyAI.cs:1555`)
- `Karşı Hüküm` darbesi trauma 0.55, FOV −5°, hitstop 0.10 sn/0.02 verir. (`Player/PlayerParryController.cs:269`, `Player/PlayerParryController.cs:276`)
- Pompalı trauma 0.35, pitch punch 4.2°, yaw ±1.1° ister. (`Weapons/GothicShotgunWeapon.cs:169`)
- 36 gib (4 baş, 12 kemik, kalan 20 et), 12 tracer; tracer 0.06 sn görünür. (`Combat/CombatVFXManager.cs:166`, `Combat/CombatVFXManager.cs:183`, `Combat/CombatVFXManager.cs:736`)
- Duvar isabeti 12 kıvılcım +6 toz; genel gib ömrü 4.5–7, baş 7–11 sn. (`Combat/CombatVFXManager.cs:808`, `Combat/CombatVFXManager.cs:815`, `Combat/CombatVFXManager.cs:894`, `Combat/CombatVFXManager.cs:925`)
- Leke yüzey payı 0.0035 m; normal eşikleri zemin ≥0.55, duvar |y|≤0.35. (`Combat/BloodDecalManager.cs:362`, `Combat/BloodDecalManager.cs:382`)
- Sayı kapasitesi 32; normal/kritik font 17/24; iyileşme sayısı 1.1× ömür ve 1.15× yükseliş; son temel ömrün %35'inde solma. (`Combat/DamageNumberSystem.cs:94`, `Combat/DamageNumberSystem.cs:227`, `Combat/DamageNumberSystem.cs:234`, `Combat/DamageNumberSystem.cs:299-300`, `Combat/DamageNumberSystem.cs:374`)
- Eşzamanlı yönlü darbe göstergesi kapasitesi 4; acı vignette tavanı 0.85 alfa. (`Player/PlayerDamageFeedback.cs:66`, `Player/PlayerDamageFeedback.cs:170`)
- FOV kick −12…22°, toparlanma 6/sn; punch görüntü sınırı pitch ±9°, yaw ±5°. (`Player/PlayerLook.cs:316`, `Player/PlayerLook.cs:349`, `Player/Feel/PlayerCameraFeel.cs:174`)
- Yay delta sınırı 0.05 sn, alt adım en fazla 1/480 sn; iniş yoğunluğu 22 m/sn'de doyar. (`Player/Feel/Spring.cs:16`, `Player/Feel/Spring.cs:22`, `Player/Feel/PlayerCameraFeel.cs:196`)
- 6 adet 2D /12 adet 3D ses; hitmarker/et/sekme aralığı 0.045/0.03/0.05 sn. (`Combat/CombatAudio.cs:148`, `Combat/CombatAudio.cs:322`, `Combat/CombatAudio.cs:340`, `Combat/CombatAudio.cs:377`)

## 8. Acceptance Criteria

Normal, etkisiz statlar ve boş başlangıç geri bildirim durumuyla sınanır; zamanlar ilgili scaled/unscaled saate göredir.

- Saat 1/0.02 iken 0.10 sn /0.02 hitstop fizik adımını 0.0004 yapar; bitince 1/0.02 geri gelir. (`Combat/HitstopManager.cs:64`, `Combat/HitstopManager.cs:108`)
- Pause sırasında kalan hitstop süresi değişmez ve yeni istek alınmaz. (`Combat/HitstopManager.cs:48`, `Combat/HitstopManager.cs:66`)
- Normal et isabeti 20, kritik et isabeti 40 kan damlası ister; kritik 28 kıvılcım ekler. (`Combat/CombatVFXManager.cs:781`, `Combat/CombatVFXManager.cs:799`, `Prefabs/Systems/CombatSystems.prefab:86`, `Prefabs/Systems/CombatSystems.prefab:89`)
- Sayı temel ömrü 0.7 simülasyon saniyesidir; 33. eşzamanlı istek ilk slotu ezer. (`Combat/DamageNumberSystem.cs:267`, `Combat/DamageNumberSystem.cs:334`, `Prefabs/Systems/CombatSystems.prefab:109`)
- FOV kick +4 ardından +2 olunca +4 kalır; ardından −5 isteği −5 yapar. (`Player/PlayerLook.cs:308`)
- 4 m/sn iniş kamera kick'i üretmez; 13 m/sn inişte normalize yoğunluk 0.5'tir. (`Player/Feel/PlayerCameraFeel.cs:195`)
- SFX düzeyi 0 olduğunda havuzdan çalınan combat sesinin volume değeri 0 olur. (`Combat/CombatAudio.cs:434`, `Combat/CombatAudio.cs:446`)

## Açık Konular

- **SORU:** Kritik sayıda altın sarısı mı, vault'taki kırmızı mı hedefleniyor? Okunabilirlik niyeti farklı. (`documentation/retro-fps/HitstopAndAudioFeedback.md:60`, `Prefabs/Systems/CombatSystems.prefab:113`)
- **SORU:** Bilinear filtre ve `LegacyRuntime.ttf` mevcut estetiğin parçası mı? Vault farklı bir piksel görünümü istiyor. (`documentation/retro-fps/CombatVFXAndDecalSystem.md:43`, `documentation/retro-fps/HitstopAndAudioFeedback.md:59`, `Combat/CombatVFXManager.cs:218`, `Combat/DamageNumberSystem.cs:218`)
- **Çelişki:** vault kritik sayıyı kırmızı ve fontu piksel olarak tanımlar; kod/prefab altın `(1,0.82,0.12,1)` ve `LegacyRuntime.ttf` kullanır. (`documentation/retro-fps/HitstopAndAudioFeedback.md:59`, `documentation/retro-fps/HitstopAndAudioFeedback.md:60`, `Combat/DamageNumberSystem.cs:218`, `Prefabs/Systems/CombatSystems.prefab:113`)
- **Çelişki:** vault Point filter ister; VFX ve leke dokuları Bilinear kullanır. (`documentation/retro-fps/CombatVFXAndDecalSystem.md:43`, `Combat/CombatVFXManager.cs:218`, `Combat/BloodDecalManager.cs:99`)
- **Çelişki:** vault global Y=0.0035 ve daima yukarı normal der; kod duvarı destekler, gerçek temas yüzeyinden 0.0035 m kaldırır. (`documentation/retro-fps/CombatVFXAndDecalSystem.md:57`, `Combat/BloodDecalManager.cs:366`, `Combat/BloodDecalManager.cs:382`)
- **Çelişki:** vault karakter/mermi katmanlarını maskeden çıkarır; kod maskesi tüm katmanlar, eleme bileşen/ad üzerinden. (`documentation/retro-fps/CombatVFXAndDecalSystem.md:56`, `Combat/BloodDecalManager.cs:46`, `Combat/BloodDecalManager.cs:332`)
- **Çelişki:** vault pitchVariation 0–0.06 der; prefab 0.8 saklar. Gauntlet 0.06 override eder, yardımcı fonksiyon da 0.06'da kırpar. (`documentation/retro-fps/GameFeelArchitecture.md:168`, `Prefabs/Systems/CombatSystems.prefab:70`, `Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity:19426`, `Combat/CombatAudio.cs:408`)
- **Çelişki:** vault kılıç punch −0.6/−2.2°, finisher hitstop 0.08/0.02 ve stun 1.2 sn der; prefab −1.1/−3°, 0.10/0.02 ve 1 sn'dir. (`documentation/retro-fps/GameFeelArchitecture.md:209`, `documentation/retro-fps/GameFeelArchitecture.md:121`, `documentation/retro-fps/GameFeelArchitecture.md:161`, `Prefabs/Player/Player.prefab:1249`, `Prefabs/Player/Player.prefab:1247`, `Prefabs/Player/Player.prefab:1232`)
- **EKSİK:** vault örneklerindeki `SpawnBloodSplash`/`SpawnDecal` API adları güncel kodda yok; karşılıklar `SpawnHitImpact`/`StampDecal` ve splatter yardımcıları. (`documentation/retro-fps/CombatVFXAndDecalSystem.md:65`, `Combat/CombatVFXManager.cs:773`, `Combat/BloodDecalManager.cs:357`, `Combat/BloodDecalManager.cs:415`)
- `SpawnBladeSlashArc` boş; yorum kullanıcı tercihiyle kaldırıldığını söylüyor. Yeniden eklenecek özellik olarak varsayılmadı. (`Combat/CombatVFXManager.cs:743`)
- **EKSİK:** CombatSystems'teki atanabilir ses klipleri boş; mevcut fallback sentetiktir. (`Prefabs/Systems/CombatSystems.prefab:51`, `Combat/CombatAudio.cs:190`)
- **Kural sapması:** ilk leke erişimi gameplay Update yolunda GameObject, doku, materyal ve havuz oluşturabilir. (`Combat/CombatVFXManager.cs:785`, `Combat/BloodDecalManager.cs:36`, `Combat/BloodDecalManager.cs:71`, `Combat/BloodDecalManager.cs:235`)
- **Kural sapması:** hit kaynaklı leke sorguları `GetComponentInParent` çağırır; hasar flinch'inde eksik viewmodel önbelleği de bileşen arar. (`Combat/BloodDecalManager.cs:332`, `Player/PlayerDamageFeedback.cs:200`)
- **Kural sapması:** VFX/leke/ses nesneleri prefab yerine prosedürel oluşturulur. Başlangıç tahsisi tek başına her kare GC kanıtı değildir. (`Combat/CombatVFXManager.cs:590`, `Combat/BloodDecalManager.cs:261`, `Combat/CombatAudio.cs:176`)
- **Kural sapması:** ses sınırları, kamera kick sınırları, havuzlar ve birçok geri bildirim süresi kodda sabittir. (`Combat/CombatAudio.cs:322`, `Player/PlayerLook.cs:316`, `Combat/DamageNumberSystem.cs:94`, `Combat/CombatVFXManager.cs:736`)
- **SORU:** `ReduceMotion` ayarı kamera sarsıntısı, FOV zıplaması ve kafa sallanmasını (`PlayerLook`, `PlayerCameraFeel`) da kapatmalı mı? Şu an yalnız hasar irkilmesi/ekran kenarı nabzı ve PostFx darbesi azaltılır; bkz. [atmosphere-rendering.md](atmosphere-rendering.md), [menus-pause-settings.md](menus-pause-settings.md). (`Player/PlayerLook.cs:66`, `Player/Feel/PlayerCameraFeel.cs:100`, `Player/PlayerDamageFeedback.cs:191`)
