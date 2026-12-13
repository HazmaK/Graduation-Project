# Karşı Hüküm (Counter-Verdict / Parry)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-17, 2026-11-27'de yeniden doğrulandı)
> **Değerler**: `Graduation Project/Assets/_Project/Prefabs/Player/Player.prefab:951-959`,
> `:902`, `:1263-1264` (betik varsayılanlarıyla aynı)
> **Betikler**: `Graduation Project/Assets/_Project/Scripts/` altında
> `Player/PlayerParryController.cs` (PPC) ve `Player/CounterVerdictTimer.cs` (CVT).

## 1. Overview

Q ya da orta fare tuşuyla, elde hangi silah olursa olsun atılan anlık bir kılıç
darbesi. Darbenin kısa penceresi içinde gelen yakın dövüş vuruşu savuşturulur ve
saldıran sersemler; menzildeki düşman mermileri nişan yönüne, daha hızlı ve daha
güçlü geri gönderilir. Başarılı savuşturmanın bekleme süresi yoktur; ıskalamanın
vardır.

## 2. Player Fantasy

Saldırıya saldırıyla cevap vermek. Doğru anda basan oyuncu hasar almaz, düşmanı
açığa düşürür ve mermiyi sahibine geri yollar.

## 3. Detailed Rules

- **Tetik:** Q ya da orta fare tuşu. (PPC:108-109)
- **Hızlı kesik:** darbe başlayınca kılıç görseli herhangi bir silahın yerine 0.25 sn
  görünür ve kılıç konisine (3.4 m / 85°) 25 temel hasarlık bir kesik atılır
  (`DamageDealt × MeleeDamage` ile ölçeklenir); kombo ilerletmez, Speed Edge/Sunder/
  mermi kesme uygulamaz.
  (`Weapons/WeaponController.cs:239-264`, `Weapons/ExecutionerBladeWeapon.cs:251-257`, `:333-335`, `:575`, `P:1222-1223`)
- **Pencere:** 0.18 sn. Bu sürede savuşturma olmazsa 0.35 sn ıskalama toparlanması
  başlar; toparlanma bitene kadar yeni darbe atılamaz. (CVT:32-59)
- **Başarı:** pencere kapanmaz, toparlanma uygulanmaz ve darbe hemen yeniden
  atılabilir. (CVT:25, :62-65)
- **Yakın dövüş savuşturma** (PPC:163-209): saldıran, bakış yönünün yatay düzlemde
  ±55° (toplam 110°) içindeyse vuruş iptal edilir ve saldıran 2.2 sn sersemler.
- **Mermi savuşturma**, iki yol:
  1. **Tarama** (PPC:116-137): pencere açıkken her karede, kameraya 4.2 m içindeki ve
     ±55° konideki mermiler yansıtılır.
  2. **Temas** (`Combat/EnemyProjectile.cs:324-332`): mermi oyuncuya değdiği anda
     pencere açıksa ve mermi konideyse yansıtılır.
- **Yansıyan mermi** nişan yönüne döner, hızı × 1.7, hasarı × 2.5 olur, uçuş
  ömrü sıfırlanır ve sahibini kaybeder (artık düşmanlara vurur). Ağır küre
  yansıtması temasta kalkanı 3 sn kırar (`IGuardBreakable`).
  (`Combat/EnemyProjectile.cs:40`, `:270-288`, `:400-404`)
- **Geri bildirim:** çınlama sesi, kıvılcım, kamera sarsıntısı 0.55, FOV −5, 0.10 sn
  hitstop (zaman ölçeği 0.02). (PPC:246-280)
- Duraklatmada ya da girdi kilitliyken zamanlayıcı sıfırlanır. (PPC:88-93)

## 4. Formulas

- **Kabul konisi:** `açı(bakış, hedef) ≤ counterAngle / 2` = 110 / 2 = 55°. Yakın
  dövüşte açı yatay düzlemde, mermide üç boyutta ölçülür. (PPC:129, :177)
- **Yansıyan mermi:** `hız' = hız × 1.7`, `hasar' = hasar × 2.5`.
  **Örnek:** 20 hasarlı, 10 m/s mermi → 50 hasar, 17 m/s.
- **Iskalama döngüsü** = pencere + toparlanma = 0.18 + 0.35 = 0.53 sn → saniyede en
  fazla ~1.9 darbe.
- **Sürekli ıskalanan darbelerin hasarı** = 25 / 0.53 ≈ 47 hasar/sn.

## 5. Edge Cases

- Saldıran bilinmiyorsa koni vuruş noktasına göre ölçülür. (PPC:168-170)
- Saldıran sersemletilemiyorsa 4 m içindeki ilk sersemletilebilir düşman sersemler;
  hangisinin seçileceği belirli değil. (PPC:190-203)
