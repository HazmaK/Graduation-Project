# Kefaretçi (Penitent)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Prefabs/Enemies/Enemy_Penitent_Kefaretci.prefab` (P).
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> K = `Combat/PenitentAI.cs`, A = `Combat/PenitentAttackLoop.cs`, V = `Combat/PenitentView.cs`.
> P yukarıdaki prefab; `Data/`, `Prefabs/` yolları `Graduation Project/Assets/_Project/`;
> `documentation/` proje köküdür. Prefabda bulunmayan alanlar ayrıca belirtilir.

## 1. Overview

Yavaş ilerleyen ön kalkanlı yakın dövüş düşmanı. Sabit dünya dikdörtgenine tek,
savuşturulabilir kapak darbesi indirir. Kalkanı yana dolanma veya küçük yüz noktasına
menzilli isabetle aşılır. (`A:84`, `A:94`, `K:434`, `K:481`, `K:580`, `K:599`)

## 2. Player Fantasy

Oyuncu yana dolaşma, hassas yüz atışı ve darbe anında parry arasında seçim yapar.
Kalkanlı hedefle yanındaki menzilli hedef arasında öncelik kurar.
(`documentation/retro-fps/KefaretciPenitent.md:26`, `:44`, `:55`)

## 3. Detailed Rules

- **Fazlar:** Advance → SlamWindup → SlamStrike → SlamRecover → Advance;
  GuardBroken ayrı açıklık fazıdır. (`A:7`, `A:148`)
- **Kalkan:** yalnız Advance ve SlamWindup'ta açıktır. Diğer fazlarda düşer;
  View tanımlı kalkan collider'larını da kapatır. (`A:84`, `V:304`)
- **Yay:** önden yatay ±65° korur. Menzilli vuruşta merkezden isabet noktasına
  yön kullanılır; merkeze çok yakınsa normal kullanılır. Melee saldırgan yönüyle
  sınanır. (`K:602`, `Combat/PenitentGuard.cs:13`, `:27`, `P:1732`)
- **Blok:** sağlık ve stagger değişmez; geri bildirim aralığı dolmadıysa yalnız
  yeni ses/efekt bastırılır. (`K:605`, `K:638`)
- **Yüz:** menzilli isabet ×2 ve kritik olarak doğrudan hasar uygular, kalkanı
  aşar. Melee yüz isabeti normal kalkan kontrolüne gider. (`K:580`, `P:1733`)
- **Diğer bölgeler:** kafa ve arka hitbox hasarı önce çarpar, sonra owner'ın
  kalkan kontrolünden geçer. Kritik olmak kalkanı aşmaz. (`Combat/Hitbox.cs:71`, `K:599`)
- **Vekiller:** ShieldPlate hasarı değiştirmeden sahibine, PenitentWeakPoint
  yüz politikasına iletir; ikisi melee guard ve DamageOwner sunar.
  (`Combat/ShieldPlate.cs:7`, `Combat/PenitentWeakPoint.cs:7`)
- **Saldırı kapısı:** yaşayan önbellekli oyuncu, alarm, LoS, dikey erişim, bitmiş
  cooldown, mesafe/açı, bitmiş av gecikmesi ve Slam token gerekir. (`K:263`, `K:280`, `A:109`)
- **Kilitleme:** hazırlık başında yatay ileri yön ve alan başlangıcı kaydedilir.
  View varsa alan Y'si zemine izdüşürülmüş değerden alınır. (`K:434`, `K:445`)
- **Hazırlık:** 1.1 sn; hazırlık/vuruş/toparlanmada yer değiştirme ve dönüş
  yapılmaz. GuardBroken'da sönümlü itki ve yerçekimi kalır. (`P:1737`, `K:359`, `K:409`)
- **Vuruş:** Strike'a girişte oyuncunun ayak konumu bir kez sınanır; alan sorgusu
  veya duvar ışını kullanılmaz. Sonradan alana girmek yeni isabet üretmez.
  (`K:461`, `K:465`, `K:477`, `A:94`)
- **Hasar:** Kefaretçi attacker olarak parry yoluna verilir. Can gerçekten
  azalmadıysa ek isabet geri bildirimi ve fırlatma yapılmaz. (`K:480`, `K:484`)
