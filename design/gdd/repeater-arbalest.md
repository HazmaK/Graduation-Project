# Tekrarlı Arbalet (Repeater Arbalest)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Prefabs/Player/Player.prefab` (P).
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> `P:satır` prefab kaynağıdır; `documentation/` yolları proje köküne göredir.
> Kod ve YAML okundu; çalışma zamanı ve elle oynanış doğrulanmadı.

## 1. Overview

Ok rezervi kullanan tam otomatik hitscan silahıdır. Birincil tek ışın,
ikincil aynı çağrıda yatay yelpaze çözer. Uçan oklar hasar taşımaz.
(`Weapons/RepeaterArbalestWeapon.cs:51`, `Weapons/RepeaterArbalestWeapon.cs:162`, `Weapons/RepeaterArbalestWeapon.cs:215`, `Weapons/RepeaterArbalestWeapon.cs:250`)

## 2. Player Fantasy

Oyuncu seri menzilli atışla baskı kurar. Tetiği bırakmak dağılımı toparlar;
yakın dövüşte hazırlanmış Sunder işareti ateşli silahı güçlendirir.
(`documentation/retro-fps/DualLoadoutAndWeapons.md:44`, `documentation/retro-fps/WeaponArsenalArchitecture.md:169`, `documentation/retro-fps/WeaponArsenalArchitecture.md:150`)

## 3. Detailed Rules

- **Girdi:** 1 ile seçilir; sol tık basılı tutularak, sağ tık yeni basışla çalışır.
  (`Weapons/WeaponController.cs:306`, `Weapons/WeaponController.cs:410`, `Weapons/RepeaterArbalestWeapon.cs:52`)
- **Birincil:** kamera ve hazır sayaç gerekir; başarılı atış 1 ok tüketir.
  22 temel hasar, 60 m ışın menzili, 0.12 sn temel aralık kullanılır.
  (`Weapons/RepeaterArbalestWeapon.cs:134`, `Weapons/RepeaterArbalestWeapon.cs:147`, `Weapons/RepeaterArbalestWeapon.cs:54`, `P:616`, `P:617`, `P:618`)
- **Dağılım:** rastgele diskten örnek alınır; yön normalleştirilir. Kullanılan
  dağılım, atışın bloom artışından önceki değerdir. (`Weapons/RepeaterArbalestWeapon.cs:150`)
- **Bloom:** her birincil atış +0.22, üst sınır 2.2. Yalnızca Tick başında
  birincil sayaç ≤0 ise 4.5/sn toparlanır; sayaç sonra azalır.
  (`Weapons/RepeaterArbalestWeapon.cs:116`, `Weapons/RepeaterArbalestWeapon.cs:154`, `P:625`, `P:626`, `P:627`)
- **İkincil:** 5 ok gerekir; 5 ışın aynı çağrıda sırayla çözülür, her biri 25
  temel hasarlıdır. İkincil dağılım/bloom uygulamaz ve bloom eklemez.
  (`Weapons/RepeaterArbalestWeapon.cs:55`, `Weapons/RepeaterArbalestWeapon.cs:196`, `Weapons/RepeaterArbalestWeapon.cs:215`, `P:620`, `P:621`)
- Yelpaze açıları -5.6°, -2.8°, 0°, +2.8°, +5.6°; menzil 48 m'dir.
  (`Weapons/RepeaterArbalestWeapon.cs:217`, `Weapons/RepeaterArbalestWeapon.cs:219`, `P:618`)
- İkincil kendi sayacını 0.65 sn, birincil sayacı 0.35 sn yapar; ikisi de
  FireRate ile bölünür. (`Weapons/RepeaterArbalestWeapon.cs:210`, `P:622`)
- **Boş tetik:** hasar/ok çıkmaz; birincil 0.22 sn, ikincil 0.30 sn temel
  toparlanma koyar. Bunlar da FireRate ile bölünür. (`Weapons/RepeaterArbalestWeapon.cs:140`, `Weapons/RepeaterArbalestWeapon.cs:202`)
- **İsabet:** en yakın ray sonucu işlenir; delip sonraki hedefe gitmez.
  Mesafe hasarını azaltan hesap yoktur. (`Weapons/RepeaterArbalestWeapon.cs:162`, `Weapons/RepeaterArbalestWeapon.cs:222`)
