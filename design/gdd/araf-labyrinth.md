# Araf labirenti (Araf Labyrinth)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/Scenes/Araf.unity`, `Graduation Project/Assets/_Project/Data/Araf/ArafTuning_Default.asset`, `Data/Araf/ArafArenaWaves_Default.asset`, `Data/Araf/ArafRoomTable_Default.asset`, `Prefabs/Araf/Rooms/Room_Shrine.prefab`
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> `Prefabs/`, `Data/`, `Resources/` kökü `Graduation Project/Assets/_Project/`;
> `Araf.unity` = `Graduation Project/Assets/Scenes/Araf.unity`; `documentation/` depo köküdür.
> İnceleme statiktir; oynanış, görsel kalite ve performans testi yapılmadı.

## 1. Overview

Araf, merkez ve üç kanat labirentini ada zincirleriyle bağlar. Kanatlardaki mühür
arenalarını temizlemek merkez portalını açar. İsteğe bağlı arenalar kart ödülü verir.
(`Run/Labyrinth/ArafWorldGenerator.cs:13`, `Run/Labyrinth/ArafLabyrinthDirector.cs:548`, `Run/Labyrinth/ArafLabyrinthDirector.cs:563`)

## 2. Player Fantasy

Oyuncu ikinci şansını almak için kapalı labirentleri ve boşluktaki adaları geçer.
Mühür topladıkça Araf uyanır; çıkışa dönüş daha fazla tehdidin içinden geçer.
Niyet: `documentation/retro-fps/ArafLabyrinthSystem.md:180`, `documentation/retro-fps/ArafLabyrinthSystem.md:183`, `documentation/retro-fps/ArafLabyrinthSystem.md:206`.

## 3. Detailed Rules

- **Yerleşim:** merkez başlangıcı ortadadır; Kuzey/Doğu/Batı ağızları kanatlara çıkar.
  Kanat başlangıcı merkeze bakan ağızdır. (`Run/Labyrinth/ArafWorldGenerator.cs:13`, `Run/Labyrinth/ArafWorldGenerator.cs:50`, `Run/Labyrinth/ArafWorldGenerator.cs:64`)
- Merkez ve kanatlar 7×7, hücre 6 m; merkez 2, kanat başına 3 oda yuvası ister.
  Normal üretim hedefi 11 yuvadır. (`Araf.unity:340`, `Araf.unity:348`, `Araf.unity:356`)
- Odalar 2×2 hücredir; koridor oyma, oda kapıları, çıkmaz açma ve BFS derinliği hesaplanır.
  (`Run/Labyrinth/LabyrinthGenerator.cs:63`, `Run/Labyrinth/LabyrinthGenerator.cs:89`, `Run/Labyrinth/LabyrinthGenerator.cs:104`)
- Her dolu kanadın en derin yuvası mühür olur; eşit derinlikte RNG seçer.
  Gerekli mühür sayısı başarılı seçim sayısıdır; `SealCount` alanı burada okunmaz.
  (`Run/Labyrinth/ArafSealSlotPicker.cs:27`, `Run/Labyrinth/ArafLabyrinthDirector.cs:158`, `Run/Labyrinth/ArafLabyrinthDirector.cs:176`)
- Merkez Calm kalır. Kanat başına bir ek OptionalArena seçilir; kalanlar Calm olur.
  (`Run/Labyrinth/ArafArenaPlanner.cs:26`, `Data/Araf/ArafTuning_Default.asset:40`)
- Roller ve bütün odalar üretimde, global yuva sırasıyla kurulur. Perde geçişinde zar yoktur.
  (`Run/Labyrinth/ArafLabyrinthDirector.cs:217`, `Run/Labyrinth/ArafLabyrinthDirector.cs:226`, `Run/Labyrinth/ArafRoomSlot.cs:47`)
- Seal/Arena sabit tanım referanslarıdır. Calm, ağırlık + `minDepth` + `maxPerRun` ile seçilir;
  aday kalmazsa sınırlar gevşetilir. (`Run/Labyrinth/ArafRoomRoller.cs:38`, `Run/Labyrinth/ArafRoomRoller.cs:58`, `Run/Labyrinth/ArafRoomRoller.cs:70`)
