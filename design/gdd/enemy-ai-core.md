# Düşman YZ çekirdeği (Enemy AI Core)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Prefabs/Enemies/Enemy_Ghoul_Stalker.prefab` (G),
> `Graduation Project/Assets/_Project/Prefabs/Enemies/Enemy_FlyingEye_Watcher.prefab` (E).
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> G/E kısaltmaları yukarıdaki prefab yollarıdır. Aşağıdaki `Data/`, `Resources/`,
> `Prefabs/` yolları `Graduation Project/Assets/_Project/`; `documentation/` proje köküdür.
> A0–A3 = `Data/Araf/AI/AggressionProfile_Araf_U0.asset`–`AggressionProfile_Araf_U3.asset`.

## 1. Overview

Ghoul Stalker, Nişancı Göz ve Kefaretçi ayrı sürücülerdir. `BasicEnemyAI` yalnızca
Ghoul'dur; ortak üst sınıf değildir. Ortak parçalar gezinme, alarm, saldırı kotası ve
arayüz sözleşmeleridir. (`Combat/BasicEnemyAI.cs:31`, `Combat/EnemyAlertHub.cs:10`,
`Combat/EnemyAttackTokens.cs:6`, `Combat/Navigation/EnemyNavigator.cs:6`)

## 2. Player Fantasy

Oyuncu kalabalıkta hareket ederken saldırı uyarılarını okuyup karşılık verir.
Sürü baskısı aynı anda saldırabilen düşman sayısıyla sınırlanır; diğerleri konum alır.
(`documentation/retro-fps/EnemyAIAndCombatFeel.md:79`, `:89`)

## 3. Detailed Rules

- **Hareket:** NavMesh sorgusu rota köşesi üretir; sürücü `CharacterController` ile
  hareket eder. NavMeshAgent hareketi kullanılmaz. (`Combat/BasicEnemyAI.cs:1094`,
  `Combat/Navigation/UnityNavMeshQuery.cs:28`, `Combat/PenitentAI.cs:425`)
- **Algı:** Ghoul önce algılama mesafesini, sonra yakınlık ya da yarım FOV açısını
  ve görüş hattını sınar. Yakınlık arkayı algılar, duvarı aşmaz.
  (`Combat/BasicEnemyAI.cs:1296`, `:1299`, `:1314`, `:1317`)
- **Alarm:** merkez kayıtlı canlı düşmanları küresel yarıçapla tarar. Gönderen,
  ölü ve null kayıt atlanır; hedef null ise çağrı sonuçsuzdur.
  (`Combat/EnemyAlertHub.cs:42`, `:49`, `:52`)
- **Alarm alımı:** Ghoul yalnız Idle/Patrol'de kovalamaya girer; yeniden yayın
  yapmaz. Göz aynı durumlarda Combat'a girer. Kefaretçi önbelleğinde yaşayan
  oyuncu yoksa alarmı reddeder. (`Combat/BasicEnemyAI.cs:1333`,
  `Combat/FlyingEyeAI.cs:1124`, `Combat/PenitentAI.cs:565`)
- **Av modu:** Ghoul, Göz ve Kefaretçi görüş kaybıyla takibi bırakmaz;
  saldırı seçimi yine görüş (Ghoul/Kefaretçi için ayrıca dikey erişim) ve uygun
  kota ister. Av girişinde profilden veya düşman varsayılanından (0.35 sn)
  başlangıç gecikmesi uygulanır. (`Combat/BasicEnemyAI.cs:292`, `:722`, `:751`, `:759`,
  `Combat/FlyingEyeAI.cs:365`, `:822`, `Combat/PenitentAI.cs:247`, `:280`, `:549`)
- **Normal takip:** Ghoul görüş kaybında son konuma gider; süre veya uzaklık sınırı
  aşılırsa Idle'a döner. Son konuma varırsa görüş olmadan güncel oyuncu konumunu
  yeniden öğrenir. (`Combat/BasicEnemyAI.cs:732`, `:743`, `:817`)