- **Hasar:** DamageDealt ve Sunder uygulanır; Hitbox kendi çarpanını uygular.
  Kritik geri bildirim Hitbox bayrağından gelir; rastgele kritik zar atılmaz.
  (`Weapons/RepeaterArbalestWeapon.cs:279`, `Combat/Hitbox.cs:62`)
- **Zorluk:** bu atış hesabı doğrudan zorluk çarpanı okumaz; FireRate ve
  DamageDealt statlarını okur. (`Weapons/RepeaterArbalestWeapon.cs:148`, `Weapons/RepeaterArbalestWeapon.cs:281`)
- **Görsel ok:** havuzlanan küplerin collider'ı kapatılıp silinir; isabet anlık
  hesaplanmıştır. Görsel hız 110'dur. (`Weapons/RepeaterArbalestWeapon.cs:250`, `Weapons/RepeaterArbalestWeapon.cs:275`, `P:624`)

## 4. Formulas

- **Atış aralığı:** `T=B/max(0.05,F)`; B temel aralık, F FireRate statıdır.
  F=1 → 0.12 sn; F=1.5 → 0.08 sn, teorik 12.5 atış/sn.
  (`Weapons/RepeaterArbalestWeapon.cs:148`, `P:617`)
- **Hasar:** `D=B×A×S×H`; B temel hasar, A DamageDealt, S Sunder, H Hitbox
  çarpanıdır. İşaretsiz gövdede H=1 varsayımıyla 22; S=1.25 ve H=2 test
  Hitbox'ında 22×1×1.25×2=55. Hedef savunması sonra uygulanabilir.
  (`Weapons/RepeaterArbalestWeapon.cs:279`, `Combat/Hitbox.cs:71`, `P:616`, `P:1239`)
- **Nominal DPS:** `B/T=22/0.12≈183.33`; yelpaze toplamı `5×25=125`.
  Iska, kare zamanlaması, hitstop ve hedef savunması hariçtir.
  (`Weapons/RepeaterArbalestWeapon.cs:148`, `Weapons/RepeaterArbalestWeapon.cs:215`, `P:616`, `P:617`, `P:620`, `P:621`)
- **Dağılım yarıçapı:** `r=(p+b)×0.015`; p=0.8 temel dağılım, b bloom.
  Yön `normalize(ileri+sağ×diskX×r+yukarı×diskY×r)` olur.
  b=0 → r=0.012, açısal tavan ≈0.688°; b=2.2 → r=0.045, ≈2.577°.
  (`Weapons/RepeaterArbalestWeapon.cs:150`, `P:619`, `P:625`)
- **Bloom:** `b'=min(2.2,b+0.22)`; toparlanmada `max(0,b-4.5×dt)`.
  dt geçen süredir; 10 artış tavana ulaşır. Tam toparlanma ≈0.489 sn uygun
  Tick zamanı ister; başlangıçtaki atış beklemesi buna dahil değildir.
  (`Weapons/RepeaterArbalestWeapon.cs:119`, `Weapons/RepeaterArbalestWeapon.cs:154`, `P:625`, `P:626`, `P:627`)
- **Yelpaze:** `a=(i-2)×2.8°`, i ışın indeksidir; i=4 → +5.6°.
  `R=60×0.8=48 m`. (`Weapons/RepeaterArbalestWeapon.cs:217`, `P:618`)

## 5. Edge Cases

- Silah kılıftayken iki sayaç ve bloom donar; holstered override yoktur.
  (`Weapons/RepeaterArbalestWeapon.cs:116`, `Weapons/WeaponBase.cs:127`)
- Birincil ikincil sayacını kilitlemez. İki tuş aynı karede hazırsa controller
  önce birincili, sonra ikincili çağırabilir. (`Weapons/WeaponController.cs:415`, `Weapons/WeaponController.cs:421`)
- `FireAlt` kendi içinde hazır olmayı denetlemez; dışarıdan doğrudan çağrı
  controller kontrolünü aşabilir. (`Weapons/RepeaterArbalestWeapon.cs:196`, `Weapons/WeaponController.cs:421`)
- `altPelletCount` değişse de 5 ok maliyeti ve `(i-2)` merkezlemesi değişmez.
  (`Weapons/RepeaterArbalestWeapon.cs:55`, `Weapons/RepeaterArbalestWeapon.cs:215`)
