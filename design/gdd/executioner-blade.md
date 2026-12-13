# İnfazcı Kılıcı (Executioner Blade)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Prefabs/Player/Player.prefab` (P).
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> `P:satır` prefab kaynağıdır; `documentation/` ve `Graduation Project/` proje köküne göredir.
> Kod ve YAML okundu; çalışma zamanı ve elle oynanış doğrulanmadı.

## 1. Overview

Cephanesiz, yeni basışlarla ilerleyen üçlü kombo. İkincil saldırı atılma veya
yüksekliğe göre ölçeklenen çakılmadır. Bitirici Sunder hazırlar; önceden sersemlemiş
hedefe atılma Blood Harvest verir. (`Weapons/WeaponBase.cs:33`, `Weapons/ExecutionerBladeWeapon.cs:261`, `Weapons/ExecutionerBladeWeapon.cs:366`, `Weapons/ExecutionerBladeWeapon.cs:404`, `Weapons/ExecutionerBladeWeapon.cs:459`)

## 2. Player Fantasy

Oyuncu hareket hızını yakın dövüş hasarına çevirir; sersemletilmiş hedefe atılarak
can ve kısa hız takviyesi kazanır. Bitiriciyle işaretlediği hedefte ateşli silaha geçer.
(`documentation/retro-fps/WeaponArsenalArchitecture.md:125`, `documentation/retro-fps/WeaponArsenalArchitecture.md:133`, `documentation/retro-fps/WeaponArsenalArchitecture.md:142`, `documentation/retro-fps/WeaponArsenalArchitecture.md:150`)

## 3. Detailed Rules

- **Girdi:** 2 ile seçilir. Her sol tık bir saldırı isteğidir; basılı tutma tekrar
  üretmez. (`Weapons/WeaponController.cs:311`, `Weapons/WeaponController.cs:410`, `Weapons/ExecutionerBladeWeapon.cs:150`)
- **Kombo:** 1→2→3→1; temel hasarlar 34/42/71.11, üçüncü hasar ×1.35'tir.
  Beklemeler 0.22/0.22/0.44 sn; son saldırı başlangıcından 0.70 sn aşılınca
  ilk adıma döner. (`Weapons/BladeComboState.cs:116`, `Weapons/BladeComboState.cs:49`, `P:1218`, `P:1219`, `P:1220`, `P:1221`, `P:1224`, `P:1225`, `P:1226`, `P:1229`)
- İlk iki vuruş anlıktır; üçüncü 0.10 sn sonra çözülür. Son 0.15 sn'de tek
  basış tamponlanır; bekleyen bitirici sırasında da basış kabul edilir.
  (`Weapons/ExecutionerBladeWeapon.cs:290`, `Weapons/BladeComboState.cs:59`, `Weapons/BladeComboState.cs:84`, `P:1227`, `P:1228`)
- **Kesik alanı:** 3.4 m overlap, toplam 85° koni; collider merkezine açı ve
  dünya görüş hattı aranır. Sahip başına tekrar vuruş engellenir; baş Hitbox
  çarpanı kullanılmaz. (`Weapons/ExecutionerBladeWeapon.cs:330`, `Weapons/ExecutionerBladeWeapon.cs:608`, `P:1222`, `P:1223`)
- **Bitirici:** menzil ×1.15, açı ×0.75; yaşayan hedefte 4 sn ×1.25 Sunder,
  sersemletilebilir hedefte 1 sn stun ve 12 itki dener.
  (`Weapons/ExecutionerBladeWeapon.cs:334`, `Weapons/ExecutionerBladeWeapon.cs:366`, `P:1230`, `P:1231`, `P:1232`, `P:1233`, `P:1238`, `P:1239`)
- **Savunma:** tüm temaslar guard ile engellendiyse kombo sıfırlanır ve +0.30 sn
  toparlanma eklenir. Başka hedefte başarılı hasar varsa sekme olmaz.
  (`Weapons/ExecutionerBladeWeapon.cs:389`, `Weapons/BladeComboState.cs:109`, `P:1236`)