- Calm tablosu Shrine/Ossuary'dir; Shrine 50 HP iyileştirmeyi bir kez verir, taban overheal sınırı 150'dir
  (`OverhealCap` kart statı veya daha yüksek `MaxHealth` bunu aşabilir). Ossuary cephane ikmali sağlar.
  (`Data/Araf/ArafRoomTable_Default.asset:15`, `Prefabs/Araf/Rooms/Room_Shrine.prefab:639`, `Run/Labyrinth/ArafRoom.cs:232`, `Run/Labyrinth/ArafRoom.cs:14`, `Player/PlayerHealth.cs:216`, `Prefabs/Araf/Rooms/Room_Ossuary.prefab:17`)
- İçerik açılınca çalışma zamanı NavMesh'i bir kez hazırlanır.
  (`Run/Labyrinth/ArafLabyrinthDirector.cs:608`, `Run/Labyrinth/ArafLabyrinthDirector.cs:614`)
- **Arena:** canlı oyuncu tetikleyiciye girince Dormant → Running; uyanış ve hunt profili
  o anda örneklenir, dalgalar buna göre kurulur. (`Run/Labyrinth/ArafArena.cs:130`)
- Başlangıç kapıları kapatır, tamamlanma açar. Son dalga dışındaki dalga, kendi canlı sayısı
  1 veya altına indiğinde ilerler; tamamlanmak için tüm dalgalarda 0 canlı gerekir.
  (`Run/Labyrinth/ArafLabyrinthDirector.cs:538`, `Run/Labyrinth/ArafLabyrinthDirector.cs:544`, `Run/Labyrinth/ArafArenaPlanner.cs:69`, `Data/Araf/ArafArenaWaves_Default.asset:25`)
- Dalgalarda Ghoul/Göz, yalnız finalde Kefaretçi vardır. Mühür finali ek bir Kefaretçi
  ve tek elit işareti alır. (`Run/Labyrinth/ArafArenaPlanner.cs:57`)
- Doğuş sırası Kefaretçi → Ghoul → Göz; elit çarpanları ilk başarılı doğuşa uygulanır.
  Bütün arena düşmanları elit değildir. (`Run/Labyrinth/ArafArena.cs:246`, `Run/Labyrinth/ArafArena.cs:284`)
- Doğuş uyarısı 0.6 sn; yatay güvenli mesafe 4 m. Uyarı sonrasında güvenlik tekrar ölçülür;
  gerekirse yeni plan ve yeni uyarı gelir. (`Data/Araf/ArafArenaWaves_Default.asset:26`, `Run/Labyrinth/ArafArena.cs:161`)
- Canlı kapasitesi 12; dolu kapasite istenen dalganın bir kısmını doğurtmayabilir.
  (`Data/Araf/ArafArenaWaves_Default.asset:29`, `Run/Labyrinth/ArafArena.cs:194`)
- **Mühür:** arena bitince otomatik alınır; görsel kaybolur, beacon ve sütun söner,
  uyanış artar, tehdit/ödül doğar. Son mühür portalı açar.
  (`Run/Labyrinth/ArafSealRoom.cs:81`, `Run/Labyrinth/ArafLabyrinthDirector.cs:563`)
- Uyanış 0'dan başlar, mühür başına +1, azami 3'tür.
  (`Run/Araf/ArafAwakening.cs:9`, `Run/Araf/ArafAwakening.cs:17`, `Data/Araf/ArafTuning_Default.asset:31`)
- **Tehdit:** NavMesh hazırken ilk devriye; her mühürde ek devriye, o kanadın dönüş yoluna
  dalga ve adalara düşman eklenir. (`Run/Araf/ArafThreatDirector.cs:135`, `Run/Araf/ArafThreatDirector.cs:142`)
- Dönüş dalgası önce yolun %30–85 kısmını dener, yetmezse tüm yola genişler.
  Adaylar başlangıç/oda hücresi olamaz; aralarında en az 2 Manhattan adımı aranır.
  (`Run/Araf/ArafThreatPlanner.cs:75`, `Run/Araf/ArafThreatPlanner.cs:109`)