- En yakın sonuç oyuncunun parçasıysa atılır; arkasındaki hedef aranmaz.
  (`Weapons/RepeaterArbalestWeapon.cs:162`)
- Görsel ok havuzu dolunca sıradaki uçan ok yeniden kullanılır; hasar geri
  alınmaz. (`Weapons/RepeaterArbalestWeapon.cs:269`)

## 6. Dependencies

- **Bağımlı olduğu:** `Silah çekirdeği` (seçim, rezerv, Sunder), `Stat katmanı`
  (DamageDealt/FireRate), `Dövüş çekirdeği` (Hitbox/IDamageable), `İnfazcı Kılıcı` (Sunder hasar artışı), `Can küresi ve cephane düşüşü` (rezerv besleme), `Girdi ve kontroller`, `Oyun hissi`, `Ses`.
  (`Weapons/RepeaterArbalestWeapon.cs:147`, `Weapons/RepeaterArbalestWeapon.cs:182`, `Weapons/RepeaterArbalestWeapon.cs:279`, `Weapons/WeaponBase.cs:133`, `Weapons/ExecutionerBladeWeapon.cs:370`, `Weapons/PlayerAmmoInventory.cs:106`)
- **Buna bağımlı:** Doğrudan bağımlı alt sistem yok (`Silah çekirdeği` üzerinden dövüş döngüsüne ve `HUD` cephanesine bağlanır).

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.

| Değer | Prefab | Önerilen aralık | Etkisi / kaynak |
|---|---|---|---|
| Birincil hasar | 22 | 20–24 | Tek isabet; `P:616` |
| Birincil aralık | 0.12 sn | 0.11–0.14 | Tempo/tüketim; `P:617` |
| Birincil menzil | 60 m | 50–65 | Ray sınırı; `P:618` |
| Temel dağılım | 0.8 | 0.7–0.9 | İlk atış doğruluğu; `P:619` |
| İkincil ışın hasarı | 25 | 23–27 | Yelpaze hasarı; `P:620` |
| İkincil ışın sayısı | 5 | 5–5 | Sabit maliyet/merkez bağı; `P:621`, `Weapons/RepeaterArbalestWeapon.cs:55`, `Weapons/RepeaterArbalestWeapon.cs:217` |
| İkincil bekleme | 0.65 sn | 0.60–0.75 | Yelpaze sıklığı; `P:622` |
| Görsel ok | Açık | Açık/kapalı | Yalnızca sunum; `P:623` |
| Görsel uçuş hızı | 110 | 100–120 | İsabetten bağımsız uçuş; `P:624` |
| Bloom tavanı | 2.2 | 2.0–2.4 | Sürekli atış dağılımı; `P:625` |
| Atış başına bloom | 0.22 | 0.20–0.24 | Dağılma hızı; `P:626` |
| Bloom toparlanması | 4.5/sn | 4–5 | Hassasiyete dönüş; `P:627` |

Kodda sabit (ayarlanamıyor): maliyet 1/5 ok; boş tetik 0.22/0.30 sn;
ikincil sonrası birincil 0.35 sn; FireRate alt sınırı 0.05; yelpaze 2.8°
aralık/2 merkez indeksi/×0.8 menzil; dağılım ×0.015; ray başlangıcı +0.35 m.
(`Weapons/RepeaterArbalestWeapon.cs:54`, `Weapons/RepeaterArbalestWeapon.cs:142`, `Weapons/RepeaterArbalestWeapon.cs:151`, `Weapons/RepeaterArbalestWeapon.cs:160`, `Weapons/RepeaterArbalestWeapon.cs:204`, `Weapons/RepeaterArbalestWeapon.cs:211`, `Weapons/RepeaterArbalestWeapon.cs:217`)

Temel tepme Z/pitch/yaw 0.06/4/1.2, ikincil 0.14/9/2.5; görsel ok/ray
tamponları 16/32'dir. (`Weapons/RepeaterArbalestWeapon.cs:44`, `Weapons/RepeaterArbalestWeapon.cs:182`, `Weapons/RepeaterArbalestWeapon.cs:237`)

## 8. Acceptance Criteria

Normal, statlar 1; sabit hasarlı test hedefi, savunma ve Hitbox çarpanı yok.