- İlk iki vuruş yerde, en yakın vurulan düşman 1.6 m'den uzaktaysa ona doğru
  2.5 itki verir. (`Weapons/ExecutionerBladeWeapon.cs:394`, `P:1234`, `P:1235`)
- **Speed Edge:** yalnızca kombo yatay hıza göre güçlenir; 8 ve altında ×1,
  13 ve üstünde ×1.35. (`Weapons/ExecutionerBladeWeapon.cs:268`, `Weapons/ExecutionerBladeWeapon.cs:300`, `P:1240`, `P:1241`, `P:1242`)
- **QuickSwipe:** Karşı Hüküm 25 temel hasarlı normal koni kesik çağırır;
  kombo ilerlemez. Speed Edge, Sunder, mermi kesme, kombo hitstop/sekme/adım
  işlemleri uygulanmaz. (`Weapons/ExecutionerBladeWeapon.cs:251`, `Weapons/ExecutionerBladeWeapon.cs:380`, `P:1263`)
- **İkincil seçim:** havada ve kamera ileri Y değeri kesin olarak -0.42'den
  küçükse çakılma; diğer durumlarda atılma. Sayaçları ayrıdır.
  (`Weapons/BladeAltState.cs:19`, `Weapons/BladeAltState.cs:23`, `P:1308`)
- **Atılma:** 28 m/sn, 0.22 sn; dokunulmazlık vermez. Yerde aşağı bakarken yatay
  düzleme indirgenir (yatay büyüklük ≤0.01 ise gövde ilerisi kullanılır); havada
  veya yukarı bakışta tam 3B kamera yönüne gider. Hasar hareket boyunca temasla
  değil, başlangıçtaki sıralanmış spherecast ile bir kez hesaplanır. 95 hasar,
  7.5 m tarama, 0.75 m yarıçap; dünya engeli mesafeyi kırpar.
  (`Weapons/ExecutionerBladeWeapon.cs:419`, `Weapons/ExecutionerBladeWeapon.cs:430`, `Weapons/ExecutionerBladeWeapon.cs:435`, `P:1266`, `P:1267`, `P:1268`, `P:1273`, `P:1274`, `P:1275`)
- Atılma beklemesi 2.2 sn; en az bir düşman öldürülürse 0.10 sn'ye atanır.
  Birincil 0.35 sn geciktirilir. (`Weapons/ExecutionerBladeWeapon.cs:414`, `Weapons/ExecutionerBladeWeapon.cs:479`, `P:1269`, `P:1276`, `P:1279`)
- **Blood Harvest:** vuruştan önce canlı ve sersemlemiş hedef gerekir. Hedef/stun
  sekansı başına bir, atılma başına en fazla bir ödül; öldüren vuruş da sayılır.
  (`Weapons/ExecutionerBladeWeapon.cs:459`, `Weapons/BloodHarvestTracker.cs:21`)
- Ödül 20 temel iyileşme, 125 overheal tavanı, 1.5 sn ×1.35 hızdır.
  HarvestHeal, HealReceived ve OverhealCap uygulanır; can artmasa da hız verilir.
  (`Weapons/ExecutionerBladeWeapon.cs:503`, `Player/PlayerHealth.cs:208`, `P:1270`, `P:1271`, `P:1283`, `P:1284`)
- **Çakılma:** başlangıç yüksekliğini kaydeder, 34 m/sn aşağı hareket başlatır;
  hasar inişte çözülür. Başlangıç beklemesi 1.25 sn, inişte 1 sn'ye atanır;
  birincil 0.5 sn gecikir. (`Weapons/ExecutionerBladeWeapon.cs:515`, `Weapons/ExecutionerBladeWeapon.cs:527`, `P:1288`, `P:1289`, `P:1290`, `P:1309`)
