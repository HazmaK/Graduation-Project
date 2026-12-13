# Gotik Pompalı + Et Kancası (Gothic Shotgun + Meat Hook)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Prefabs/Player/Player.prefab` (P).
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> `P:satır` prefab kaynağıdır; `documentation/` yolları proje köküne göredir.
> Kod ve YAML okundu; çalışma zamanı ve elle oynanış doğrulanmadı.

## 1. Overview

Yeni basışla ateş eden hitscan pompalı. Atış iki fişek tüketir; saçma hasarları
Hitbox/hedef referansına göre toplanır. Ücretsiz ikincil, uygun hedefe kanca
takıp oyuncuyu çeker. (`Weapons/GothicShotgunWeapon.cs:48`, `Weapons/GothicShotgunWeapon.cs:117`, `Weapons/GothicShotgunWeapon.cs:178`, `Weapons/GothicShotgunWeapon.cs:227`)

## 2. Player Fantasy

Oyuncu kancayla mesafeyi kapatır ve yakın temasta yüksek toplu hasar verir.
Havada atış veya sapan zıplaması, kanca yaklaşımından çıkış sağlar.
(`documentation/retro-fps/DualLoadoutAndWeapons.md:68`, `documentation/retro-fps/WeaponArsenalArchitecture.md:111`, `documentation/retro-fps/WeaponArsenalArchitecture.md:115`)

## 3. Detailed Rules

- **Girdi:** 3 ile seçilir; yeni sol tık atış, yeni sağ tık kanca isteğidir.
  Çekilirken Space sapan zıplaması yapar. (`Weapons/WeaponController.cs:316`, `Weapons/WeaponController.cs:410`, `Player/PlayerMovement.cs:761`)
- **Atış:** 2 fişek birlikte tüketilir. 18 saçmanın her biri 18 temel hasar;
  temel atış aralığı 0.95 sn, ray menzili 42 m'dir.
  (`Weapons/GothicShotgunWeapon.cs:50`, `Weapons/GothicShotgunWeapon.cs:121`, `P:158`, `P:159`, `P:160`, `P:161`)
- **Dağılım:** 5.8 parametresi radyana çevrilip rastgele diskle çarpılır;
  çıkan yön normalleştirilir. Mesafeye göre hasar düşüşü hesaplanmaz.
  (`Weapons/GothicShotgunWeapon.cs:138`, `P:162`)
- **Hasar toplama:** anahtar gerçek `IDamageable` referansıdır; bir düşmanın
  farklı Hitbox'ları ayrı kayıtlardır. Sunder önce, Hitbox çarpanı toplanmış
  ham hasara bir kez uygulanır. (`Weapons/GothicShotgunWeapon.cs:178`, `Weapons/GothicShotgunWeapon.cs:196`, `Weapons/GothicShotgunWeapon.cs:218`, `Combat/Hitbox.cs:71`)
- Atış başına tek hit geri bildirimi çıkar; herhangi bir kritik Hitbox teması
  kritik geri bildirime yeterlidir. (`Weapons/GothicShotgunWeapon.cs:160`, `Weapons/GothicShotgunWeapon.cs:191`)
- Başarılı atış varsa kancayı bırakır, sonra havadaysa kamera tersine 5.2 itki
  dener (betik varsayılanı 6.5). (`Weapons/GothicShotgunWeapon.cs:17`, `Weapons/GothicShotgunWeapon.cs:162`, `P:163`)
- Yetersiz fişekte atış olmaz; FireRate ile bölünen 0.25 sn boş tetik
  toparlanması başlar. (`Weapons/GothicShotgunWeapon.cs:121`)
- **Kanca:** cephane tüketmez; kamera, hareket bileşeni ve hazır ikincil sayaç
  gerekir. Iska da 0.85 sn temel bekleme tüketir.
  (`Weapons/GothicShotgunWeapon.cs:51`, `Weapons/GothicShotgunWeapon.cs:227`, `P:166`)
