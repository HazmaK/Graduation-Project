# Silah Çekirdeği (Weapons Core)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Prefabs/Player/Player.prefab` (P).
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> `P:satır` prefab kaynağıdır; `documentation/` yolları proje köküne göredir.
> Kod ve YAML okundu; çalışma zamanı ve elle oynanış doğrulanmadı.

## 1. Overview

Aktif silahı, silah değişimini ve ateş girdisini `WeaponController` yönetir.
Silahlar `WeaponBase` üzerinden ortak cephane, hedef ve Sunder hizmetlerini kullanır.
(`Weapons/WeaponController.cs:185`, `Weapons/WeaponController.cs:200`, `Weapons/WeaponBase.cs:83`, `Weapons/WeaponBase.cs:133`)

## 2. Player Fantasy

Oyuncu menzilli baskı, yakın dövüş ve mesafe kapatma arasında hızlı geçiş yapar.
Karşı Hüküm, eldeki silaha bağlı kalmadan saldırıya cevap verme yoludur.
(`documentation/retro-fps/DualLoadoutAndWeapons.md:17`, `documentation/retro-fps/DualLoadoutAndWeapons.md:25`, `documentation/retro-fps/DualLoadoutAndWeapons.md:31`)

## 3. Detailed Rules

- **Yuvalar:** Tekrarlı Arbalet = 0, İnfazcı Kılıcı = 1, Gotik Pompalı = 2.
  Başlangıçta Arbalet kuşanılır. (`Weapons/WeaponController.cs:9`, `Weapons/WeaponController.cs:62`)
- **Kayıt:** prefab üç silah görselini bağlar; ek kayıt dizisi boştur. (`P:897`, `P:901`)
- **Kurulum:** Arbalet ve kılıç bileşeni yoksa eklenebilir. Pompalı için atanmış
  görsel ya da mevcut alt bileşen gerekir. (`Weapons/WeaponController.cs:123`)
- **Seçim:** 1/2/3 tuşları doğrudan yuva seçer. Tekerlek üç yuva arasında döner.
  Klavye yoksa tekerlek koduna da ulaşılmaz. (`Weapons/WeaponController.cs:300`)
- **Geçiş:** eski silahın `OnUnequip`, yenisinin `OnEquip` metodu çağrılır;
  görseller ve olay güncellenir. Ayrı ateş kilidi yoktur. (`Weapons/WeaponController.cs:339`)
- **Birincil:** tam otomatik silahta basılı tutma; diğerlerinde yeni basış gerekir.
  **İkincil:** yeni sağ tık gerekir. (`Weapons/WeaponController.cs:410`)
- **İmleç:** kilitsizken tıklamak imleci kilitler; aynı karede atış yapılabilir.
  (`Weapons/WeaponController.cs:393`)
- **Zaman:** aktif silah `Tick`, diğerleri `TickHolstered` alır. Temel kılıf
  metodu boştur; kılıç bunu değiştirir. (`Weapons/WeaponController.cs:208`, `Weapons/WeaponBase.cs:127`, `Weapons/ExecutionerBladeWeapon.cs:218`)
- **Girdi engeli:** bu controller silahları ilerletmez, hızlı kılıcı kapatır.
  Devamda iki ateş tuşu da bırakılmadan atış kabul edilmez. (`Weapons/WeaponController.cs:202`, `Weapons/WeaponController.cs:386`)
- **Devre dışı:** tüm kayıtlı silahlarda bekleyen işler iptal edilir.
  (`Weapons/WeaponController.cs:226`)
- **Hızlı kılıç:** Q/MMB isteği Karşı Hüküm zamanlayıcısından geçer.
  Kılıç görseli 0.25 sn ödünç alınır; aktif yuva değişmez. (`Player/PlayerParryController.cs:106`, `Weapons/WeaponController.cs:239`, `P:902`)
- Bu sırada aktif silah ilerler, ateş ve seçim engellenir. Yeni başarılı istek
  süreyi yeniden başlatır ve yeniden `QuickSwipe` çağırır. (`Weapons/WeaponController.cs:208`, `Weapons/WeaponController.cs:259`)