- **Bağımsız kanallar:** Ghoul `Melee`, Kefaretçi `Slam`, ağır Göz hazırlığı
  `RangedHeavy` kullanır. Hafif Göz atışı kota istemez.
  (`Combat/BasicEnemyAI.cs:993`, `Combat/PenitentAI.cs:283`, `Combat/FlyingEyeAI.cs:904`)
- **Kota:** kullanım sayacı kanal genelindedir. Pozitif profil limiti yalnız o
  talebin eşiğini değiştirir; yeni havuz açmaz. Bırakma sayacı negatif yapmaz.
  (`Combat/EnemyAttackTokens.cs:35`, `:48`, `:60`)
- **Uyanış profili:** uyanış indeksi profil dizisine sıkıştırılır; boş dizi null
  verir. Bu seçim zorluk seçiminden ayrıdır. (`Run/Labyrinth/ArafArenaWaveTable.cs:26`,
  `Combat/Difficulty/GameDifficulty.cs:57`)
- **Rota yenileme:** geçersizleştirme, süre dolumu veya hedefin hareket eşiğini
  aşması yeniden planlatır. Köşeye varış XZ düzlemindedir.
  (`Combat/Navigation/EnemyNavigator.cs:39`, `:74`)
- **NavMesh yokluğu:** yalnız düşmanın kendisi mesh'e örneklenemiyorsa Direct
  seçilir. Hedefe rota bulunamaması ayrı Partial/Unreachable politikasıdır.
  (`Combat/Navigation/EnemyNavigator.cs:87`, `:103`, `:113`)
- **Hedef izdüşümü:** önce dar, sonra geniş örnekleme yapılır. Geniş örneklemede
  uç nokta hedefe fazla uzak/yüksekteyse Complete rota Partial sayılır.
  (`Combat/Navigation/EnemyNavigator.cs:94`, `:106`)
- **Ulaşılamayan yakın dövüş hedefi:** uygun yakınlık ve yükseklikteki rota ucu
  izlenir. Değilse pusu halkasında erişilebilir, düşmana yatayda en yakın aday
  seçilir. Hedef yeterince kayana veya rota geçersizleşene kadar saklanır.
  (`Combat/Navigation/MeleeUnreachableResponse.cs:24`, `:33`, `:50`, `:65`)
- **Kuşatma:** mevcut yuva sahipliği korunur; yeni düşman en yakın boş açıyı alır.
  Dolu veya geçersiz talep `-1` verir. (`Combat/MeleeSurroundSlots.cs:21`)
- **Kenar koruması:** öndeki aşağı ışın GroundMask kullanır; trigger ve kendi
  collider'larını eler. Ghoul stagger itkisi bu korumadan geçmez; Kefaretçi
  GuardBroken itkisi geçer. (`Combat/LedgeProbe.cs:15`, `Combat/BasicEnemyAI.cs:1167`,
  `Combat/PenitentAI.cs:415`)
- **Runtime bake:** alt hiyerarşinin fizik collider'ları eşzamanlı pişirilir;
  etkin maske `includeLayers & GroundMask` olur. Araf bağlantısı vardır.
  (`Combat/Navigation/RuntimeNavMeshBaker.cs:35`, `Run/Labyrinth/ArafLabyrinthDirector.cs:624`)
- **Zorluk:** düşman can/hız/cooldown değerleri doğuşta alınır. Token ofsetleri
  ve oyuncunun aldığı hasar güncel ayarı okur. (`Combat/BasicEnemyAI.cs:242`,
  `Combat/Difficulty/GameDifficulty.cs:63`, `Player/PlayerHealth.cs:160`)
- **Elit:** tekrar uygulama yığılmaz; yeni azami can hesaplanınca mevcut can dolar.
  (`Combat/BasicEnemyAI.cs:253`, `Combat/FlyingEyeAI.cs:328`, `Combat/PenitentAI.cs:724`)
- **Yaşam döngüsü:** direktör doğuşu otomatik yeniden doğuşu kapatır; despawn
  düşmanı kapatır, öldürme olayı üretmez. (`Combat/BasicEnemyAI.cs:1606`, `:1634`,
  `Combat/FlyingEyeAI.cs:1332`, `:1362`, `Combat/PenitentAI.cs:801`, `:813`)