- Zaten çekiliyorsa hazır sağ tık yeni hedef aramak yerine bırakır; 0.35 sn
  temel bırakma beklemesi koyar. (`Weapons/GothicShotgunWeapon.cs:230`)
- **Hedefleme:** önce doğrudan ray; sonra ilk engel mesafesiyle sınırlı 0.60 m
  yarıçaplı spherecast. Yedek adayın görünürlüğü kontrol edilir.
  (`Weapons/GothicShotgunWeapon.cs:259`)
- Oyuncunun parçaları, PlayerHealth ve ölü encounter düşmanı reddedilir.
  `IDamageable`, `IStunnable` veya `IEncounterEnemy` sözleşmelerinden herhangi
  biri kabul için yeterlidir; ayrı faction kontrolü yoktur.
  (`Weapons/GothicShotgunWeapon.cs:302`)
- **Tutunma:** önce 1.5 sn stun denenir, sonra 10 temel darbe hasarı uygulanır;
  en son vurulan noktaya 29 hızla çekilme başlatılır. Hareketli hedefin temas
  noktası ofsetle takip edilir. (`Weapons/GothicShotgunWeapon.cs:239`, `Player/PlayerMovement.cs:705`, `P:165`, `P:167`)
- **Çekilme:** hareket hızı hedef yönüne atanır. Hedefe ≤2 m veya süre ≥1.6 sn
  olduğunda otomatik bırakılır. (`Player/PlayerMovement.cs:773`, `Player/PlayerMovement.cs:779`, `Player/PlayerMovement.cs:89`)
- **Silah değiştirme:** kancayı bitirir, hızı sıfırlar. Normal bırakma ve Space
  momentum dönüşümünü kullanır. (`Weapons/GothicShotgunWeapon.cs:321`, `Player/PlayerMovement.cs:728`, `Player/PlayerMovement.cs:762`)
- **Statlar:** DamageDealt saçma/kanca hasarını, FireRate atış/kanca/boş tetik/
  bırakma beklemelerini etkiler. Doğrudan zorluk çarpanı okunmaz.
  (`Weapons/GothicShotgunWeapon.cs:123`, `Weapons/GothicShotgunWeapon.cs:128`, `Weapons/GothicShotgunWeapon.cs:149`, `Weapons/GothicShotgunWeapon.cs:234`, `Weapons/GothicShotgunWeapon.cs:245`)

## 4. Formulas

- **Bekleme:** `T=B/max(0.05,F)`; B temel süre, F FireRate.
  F=1.5 → atış 0.95/1.5≈0.6333 sn; kanca 0.85/1.5≈0.5667 sn.
  (`Weapons/GothicShotgunWeapon.cs:128`, `Weapons/GothicShotgunWeapon.cs:237`, `P:160`, `P:166`)
- **Saçma yönü:** `normalize(ileri+sağ×x+yukarı×y)`;
  `(x,y)=rastgeleDisk×5.8×π/180`. Disk yarıçapı ≈0.10123, gerçek açısal
  tavan `atan(0.10123)≈5.780°`. (`Weapons/GothicShotgunWeapon.cs:141`, `P:162`)
- **Hasar:** her kabul edilen saçma `18×A×S`, sonra ilgili Hitbox ×H.
  A DamageDealt, S Sunder, H Hitbox çarpanıdır. A=H=S=1 ile tam isabet
  18×18=324; S=1.25 ile 405; S=1/H=2 test Hitbox'ında 648.
  Hedef savunması hariçtir. (`Weapons/GothicShotgunWeapon.cs:149`, `Weapons/GothicShotgunWeapon.cs:191`, `Weapons/GothicShotgunWeapon.cs:218`, `P:158`, `P:159`, `P:1239`)
- **Kanca hasarı:** `10×A×S`; kök hedefe kritik=false ile gider, vurulan
  Hitbox çarpanı kullanılmaz. A=1, S=1.25 →12.5.
  (`Weapons/GothicShotgunWeapon.cs:245`, `Weapons/GothicShotgunWeapon.cs:310`, `P:167`, `P:1239`)