- **Cephane:** ok 60/120, fişek 16/32 başlar. Başlangıç miktarı kapasiteye
  sıkıştırılır; tüketim bölünmez. (`P:973`, `P:974`, `P:975`, `P:976`, `Weapons/PlayerAmmoInventory.cs:39`, `Weapons/PlayerAmmoInventory.cs:73`)
- Toplama boş kapasiteyle sınırlıdır; yalnızca gerçekten eklenen miktar için
  değişim/toplama olayları çıkar. (`Weapons/PlayerAmmoInventory.cs:106`)
- Envanter bulunmazsa cephane kontrolleri başarılıdır; tüketim sınırsız gibi
  davranır. (`Weapons/WeaponBase.cs:91`)
- **Sunder:** Hitbox ve hasar vekili asıl sahibine çözülür; ateşli silah hasarı
  sahibin işaretiyle çarpılır. (`Weapons/WeaponBase.cs:133`)
- Yeniden işaretleme süreyi yeniler, aktif güçlü çarpanı korur. Dolu kapasitede
  en erken bitecek işaret değişir; bitiş anında işaret geçersizdir. (`Combat/SunderTracker.cs:12`, `Combat/SunderTracker.cs:86`)
- Ölü encounter düşmanı işaretlenmez; ölüm işareti temizler. Yok olmuş veya
  süresi dolmuş hedefler okuma/uygulamada temizlenir. (`Combat/SunderMarks.cs:21`, `Combat/SunderMarks.cs:73`, `Combat/SunderMarks.cs:78`)
- **Görünüm:** normalde sway/bob, savurmada yakın dövüş profili kullanılır.
  Tepme, atalet, iniş ve kuşanma ofsetleri birlikte yazılır. (`Weapons/ProceduralViewmodel.cs:173`, `Weapons/ProceduralViewmodel.cs:244`)
- Bob yalnızca yerde ve yatay hız >0.5 iken üretilir; havada dikey atalet vardır.
  Simülasyon engeli görünümü dondurur. (`Weapons/ProceduralViewmodel.cs:175`, `Weapons/ProceduralViewmodel.cs:208`, `Weapons/ProceduralViewmodel.cs:247`)

## 4. Formulas

- **Cephane ekleme:** `a=min(M-C,istenen)`; M kapasite, C mevcut miktardır.
  115/120 oka 10 ekleme isteği → 5 eklenir. (`Weapons/PlayerAmmoInventory.cs:114`, `P:973`)
- **Doluluk:** `C/M`; M≤0 ise 1. Başlangıçta 60/120 = 0.5.
  (`Weapons/PlayerAmmoInventory.cs:169`, `P:973`, `P:974`)
- **Sunder hasarı:** `D'=D×S`; D işaretsiz hasar, S aktif çarpandır.
  Arbalet gövde isabeti 22×1.25 = 27.5; Hitbox daha sonra çarpar.
  (`Weapons/WeaponBase.cs:133`, `Weapons/RepeaterArbalestWeapon.cs:279`, `Combat/Hitbox.cs:71`, `P:616`, `P:1239`)
- **Sway:** `x=clamp(-fareX×0.05×A,-L,L)`; A=0.025, L=0.06.
  Ham fareX=20 → x=-0.025. (`Weapons/ProceduralViewmodel.cs:195`, `Weapons/ProceduralViewmodel.cs:198`, `P:511`, `P:512`)
- **Atalet:** `y=clamp(-vy×0.006,-0.05,0.05)`; vy dikey hızdır.
  vy=10 → y=-0.05, hedef pitch=+4°. (`Weapons/ProceduralViewmodel.cs:247`, `P:520`, `P:521`, `P:522`)

## 5. Edge Cases

- Eksik yuva seçimi sessizce başarısız olur; tekerlek sonraki dolu yuvayı aramaz.
  (`Weapons/WeaponController.cs:325`, `Weapons/WeaponController.cs:342`)
