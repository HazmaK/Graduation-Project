# Ghoul Stalker (Ghoul Stalker)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Prefabs/Enemies/Enemy_Ghoul_Stalker.prefab` (P).
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> P yukarıdaki prefab; `Data/`, `Resources/` yolları `Graduation Project/Assets/_Project/`;
> `documentation/` proje köküdür. B = `Combat/BasicEnemyAI.cs`, A = `Combat/GhoulAttackLoop.cs`.

## 1. Overview

Yerde ilerleyen yakın dövüş düşmanı. İki pençe savurması veya yönlenen atılma
yapar; sürüş `BasicEnemyAI`, saldırı zamanı ve poise `GhoulAttackLoop` içindedir.
(`B:31`, `A:7`, `A:135`)

## 2. Player Fantasy

Oyuncu sürekli geri yürüyerek güvende kalamaz; atılmayı yana hareketle karşılar.
Pençe uyarısını okuyup savuşturur veya toparlanma sırasında saldırır.
(`documentation/retro-fps/EnemyAIAndCombatFeel.md:75`, `:79`, `:82`, `:85`)

## 3. Detailed Rules

- **Durumlar:** Idle, Patrol, Chase, Windup, Attack, Stagger, Dead. Ayrı LostSight
  durumu yoktur. (`B:9`)
- **Algı:** 18 m mesafe, toplam 110° FOV; 2.8 m yakınlık arkayı da algılar.
  Her iki algı yolu görüş hattı ister. (`P:1038`, `B:1296`, `B:1299`, `B:1314`)
- **Takip:** görüş kaybında 3.5 sn veya 24 m aşımı takipten Idle'a döndürür.
  Av modunda bu vazgeçme kapıları aşılır. (`P:1041`, `B:722`, `B:737`)
- **Son konum:** görüş yokken son konuma yatayda 1 m yaklaşmak güncel oyuncu
  konumunu yeniden kaydeder. (`P:1095`, `B:817`)
- **Seçim:** görüş, dikey erişim ve Melee token gerekir. Pençe uygunsa önceliklidir;
  2.4 m içinde başlar. Atılma 3.2–7.5 m ister. Aradaki boşlukta saldırı seçilmez.
  (`B:751`, `B:759`, `A:195`, `P:1057`, `P:1070`)
- **Pençe:** ilk hazırlık → ilk vuruş → ikinci hazırlık → ikinci vuruş → toparlanma.
  Her aktif pencere bir isabet tüketir; her hazırlık bir glint üretir.
  (`A:219`, `A:263`)
- **Pençe hareketi:** hazırlıkta oyuncuya dönüp ileri süzülür. Vuruşta yatay uzaklık
  1.1 m üstündeyse adım atar; toparlanmada durur ve yavaş döner. (`B:1104`, `B:1113`, `B:1116`)
- **Atılma:** hazırlıkta durur. Aktifken hedefe dönüp ilerler. İsabet kısa;
  süre bitimi, yan çarpışma veya kenar engeli uzun toparlanma başlatır.
  (`B:1121`, `B:1126`, `B:1139`, `A:253`, `A:263`, `B:1076`)
- **İsabet:** yatay menzil, yatay yarım açı ve dikey erişim sınanır. Aktif
  pencerede yeni LoS ışını atılmaz. (`B:1150`)
- **Bekleme:** cooldown toparlanmaya girişte başlar; toparlanma bu sürenin bir
  bölümünü tüketir. (`A:246`, `A:335`, `A:187`)
- **Token:** normalde toparlanma sonuna kadar tutulur. Av profili isterse
  toparlanmanın başında bırakılır. (`B:1045`, `B:1053`)
- **Depar:** görüş açık, niyet pusu değil ve mesafe 9 m üstündeyse takip hızı
  ×1.35 olur. (`B:830`, `P:1086`)