- Dönüş düşmanları yalnız 22 m içindeyken 0.5 sn arayla uyarılır.
  (`Araf.unity:297`, `Run/Araf/ArafThreatDirector.cs:34`, `Run/Araf/ArafThreatDirector.cs:360`)
- Ada seçimi zincirler arasında döner; en az üç platformlu zincirde ilk/son hariçtir.
  Farklı adaylar bitmeden tekrar kullanılmaz. (`Run/Araf/ArafIslandThreatPlanner.cs:28`)
- Tehdit doğuşları `OnSpawnFromDirector` çağırır; arena elit/hunt zincirini uygulamaz.
  (`Run/Araf/ArafThreatDirector.cs:388`, `Run/Labyrinth/ArafArena.cs:282`)
- **Yara:** girişte MaxHealth'e flat −25; Tower dirilmesinden önce silinir.
  Dirilme etkin azami canı doldurur. (`Data/Araf/ArafTuning_Default.asset:29`, `Run/Araf/ArafWound.cs:16`, `Run/RunDirector.cs:397`, `Player/PlayerHealth.cs:302`)
- **Boşluk:** yalnız InAraf'taki canlı, hareket ve güvenli nokta bileşenli oyuncu kurtarılır.
  Hasar parry'yi atlar; dash dokunulmazlığı geçerlidir. Sonra güvenli poza ışınlanır.
  (`Run/Araf/ArafVoidFall.cs:79`, `Player/PlayerHealth.cs:185`)
- Güvenli poz kesintisiz 0.3 sn zeminde kalınca kaydedilir; ilk kayıttan önce giriş kullanılır.
  (`Araf.unity:326`, `Run/Araf/ArafSafeGround.cs:21`, `Run/Araf/ArafSafeGround.cs:47`)
- Düşman düşüşü doğrudan Destroy değildir; `IDamageable` üzerinden 100000 hasar vurur.
  (`Run/Araf/ArafVoidFall.cs:109`)
- **Ödül:** mühür nadirliği toplama sırasına, optional arena nadirliği bitişteki uyanışa bağlıdır.
  (`Run/Labyrinth/ArafLabyrinthDirector.cs:548`, `Run/Labyrinth/ArafLabyrinthDirector.cs:597`)
- Teklif bütçesi mühür + optional arena, üst sınır 6; her başarılı zar en çok iki kart gösterir.
  İki kimlik de hemen görülmüş olur; ret bunları yeniden aday yapmaz.
  (`Run/Labyrinth/ArafLabyrinthDirector.cs:225`, `Run/Cards/CardOfferRoller.cs:9`, `Run/Cards/CardOfferRoller.cs:40`)
- Nadirlik filtresinde aday kalmazsa nötr çarpanla tekrar seçim yapılır.
  Dolayısıyla “yalnız Common” havuz tükenince mutlak sınır değildir. (`Run/Cards/CardOfferRoller.cs:54`)
- Sunak 0.75 sn scaled bekleme sonrası canlı oyuncunun temasında (`OnTriggerStay` dahil) teklifi açar;
  aynı anda yalnız bir teklif açık olabilir. Seçim veya ret sunağı tüketir. (`Prefabs/Araf/CardAltar.prefab:221`, `Run/Cards/ArafCardAltar.cs:52`, `Run/Cards/ArafCardAltar.cs:55`, `Run/Cards/ArafCardAltar.cs:73`)
- Açık portal canlı oyuncunun temasıyla kaçış bildirir; etkileşim tuşu gerekmez.
  (`Run/ArafEscapePortal.cs:82`)

## 4. Formulas

- **Yara:** `Hflat=B−W`; `B` diğer modifier'lardan önceki taban, `W=25` yara miktarıdır.
  Başka modifier yokken Player prefab tabanı 100 → 75 azami HP ve dirilme canı.
  (`Prefabs/Player/Player.prefab:915`, `Run/Araf/ArafWound.cs:16`, `Data/Araf/ArafTuning_Default.asset:29`, `Player/PlayerHealth.cs:302`)