- Hızlı kılıcın ilk karesinde süre azalmaz; süre sonu, girdi engeli veya disable
  görselleri geri yükler. (`Weapons/WeaponController.cs:202`, `Weapons/WeaponController.cs:217`, `Weapons/WeaponController.cs:226`)
- Sunder oynanış kapasitesi 32, görünür işaret kapasitesi 8'dir. Görsel havuzda
  en erken bitecek işaret değişir; görünmeyen işaret hasarı artırabilir.
  (`Combat/SunderTracker.cs:6`, `Combat/SunderMarkView.cs:9`, `Combat/SunderMarkView.cs:94`)
- Ortak ray sorgusu trigger'ları yok sayar, dönen sonuçların en yakınını seçer;
  tampon doluluğunu hata saymaz. (`Weapons/WeaponBase.cs:247`)

## 6. Dependencies

- **Bağımlı olduğu:** `Dövüş çekirdeği` (Hitbox/hedef), `Stat katmanı` (silahların
  stat okuması), `Girdi ve kontroller`, `Oyuncu hareketi` (viewmodel olayları), `Oyun hissi` (görsel/işitsel tepki), `Ses`.
  (`Weapons/WeaponBase.cs:133`, `Weapons/RepeaterArbalestWeapon.cs:148`, `Weapons/ProceduralViewmodel.cs:113`)
- **Buna bağımlı:** `Tekrarlı Arbalet`, `İnfazcı Kılıcı`, `Gotik Pompalı + Meat Hook`,
  `Karşı Hüküm` (hızlı kılıç), `Can küresi ve cephane düşüşü` (cephane ekleme), `Boss çerçevesi + Yargıç` (cephane ödülü), `HUD`.
  (`Weapons/WeaponController.cs:123`, `Player/PlayerParryController.cs:113`, `Weapons/PlayerAmmoInventory.cs:106`, `Combat/AmmoRewardUtility.cs:19`)

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.

| Değer | Prefab | Önerilen aralık | Etkisi / kaynak |
|---|---|---|---|
| Hızlı kılıç süresi | 0.25 sn | 0.20–0.30 | Girdi kilidi; `P:902` |
| Ok kapasitesi / başlangıç | 120 / 60 | 100–140 / 50–70 | Rezerv; `P:973`, `P:974` |
| Fişek kapasitesi / başlangıç | 32 / 16 | 28–36 / 12–20 | Rezerv; `P:975`, `P:976` |
| Sway miktarı / sınırı | 0.025 / 0.06 | 0.020–0.030 / 0.05–0.07 | Fare salınımı; `P:511`, `P:512` |
| Sway yumuşatma / dönüş | 12 / 2.5 | 10–14 / 2–3 | Takip; `P:513`, `P:514` |
| Bob frekansı / yatay / dikey | 9 / 0.015 / 0.022 | 8–10 / 0.012–0.018 / 0.018–0.026 | Adım; `P:515`, `P:516`, `P:517` |
| Recoil frekansı / sönüm | 9 Hz / 0.5 | 8–10 / 0.45–0.60 | Tepme dönüşü; `P:518`, `P:519` |
| Atalet ölçeği / tavan / pitch / yumuşatma | 0.006 / 0.05 / 4° / 12 | 0.005–0.007 / 0.04–0.06 / 3–5 / 10–14 | Hava hissi; `P:520`, `P:521`, `P:522`, `P:523` |
| İniş dip / pitch / zıplama dip | 0.05 / 5° / 0.012 | 0.04–0.06 / 4–6 / 0.010–0.014 | Hareket tepkisi; `P:524`, `P:525`, `P:526` |
| Equip düşüş / süre / pitch | 0.28 / 0.16 sn / 35° | 0.24–0.32 / 0.14–0.20 / 30–40 | Görsel kalkış; `P:527`, `P:528`, `P:529` |

Ortak görünüm değerleri diğer iki silahta da aynıdır. (`P:53`, `P:60`, `P:69`, `P:1113`, `P:1120`, `P:1129`)