- Yükseklik 1→6 m için hasar 45→120, yarıçap 3→5.5 m, stun 0.5→1.8 sn.
  Alan içinde mesafe hasar düşüşü yoktur. (`Weapons/SlamImpactScaling.cs:24`, `Weapons/ExecutionerBladeWeapon.cs:548`, `P:1291`, `P:1292`, `P:1294`, `P:1295`, `P:1296`, `P:1297`, `P:1298`, `P:1299`)
- Kredili yükseklik ≥3.5 m ise hasardan önce 2 sn guard break denenir; stun
  başarılı hasardan sonradır. (`Weapons/ExecutionerBladeWeapon.cs:561`, `P:1300`, `P:1301`)
- Aynı havada kalışta atılma yapıldıysa çakılmanın yükseklik kredisi en fazla
  4 m'dir. Yere temas atılma işaretini temizler; aktif atılma istisnadır.
  (`Weapons/BladeAltState.cs:27`, `Weapons/BladeAltState.cs:47`, `Weapons/ExecutionerBladeWeapon.cs:228`, `P:1293`)
- **Mermi kesme:** kombo 2.8 m/±75°, aktif atılma 1.8 m/±90° içinde
  yansıtılmamış mermileri yok eder; dünya görüşü aramaz.
  (`Weapons/ExecutionerBladeWeapon.cs:305`, `Weapons/ExecutionerBladeWeapon.cs:209`, `Weapons/ExecutionerBladeWeapon.cs:311`, `P:1318`, `P:1319`, `P:1320`, `P:1321`)
- Hasar `DamageDealt×MeleeDamage` kullanır; FireRate ve doğrudan zorluk çarpanı
  okumaz. (`Weapons/ExecutionerBladeWeapon.cs:575`)

## 4. Formulas

- **Hız çarpanı:** `E=1+clamp01((v-8)/5)×0.35`; v yatay hızdır.
  v=10.5 → E=1.175; ilk kesik 34×1.175=39.95.
  (`Weapons/BladeSpeedEdge.cs:9`, `P:1218`, `P:1240`, `P:1241`, `P:1242`)
- **Kombo hasarı:** `D=B×E×A×M×K`; A DamageDealt, M MeleeDamage,
  K bitiricide 1.35, diğerlerinde 1'dir. Sabitken bitirici 71.11×1.35=95.9985;
  tam kombo 34+42+95.9985=171.9985. (`Weapons/ExecutionerBladeWeapon.cs:307`, `Weapons/ExecutionerBladeWeapon.cs:333`, `Weapons/ExecutionerBladeWeapon.cs:355`, `Weapons/ExecutionerBladeWeapon.cs:575`, `P:1218`, `P:1219`, `P:1220`, `P:1229`)
- **İdeal zaman:** saldırılar 0/0.22/0.44 sn'de başlar; bitirici 0.54'te vurur,
  yeni döngü 0.88'de açılır. Nominal DPS 171.9985/0.88≈195.45; hitstop,
  kare gecikmesi ve savunma hariçtir. (`Weapons/BladeComboState.cs:116`, `P:1224`, `P:1225`, `P:1226`, `P:1227`)
- **Bitirici alanı:** menzil 3.4×1.15=3.91 m; tam açı 85×0.75=63.75°.
  (`Weapons/ExecutionerBladeWeapon.cs:334`, `P:1222`, `P:1223`, `P:1230`, `P:1231`)
- **Atılma:** `D=95×A×M`; M=1.45 →137.75. Kritik bayrağı true olsa da
  ayrıca ×1.35 uygulanmaz. Engelsiz nominal yol 28×0.22=6.16 m'dir.
  (`Weapons/ExecutionerBladeWeapon.cs:430`, `Weapons/ExecutionerBladeWeapon.cs:467`, `P:1266`, `P:1267`, `P:1268`)
- **Hasat:** `yeniCan=min(C,eskiCan+HealReceived(HarvestHeal(20)))`;
  C etkin overheal tavanıdır. Değiştiricisiz 115→125, gerçek kazanç 10.
  (`Weapons/ExecutionerBladeWeapon.cs:506`, `Player/PlayerHealth.cs:213`, `P:1270`, `P:1283`)