- **Kota bekleme:** token reddedildiğinde veya avda 7 m içinde iki saldırı da
  beklemedeyken başlar; en az 0.6 sn sürer. Kuşatma yuvasına gider, varınca yarım
  flank hızında teğet hareket eder; yuvalar doluysa yörünge/radyal düzeltme
  kullanır. (`B:787`, `B:792`, `B:801`, `B:906`, `B:943`)
- **Aldatma:** av profili, yuva varışı, görüş ve bitmiş aldatma cooldown'u ister.
  İleri hareket ve parlama vardır; saldırı penceresi açılmaz. (`B:918`, `B:925`)
- **Poise:** kritik olmayan hasar zaman penceresinde birikir. ClawStrike ve
  Lunging kritik olmayan stagger'ı reddeder; kritik yalnız Lunging'de reddedilir.
  (`A:288`, `A:298`, `A:302`)
- **Poise kırılması:** saldırıyı iptal eder, token ve yuvayı bırakır; Stagger ve
  hasara bağlı yatay itki verir. Idle/Patrol'de alınan hasar kovalamayı ve sürü
  alarmını başlatır. (`B:1362`, `B:1365`)
- **Açık Stun:** poise/zırhı aşarak tüm saldırıları keser. Tekrar çağrı mevcut
  sürenin yerine yenisini yazar. (`B:1400`, `B:1411`)
- **Hitbox:** adında head olan çocuk collider ×2 kritik, diğer çocuklar ×1
  olur. Kök collider bu kurulumda atlanır. (`B:466`, `B:479`)
- **Ölüm:** collider'lar kapanır; gib, kafa kopması veya betikli düşüş seçilir.
  Düşüşler tetiklenir; öldürme olayı sonra OnEnemyDeath yayınlanır.
  (`B:1451`, `B:1470`, `B:1473`, `B:1556`)
- **Doğuş:** prefab otomatik doğar; direktör bunu kapatır. Respawn canı doldurur,
  avı, elitliği, saldırıyı ve gezinmeyi sıfırlar. (`P:1033`, `B:1560`, `B:1608`)

## 4. Formulas

- **Hasar:** `D=20×E×S`; E elit hasar çarpanı, S saldırı ölçeğidir. Normal,
  elit/perk yokken pençeler `20×0.5=10`, `20×0.7=14`, atılma `20×0.9=18` verir.
  Oyuncu stat/zorluk işlemi bundan sonradır. (`B:231`, `B:1159`, `P:1050`,
  `P:1067`, `P:1079`, `Player/PlayerHealth.cs:160`)
- **Can:** `H=150×elitCan×zorlukCan`; Normal, elit yokken `150×1×1=150`.
  (`B:232`, `P:1031`, `Resources/Difficulty/DifficultyPreset_Normal.asset:16`)
- **Takip:** `V=4.8×elitHız×avHız×zorlukHız`; depar uygunsa ×1.35.
  Normal, profilsiz ve elit değilken `4.8×1.35=6.48 m/sn`. Flank elit hızını
  kullanmaz; pençe/atılma hareketi bu formüle girmez. (`B:233`, `B:236`, `B:830`, `B:1107`, `B:1135`, `P:1035`, `P:1086`)
- **Cooldown:** `C=max(0,taban×avCooldown×zorlukCooldown×(1+J×r))`.
  J=0.2; r [-1,1] rastgele girdidir. Normal profilsiz pençe `0.9×(1±0.2)`
  ile 0.72–1.08 sn, atılma 2.08–3.12 sn olur. (`A:328`, `B:238`, `P:1069`, `P:1082`, `P:1083`)
- **Kombo:** faz süreleri toplamı `0.38+0.12+0.24+0.12+0.55=1.41 sn`.
  Tick başına tek faz ilerlediğinden kare aralığı bunu uzatabilir. (`A:219`, `P:1060`, `P:1063`, `P:1064`)