- **Stun sözleşmesi:** IsStunned kabul edilen sersemlemeyi, StunSequence onun
  monoton kimliğini bildirir; normal toparlanma pozu stun sayılmaz.
  (`Combat/IStunState.cs:4`, `Combat/BasicEnemyAI.cs:198`, `Combat/FlyingEyeAI.cs:271`,
  `Combat/PenitentAI.cs:168`)

## 4. Formulas

- **Kapasite:** `C=max(1,(L>0 ? L : B)+O)`. L çağıranın limiti, B kanal tabanı,
  O zorluk ofsetidir. Normal profilsiz Melee: `max(1,2+0)=2`; U2: `4+0=4`.
  (`Combat/EnemyAttackTokens.cs:35`, `Resources/Difficulty/DifficultyPreset_Normal.asset:19`, `A2:16`)
- **Dikey erişim:** `abs(düşmanY-hedefY)≤T`. T=1.6 m iken 1.5 m geçer,
  1.7 m geçmez. (`Combat/Navigation/EnemyNavigator.cs:77`, `G:1107`)
- **Yuva:** `hedef+R×(sin(i×45°),0,cos(i×45°))`. R yarıçap, i yuva indeksidir.
  Hedef sıfır, R=3 m, i=2 için `(3,0,0)` olur. (`Combat/MeleeSurroundSlots.cs:61`, `G:1090`)

## 5. Edge Cases

- Farklı profilli düşmanlar aynı sayaçta farklı kapasite eşikleri görür.
  (`Combat/EnemyAttackTokens.cs:48`)
- Mesh üzerindeki ulaşılamaz rotada köşe yoksa düşmanın konumu döner; mesh dışı
  düşmanda doğrudan hedef döner. (`Combat/Navigation/EnemyNavigator.cs:46`)
- Köşe tamponu dolduğunda özel taşma kurtarması yoktur.
  (`Combat/Navigation/UnityNavMeshQuery.cs:34`)
- Sıfır yatay kenar yönü güvenli; boş ışın tamponu güvensiz kabul edilir.
  (`Combat/LedgeProbe.cs:18`)
- Kefaretçi prefabında navSettings yoktur. Betik nesne oluşturur; deserialize
  edilmiş çalışma değeri Play Mode'da doğrulanmadı. (`Combat/PenitentAI.cs:35`,
  `Prefabs/Enemies/Enemy_Penitent_Kefaretci.prefab:1723`)

## 6. Dependencies

- **Bağımlı olduğu:** `Dövüş çekirdeği` (arayüzler), `Zorluk ayarı` (doğuş çarpanları ve saldırı jetonları),
  `Araf labirenti` (runtime bake). (`Combat/BasicEnemyAI.cs:31`, `:242`,
  `Run/Labyrinth/ArafLabyrinthDirector.cs:624`)
- **Buna bağımlı:** `Ghoul Stalker`, `Nişancı Göz`, `Kefaretçi`; `Karşı Hüküm` (stun/mermi yansıtma),
  `Karşılaşma ve dalga direktörü` (spawn/despawn/algılama). (`Combat/BasicEnemyAI.cs:1400`, `:1606`,
  `Combat/FlyingEyeAI.cs:904`, `Combat/PenitentAI.cs:283`)

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.
G/E gezinme değerleri aynıdır; betik varsayılanları da aynıdır.
(`Combat/Navigation/EnemyNavSettings.cs:9`, `G:1102`, `E:409`)
Profil varsayılanları `Combat/EnemyAggressionProfile.cs:10`, `:12`, `:14`, `:16`,
`:30`, `:32`, `:34` kaynaklarındandır.