- **Ada sayısı:** `n=max(r,ceil(max(0,h)/a)−1)`; `r` 4–6 rastgele sayı,
  `h` kanat yüksekliği, `a=0.8 m` yukarı adım sınırıdır. `h=4` için gereken alt sınır 4'tür.
  **Yükseklik:** `y_p=h×(p+1)/(n+1)`; `n=4,h=4` için 0.8/1.6/2.4/3.2 m.
  (`Run/Labyrinth/ArafWorldGenerator.cs:29`, `Run/Labyrinth/ArafWorldGenerator.cs:44`, `Araf.unity:366`)
- **Mühür düşman planı:** `N=w×(G+E)+P+S`; `w` dalga, `G/E` dalga başına Ghoul/Göz,
  `P` final Kefaretçi, `S` ek mühür Kefaretçisi. Uyanış 0: `3×(3+0)+0+1=10`.
  Bu plan sayısıdır; kapasite ve eksik prefab doğuşu azaltabilir.
  (`Run/Labyrinth/ArafArenaPlanner.cs:57`, `Data/Araf/ArafArenaWaves_Default.asset:19`, `Run/Labyrinth/ArafArena.cs:194`)
- **Teklif:** `Q=clamp(M+O,0,6)`; `M/O` mühür/optional arena sayısıdır.
  Varsayılan `3+3=6` teklif; en çok 12 farklı gösterilmiş kimlik.
  (`Run/Labyrinth/ArafLabyrinthDirector.cs:225`, `Run/Cards/CardOfferRoller.cs:9`, `Run/Cards/CardOfferRoller.cs:46`)
- **Düşüş:** `cap=max(0,min(F,H−1))`; `F=20`, `H` mevcut HP.
  Kart modifier'ı ve dash yokken Normal'de `H=10 → cap=9 → 1 HP`. Normal çarpanı 1'dir. (`Resources/Difficulty/DifficultyPreset_Normal.asset:15`)
  Hard çarpanı 1.3 sonradan gelir: `9×1.3=11.7`, ölüm mümkündür; statik hata çıkarımıdır.
  (`Run/Araf/ArafFallRules.cs:10`, `Araf.unity:312`, `Run/Araf/ArafVoidFall.cs:92`, `Player/PlayerHealth.cs:189`, `Resources/Difficulty/DifficultyPreset_Hard.asset:15`)
- **Sis:** `u=clamp01(t/3)`, `s=u²(3−2u)`; `t` geçişte geçen scaled saniyedir.
  Uyanış 0→1 geçişinin 1.5 sn anında başlangıç/bitiş 18/127.5 m olur.
  (`Run/Araf/ArafAtmosphereDirector.cs:101`, `Araf.unity:182`, `Data/Araf/ArafTuning_Default.asset:15`)

## 5. Edge Cases

- Sıfır mühür seçilirse tracker tamamlanmıştır; portal başlangıçta açılır.
  `SealCount=3` bunu zorlamaz. (`Run/Labyrinth/ArafLabyrinthDirector.cs:176`, `Run/Labyrinth/ArafLabyrinthDirector.cs:464`)
- Eksik oda/prefab boş yuva bırakır; eksik arena bileşeni uyarı verir. (`Run/Labyrinth/ArafLabyrinthDirector.cs:493`)
- Calm fallback `minDepth/maxPerRun` sınırlarını aşabilir; Shrine üst sınırı mutlak değildir. (`Run/Labyrinth/ArafRoomRoller.cs:70`)
- 4 m'ye uygun doğuş yoksa en uzak noktalar kullanılır; yeterli nokta yoksa tekrar kullanılır. (`Run/Labyrinth/ArafArenaPlanner.cs:75`)
- Uygun tehdit yeri yoksa devriye ve ada doğuşlarında istenen sayının tamamı doğmayabilir;
  dönüş dalgasında hiç uygun hücre yoksa dalga atlanır, en az 1 hücre seçildiyse kalanlar
  küçük yatay kaydırmayla (`min(1.5, cellSize×0.3)` m) aynı hücreleri paylaşır.
  (`Run/Araf/ArafThreatPlanner.cs:106`, `Run/Araf/ArafThreatDirector.cs:293`, `Run/Araf/ArafThreatDirector.cs:302`)
- Düşman 100000 hasardan sağ kalırsa boşluk doğrudan öldürmez. (`Run/Araf/ArafVoidFall.cs:115`)