- **Çakılma:** `h=min(max(0,başlangıçY-inişY),krediTavanı)`;
  `t=clamp01((h-1)/5)`, `D=45+75t`, `R=3+2.5t`, `stun=0.5+1.3t`.
  h=4 → t=0.6, D=90, R=4.5 m, stun=1.28 sn; guard break eşiği aşılır.
  (`Weapons/SlamImpactScaling.cs:24`, `Weapons/ExecutionerBladeWeapon.cs:561`, `P:1291`, `P:1292`, `P:1294`, `P:1295`, `P:1296`, `P:1297`, `P:1298`, `P:1299`, `P:1300`)

## 5. Edge Cases

- Bitirici gecikme sonunda güncel kamera ve hızı kullanır; başlangıç anını
  saklamaz. (`Weapons/ExecutionerBladeWeapon.cs:205`, `Weapons/ExecutionerBladeWeapon.cs:300`)
- Kılıfa alma tamponu, bekleyen bitiriciyi ve atılma mermi kesmesini iptal eder;
  atılma veya çakılma da tamponu ve bekleyen bitiriciyi iptal eder; sayaçlar
  ilerler. Başlatılmış çakılma inişi kılıfa almayla sürer.
  (`Weapons/ExecutionerBladeWeapon.cs:218`, `Weapons/ExecutionerBladeWeapon.cs:244`, `Weapons/ExecutionerBladeWeapon.cs:415`, `Weapons/ExecutionerBladeWeapon.cs:518`, `Weapons/ExecutionerBladeWeapon.cs:529`, `Weapons/BladeComboState.cs:102`)
- Kanca veya yeni atılma çakılmanın iniş callback'ini siler.
  (`Player/PlayerMovement.cs:705`, `Player/PlayerMovement.cs:789`)
- Dolu atılma/engel tamponunda hareket başlamıştır ama hasar çözülmez;
  dolu görüş tamponunda görünürlük reddedilir. Kesik/çakılma overlap doluluğu
  reddedilmez, sonuç eksik kalabilir. (`Weapons/ExecutionerBladeWeapon.cs:336`, `Weapons/ExecutionerBladeWeapon.cs:439`, `Weapons/ExecutionerBladeWeapon.cs:453`, `Weapons/ExecutionerBladeWeapon.cs:548`, `Weapons/ExecutionerBladeWeapon.cs:637`)
- Harvest defteri girişleri geri kazanılmaz; 512 farklı hedef dolunca yeni
  hedefe ödül verilmez. (`Weapons/BloodHarvestTracker.cs:15`, `Weapons/BloodHarvestTracker.cs:28`, `P:1272`)
- 1 m altı çakılma da hafif uç değerini verir; asgari yükseklik başlatma
  koşulu değildir. (`Weapons/SlamImpactScaling.cs:24`, `P:1291`)

## 6. Dependencies

- **Bağımlı olduğu:** `Silah çekirdeği`, `Dövüş çekirdeği` (guard/stun/hasar vekili),
  `Stat katmanı` (melee/Harvest statları; `Lanet/lütuf kartları` üzerinden beslenir), `Girdi ve kontroller`, `Oyuncu hareketi`, `Oyuncu canı, overheal, ölüm`, `Can küresi ve cephane düşüşü` (ayrı hasat ekonomisi), `Boss çerçevesi + Yargıç` (stun durumu), `Oyun hissi`, `Ses`.
  (`Weapons/ExecutionerBladeWeapon.cs:182`, `Weapons/ExecutionerBladeWeapon.cs:503`, `Weapons/ExecutionerBladeWeapon.cs:575`, `Weapons/ExecutionerBladeWeapon.cs:578`, `Weapons/ExecutionerBladeWeapon.cs:608`, `Editor/CurseCardBuilder.cs:40`)