- **Poise itkisi:** `K=clamp(hasar×0.09,2.5,10)`; 70 hasarda 6.3 m/sn.
  Yatay sönüm `K×exp(-8×dt)`; 0.1 sn sonra yaklaşık 2.83 m/sn. (`B:1378`, `B:1172`)
- **Aldatma olasılığı:** uygun karede `p=oran×dt`. U2 oranı 0.35/sn, dt=1/60 sn
  iken `p≈0.00583`, yani kare başına %0.583'tür. (`B:923`,
  `Data/Araf/AI/AggressionProfile_Araf_U2.asset:22`)

## 5. Edge Cases

- Lunging kritik hasarı can düşürür ama poise stagger vermez; açık Stun keser.
  (`A:298`, `B:1351`, `B:1400`)
- Zırhlı fazda hasar yine poise'a eklenir; pencere içindeki sonraki uygun vuruş
  kırabilir. (`A:295`, `A:302`)
- Parry TakeDamage içinden saldırıyı iptal edebilir; sürücü dönüşte durumu
  yeniden sınar. (`B:1159`, `B:1163`)
- Doğrudan negatif TakeDamage can artırır; sıfıra sıkıştırma yoktur. (`B:1351`)
- Stagger hareketi kenar kontrolünden geçmez. (`B:1167`)

## 6. Dependencies

- **Bağımlı olduğu:** `Düşman YZ çekirdeği` (alarm, Melee, kuşatma, gezinme),
  `Zorluk ayarı` (doğuş çarpanları), `Oyuncu canı, overheal, ölüm` / `Karşı Hüküm` (parry hasar yolu), `Can küresi ve cephane düşüşü` (ölüm düşüşleri), `Oyun hissi` (vuruş/öldürme olayı), `Ses`.
  (`B:993`, `B:242`, `B:1159`, `B:1451`, `B:1556`)
- **Buna bağımlı:** `Karşılaşma ve dalga direktörü` (tehdit/doğuş/ölüm), `Araf labirenti` (arena doğuşları).
  (`P:1034`, `B:1606`, `Data/Araf/ArafArenaWaves_Default.asset:15`)

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.
Bu tablodaki prefab değerleri betik varsayılanlarıyla aynıdır. (`B:34`, `B:45`, `A:16`)
Ortak navSettings ve av çarpanları: Düşman YZ çekirdeği. (`P:1101`, `B:238`)