## 6. Dependencies

- **Bağımlı olduğu:** `Koşu yapısı`, `Oyuncu canı, overheal, ölüm`, `Oyuncu hareketi`, `Stat katmanı`,
  `Seed'li rastgelelik`, `Lanet/lütuf kartları`, `Düşman YZ çekirdeği`, `Ghoul Stalker`, `Nişancı Göz`, `Kefaretçi` (arena/ada doğuşları), `Zorluk ayarı`, `Ses`.
  (`Run/RunDirector.cs:344`, `Run/Araf/ArafVoidFall.cs:87`, `Run/Labyrinth/ArafLabyrinthDirector.cs:126`, `Player/PlayerHealth.cs:189`, `Data/Araf/ArafArenaWaves_Default.asset:15`, `Araf.unity:293`)
- **Buna bağımlı:** `Koşu yapısı` (ikinci şanstan dönüş), `Lanet/lütuf kartları` (sunak kaynakları),
  `Düşman YZ çekirdeği` (runtime NavMesh bake), `Boss çerçevesi + Yargıç` (boss checkpoint'i), `Atmosfer ve retro render` (Araf atmosferi), `Ses` (uyanış ve fısıltı bağlamı).
  (`Run/ArafEscapePortal.cs:98`, `Run/Labyrinth/ArafLabyrinthDirector.cs:553`, `Run/Araf/ArafAtmosphereDirector.cs:27-36`)

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.
Diziler uyanış 0/1/2/3 sırasındadır; aralıklar hücre/eleman başınadır.
Nadirlik üçlüleri Common/Rare/Relic çarpanlarıdır; olasılık yüzdesi değildir. (`Run/Cards/CardOfferRoller.cs:66`)

| Değer | Prefab/asset/sahne | Önerilen aralık | Etkisi / kaynak |
|---|---|---|---|
| Merkez/kanat ızgarası | 7×7 / 7×7 | Kenar 7–8 | Yol boyu; `Araf.unity:341`, `Araf.unity:349` |
| Oda hedefi merkez/kanat | 2 / 3 | 2–3 / 3–4 | İçerik yoğunluğu; `Araf.unity:344`, `Araf.unity:352` |
| Hücre / braid / boş oda aralığı / kapı | 6 m / 0.15 / 1 / 2 | 5.5–6.5 / 0.10–0.20 / 1–2 / 1–2 | Koridor yapısı; `Araf.unity:343`, `Araf.unity:351` |
| Kanat / Y ofseti | 3 / +2.4,−3.2,+4 m | 2–3 / mevcut değer ±0.4 m | Rota ve yükselti; `Araf.unity:356` |
| Platform sayısı / genişliği | 4–6 / 5 m | Alt 4–5, üst 5–6 / 4.5–5.5 | Parkur; `Araf.unity:361` |
| Platform aralığı / yukarı adım / yan sapma | 2–3.5 / 0.8 / 1.5 m | Alt 1.8–2.2, üst 3.2–3.5 / 0.7–0.8 / 1–1.5 | Atlama; `Araf.unity:364` |
| Duvar yüksekliği / kalınlığı; ada kalınlığı | 5 / 0.6 / 1.2 m | 4.5–5.5 / 0.5–0.7 / 1–1.4 | Kapalı hacim; `Data/Araf/LabyrinthKit_Araf.asset:23` |
| Yara / azami uyanış | 25 HP / 3 | 20–30 / 2–3 | Giriş bedeli/tehdit; `Data/Araf/ArafTuning_Default.asset:29` |
| SealCount | 3; mevcut seçimde okunmuyor | İşlevsel aralık yok | Portal hedefini değiştirmez; `Data/Araf/ArafTuning_Default.asset:30`, `Run/Labyrinth/ArafLabyrinthDirector.cs:158` |
| Optional arena/kanat | 1 | 0–1 | İsteğe bağlı risk/ödül; `Data/Araf/ArafTuning_Default.asset:40` |
| Optional / mühür dalgası | 2,2,3,3 / 3,3,3,3 | 2–3 / 3–4 | Savaş uzunluğu; `Data/Araf/ArafArenaWaves_Default.asset:19` |
| Ghoul / Göz / final Kefaretçi | 3,3,4,4 / 0,1,1,2 / 0,0,1,1 | Mevcut ±1, alt 0 | Kompozisyon; `Data/Araf/ArafArenaWaves_Default.asset:21` |
| Ek mühür Kefaretçisi / ilerleme eşiği / canlı tavanı | 1 / 1 / 12 | 1–2 / 0–1 / 10–12 | Final ve örtüşme; `Data/Araf/ArafArenaWaves_Default.asset:24`, `Data/Araf/ArafArenaWaves_Default.asset:29` |
| Uyarı / doğuş mesafesi / arena alarmı | 0.6 sn / 4 m / 0.5 sn | 0.5–0.7 / 3.5–4.5 / 0.4–0.6 | Tepki süresi; `Data/Araf/ArafArenaWaves_Default.asset:26` |
| Elit hasar / hız / can | 1.4 / 1.4 / 1.25 | 1.3–1.5 / 1.3–1.5 / 1.15–1.35 | Tek elit doğuş; `Araf.unity:385` |
| Devriye ekleme / canlı tavanı | 2,2,3,3 / 12 | Pozitif eleman ±1 / 10–12 | Koridor yoğunluğu; `Data/Araf/ArafTuning_Default.asset:32` |
| Dönüş dalgası / uzaklık | 0,3,4,5 / 14 m | Sıfır sabit, diğerleri ±1 / 12–16 | Mühür sonrası baskı; `Data/Araf/ArafTuning_Default.asset:34` |
| Ada Göz/Kefaretçi ekleme / canlı tavanı | 0,2,2,3 / 0,0,1,1 / 10 | Sıfırlar sabit, pozitifler ±1 / 8–10 | Parkur tehdidi; `Data/Araf/ArafTuning_Default.asset:36` |
| Göz doğuş yüksekliği / dönüş alarm mesafesi | 3 / 22 m | 2.5–3 / 20–24 | Doğuş/yeniden uyarı; `Data/Araf/ArafTuning_Default.asset:39`, `Araf.unity:297` |
| Düşüş hasarı / güvenli bekleme | 20 HP / 0.3 sn | 15–25 / 0.25–0.4 | Düşme bedeli/kayıt; `Araf.unity:312`, `Araf.unity:326` |
| Shrine iyileştirme | 50 HP (betik varsayılanı 0) | 40–60 | Tek iyileşme; `Prefabs/Araf/Rooms/Room_Shrine.prefab:639`, `Run/Labyrinth/ArafRoom.cs:19` |
| Shrine/Ossuary ağırlık | 1 / 1.5 (betik varsayılanı 1) | 0.8–1.2 / 1.2–1.8 | Calm seçimi; `Data/Araf/Rooms/ArafRoom_Shrine.asset:18`, `Data/Araf/Rooms/ArafRoom_Ossuary.asset:18`, `Run/Labyrinth/ArafRoomDefinition.cs:12` |
| Shrine/Ossuary maxPerRun | 1 (betik varsayılanı 99) / 99 | 1–2 / 99 | Normal seçim kotası; `Data/Araf/Rooms/ArafRoom_Shrine.asset:20`, `Data/Araf/Rooms/ArafRoom_Ossuary.asset:20`, `Run/Labyrinth/ArafRoomDefinition.cs:14` |
| Shrine/Ossuary minDepth | 0 / 0 | 0–1 | Normal seçim derinliği; `Data/Araf/Rooms/ArafRoom_Shrine.asset:19`, `Data/Araf/Rooms/ArafRoom_Ossuary.asset:19` |
| Mühür nadirliği, sıra 1/2/3 | (1,0,0); (1,1,0); (0.5,1.5,1) | Sıfırlar sabit; pozitifler ±%10 | Ödül havuzu; `Data/Araf/ArafTuning_Default.asset:54` |
| Optional nadirliği | (1,0,0); (1,0.5,0); (1,1,0); (0.5,1.5,0.5) | Sıfırlar sabit; pozitifler ±%10 | Bitiriş uyanışı ödülü; `Data/Araf/ArafTuning_Default.asset:41` |
| Sunak kurma beklemesi | 0.75 sn | 0.6–0.9 | Teklifin açılma anı; `Prefabs/Araf/CardAltar.prefab:221` |
| Sis başlangıç / bitiş | 20,16,12,8 / 140,115,90,70 m | Her değer ±2 / ±10; sıra korunsun | Görüş; `Data/Araf/ArafTuning_Default.asset:15` |
| Sis geçişi | 3 sn | 2.5–3.5 | Uyanış hissi; `Araf.unity:182` |

Kodda sabit (ayarlanamıyor):

- Boşluk alt payı 12 m, tetikleyici kenar payı 40 m/kalınlık 6 m, yeniden temas 0.5 sn,
  güvenli dikey bant +4 m, sağ kalan HP hedefi 1. (`Run/Labyrinth/ArafLabyrinthDirector.cs:73`, `Run/Araf/ArafVoidFall.cs:11`, `Run/Araf/ArafSafeGround.cs:65`, `Run/Araf/ArafFallRules.cs:10`)
- Dönüş alarmı 0.5 sn, yol tercihi %30–85/ayrım 2 hücre; Shrine overheal 150.
  (`Run/Araf/ArafThreatDirector.cs:34`, `Run/Araf/ArafThreatPlanner.cs:81`, `Run/Araf/ArafThreatPlanner.cs:97`, `Run/Labyrinth/ArafRoom.cs:14`)
- Teklif tavanı 6; oda yerleştirme denemesi 200/arama düğümü 200000, oda 2×2/azami kapı 2.
  (`Run/Cards/CardOfferRoller.cs:9`, `Run/Labyrinth/LabyrinthGenerator.cs:9`, `Run/Labyrinth/LabyrinthGenerator.cs:69`, `Run/Labyrinth/LabyrinthGenerator.cs:89`)

## 8. Acceptance Criteria

Normal zorluk, varsayılan sahne/asset; testler henüz çalıştırılmadı.

- Başarılı varsayılan üretimde merkez + 3 kanat, 3 mühür/3 optional arena/5 Calm oda görülür. (`Araf.unity:340`, `Run/Labyrinth/ArafLabyrinthDirector.cs:217`)
- Uyanış 0 mühür arenası 3 dalga ve plan olarak toplam 10 düşman üretir; son dalgada tek elit vardır. (`Run/Labyrinth/ArafArenaPlanner.cs:57`, `Data/Araf/ArafArenaWaves_Default.asset:19`, `Run/Labyrinth/ArafArena.cs:284`)
- Son dalga sonrası toplam canlı 1 iken arena bitmez; 0 olduğunda biter. (`Run/Labyrinth/ArafArenaPlanner.cs:72`)
- İlk mühür uyanışı 0→1 yapar; 3/3 mühür portalı açar. (`Run/Araf/ArafAwakening.cs:17`, `Run/Labyrinth/ArafLabyrinthDirector.cs:602`)
- Başka modifier olmadan taban 100 HP, girişte azami 75 HP; çıkışta yara kaynağı yoktur. (`Run/Araf/ArafWound.cs:16`, `Run/RunDirector.cs:397`)
- Kart/dash yokken 10 HP ile Normal düşüşte 1 HP kalır ve güvenli poza dönülür. (`Run/Araf/ArafVoidFall.cs:92`, `Run/Araf/ArafVoidFall.cs:104`)
- 3 mühür + 3 optional arena için yedinci başarılı teklif verilmez. (`Run/Labyrinth/ArafLabyrinthDirector.cs:225`, `Run/Cards/CardOfferRoller.cs:43`)

## Açık Konular

- **SORU:** Hard'da düşüş de öldürmemeli mi? **Çelişki:** vault asla öldürmez diyor; difficulty
  çarpanı nonlethal sınırdan sonra uygulanıyor; bkz. [player-health.md](player-health.md), [difficulty.md](difficulty.md). (`documentation/retro-fps/ArafLabyrinthSystem.md:191`, `Run/Araf/ArafVoidFall.cs:92`, `Player/PlayerHealth.cs:189`)
- **SORU:** Erken ölümle erişilen altı teklif mevcut risk/ödül hedefi mi? Yara geçici, kat bazlı ödül
  ölçeklemesi **EKSİK**; ödül mühür sırası/uyanış kullanır; **Çelişki:** kart tasarımı ziyaret başına 1–3 teklif önerir; bkz. [curse-cards.md](curse-cards.md). (`documentation/retro-fps/ArafLabyrinthSystem.md:211`, `Run/Labyrinth/ArafLabyrinthDirector.cs:548`, `Run/Labyrinth/ArafLabyrinthDirector.cs:597`)
- **SORU:** `SealCount` ayarının işlevsiz kalması kasıtlı mı? Tracker seçilen kanat mühürlerini sayar. (`Data/Araf/ArafTuning_Default.asset:30`, `Run/Labyrinth/ArafLabyrinthDirector.cs:176`)
- **Çelişki:** vault §9 başlığı henüz kodlanmadı der; aynı notun Faz 4'ü ve kod arenaları doğrular. (`documentation/retro-fps/ArafLabyrinthSystem.md:165`, `documentation/retro-fps/ArafLabyrinthSystem.md:249`, `Run/Labyrinth/ArafLabyrinthDirector.cs:217`)
- **Çelişki:** eski bölümler perde zarı/Combat-Ambush/iki elit Ghoul ve üç mühür-only teklif der;
  kod önceden kurulu Calm/arenalar, dalgalar ve altı teklif kullanır. Faz 4 bu eski kuralları geçersiz kılar.
  (`documentation/retro-fps/ArafLabyrinthSystem.md:44`, `documentation/retro-fps/ArafLabyrinthSystem.md:49`, `documentation/retro-fps/ArafLabyrinthSystem.md:198`, `documentation/retro-fps/ArafLabyrinthSystem.md:251`, `Run/Labyrinth/ArafLabyrinthDirector.cs:226`, `Run/Labyrinth/ArafArenaPlanner.cs:57`, `Run/Cards/CardOfferRoller.cs:9`)
- **Çelişki:** vault dönüş alarmını 2 sn ve yolu %30–85 ile sınırlı anlatır; kod 0.5 sn/22 m ve
  tüm yola genişleyen ikinci geçiş kullanır. (`documentation/retro-fps/ArafLabyrinthSystem.md:87`, `documentation/retro-fps/ArafLabyrinthSystem.md:88`, `Run/Araf/ArafThreatDirector.cs:34`, `Run/Araf/ArafThreatPlanner.cs:103`)
- **Çelişki:** vault genel Araf düşmanını %40 agresif anlatır; kod yalnız arena elit işaretini
  güçlendirir, tehdit doğuşuna aynı çarpanları uygulamaz. (`documentation/retro-fps/CoreLoopAndPurgatory.md:60`, `Run/Labyrinth/ArafArena.cs:284`, `Run/Araf/ArafThreatDirector.cs:402`)
- **Çelişki:** kart notu Combat/Ambush kaynağı ve iki teklif der; kod mühür/optional ve altı teklif kullanır.
  (`documentation/retro-fps/CurseBlessingCards.md:46`, `documentation/retro-fps/CurseBlessingCards.md:47`, `Run/Labyrinth/ArafLabyrinthDirector.cs:548`, `Run/Cards/CardOfferRoller.cs:9`)
- **Çelişki:** kart notu eşit seçim ve sahip olunan/aynı teklifteki kartları dışlama der; kod nadirlikle
  ağırlıklandırır ve reddedilmiş dahil tüm gösterilmiş kimlikleri dışlar. (`documentation/retro-fps/CurseBlessingCards.md:49`, `Run/Cards/CardOfferRoller.cs:66`, `Run/Cards/CardOfferRoller.cs:78`)
- **Kural sapması:** `GridPos` ve `Doorway` public readonly alan açar. (`Run/Labyrinth/LabyrinthTypes.cs:24`, `Run/Labyrinth/LabyrinthTypes.cs:96`)
- **Kural sapması:** boşluk mesafeleri, HP hedefi, alarm aralığı ve Shrine overheal kodda sabittir. (`Run/Araf/ArafVoidFall.cs:11`, `Run/Araf/ArafFallRules.cs:10`, `Run/Araf/ArafThreatDirector.cs:34`, `Run/Labyrinth/ArafRoom.cs:14`)