- **Hava itkisi:** `I=-kameraİleri×5.2`; ileri=(0,0,1) → I=(0,0,-5.2).
  AddImpulse diğer özel hareketlerde reddedilebilir.
  (`Weapons/GothicShotgunWeapon.cs:165`, `Player/PlayerMovement.cs:269`, `P:163`)
- **Çekiş:** `v=normalize(hedefNokta-oyuncuMerkezi)×29`;
  oyuncuMerkezi=oyuncuPozisyonu+(0,1,0). Doğrudan öndeki hedef → ileri hız 29.
  (`Player/PlayerMovement.cs:756`, `Player/PlayerMovement.cs:779`, `P:165`)
- **Bırakma:** yatay hız >`W×1.4` ise yatay hız `W×1.55`, dikey hız
  `max(eskiY,3.2)` olur; W etkin yürüyüş hızıdır. W=8 ve düz çekiş 29 iken
  sonuç yatay 12.4/dikey 3.2'dir. (`Player/PlayerMovement.cs:742`, `P:806`, `P:165`)
- **Sapan:** önce `v=nişan×(29×0.95)+yukarı×7.2×1.2`;
  sonra bırakma uygulanır. Düz nişanda ilk hız 27.55/8.64, W=8 ile
  bırakma sonrası 12.4/8.64 olur. (`Player/PlayerMovement.cs:743`, `Player/PlayerMovement.cs:765`, `P:165`, `P:806`, `P:814`)

## 5. Edge Cases

- Kılıftayken atış/kanca sayaçları donar; holstered override yoktur.
  (`Weapons/GothicShotgunWeapon.cs:103`, `Weapons/WeaponBase.cs:127`)
- 1 fişek atışa yetmez; 0 cephaneyle kanca çalışabilir.
  (`Weapons/GothicShotgunWeapon.cs:50`, `Weapons/GothicShotgunWeapon.cs:121`, `Weapons/GothicShotgunWeapon.cs:227`)
- Yeni kanca hazır olmadan sağ tıkla çözülemez; Space ve başarılı birincil
  atışın bırakma yolları ayrıdır. (`Weapons/GothicShotgunWeapon.cs:230`, `Weapons/GothicShotgunWeapon.cs:162`, `Player/PlayerMovement.cs:762`)
- Hasar toplama kapasitesi 12 referanstır. Fazlası hemen hasar alır; bu yüzden
  her hedefe tek çağrı garantisi taşma sonrasında geçerli değildir.
  (`Weapons/GothicShotgunWeapon.cs:33`, `Weapons/GothicShotgunWeapon.cs:204`)
- Kanca darbesi hedefi öldürse de `StartGrapple` öncesi canlılık yeniden
  denetlenmez. (`Weapons/GothicShotgunWeapon.cs:245`)
- Uygun sözleşmeli hasar alabilen nesneler de kanca adayı olabilir.
  Ray/spherecast doluluğu ayrıca reddedilmez. (`Weapons/GothicShotgunWeapon.cs:269`, `Weapons/GothicShotgunWeapon.cs:278`, `Weapons/GothicShotgunWeapon.cs:302`)
- Kanca başlatmak meteor çakılmasını ve iniş callback'ini iptal eder.
  (`Player/PlayerMovement.cs:705`)

## 6. Dependencies

- **Bağımlı olduğu:** `Silah çekirdeği` (rezerv/seçim/Sunder), `Stat katmanı`,
  `Dövüş çekirdeği` (Hitbox/stun), `Girdi ve kontroller`, `Oyuncu hareketi` (çekiş/sapan/itki), `İnfazcı Kılıcı` (Sunder sonrası atış), `Can küresi ve cephane düşüşü` (fişek rezervi), `Oyun hissi`, `Ses`.
  (`Weapons/GothicShotgunWeapon.cs:117`, `Weapons/GothicShotgunWeapon.cs:178`, `Weapons/GothicShotgunWeapon.cs:227`, `Weapons/WeaponBase.cs:133`, `Weapons/PlayerAmmoInventory.cs:125`)