| Değer | Prefab / asset | Önerilen aralık | Etkisi |
|---|---|---|---|
| Yeniden rota | 0.4 sn (`G:1102`, `E:409`) | 0.3–0.5 | Hedefe tepki |
| Hedef kayma eşiği | 1.5 m (`G:1103`, `E:410`) | 1.2–1.8 | Erken planlama |
| Köşe varışı | 0.6 m (`G:1104`, `E:411`) | 0.45–0.75 | Köşe kesme |
| Dar / geniş örnekleme | 2.5 / 6 m (`G:1105`, `E:412`) | 2–3 / 5–7 | Mesh'e izdüşüm |
| Dikey erişim | 1.6 m (`G:1107`, `E:414`) | 1.4–1.8 | Katlar arası yakın dövüş |
| Kısmi rota ucu | 2.2 m (`G:1108`, `E:415`) | 1.8–2.5 | Pusu yerine yaklaşma |
| Pusu min / max | 5 / 7 m (`G:1109`, `E:416`) | 4.5–5.5 / 6.5–7.5 | Bekleme halkası |
| Pusu örnek sayısı | 8 (`G:1111`, `E:418`) | 6–10 | Aday yön sayısı |
| Pusu yenileme kayması | 3 m (`G:1112`, `E:419`) | 2.5–3.5 | Pusu kararlılığı |
| Av gecikmesi U0/U1/U2/U3 | 0.45/0.4/0.35/0.3 sn (`A0:15`, `A1:15`, `A2:15`, `A3:15`) (betik varsayılanı 0.35) | 0.25–0.5 | Doğuş tepkisi |
| Melee limiti U0/U1/U2/U3 | 3/3/4/4 (`A0:16`, `A1:16`, `A2:16`, `A3:16`) (betik varsayılanı 3) | 2–4 | Eşzamanlı Ghoul |
| Slam limiti U0/U1/U2/U3 | 1/1/1/2 (`A0:17`, `A1:17`, `A2:17`, `A3:17`) (betik varsayılanı 1) | 1–2 | Eşzamanlı alan baskısı |
| Ağır atış limiti U0/U1/U2/U3 | 2/2/2/3 (`A0:18`, `A1:18`, `A2:18`, `A3:18`) (betik varsayılanı 2) | 1–3 | Ağır hazırlık sayısı |
| Av hareket U0/U1/U2/U3 | 1/1.08/1.15/1.22 (`A0:25`, `A1:25`, `A2:25`, `A3:25`) (betik varsayılanı 1.15) | 1–1.25 | Takip baskısı |
| Av dönüş U0/U1/U2/U3 | 1.2/1.3/1.45/1.6 (`A0:26`, `A1:26`, `A2:26`, `A3:26`) (betik varsayılanı 1.45) | 1.1–1.65 | Ghoul/Kefaretçi dönüşü |
| Av cooldown U0/U1/U2/U3 | 1/0.9/0.8/0.7 (`A0:27`, `A1:27`, `A2:27`, `A3:27`) (betik varsayılanı 0.8) | 0.7–1 | Ghoul/Göz sıklığı |

Kodda sabit (ayarlanamıyor): başlangıç kanal tabanları Melee/Slam/RangedHeavy
2/1/2 (runtime setter vardır), köşe tamponu 32, kuşatma 8 yuva / 45°, kenar ışını
başlangıcı 0.5 m. (`Combat/EnemyAttackTokens.cs:8`, `Combat/Navigation/EnemyNavigator.cs:9`,
`Combat/MeleeSurroundSlots.cs:9`, `:63`, `Combat/LedgeProbe.cs:8`)

## 8. Acceptance Criteria

Statik kaynaklardan türetildi; çalışma testi yapılmadı. Koşul: Normal, aksi yazılmadıkça profilsiz.

- Boş Melee kanalında iki talep kabul, üçüncü ret alır; Slam'de bir, ağırda iki
  talep kabul olur. Kanallar birbirini tüketmez. (`Combat/EnemyAttackTokens.cs:8`, `:48`)
- Melee doluyken U2 limitli üçüncü talep kabul olur; beşinci reddedilir.
  (`Combat/EnemyAttackTokens.cs:48`, `A2:16`)