- **Buna bağımlı:** `Karşı Hüküm` (QuickSwipe); `Tekrarlı Arbalet` ve `Gotik Pompalı + Meat Hook`
  (Sunder hasar bonusu; kancayla çakılma iptali).
  (`Weapons/WeaponController.cs:262`, `Weapons/WeaponBase.cs:133`, `Player/PlayerMovement.cs:705`)

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.

| Değer | Prefab | Önerilen aralık | Etkisi / kaynak |
|---|---|---|---|
| Kesik / geri kesik / bitirici temel | 34 / 42 / 71.11 | 32–36 / 40–44 / 68–74 | Kombo; `P:1218`, `P:1219`, `P:1220` |
| Kombo sıfırlama | 0.70 sn | 0.65–0.80 | Zincir hafızası; `P:1221` |
| Menzil / tam açı | 3.4 m / 85° | 3.2–3.6 / 80–90 | Temas; `P:1222`, `P:1223` |
| Adım beklemeleri | 0.22 / 0.22 / 0.44 sn | 0.20–0.24 / 0.20–0.24 / 0.40–0.48 | Tempo; `P:1224`, `P:1225`, `P:1226` |
| Bitirici kurma / tampon | 0.10 / 0.15 sn | 0.08–0.12 / 0.12–0.18 | Girdi; `P:1227`, `P:1228` |
| Kritik / bitirici menzil / açı çarpanı | 1.35 / 1.15 / 0.75 | 1.30–1.40 / 1.10–1.20 / 0.70–0.80 | Bitirici; `P:1229`, `P:1230`, `P:1231` |
| Bitirici stun / itki | 1 sn / 12 | 0.8–1.2 / 10–14 | Kontrol; `P:1232`, `P:1233` |
| Adım eşiği / itkisi | 1.6 m / 2.5 | 1.4–1.8 / 2–3 | Yaklaşma; `P:1234`, `P:1235` |
| Guard toparlanma / punch | 0.30 sn / 2 | 0.25–0.35 / 1.5–2.5 | Sekme; `P:1236`, `P:1237` |
| Sunder süre / çarpan | 4 sn / 1.25 | 3.5–4.5 / 1.20–1.30 | Silah rotasyonu; `P:1238`, `P:1239` |
| Speed Edge alt / üst hız / bonus | 8 / 13 / 0.35 | 7.5–8.5 / 12–14 / 0.30–0.40 | Hız ödülü; `P:1240`, `P:1241`, `P:1242` |
| Hafif / ağır hitstop; ölçek | 0.035 / 0.10 sn; 0.05 / 0.02 | 0.030–0.040 / 0.08–0.12; 0.04–0.06 / 0.015–0.025 | Vuruş hissi; `P:1245`, `P:1246`, `P:1247`, `P:1248` |
| QuickSwipe hasar / animasyon | 25 / 0.18 sn | 23–27 / 0.16–0.20 | Karşı Hüküm; `P:1263`, `P:1264` |
| Atılma hasar / hız / süre / bekleme | 95 / 28 / 0.22 / 2.2 sn | 90–100 / 26–30 / 0.20–0.24 / 2–2.4 | Hücum; `P:1266`, `P:1267`, `P:1268`, `P:1269` |
| Harvest can / hız süresi / kapasite | 20 / 1.5 sn / 512 | 18–22 / 1.3–1.7 / 512–640 | Ödül/defter; `P:1270`, `P:1271`, `P:1272` |
| Atılma tarama / yarıçap | 7.5 / 0.75 m | 7–8 / 0.65–0.85 | Hasar erişimi; `P:1273`, `P:1274` |
| Yön asgari kare büyüklüğü | 0.01 | 0.008–0.012 | Yön yedeği; `P:1275` |
| Atılma birincil toparlanma / öldürme reset | 0.35 / 0.10 sn | 0.30–0.40 / 0.08–0.12 | Zincir tempo; `P:1276`, `P:1279` |
| Harvest tavan / hız çarpanı | 125 / 1.35 | 120–130 / 1.30–1.40 | Taşan can/hız; `P:1283`, `P:1284` |
| Çakılma hız / başlangıç / iniş bekleme | 34 / 1.25 / 1 sn | 32–36 / 1.1–1.4 / 0.9–1.1 | İniş tempo; `P:1288`, `P:1289`, `P:1290` |
| Alt / üst / atılma sonrası yükseklik | 1 / 6 / 4 m | 0.8–1.2 / 5.5–6.5 / 3.5–4.5 | Ölçekleme; `P:1291`, `P:1292`, `P:1293` |
| Çakılma hafif / ağır hasar | 45 / 120 | 42–48 / 114–126 | Alan hasarı; `P:1294`, `P:1295` |
| Çakılma hafif / ağır yarıçap | 3 / 5.5 m | 2.8–3.2 / 5–6 | Alan; `P:1296`, `P:1297` |
| Çakılma hafif / ağır stun | 0.5 / 1.8 sn | 0.4–0.6 / 1.6–2 | Kontrol; `P:1298`, `P:1299` |
| Guard yükseklik / süre / görüş yüksekliği | 3.5 m / 2 sn / 0.5 m | 3.3–3.7 / 1.8–2.2 / 0.4–0.6 | Kalkan/görüş; `P:1300`, `P:1301`, `P:1302` |
| Çakılma bakış / birincil toparlanma | -0.42 / 0.5 sn | -0.46–-0.38 / 0.45–0.55 | Mod seçimi; `P:1308`, `P:1309` |
| Çakılma itki Y / hız | 0.35 / 4.5 | 0.30–0.40 / 4–5 | Hedef itme; `P:1314`, `P:1315` |
| Mermi kesme | Açık | Açık/kapalı | Savunma; `P:1317` |
| Kombo kesme yarıçap / yarım açı | 2.8 m / 75° | 2.6–3 / 70–80 | Mermi konisi; `P:1318`, `P:1319` |
| Atılma kesme yarıçap / yarım açı | 1.8 m / 90° | 1.6–2 / 85–95 | Hücum koruması; `P:1320`, `P:1321` |
| Kesme hitstop / ölçek | 0.04 sn / 0.05 | 0.035–0.045 / 0.04–0.06 | Kesme hissi; `P:1322`, `P:1323` |