- **Buna bağımlı:** `İnfazcı Kılıcı` (kanca kullanımı havada çakılmayı iptal eder).
  (`Player/PlayerMovement.cs:705`)

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.

| Değer | Prefab | Önerilen aralık | Etkisi / kaynak |
|---|---|---|---|
| Saçma hasarı | 18 | 17–19 | İsabet hasarı; `P:158` |
| Saçma sayısı | 18 | 16–20 | Toplam hasar/dağılım; `P:159` |
| Atış aralığı | 0.95 sn | 0.90–1.05 | Tempo; `P:160` |
| Menzil | 42 m | 38–46 | Ray sınırı; `P:161` |
| Dağılım parametresi | 5.8 | 5.3–6.3 | Tam isabet mesafesi; `P:162` |
| Havada geri itki | 5.2 (betik varsayılanı 6.5) | 4.8–5.6 | Hava yönlendirme; `P:163`, `Weapons/GothicShotgunWeapon.cs:17` |
| Kanca menzili | 32 m | 28–34 | Yaklaşma erişimi; `P:164` |
| Çekiş hızı | 29 | 27–31 | Yaklaşma süresi; `P:165` |
| Kanca bekleme | 0.85 sn | 0.80–0.95 | Deneme sıklığı; `P:166` |
| Kanca darbe hasarı | 10 | 8–12 | Ücretsiz temas hasarı; `P:167` |

Kodda sabit (ayarlanamıyor): 2/0 fişek maliyeti; boş tetik 0.25 sn;
bırakma 0.35 sn; stun 1.5 sn; hedefleme yarıçapı 0.60 m; FireRate tabanı
0.05; ray başlangıcı +0.35 m; toplama/ray/kanca tamponları 12/32/16.
(`Weapons/GothicShotgunWeapon.cs:33`, `Weapons/GothicShotgunWeapon.cs:40`, `Weapons/GothicShotgunWeapon.cs:50`, `Weapons/GothicShotgunWeapon.cs:123`, `Weapons/GothicShotgunWeapon.cs:144`, `Weapons/GothicShotgunWeapon.cs:234`, `Weapons/GothicShotgunWeapon.cs:242`, `Weapons/GothicShotgunWeapon.cs:278`)

Çekiş durma mesafesi 2 m, zaman aşımı 1.6 sn, asgari hız 16; bırakmada
yatay eşik ×1.4/hedef ×1.55, yukarı taban 3.2; sapan ×0.95/yukarı ×1.2.
Atış görünüm tepmesi Z/pitch/yaw=0.24/16/4, kamera pitch=4.2'dir.
(`Player/PlayerMovement.cs:89`, `Player/PlayerMovement.cs:713`, `Player/PlayerMovement.cs:743`, `Player/PlayerMovement.cs:765`, `Weapons/GothicShotgunWeapon.cs:166`, `Weapons/GothicShotgunWeapon.cs:170`)

## 8. Acceptance Criteria

Normal, statlar 1; geniş, savunmasız gövde test hedefi, Hitbox çarpanı yok.

- Tam 18 saçma isabeti 324 hasar verir ve rezervden 2 fişek düşer.
  (`Weapons/GothicShotgunWeapon.cs:121`, `Weapons/GothicShotgunWeapon.cs:149`, `P:158`, `P:159`)
- Aynı tam isabet ×1.25 Sunder ile 405 hasar verir.
  (`Weapons/GothicShotgunWeapon.cs:192`, `P:158`, `P:159`, `P:1239`)
- Rezerv 1 iken atış olmaz, rezerv 1 kalır; 0.25 sn boş tetik beklemesi başlar.
  (`Weapons/GothicShotgunWeapon.cs:121`, `Weapons/PlayerAmmoInventory.cs:88`)