| Değer | Prefab | Önerilen aralık | Etkisi |
|---|---|---|---|
| Can / tehdit | 150 / 1 (`P:1031`, `P:1034`) | 135–165 / 1–1.2 | Dayanıklılık / dalga maliyeti |
| Otomatik doğuş / süre | açık / 4 sn (`P:1032`) | açık-kapalı / 3–5 | Yönetilmeyen test düşmanı |
| Takip / devriye / flank | 4.8 / 2.2 / 4.2 m/sn (`P:1035`, `P:1043`, `P:1089`) | 4.4–5.2 / 2–2.5 / 3.8–4.6 | Yaklaşma |
| Dönüş / yerçekimi | 10 / 22 (`P:1036`) | 8–12 / 20–24 | Slerp / yere dönüş |
| Algı / FOV / yakınlık | 18 m / 110° / 2.8 m (`P:1038`) | 16–20 / 100–120 / 2.5–3.1 | Fark etme |
| Takip kaybı mesafe / süre | 24 m / 3.5 sn (`P:1041`) | 22–26 / 3–4 | Vazgeçme |
| Devriye yarıçapı / boş bekleme | 6 m / 1.5–3 sn (`P:1044`) | 5–7 / alt 1.2–1.8, üst 2.5–3.5 | Devriye ritmi |
| Alarm / hasar / stun itkisi | 10 m / 20 / 5.5 m/sn (`P:1047`, `P:1050`) | 9–11 / 18–22 / 5–6 | Sürü / saldırı / parry |
| Pençe başlangıç / isabet / yarım açı | 2.4 / 2.6 m / 70° (`P:1057`) | 2.2–2.6 / 2.4–2.8 / 60–75 | Pençe erişimi |
| Pençe ilk / ikinci hazırlık | 0.38 / 0.24 sn (`P:1060`) | 0.34–0.42 / 0.22–0.28 | Tepki süresi |
| Pençe glint / aktif / toparlanma | 0.16 / 0.12 / 0.55 sn (`P:1062`) | 0.14–0.18 / 0.10–0.14 / 0.5–0.65 | Okunabilirlik / ceza |
| Pençe süzülme / adım | 1.6 / 4 m/sn (`P:1065`) | 1.4–1.8 / 3.5–4.5 | Geri yürüyeni yakalama |
| Pençe hasar ölçekleri | 0.5 / 0.7 (`P:1067`) | 0.45–0.55 / 0.65–0.75 | Kombo hasarı |
| Pençe cooldown | 0.9 sn (`P:1069`) | 0.8–1 | Kombo sıklığı |
| Atılma min / max | 3.2 / 7.5 m (`P:1070`) | 3–3.5 / 7–8 | Seçim boşluğu |
| Atılma hazırlık / glint | 0.45 / 0.18 sn (`P:1072`) | 0.4–0.5 / 0.16–0.2 | Uyarı |
| Atılma hız / süre / dönüş | 15 m/sn / 0.42 sn / 110°/sn (`P:1074`) | 14–16 / 0.38–0.46 / 100–120 | Hücum takibi |
| Atılma isabet / yarım açı / ölçek | 1.7 m / 60° / 0.9 (`P:1077`) | 1.5–1.9 / 55–65 / 0.8–1 | İsabet |
| İsabet / ıska toparlanması | 0.35 / 0.8 sn (`P:1080`) | 0.3–0.4 / 0.7–0.9 | Cezalandırma |
| Atılma cooldown / jitter | 2.6 sn / ±%20 (`P:1082`) | 2.3–2.9 / %10–25 | Hücum sıklığı |
| Poise / pencere | 70 / 1 sn (`P:1084`) | 60–80 / 0.8–1.2 | Kesme eşiği |
| Depar çarpanı / eşiği | 1.35 / 9 m (`P:1086`) | 1.25–1.45 / 8–10 | Uzak takip |
| Kuşatma min / max / devreye giriş | 3 / 3.5 / 7 m (`P:1090`) | 2.8–3.2 / 3.3–3.7 / 6–8 | Token beklerken konum |
| Token bekleme / yuva varışı / son konum | 0.6 sn / 0.6 m / 1 m (`P:1093`) | 0.5–0.7 / 0.5–0.7 / 0.8–1.2 | Bekleme ve arama |
| Kenar ileri bakış / düşüş | 0.7 / 1.2 m (`P:1096`) | 0.6–0.8 / 1–1.4 | Uçurum güvenliği |
| Profilsiz av gecikmesi / aldatma aralığı / duruş | 0.35 sn / 1 sn / 1.2 m (`P:1098`) | 0.3–0.4 / 0.8–1.2 / 1–1.4 | Av girişi ve aldatma |

Av profilleri kuşatma yarıçapını 2.8–3.5 m, aldatma süresini 0.22 sn, hızını
5.5 m/sn yapar; öneri 2.6–3 / 3.3–3.7 m, 0.2–0.25 sn, 5–6 m/sn.
U0/U1/U2/U3 aldatma oranı 0.2/0.3/0.35/0.45/sn'dir (betik varsayılanı 0.35);
öneri 0.15–0.5/sn. Toparlanmada token bırakma hepsinde açıktır; öneri açık/kapalı.
(`Data/Araf/AI/AggressionProfile_Araf_U0.asset:19`, `:22`,
`Data/Araf/AI/AggressionProfile_Araf_U1.asset:22`, `Data/Araf/AI/AggressionProfile_Araf_U2.asset:22`,
`Data/Araf/AI/AggressionProfile_Araf_U3.asset:22`, `Combat/EnemyAggressionProfile.cs:24`)