- **Fırlatma:** can azaldıktan sonra hitstop/kamera/VFX/ses çalışır; ölen oyuncuya
  itki verilmez. Kanca ve lunge önce durdurulur. Dash, meteor veya hâlâ etkin
  özel hareket varsa itki uygulanmaz. (`K:485`, `K:497`, `K:498`, `K:501`)
- **Token:** hazırlık ve Strike boyunca tutulur; Recover'a girişte veya iptalde
  bırakılır. Melee kanalını tüketmez. (`A:86`, `K:283`, `K:290`)
- **Cooldown:** Strike bittiğinde veya etkin slam iptalinde atanır;
  Recover/GuardBroken sırasında da azalır. Av profilinin cooldown çarpanı
  kullanılmaz; zorluk çarpanı uygulanır. (`A:133`, `A:154`, `A:166`, `K:772`)
- **Hasar stagger'ı:** yalnız kalkan aşağıdayken kritik veya ≥40 hasar açıklık
  yaratır/uzatır. Bu yol yatay itki üretmez. (`K:628`, `P:1756`)
- **Stun / BreakGuard:** pozitif süre ister; mevcut uzun açıklığı korur. Stun
  normalize yatay itki verir; BreakGuard yatay hızı sıfırlar. (`K:653`, `K:665`, `A:176`)
- **Yürüyüş:** devriye gezinmesi yoktur. Alarmsız Advance durur; alarmlı Advance
  rota izler. Yürüyüş ve kırılma itkisi kenar kontrolünden geçer. (`K:376`, `K:415`)
- **İptal:** oyuncu yoksa/ölüyse etkin slam iptal edilir. Başlamış slam salt LoS
  kaybıyla kesilmez. (`K:263`, `A:145`)
- **Ölüm:** her ölüm gib üretir, collider ve art kapanır, düşüşler/öldürme/ölüm
  olayları çalışır. Respawn durumu geri kurar (`StunSequence` korunur); direktör
  doğuşu kendi başına kovalamayı başlatmaz. (`K:686`, `K:701`, `K:712`, `K:776`, `K:794`, `K:801`)

## 4. Formulas

- **Koruma:** f yatay ileri, d gelen saldırgan yönüdür;
  `dot(normalize(f),normalize(d))+tolerans≥cos(65°)` ise blok.
  60° bloklanır; 70° geçer. (`Combat/PenitentGuard.cs:27`, `P:1732`)
- **Bölge hasarı:** `D=giriş×hitbox`; kalkan kontrolü sonra gelir. Engelsiz 20
  hasar kafa ×2 ile 40, arka ×1.5 ile 30, menzilli yüz ×2 ile 40 olur.
  (`Combat/Hitbox.cs:71`, `P:70`, `P:859`, `K:588`, `P:1733`)
- **Alan:** o kaydedilmiş başlangıç, f yatay ileri, p ayaktır;
  `a=dot(p-o,f)`, `b=dot(p-o,cross(up,f))`.
  `0≤a≤6.5`, `abs(b)≤2.25`, `abs(pY-oY)≤2.5` ise isabet.
  o=0 ve f=+Z iken `(2,1,6)` içeride, `(2.3,1,6)` dışarıdadır.
  (`A:94`, `P:1742`)
- **Cooldown:** `C=max(0,3.5×zorlukCooldown×(1+0.2×r))`; r [-1,1] jitter'dır.
  Normalde `3.5×1×0.8=2.8` ile `3.5×1×1.2=4.2 sn` arasıdır.
  (`A:207`, `P:1740`, `Resources/Difficulty/DifficultyPreset_Normal.asset:18`)
- **Kırılma uzatma:** `yeni=max(eski,min(tavan,eski+ek))`. Eski=3 sn,
  ek=0.35, tavan=4 ise 3.35 sn; mevcut 5 sn kısalmaz. (`A:184`, `P:1757`)
- **İtki:** `I=normalize(yatayAlanYönü)×5+up×9`; +Z şeridi `(0,9,5)` m/sn
  ekler. Dikey yönün yatay bileşeni yoksa yalnız yukarı itki kalır.
  (`Combat/PenitentSlamLaunch.cs:10`, `P:1747`)
