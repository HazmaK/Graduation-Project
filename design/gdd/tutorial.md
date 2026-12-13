# Öğretici (Tutorial)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: Öğretici prefab/asset'i bulunamadı; yardımcı kukla:
> `Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity:18168`.
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`;
> tasarım ve sahne yolları proje kökündendir.

## 1. Overview

**EKSİK:** adımlı öğretici, tamamlama kaydı ve öğreticiye özel oda akışı bulunamadı.
Kod, prefab/asset ve sahnelerde Tutorial/öğretici taraması yapıldı. Mevcut
`CombatDummy` bir hasar test hedefidir. (`Combat/CombatDummy.cs:7`, `:13`)

## 2. Player Fantasy

Karakter kuleye hapsedilir ve en alt kattan yeniden başlar. Oyuncu küçüklü büyüklü
şeytani varlıklarla savaşarak yukarı çıkar. (`design/game-brief.md:9`, `:11`)

## 3. Detailed Rules

### Mevcut parçalar

- `CombatDummy`, `IDamageable` uygular; öğretici görevi veya başarı olayı tanımlamaz.
  (`Combat/CombatDummy.cs:13`, `:83`)
- Gauntlet kuklası 300 can ve 2.5 sn iyileşme gecikmesi taşır; betik varsayılanları
  aynıdır. (`Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity:18169`,
  `:18170`, `Combat/CombatDummy.cs:16`)
- Hasar canı en az 0'a indirir; ölüm/silme dalı yoktur. Son vuruş zamanını sıfırlar.
  (`Combat/CombatDummy.cs:89`, `:90`)
- Gecikmeden sonra saniyede azami canın yarısı kadar iyileşir; tamamen boşken de
  bu yol çalışır. (`Combat/CombatDummy.cs:138`)
- Çocuk collider adında `head` varsa hitbox çarpanı 2, diğerlerinde 1 olur.
  (`Combat/CombatDummy.cs:66`)
- Bunlar öğretici tamamlandı koşulu değildir; kukla yalnız hasarı işler.
  (`Combat/CombatDummy.cs:83`)

### Kaynaklardaki niyet

- Brief oyuncunun en alt katta kontrol aldığını söyler; öğreticiyi eksik işaretler.
  (niyet, kodda yok) (`design/game-brief.md:41`)
- Girişte hareket, dash, parry ve kaynak döngüsü öğretilecektir.
  (niyet, kodda yok) (`production/roadmap.md:103`)
- Öğretici giriş odası yapılacaklar listesindedir.
  (niyet, kodda yok) (`production/roadmap.md:169`)
- Vault kule girişinden kat karşılaşmalarına geçiş niyeti taşır; öğretici adımı
  tanımlamaz. (`documentation/retro-fps/CoreLoopAndPurgatory.md:25`)

## 4. Formulas

Öğretici ilerleme formülü: KARAR BEKLİYOR — kodda yok. (`production/roadmap.md:169`)
Yardımcı kukla için `iyileşme/sn = azamiCan × 0.5`; azamiCan = 300 HP → 150 HP/sn.
Bu değer öğretici ödülü değildir. (`Combat/CombatDummy.cs:142`,
`Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity:18169`)

## 5. Edge Cases

- Kukla 0 canda kalabilir; ölüm olayı üretmediğinden öldürme hedefi doğrulamaz.
  (`Combat/CombatDummy.cs:83`)
- Yeni vuruş iyileşme beklemesini yeniden başlatır. (`Combat/CombatDummy.cs:89`)
- Tekrar giriş, atlama ve yarıda bırakma için öğretici durumu bulunamadı;
  bunlara ilişkin niyet de ayrıntılandırılmamış. (`production/roadmap.md:169`)

## 6. Dependencies

- **Bağımlı olduğu:** niyet düzeyinde `Dövüş çekirdeği`, `Oyuncu hareketi`, `Karşı Hüküm`, `Oyuncu canı, overheal, ölüm`,
  `Can küresi ve cephane düşüşü`, `Oyun hissi`, `Ses` ve `Menü, pause, ayarlar, dil`; hareket/parry/kaynak öğretimi kapsamından gelir.
  (`production/roadmap.md:103`)
- **Buna bağımlı:** `Hikâye sunumu` için en alt katta kontrol verme akışı;
  öğretici bağlantısı **EKSİK**. (`design/game-brief.md:41`)

## 7. Tuning Knobs

Öğretici için KARAR BEKLİYOR — kodda yok. (`production/roadmap.md:169`)
Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.

| Yardımcı değer | Sahne | Önerilen aralık | Etkisi |
|---|---|---|---|
| Kukla canı | 300 HP (`Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity:18169`) | 250–350 HP | Deneme vuruşları |
| İyileşme gecikmesi | 2.5 sn (`Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity:18170`) | 2–3 sn | Denemeler arası bekleme |

Kodda sabit (ayarlanamıyor): kukla iyileşme katsayısı 0.5/sn ve kafa/gövde hitbox
çarpanları 2/1. (`Combat/CombatDummy.cs:79`, `:142`)

## 8. Acceptance Criteria

KARAR BEKLİYOR — kodda yok; aşağıdakiler uygulama testi sonucu değildir.

- Giriş öğreticisi hareket ve dash'i öğretir (niyet). (`production/roadmap.md:103`)
- Giriş öğreticisi parry ve kaynak döngüsünü öğretir (niyet). (`production/roadmap.md:103`)
- Oyuncu en alt katta kontrol alır (niyet). (`design/game-brief.md:41`)

## Açık Konular

- **EKSİK:** öğretici adımları, hedef denetimi, metinleri ve tamamlanma kaydı.
  (`design/game-brief.md:43`, `production/roadmap.md:169`)
- **SORU:** Öğretici oda akışında nerede başlar ve hangi eylemlerle tamamlanır?
  Kaynak yalnız giriş odası ve konu listesini verir; bkz. [story-presentation.md](story-presentation.md), [menus-pause-settings.md](menus-pause-settings.md). (`production/roadmap.md:103`, `:169`)
- **SORU:** Öğretici atlanabilir mi ve yeni koşuda tekrar eder mi?
  Tamamlanma/kayıt niyeti belirtilmemiş. (`design/game-brief.md:43`)
- **SORU:** Kukla öğreticinin parçası mı, yalnız test aracı mı kalacak?
  Mevcut sınıf kendini test hedefi olarak tanımlar. (`Combat/CombatDummy.cs:7`)
- **Kural sapması:** kuklanın iyileşme katsayısı ve hitbox çarpanları kodda sabit.
  (`Combat/CombatDummy.cs:79`, `:142`)
- **Kural sapması:** kuklalar sahnede doğrudan serialize edilmiş; prefab tabanlı
  nesne kuralına uymaz. (`Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity:18168`)