Kodda sabit (ayarlanamıyor): oyuncu arama 0.5 sn; devriye varışı 0.8 m ve süresi
4–7 sn; atılma başlangıcında asgari pençe cooldown'u 0.4 sn. (`B:143`, `B:665`, `B:688`, `A:213`)
Pençe adımı duruşu 1.1 m; poise stagger 0.35 sn; itki çarpanı 0.09, sınırları
2.5–10 m/sn, ≥60 hasarda yukarı hız 1.5, sönüm 8/sn. (`B:1113`, `B:1374`, `B:1378`, `B:1381`, `B:1172`)
Kafa/gövde ×2/×1; gib eşiği 50, aşırı ölüm canı −25, kritik gib eşiği 35;
kafa kopma yüksekliği 1.45 m. (`B:479`, `B:1473`, `B:1474`)

## 8. Acceptance Criteria

Statik kaynaklardan türetildi; çalışma testi yapılmadı. Normal, elit/profil/perk yok.

- Tam kombo yalnız birer isabetle 10 ve 14, atılma 18 hasar verir. (`B:1159`, `P:1067`, `P:1079`)
- Görüş açıkken 2.3 m'de pençe, 3.3 m'de atılma seçilir; 2.8 m'de ikisi de
  seçilmez. Cooldown'lar boş olmalıdır. (`A:195`, `P:1057`, `P:1070`)
- 1 sn içinde 70 kritik olmayan poise hasarı, zırhlı faz dışında 0.35 sn stagger
  üretir. Lunging kritik vuruşu üretmez. (`A:288`, `P:1084`, `B:1374`)
- Açık 2.2 sn Stun Lunging'i keser; oyuncu prefabındaki parry bunu gönderir.
  (`B:1400`, `Player/PlayerParryController.cs:183`, `Prefabs/Player/Player.prefab:956`)
- Görüş açık, pusu dışında ve 10 m uzakta takip hızı 6.48 m/sn olur.
  (`B:830`, `P:1035`, `P:1086`)

## Açık Konular

- **SORU:** aktif vuruş duvar arkasındaki oyuncuya ulaşmalı mı? İsabette engel
  kontrolü **EKSİK**. (`B:1150`)
- **SORU:** kısa yeni Stun uzun mevcut sersemlemeyi kısaltmalı mı? Süre doğrudan
  değiştirilir. (`B:1411`)
- **Çelişki:** vault token bekleyenlerin 4.5 m yörüngesini anlatır; prefab 3–3.5 m
  yuva kullanır, flankRadius artık kullanılmaz. (`documentation/retro-fps/EnemyAIAndCombatFeel.md:89`, `P:1090`, `B:86`)
- **Çelişki:** vault genel uyarıyı 0.45 sn der; pençe hazırlıkları 0.38/0.24,
  glint önden süresi 0.16 sn'dir. (`documentation/retro-fps/EnemyAIAndSpawning.md:61`, `P:1060`, `P:1062`)
- **Çelişki:** vault kafa vuruşunu koşulsuz stagger sayar; Lunging bunu reddeder.
  (`documentation/retro-fps/EnemyAIAndSpawning.md:62`, `A:298`)
- **Çelişki:** vault stagger içindeki vuruş süreyi uzatır der; kod yalnız uygun
  poise/kritik kırılmada en az 0.35 sn'ye yeniler. (`documentation/retro-fps/EnemyAIAndCombatFeel.md:64`, `B:1365`, `B:1374`)
- **Kural sapması:** Update hedef araması GetComponent ve collider dizisi tahsisine
  ulaşır; yukarıdaki oynanış eşikleri kodda sabittir. (`B:565`, `B:449`, `B:462`, `B:1374`)