- Zaten yansıtılmış mermi yeniden yansıtılmaz. (PPC:125)
- Savuşturulamaz hasar (Yargıç'ın 5 saldırısı) bu sistemden geçmez.
- Dash dokunulmazlığı yakın dövüş savuşturmasından önce gelir; dash sırasında
  yakın dövüş parry tetiklenmez, ancak mermi taraması/yansıtması sürer.
  (`Player/PlayerHealth.cs:147-158`, `PPC:103`, `Combat/EnemyProjectile.cs:326`)
- Kılıç kayıtlı değilse darbe atılmaz ama pencere yine açılır. (PPC:110-113)
- Yakın dövüş savuşturmasında "0" hasar sayısı gösterilir. (PPC:206-207)

## 6. Dependencies

- **Bağımlı olduğu:** `Dövüş çekirdeği` (`IStunnable`, hedef önbelleği), `Girdi ve kontroller`, `Oyuncu canı, overheal, ölüm`
  (hasar sırasındaki 3. adım), `Silah çekirdeği` ve `İnfazcı Kılıcı` (hızlı kesik), `Nişancı Göz` / `Düşman YZ çekirdeği` (düşman
  mermileri), `Oyun hissi`, `Ses`, `Menü, pause, ayarlar, dil`, `Kalıcı ilerleme (ruh cevheri)` (niyet).
- **Buna bağımlı:** `Oyuncu canı, overheal, ölüm` (savuşturulan darbe iptali), `Nişancı Göz` (yansıyan mermi cezası), `Kefaretçi` (çarpma
  savuşturması, kalkan kırma), `Ghoul Stalker`, `Boss çerçevesi + Yargıç` (savuşturulabilir saldırılar, cephane
  ödülü), `HUD` (parry yuvası), `Oyun hissi` (olay yayını), `Atmosfer ve retro render` (post-işlem olayları), `Öğretici` (niyet).

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.

| Değer | Prefab | Önerilen aralık | Etkisi |
|---|---|---|---|
| Pencere | 0.18 sn | 0.12 – 0.25 | Zamanlama zorluğu |
| Iskalama toparlanması | 0.35 sn | 0.25 – 0.60 | Tuşa abanmanın bedeli |
| Kabul açısı | 110° | 80 – 140 | Nişan gereksinimi |
| Mermi yakalama yarıçapı | 4.2 m | 3 – 5 | Merminin ne kadar erken yansıdığı |
| Sersemletme süresi | 2.2 sn | 1.5 – 3.0 | Açılan saldırı fırsatı |
| Yedek sersemletme yarıçapı | 4 m | 3 – 5 | Saldıran sersemletilemezse arama mesafesi |
| Yansıma hız çarpanı | 1.7 | 1.3 – 2.2 | Yansıyan merminin isabet şansı |
| Yansıma hasar çarpanı | 2.5 | 1.5 – 3.5 | Parry'nin ödülü |
| Hızlı kesik hasarı | 25 | 15 – 35 | Iskalanan darbenin değeri |
| Kılıç görsel süresi | 0.25 sn | 0.18 – 0.35 | Silahın gizli kaldığı süre |

Kodda sabit (ayarlanamıyor): sarsıntı 0.55, FOV −5, hitstop 0.10 sn / 0.02.
(PPC:269-276)

## 8. Acceptance Criteria

- Pencere içinde önden gelen yakın dövüş vuruşu can düşürmez ve saldıran 2.2 sn
  sersemler.
- Arkadan (koninin dışından) gelen vuruş savuşturulmaz.
- Iskalanan darbeden sonra 0.35 sn boyunca yeni darbe atılamaz.
- Başarılı savuşturmadan hemen sonra yeni darbe atılabilir.
- Yansıyan merminin hızı 1.7, hasarı 2.5 katıdır ve nişan yönüne gider.
- Oyun duraklatıldığında açık pencere kapanır.

## Açık Konular

- **Tutarsızlık:** temasla yansıtma, prefab'daki çarpanları değil koddaki sabit
  varsayılanları (1.7 / 2.5) kullanıyor (`Combat/EnemyProjectile.cs:329`). Değerler
  bugün aynı; prefab'da değiştirilirse iki yol farklı sonuç verir.
  **SORU:** bu ayrı bir kod düzeltmesi olarak ele alınsın mı?
- **Denge riski (elle doğrulanmadı):** bekleme süresi olmadan saniyede ~1.9 darbe,
  25'er hasar. Yol haritası B5'e göre darbe Ghoul'ları tek başına sersemletiyor olabilir.
  **SORU:** ıskalanan darbe hasar vermeye devam etsin mi?
- **Kural sapması:** geri bildirim değerleri kodda sabit.
- **EKSİK:** vault'taki kalıcı ilerleme tasarımı "Parry Kabul Açısı" yükseltmesinden
  söz ediyor; stat katmanında parry stat'ı yok.