- **Ölçek:** `H=320×elitCan×zorlukCan`, `V=2.6×elitHız×zorlukHız×avHız`,
  `D=35×elitHasar`. Normal, profilsiz ve elit değilken 320 can, 2.6 m/sn,
  tarafsız statlarla oyuncuya 35 hasar verir. (`K:759`, `K:370`, `P:1715`,
  `P:1746`, `Player/PlayerHealth.cs:160`, `Resources/Difficulty/DifficultyPreset_Normal.asset:15`)

## 5. Edge Cases

- Kalkan açıkken yüz kritik hasarı geçer ama stagger vermez. (`K:588`, `K:628`)
- Yansıyan ağır önce 3 sn kalkan kırar; ardından gelen kritik hasar hayatta kalan
  Kefaretçi'de bunu 3.35 sn'ye çıkarabilir. (`Combat/EnemyProjectile.cs:400`, `:41`, `K:628`, `P:1757`)
- Alan kontrolü duvarı dikkate almaz. Zıplama yalnız ayak alanın ±2.5 m dikey
  sınırını aşarsa kaçırır; slam başlangıcındaki dikey erişim ayrıca sınanır.
  (`K:477`, `A:103`, `P:1745`, `K:280`)
- Negatif hasar sıfıra sıkışır; can artırmaz. (`K:615`)
- BeginHunt null hedefi reddeder. Alarm kendi başına oyuncu keşfetmez;
  önbellek bakımı coroutine üzerinden arar. (`K:545`, `K:565`, `K:511`)
- View death tetiklese de art'ı hemen gizler; ölüm klibi görünür kalmaz.
  (`V:292`)

## 6. Dependencies

- **Bağımlı olduğu:** `Düşman YZ çekirdeği` (Slam/rota/alarm), `Zorluk ayarı`, `Dövüş çekirdeği`,
  `Oyuncu canı, overheal, ölüm` / `Karşı Hüküm` (parry/kalkan kırma), `Oyuncu hareketi` (fırlatma), `Nişancı Göz` (ağır yansıma kalkan kırma), `Can küresi ve cephane düşüşü` (ölüm düşüşleri), `Oyun hissi`, `Ses`.
  (`K:283`, `K:772`, `K:481`, `K:503`, `Combat/EnemyProjectile.cs:400`, `K:696`, `K:712`)
- **Buna bağımlı:** `Karşılaşma ve dalga direktörü`, `Araf labirenti` (arena doğuşları). (`Data/Araf/ArafArenaWaves_Default.asset:15`)
- View yalnız sunum değildir; kalkan collider'larını ve slam zemin Y'sini etkiler.
  (`V:309`, `K:445`)

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.
Belirtilen istisnalar dışında P ile betik varsayılanları aynıdır. (`K:22`, `A:26`)