Kodda sabit (ayarlanamıyor): overlap/atılma/görüş/hedef dizileri 32;
kombo zaman toleransı 0.0000001; atılma çıkışı yürüyüş×1.35;
çakılma başlangıcında yatay hız ×0.25, her hareket güncellemesinde ×0.85.
(`Weapons/ExecutionerBladeWeapon.cs:132`, `Weapons/BladeComboState.cs:8`, `Player/PlayerMovement.cs:818`, `Player/PlayerMovement.cs:851`, `Player/PlayerMovement.cs:861`)

## 8. Acceptance Criteria

Normal, statlar 1, hız ≤8; savunmasız test hedefi. Zamanlar oyun zamanıdır.

- Yeni basışlarla kombo 34, 42, 95.9985 hasar verir; üçüncü vuruş 0.10 sn
  kurma dolmadan hasar vermez. (`Weapons/ExecutionerBladeWeapon.cs:290`, `Weapons/ExecutionerBladeWeapon.cs:355`, `P:1218`, `P:1219`, `P:1220`, `P:1227`, `P:1229`)
- Hız 13 iken ilk kesik 45.9 hasar verir. (`Weapons/BladeSpeedEdge.cs:9`, `P:1218`, `P:1241`, `P:1242`)
- Hasatta 115 can 125 olur; aynı stun sekansında ikinci hasat can/hız ödülü
  üretmez. (`Player/PlayerHealth.cs:221`, `Weapons/BloodHarvestTracker.cs:34`, `P:1270`, `P:1283`)
- Sersemlememiş hedefi atılmayla öldürmek hasat vermez; atılma beklemesi
  0.10 sn olur. (`Weapons/BloodHarvestTracker.cs:24`, `Weapons/ExecutionerBladeWeapon.cs:479`, `P:1279`)