Kodda sabit (ayarlanamıyor): tekerlek eşiği ±0.5, yuva çevrimi 3;
Sunder 32 oynanış / 8 görsel; bob eşiği 0.5, hız katsayısı 0.65;
fare ölçeği 0.05 ve dönüş sınırı ±6°.
(`Weapons/WeaponController.cs:325`, `Weapons/WeaponController.cs:327`, `Combat/SunderTracker.cs:6`, `Combat/SunderMarkView.cs:9`, `Weapons/ProceduralViewmodel.cs:195`, `Weapons/ProceduralViewmodel.cs:202`, `Weapons/ProceduralViewmodel.cs:211`)

## 8. Acceptance Criteria

Normal, değiştiricisiz statlar; aşağıdakiler beklenen sonuçlardır, çalıştırılmış test değildir.

- Yeni oyuncu 60 ok, 16 fişek ve Arbalet ile başlar. (`P:974`, `P:976`, `Weapons/WeaponController.cs:66`)
- 115 oka 10 eklenince 120 olur; eklenen miktar 5 döner. (`Weapons/PlayerAmmoInventory.cs:114`, `P:973`)
- 1 fişekten 2 tüketme isteği başarısızdır; miktar 1 kalır. (`Weapons/PlayerAmmoInventory.cs:88`)
- Hızlı kılıç sırasında 0.25 sn seçim/ateş girdisi işlenmez; aktif yuva aynı kalır.
  (`Weapons/WeaponController.cs:215`, `Weapons/WeaponController.cs:239`, `P:902`)
- 4 sn / ×1.25 işarette gövde Arbalet isabeti 27.5, süre dolunca 22 olur.
  (`Combat/SunderTracker.cs:86`, `Weapons/WeaponBase.cs:133`, `P:616`, `P:1238`, `P:1239`)

## Açık Konular

- **Çelişki:** vault zıplarken bob tarif eder (`documentation/retro-fps/WeaponArsenalArchitecture.md:174`); kod yalnızca yerde üretir (`Weapons/ProceduralViewmodel.cs:208`).
- **EKSİK:** vault'taki `CycleNextWeapon()` API'si yok; çevrim girdi metodunun içindedir. (`documentation/retro-fps/WeaponArsenalArchitecture.md:66`, `Weapons/WeaponController.cs:300`)
- **EKSİK:** “Loot & Swap” edinim/kilit açma durumu uygulanmamış; mevcut silahlar başlangıçta kaydedilir. (`documentation/retro-fps/DualLoadoutAndWeapons.md:25`, `Weapons/WeaponController.cs:123`)
- **SORU:** Arbalet/pompalı kılıftayken bekleme sürelerinin donması isteniyor mu? Kılıçta süre ilerliyor. (`Weapons/WeaponBase.cs:127`, `Weapons/ExecutionerBladeWeapon.cs:218`)
- **SORU:** envanter bulunamadığında sınırsız cephane davranışı korunacak mı? Eksik bağlantı kaynak kısıtını kaldırır. (`Weapons/WeaponBase.cs:91`)
- **SORU:** 32 etkin Sunder için 8 görünür işaret yeterli mi? Bazı hedeflerde bonus görünmez. (`Combat/SunderTracker.cs:6`, `Combat/SunderMarkView.cs:9`)
- **Kural sapması:** dört temel alan `[SerializeField] protected`; private standardına uymaz. (`Weapons/WeaponBase.cs:14`)
- **Kural sapması:** Update'ten erişilen hedef önbelleği kaçırması `GetComponentInParent` çağırır; sözlük büyümesi heap tahsisi yapabilir. Ölçülmedi. (`Weapons/WeaponController.cs:223`, `Weapons/WeaponBase.cs:176`, `Weapons/WeaponBase.cs:238`)
- **Kural sapması:** vuruşta ölüm olayından çıkma/yeniden abone olma tahsis riski taşır; delegate önbelleklidir, gerçek tahsis ölçülmedi. (`Combat/SunderMarks.cs:12`, `Combat/SunderMarks.cs:44`)
- **Kural sapması:** yukarıdaki oynanış eşikleri ve kapasiteler kodda sabittir. (`Weapons/WeaponController.cs:325`, `Combat/SunderTracker.cs:6`)