| Değer | Prefab / kaynak | Önerilen aralık | Etkisi |
|---|---|---|---|
| Can / tehdit | 320 / 3 (`P:1715`) | 290–350 / 2.7–3.3 | Dayanıklılık / dalga maliyeti |
| Yürüyüş / dönüş | 2.6 m/sn / 110°/sn (`P:1717`) | 2.4–2.8 / 100–120 | Yaklaşma / yanını kollama |
| Yerçekimi / yere tutunma hızı | 22 / −2 (`P:1719`) | 20–24 / −2.5–−1.5 | Zemin teması |
| Durma mesafesi | 1.2 m (`P:1721`) | 1–1.4 | Yakına yığılma |
| Otomatik doğuş / süre | açık / 4 sn (`P:1722`) | açık-kapalı / 3–5 | Yönetilmeyen düşman |
| Algı / FOV / yakınlık | 18 m / 110° / 2.8 m (`P:1724`) | 16–20 / 100–120 / 2.5–3.1 | Fark etme |
| Takip kaybı / alarm | 3.5 sn / 10 m (`P:1727`) | 3–4 / 9–11 | Alarm süresi / yayılım |
| Yedek göz / hedef yüksekliği / arama | 1.7 / 1.1 m / 0.5 sn (`P:1729`) | 1.6–1.8 / 1–1.2 / 0.4–0.6 | Algı başlangıcı / hedefi bulma |
| Kalkan yarım açı / yüz çarpanı | 65° / 2 (`P:1732`) | 60–70 / 1.8–2.2 | Yan açıklık / hassas nişan ödülü |
| Slam tetik / yarım açı | 5.5 m / 35° (`P:1735`) | 5–6 / 30–40 | Saldırı başlatma |
| Hazırlık / Strike / Recover | 1.1 / 0.2 / 1.1 sn (`P:1737`) | 1–1.2 / 0.18–0.22 / 1–1.2 | Uyarı / faz / açıklık |
| Cooldown / jitter | 3.5 sn / ±%20 (`P:1740`) | 3.2–3.8 / %10–25 | Darbe sıklığı |
| Alan uzunluk / genişlik | 6.5 / 4.5 m (`P:1742`) | 6–7 / 4–5 | Yana kaçış mesafesi |
| Alan ön ofset / dikey tolerans | 0.4 / 2.5 m (`P:1744`) | 0.3–0.5 / 2.2–2.8 | Yakın kenar / zıplama güvenliği |
| Slam hasarı | 35 (`P:1746`) | 32–38 | İsabet bedeli |
| Fırlatma yukarı / ileri | 9 / 5 m/sn (`P:1747`) | 8–10 / 4.5–5.5 | Havaya kaldırma / uzaklaştırma |
| İsabet hitstop / ölçek | 0.12 sn / 0.03 (`P:1749`) | 0.1–0.14 / 0.02–0.04 | Darbe hissi |
| Kamera trauma / punch / FOV | 0.3 / (5,0)° / 6° (`P:1751`) | 0.25–0.35 / (4–6,0) / 5–7 | Oyuncu geri bildirimi |
| Stun itkisi / sönüm | 3 m/sn / 8/sn (`P:1754`) | 2.5–3.5 / 7–9 | Parry sonrası konum |
| Stagger eşik / ek / tavan | 40 / 0.35 / 4 sn (`P:1756`) | 36–44 / 0.3–0.4 / 3.5–4.5 | Açıklığı sürdürme |
| Blok geri bildirim aralığı | 0.08 sn (`P:1759`) | 0.06–0.1 | Ses/efekt yoğunluğu |
| Kafa / arka çarpan | 2 / 1.5 (`P:70`, `P:859`) (betik varsayılanı 1; `Combat/Hitbox.cs:15`) | 1.8–2.2 / 1.3–1.7 | Bölge ödülü |
| Kafa / arka kritik | açık / kapalı (`P:71`, `P:860`) (betik varsayılanı kapalı; `Combat/Hitbox.cs:18`) | açık-kapalı | Kritik yolu |
| Yüz yarıçapı / yerel konumu | 0.07 m / (0,1.9,0.35) (`P:355`, `P:330`) | 0.06–0.08 / Y 1.85–1.95, Z 0.32–0.38 | İsabet zorluğu |
| Ölüm gib / yedek can küresi | 7 / 1 (`P:1767`) | 6–8 / 1–2 | Ölüm çıktısı |
| Kenar ileri bakış / düşüş | Prefabda yok; betik 0.9 / 1.2 m (`K:37`) | 0.8–1 / 1–1.4 | Kenar güvenliği; runtime doğrulanmadı |
| Profilsiz av gecikmesi | Prefabda yok; betik 0.35 sn (`K:53`) | 0.3–0.4 | Av girişi; runtime doğrulanmadı |