- 4 m kredili çakılma 90 hasar, 4.5 m alan, kabul eden hedefte 1.28 sn stun
  verir; guard break 2 sn istenir. (`Weapons/SlamImpactScaling.cs:24`, `Weapons/ExecutionerBladeWeapon.cs:561`, `P:1294`, `P:1295`, `P:1296`, `P:1297`, `P:1298`, `P:1299`, `P:1301`)
- Havada ileriY=-0.42 iken atılma, -0.43 iken çakılma seçilir.
  (`Weapons/BladeAltState.cs:19`, `P:1308`)

## Açık Konular

- **Çelişki:** eski diyagram 45/55/95 kombo der (`documentation/retro-fps/WeaponArsenalArchitecture.md:56`); prefab 34/42/71.11×1.35 kullanır (`P:1218`, `P:1219`, `P:1220`, `P:1229`, `Weapons/ExecutionerBladeWeapon.cs:355`).
- **Çelişki:** diyagram havayı çakılma olarak özetler (`documentation/retro-fps/WeaponArsenalArchitecture.md:57`); kod havada yatay/yukarı bakışta da atılır (`Weapons/BladeAltState.cs:19`).
- **Çelişki:** vault tekrar korumasında HashSet zorunlu der (`documentation/retro-fps/DualLoadoutAndWeapons.md:89`); kod 32 referanslık sabit dizi kullanır (`Weapons/ExecutionerBladeWeapon.cs:135`, `Weapons/ExecutionerBladeWeapon.cs:611`).
- **Çelişki:** vault `starving_steel` için Harvest 40 ve melee ×1.5 der (`documentation/retro-fps/WeaponArsenalArchitecture.md:157`); asset +%45 melee ve ×1.75 Harvest, yani 35 verir (`Graduation Project/Assets/_Project/Data/Araf/Cards/Card_starving_steel.asset:23`, `Graduation Project/Assets/_Project/Data/Araf/Cards/Card_starving_steel.asset:27`, `Editor/CurseCardBuilder.cs:41`).
- **Çelişki:** vault kombo sırasıyla artan pitch der (`documentation/retro-fps/WeaponArsenalArchitecture.md:165`); kesik 1.05, geri kesik 0.95'tir, bitirici ayrı ses çağırır (`P:1256`, `P:1257`, `Weapons/ExecutionerBladeWeapon.cs:282`).
- **SORU:** nokta temasında atılma isabeti garanti edilecek mi? Vault garanti eder; kod ayrı başlangıç overlap sorgusu yapmaz, çalışma zamanı doğrulanmadı. (`documentation/retro-fps/WeaponArsenalArchitecture.md:141`, `Weapons/ExecutionerBladeWeapon.cs:445`)
- **SORU:** 512 hedeflik hasat defterinin dolması kabul ediliyor mu? Giriş geri kazanımı yoktur. (`P:1272`, `Weapons/BloodHarvestTracker.cs:28`)
- **SORU:** 7.5 m hasar taraması ile 6.16 m nominal yol farkı isteniyor mu? Hasar hareketten önce çözülür. (`P:1273`, `P:1267`, `P:1268`, `Weapons/ExecutionerBladeWeapon.cs:430`, `Weapons/ExecutionerBladeWeapon.cs:445`)
- **Kural sapması:** oynanış kapasiteleri ve hareket çarpanları kodda sabittir. (`Weapons/ExecutionerBladeWeapon.cs:132`, `Player/PlayerMovement.cs:818`, `Player/PlayerMovement.cs:861`)
- **Kural sapması:** Update vuruş yolundaki önbellek kaçırması bileşen arar/büyüyebilir; Sunder aboneliği tahsis riski taşır. GC ölçülmedi. (`Weapons/ExecutionerBladeWeapon.cs:351`, `Weapons/WeaponBase.cs:176`, `Weapons/WeaponBase.cs:238`, `Combat/SunderMarks.cs:44`)