- Dikey fark 1.6 m kabul, 1.7 m ret alır. (`Combat/Navigation/EnemyNavigator.cs:77`, `G:1107`)
- Sekiz farklı sahip yuva alır; dokuzuncu `-1` alır. (`Combat/MeleeSurroundSlots.cs:9`, `:21`)
- Rota geçersizleştirilince sonraki Tick planlar; sabit hedefte 0.4 sn sonunda
  yeniden planlar. (`Combat/Navigation/EnemyNavigator.cs:42`, `G:1102`)

## Açık Konular

- **SORU:** görüş olmadan güncel oyuncu konumunu öğrenme sürsün mü? Normal Ghoul
  son konuma varınca hedefi yeniliyor. (`Combat/BasicEnemyAI.cs:817`)
- **SORU:** farklı çağıran limitleri ortak sayacı farklı yorumlamalı mı? Karışık
  profillerin eşzamanlı baskısı tek tavanla tanımlı değil. (`Combat/EnemyAttackTokens.cs:48`)
- **Çelişki:** vault Patrol'a dönüş ve LostSight durumu diyor; kod Idle'a döner,
  LostSight enum'u yoktur. (`documentation/retro-fps/EnemyAIAndCombatFeel.md:52`,
  `documentation/retro-fps/EnemyAIAndSpawning.md:37`, `Combat/BasicEnemyAI.cs:9`, `:743`)
- **Çelişki:** vault açı testinde 110° diyor; kod yarısını kullanır.
  (`documentation/retro-fps/EnemyAIAndCombatFeel.md:49`, `Combat/BasicEnemyAI.cs:1314`)
- **Çelişki:** vault alarmı 10 m çap diye yazar; kod 10 m yarıçap kullanır.
  (`documentation/retro-fps/EnemyAIAndSpawning.md:60`, `Combat/EnemyAlertHub.cs:52`, `G:1047`)
- **Çelişki:** vault Ghoul pususu 3–4.5 m ve Araf bake bağlantısı ileride diyor;
  prefab 5–7 m, bağlantı mevcut. (`documentation/retro-fps/EnemyAIAndSpawning.md:121`,
  `:124`, `G:1109`, `Run/Labyrinth/ArafLabyrinthDirector.cs:624`)
- **Çelişki:** vault IAlertableEnemy'yi BasicEnemyAI / RetroFPS.Combat / Alert(Vector3)
  olarak verir; kod EnemyAlertHub / RetroFPS / ReceiveAlert(Transform) kullanır.
  (`documentation/retro-fps/CombatAndDamageInterfaces.md:102`, `Combat/EnemyAlertHub.cs:4`, `:10`)
- **Çelişki:** vault hasar/stun/encounter arayüz yollarını Scripts/Combat altında
  verir; mevcut dosyalar Core/Interfaces altındadır.
  (`documentation/retro-fps/CombatAndDamageInterfaces.md:22`, `:45`, `:68`,
  `Core/Interfaces/IDamageable.cs:8`, `Core/Interfaces/IStunnable.cs:9`, `Core/Interfaces/IEncounterEnemy.cs:10`)
- **EKSİK:** vault'taki silah sesiyle alarm bağlantısı Weapons çağrılarında yok;
  merkez yalnız açık yayınları işler. (`documentation/retro-fps/EnemyAIAndCombatFeel.md:35`, `Combat/EnemyAlertHub.cs:42`)
- **EKSİK:** vault'taki iskelet ragdoll etkinleştirmesi düşman ölümlerinde yok;
  transform/gib yolları vardır. (`documentation/retro-fps/EnemyAIAndCombatFeel.md:71`,
  `Combat/BasicEnemyAI.cs:1498`, `Combat/PenitentAI.cs:701`)
- **Kural sapması:** Ghoul Update hedef araması GetComponent ve collider dizisi
  tahsisine ulaşır. (`Combat/BasicEnemyAI.cs:565`, `:449`, `:462`)
- **Kural sapması:** EnemyProjectileSettings public değiştirilebilir alan açar;
  kanal tabanları ve yukarıdaki gezinme sabitleri kod içindedir.
  (`Core/Interfaces/EnemyProjectileSettings.cs:9`, `Combat/EnemyAttackTokens.cs:8`)