navSettings prefabda yoktur; betik EnemyNavSettings oluşturur. Ortak varsayılanlar
Düşman YZ çekirdeği'ndedir; Kefaretçi için oynanan değer olarak doğrulanmadı.
(`K:35`, `P:1723`)
Kodda sabit (ayarlanamıyor): merkez isabet yedeği 0.05 m, yön/sınır toleransı
0.000001; yürüyüş köşe ölü alanı 0.05 m. (`Combat/PenitentGuard.cs:8`, `K:386`)
Dış kaynaklar: parry Stun 2.2 sn (`Prefabs/Player/Player.prefab:956`), yansıyan ağır
kalkan kırma 3 sn (`Combat/EnemyProjectile.cs:41`; mermi asset'i yok, betik varsayılanı).

## 8. Acceptance Criteria

Statik kaynaklardan türetildi; çalışma testi yapılmadı. Normal, elit/profil/perk yok.

- Advance'ta önden 20 gövde hasarı canı 320'de bırakır; 70° dışından engellenmeyen
  gövde isabeti canı 300 yapar. (`K:599`, `P:1715`, `P:1732`, `Combat/PenitentGuard.cs:27`)
- Önden 20 menzilli yüz isabeti canı 280 yapar, kalkanı indirmez ve stagger
  üretmez. (`K:588`, `K:628`, `P:1733`)
- Sabit alanın içine, hazırlıktan sonra giren oyuncu Strike girişinde bir kez
  35 hasar alır; 0.2 sn Strike içinde tekrar almaz. (`K:465`, `P:1738`, `P:1746`)
- Alan başlangıcı sıfır ve ileri +Z iken `(2,1,6)` isabet, `(2.3,1,6)` ve
  `(0,3,4)` ıska verir. (`A:94`, `P:1742`, `P:1745`)
- Parry'de can azalmaz, fırlatma olmaz, Kefaretçi 2.2 sn sersemler.
  (`K:481`, `K:484`, `Player/PlayerParryController.cs:183`, `Prefabs/Player/Player.prefab:956`)
- Kalkan aşağıdayken 40 hasar 0.35 sn açıklık yaratır; kalan 3 sn açıklık
  3.35 sn olur. (`K:628`, `A:184`, `P:1756`)

## Açık Konular

- **SORU:** slam duvar arkasındaki oyuncuyu vurmalı mı? Alan isabetinde engel
  sınaması **EKSİK**. (`K:477`)
- **SORU:** prefabda olmayan navSettings/kenar/av gecikmesi hangi oynanan değerlere
  sahip? Deserialize sonucu Play Mode doğrulaması **EKSİK**. (`K:35`, `K:37`, `K:53`, `P:1723`)
- **SORU:** av cooldown çarpanı Kefaretçi'yi etkilemeli mi? Şu an yalnız zorluk
  cooldown'u kullanılır; bkz. [difficulty.md](difficulty.md). (`K:543`, `K:772`, `Combat/EnemyAggressionProfile.cs:34`)
- **Çelişki:** genel vault notu melee'nin kalkanı aşmasını tarifler; kod önden
  melee'yi engeller. Özel not da yeni kuralı yazar. (`documentation/retro-fps/EnemyAIAndSpawning.md:97`,
  `documentation/retro-fps/KefaretciPenitent.md:38`, `K:602`)
- **Çelişki:** vault Gauntlet/Araf'ta yok der; güncel dalga verisi iki yerde de
  prefabı referanslar. (`documentation/retro-fps/KefaretciPenitent.md:260`, `:268`,
  `Data/Waves/WaveSet_Gauntlet_R1_Crypt.asset:61`, `Data/Araf/ArafArenaWaves_Default.asset:17`)
- **Çelişki:** vault ayrı Outline/Fill/Impact nesneleri der; View tek shader
  projektörü sürer. (`documentation/retro-fps/KefaretciPenitent.md:53`, `:55`, `V:373`)
- **Çelişki:** vault ölümcül slam'de ek geri bildirim yok der; kod geri bildirimi
  ölüm kontrolünden önce verir. (`documentation/retro-fps/KefaretciPenitent.md:57`, `K:485`, `K:497`)
- **Çelişki:** vault kanca/lunge itkisini iptal sayar; kod önce ikisini durdurur,
  sonra itki verebilir. (`documentation/retro-fps/KefaretciPenitent.md:57`, `K:498`)
- **Çelişki:** vault kurulum yüz Z'sini 0.28 yazar; prefab 0.35'tir; aynı notun
  kural bölümü de 0.35 der. (`documentation/retro-fps/KefaretciPenitent.md:193`, `:43`, `P:330`)
- **Çelişki:** vault Visual'ı yalnız sunum sayar; kod View'dan slam Y'sini alır,
  View kalkan collider'larını açıp kapatır. (`documentation/retro-fps/KefaretciPenitent.md:218`, `K:445`, `V:309`)
- **EKSİK:** kalkan dayanıklılığı/hasarla kırma sayacı yoktur. Kalkan açıkken
  blok hasarı kırılma üretmez. (`K:605`, `K:628`, `K:653`)
- **Kural sapması:** merkez yedek mesafesi ve yürüyüş ölü alanı kodda sabittir.
  (`Combat/PenitentGuard.cs:8`, `K:386`)