- Tek birincil isabet 22 hasar verir, 1 ok tüketir; 0.12 sn dolmadan tekrar
  ateş etmez. (`Weapons/RepeaterArbalestWeapon.cs:134`, `P:616`, `P:617`)
- 4 okla ikincil hasar vermez ve rezervi azaltmaz; 5 okla rezerv 0 olur ve
  5 ışın çözülür. (`Weapons/RepeaterArbalestWeapon.cs:196`, `Weapons/RepeaterArbalestWeapon.cs:55`, `P:621`)
- Geniş gövde test hedefinde tüm yelpaze isabetleri 125 toplam ham hasar verir.
  (`Weapons/RepeaterArbalestWeapon.cs:215`, `P:620`, `P:621`)
- ×1.25 Sunder altındaki tek birincil gövde isabeti 27.5 hasar verir.
  (`Weapons/RepeaterArbalestWeapon.cs:279`, `P:616`, `P:1239`)
- İkincil sonrası FireRate=1 iken birincil en erken 0.35 sn, ikincil 0.65 sn
  sonra hazırdır; sayaçlar aktif Tick ile ilerler. (`Weapons/RepeaterArbalestWeapon.cs:116`, `Weapons/RepeaterArbalestWeapon.cs:210`, `P:622`)

## Açık Konular

- **Çelişki:** vault 8.5 atış/sn ve 28 hasar der (`documentation/retro-fps/DualLoadoutAndWeapons.md:46`, `documentation/retro-fps/DualLoadoutAndWeapons.md:47`); prefab 0.12 sn ve 22, yani ≈8.333 atış/sn kullanır (`P:616`, `P:617`, `Weapons/RepeaterArbalestWeapon.cs:148`).
- **Çelişki:** vault ≈238 DPS'yi referans gösterir (`documentation/retro-fps/DualLoadoutAndWeapons.md:88`); mevcut nominal değer ≈183.33'tür (`P:616`, `P:617`, `Weapons/RepeaterArbalestWeapon.cs:148`).
- **Çelişki:** vault 2.4° bloom ve 0.15 sn toparlanma der (`documentation/retro-fps/DualLoadoutAndWeapons.md:49`); kod temel 0.8+bloom 2.2'yi ×0.015 kullanır ve uygun Tick'te 4.5/sn toparlar (`Weapons/RepeaterArbalestWeapon.cs:119`, `Weapons/RepeaterArbalestWeapon.cs:151`, `P:619`, `P:625`, `P:627`).
- **Çelişki:** diyagram üçlü seri der (`documentation/retro-fps/WeaponArsenalArchitecture.md:49`); kod/prefab 5 eşzamanlı yelpaze ışını kullanır (`Weapons/RepeaterArbalestWeapon.cs:215`, `P:621`).
- **EKSİK:** vault'taki zırh delme rolüne karşılık silah tarafında penetrasyon/zırh atlama yoktur; tek en yakın sonuç işlenir. (`documentation/retro-fps/DualLoadoutAndWeapons.md:44`, `Weapons/RepeaterArbalestWeapon.cs:162`)
- **SORU:** 22 hasar / 0.12 sn denge referansı kabul edilecek mi? Vault'taki referans farklıdır. (`P:616`, `P:617`, `documentation/retro-fps/DualLoadoutAndWeapons.md:88`)
- **SORU:** aynı karede birincil+ikincil kullanımı isteniyor mu? İki saldırı peş peşe çözülebilir. (`Weapons/WeaponController.cs:415`, `Weapons/WeaponController.cs:421`)
- **Kural sapması:** maliyet, yelpaze geometrisi, toparlanmalar ve tepme değerleri kodda sabittir. (`Weapons/RepeaterArbalestWeapon.cs:54`, `Weapons/RepeaterArbalestWeapon.cs:211`, `Weapons/RepeaterArbalestWeapon.cs:217`, `Weapons/RepeaterArbalestWeapon.cs:237`)
- **Kural sapması:** Update'ten erişilen hedef önbelleği kaçırması bileşen araması ve sözlük büyümesi yapabilir; GC ölçülmedi. (`Weapons/WeaponController.cs:223`, `Weapons/RepeaterArbalestWeapon.cs:282`, `Weapons/WeaponBase.cs:176`, `Weapons/WeaponBase.cs:238`)