- Kanca 0 fişekle uygun hedefte 10 hasar ve kabul eden hedefte 1.5 sn stun
  üretir; düz çekiş hızı 29 olur. (`Weapons/GothicShotgunWeapon.cs:239`, `Player/PlayerMovement.cs:779`, `P:165`, `P:167`)
- Boşa kanca 0.85 sn bekleme koyar; FireRate=1 iken bu süre dolmadan sağ tık
  yeniden işlenmez. (`Weapons/GothicShotgunWeapon.cs:230`, `Weapons/GothicShotgunWeapon.cs:237`, `P:166`)
- Çekişte mesafe 2 m'ye veya süre 1.6 sn'ye gelince kanca biter.
  (`Player/PlayerMovement.cs:89`, `Player/PlayerMovement.cs:773`)
- Kancadayken başka silaha geçiş anında hareket hızı sıfırlanır.
  (`Weapons/GothicShotgunWeapon.cs:325`, `Player/PlayerMovement.cs:736`)

## Açık Konular

- **Çelişki:** vault havada itkiyi 6.5 der (`documentation/retro-fps/WeaponArsenalArchitecture.md:111`); betik de 6.5'tir ama prefab 5.2 kullanır (`Weapons/GothicShotgunWeapon.cs:17`, `P:163`).
- **Çelişki:** vault kancayı düşmanla sınırlar (`documentation/retro-fps/WeaponArsenalArchitecture.md:113`); kod uygun arayüzleri denetler, faction koşulu yoktur (`Weapons/GothicShotgunWeapon.cs:302`).
- **Çelişki:** vault `IDamageable` şartı koyar (`documentation/retro-fps/DualLoadoutAndWeapons.md:71`); kod yalnız stun/encounter arayüzlü hedefi de kabul eder (`Weapons/GothicShotgunWeapon.cs:315`).
- **Çelişki:** vault yüksek hızla çıkışı tarif eder (`documentation/retro-fps/DualLoadoutAndWeapons.md:73`); kod yüksek yatay hızı yürüyüş×1.55'e dönüştürür, silah değişiminde sıfırlar (`Player/PlayerMovement.cs:743`, `Weapons/GothicShotgunWeapon.cs:325`).
- **EKSİK:** mesafeye göre hasar düşüşü hesabı ve ayarı yoktur; hasar 42 m ray sınırına kadar sabittir. (`Weapons/GothicShotgunWeapon.cs:138`, `Weapons/GothicShotgunWeapon.cs:149`, `P:161`)
- **SORU:** hasar düşüşü eklenecek mi? Mevcut davranışta mesafenin etkisi dağılım ve ray sınırıdır. (`Weapons/GothicShotgunWeapon.cs:138`, `P:161`, `P:162`)
- **SORU:** kanca hasar alabilen nesnelere de tutunsun mu? Kodda düşman faction şartı yoktur. (`Weapons/GothicShotgunWeapon.cs:302`)
- **SORU:** öldürücü kanca darbesinden sonra çekiş başlatılması isteniyor mu? Hasar sonrası canlılık yeniden okunmaz. (`Weapons/GothicShotgunWeapon.cs:245`, `Weapons/GothicShotgunWeapon.cs:251`)
- **Kural sapması:** maliyet, stun, toparlanma, çekiş/bırakma ve tepme sayıları kodda sabittir. (`Weapons/GothicShotgunWeapon.cs:50`, `Weapons/GothicShotgunWeapon.cs:123`, `Weapons/GothicShotgunWeapon.cs:242`, `Player/PlayerMovement.cs:743`)
- **Kural sapması:** Update'te saçma/kanca hedef sorgusu önbellek kaçırırsa bileşen araması ve sözlük büyümesi olabilir; GC ölçülmedi. (`Weapons/WeaponController.cs:223`, `Weapons/GothicShotgunWeapon.cs:180`, `Weapons/GothicShotgunWeapon.cs:309`, `Weapons/WeaponBase.cs:176`, `Weapons/WeaponBase.cs:238`)
