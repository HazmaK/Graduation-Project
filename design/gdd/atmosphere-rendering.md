# Atmosfer ve Retro Render (Atmosphere and Retro Rendering)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: `Graduation Project/Assets/_Project/Prefabs/Rendering/PostFx_Rig.prefab`,
> `Data/Rendering/PostFx/PostFx_*.asset`, `Data/Rendering/PostFx/PostFxConfig_Default.asset`,
> `Data/Araf/ArafTuning_Default.asset`; Data yolları `Graduation Project/Assets/_Project/` altındadır.
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`.
> Asset kısaltmaları: C = `Graduation Project/Assets/_Project/Data/Rendering/PostFx/PostFxConfig_Default.asset`;
> R = `Graduation Project/Assets/_Project/Prefabs/Rendering/PostFx_Rig.prefab`;
> A = `Graduation Project/Assets/_Project/Data/Araf/ArafTuning_Default.asset`.
> Profil tablosunda P kökü = `Graduation Project/Assets/_Project/Data/Rendering/PostFx/`.
> S = `Graduation Project/Assets/Scenes/SampleScene.unity`; G = `Graduation Project/Assets/Scenes/TestLevel_Gauntlet.unity`;
> AR = `Graduation Project/Assets/Scenes/Araf.unity`. Vault ve design yolları proje köküne göredir.

## 1. Overview

URP Volume katmanları alanı, can durumunu ve darbeleri görüntüye taşır. Meşale
titremesi ve sahne sisi ayrı çalışır. (`Rendering/PostFx/PostFxDirector.cs:86-120`, `Environment/GothicTorchFlicker.cs:105-123`, `Run/Araf/ArafAtmosphereDirector.cs:55-66`)
Retro sunumda point-filtered prosedürel dokular vardır; düşük çözünürlüklü ekran
geçişi **EKSİK**. (`Environment/GymArenaBuilder.cs:393-402`, `Core/GameResolutionManager.cs:10-15`)

## 2. Player Fantasy

Koyu gotik gölgeler ve sıcak meşaleler kule hissini taşır.
Soğuk mor gölgeler ve parlayan saldırılar görüşte ayrılır.
(`documentation/retro-fps/EnvironmentAndAudioAtmosphere.md:17-18`, `documentation/retro-fps/PostFxArchitecture.md:9-11`)

## 3. Detailed Rules

**Katmanlar:** tüm rig Volume'ları globaldir. Öncelik arttıkça üst katman uygulanır;
sıfır ağırlıklı katman kapatılır. (`R:47-51`, `R:96-100`, `R:145-149`, `R:256-260`, `R:305-309`, `R:354-358`, `R:403-407`, `Rendering/PostFx/PostFxDirector.cs:217-223`)

| Katman | Öncelik | Ağırlık hedefi | Kaynak |
|---|---|---|---|
| Base | 10 | PostProcessing açıksa 1 | `R:355`, `Rendering/PostFx/PostFxMixer.cs:118` |
| Araf | 20 | InAraf ise 1 | `R:257`, `Rendering/PostFx/PostFxMixer.cs:148` |
| Boss | 21 | Boss etkin, Araf dışında ise 1 | `R:48`, `Rendering/PostFx/PostFxMixer.cs:149` |
| BossPhase2 | 22 | Boss hedefi açık ve faz ≥ 2 ise 1 | `R:97`, `Rendering/PostFx/PostFxMixer.cs:150`, `Rendering/PostFx/PostFxDirector.cs:17` |
| LowHealth | 30 | Can oranına göre 0–1 | `R:404`, `Rendering/PostFx/PostFxMixer.cs:152-153` |
| Death | 31 | Ölü ise 1 | `R:306`, `Rendering/PostFx/PostFxMixer.cs:151` |
| Runtime | 50 | Her zaman 1 | `R:146-148`, `Rendering/PostFx/PostFxDirector.cs:211` |

**Ana görünüş değerleri:** aşağıdaki sayılar aktif profil override'larıdır.
PostExposure, chromatic aberration (CA) ve lens distortion yalnız runtime profiline
yazılır. (`Rendering/PostFx/PostFxDirector.cs:73-83`, `Rendering/PostFx/PostFxDirector.cs:212-214`)

| Profil | Temel görünüş | Kaynak (P kökünden) |
|---|---|---|
| Base | Kontrast 6, doygunluk −4; bloom eşik 0.85, şiddet 0.60, scatter 0.55; vignette 0.16; grain 0.20 | `PostFx_Base.asset:19-30`, `:50-55`, `:97-102`, `:181-189` |
| Araf | Mor filtre RGB (0.86, 0.82, 1); kontrast 8, doygunluk 6; bloom 0.65; vignette 0.26; grain 0.36 | `PostFx_Araf.asset:22-27`, `:90-101`, `:137-139`, `:162-173` |
| Boss | Kontrast 10, doygunluk −18; vignette 0.30 | `PostFx_Boss.asset:41-52`, `:72-74` |
| BossPhase2 | Sıcak filtre RGB (1, 0.86, 0.82), doygunluk −10; vignette 0.34; grain 0.30 | `PostFx_BossPhase2.asset:22-24`, `:47-49`, `:91-99` |
| LowHealth | Doygunluk −35; vignette 0.36 | `PostFx_LowHealth.asset:37-39`, `:71-73` |
| Death | Doygunluk −90, kontrast 20; vignette 0.45; grain 0.45 | `PostFx_Death.asset:22-24`, `:63-74`, `:91-93` |

- **Karışım:** alanlar saniyede 1.5 ağırlık birimiyle değişir; düşük can 3,
  ölüm girişi 1.6, ölümden çıkış 4 kullanır. (`C:15-18`, `Rendering/PostFx/PostFxMixer.cs:114-126`)
- **Düşük can:** azami canın %30'unda hedef 0, %12'sinde hedef 1'dir.
  Arada doğrusal artar. (`C:19-20`, `Rendering/PostFx/PostFxMixer.cs:152-153`)
- **Hasar:** 40 hasarda CA 0.75'e ulaşır; alt uç 0.25'tir. Darbe 0.30 sn'de söner.
  (`C:24-27`, `Rendering/PostFx/PostFxMixer.cs:83-88`)
- **Karşı Hüküm:** CA 0.35 / 0.18 sn; pozlama +0.25 EV / 0.14 sn.
  Yalnız pozlama başlangıçları arasında en az 0.35 sn vardır. (`C:29-35`, `Rendering/PostFx/PostFxMixer.cs:93-101`)
- **Dash:** distortion darbesi −0.16, sönme 0.28 sn. Hitstop CA tabanı 0.22'dir.
  Darbe CA'ları toplanmaz; en büyüğü alınır. (`C:28`, `C:33-34`, `Rendering/PostFx/PostFxMixer.cs:105-110`, `Rendering/PostFx/PostFxMixer.cs:159-165`)
- **Ayarlar:** ScreenEffects statik CA/distortion ve darbeleri ölçekler. ReduceMotion
  darbeleri siler; alan derecelendirmesini ve statik bozulmayı korur.
  (`Rendering/PostFx/PostFxMixer.cs:46-61`, `Rendering/PostFx/PostFxMixer.cs:147-171`)
- **PostProcessing kapalı:** yazılmış katmanlar, CA ve distortion sıfırlanır;
  parlaklık hesabı sürer. Kamera bayrağı kapatılmaz. (`Rendering/PostFx/PostFxMixer.cs:138-170`, `Rendering/PostFx/PostFxDirector.cs:203-214`)
- **Pause:** PostFx karışımı durur; ayar değişikliği aynı anda uygulanabilir.
  Hitstop sırasında PostFx birimsiz zamanla sürer. (`Rendering/PostFx/PostFxDirector.cs:142-148`, `Rendering/PostFx/PostFxDirector.cs:193-201`)

**Sis ve ışık:** Gauntlet lineer sisi 14–60 m, RGB (0.035, 0.03, 0.045);
ambient RGB (0.16, 0.16, 0.21). (`G:17-27`)
SampleScene, Gym atmosferinde 14–48 m sis ve ambient RGB (0.12, 0.13, 0.16)
kullanır. (`S:4666-4670`, `Environment/GymArenaBuilder.cs:270-281`)
Araf başlangıcı 20–140 m, mor sis RGB (0.10, 0.05, 0.16), ambient RGB
(0.09, 0.06, 0.14). (`AR:17-27`, `A:15-25`)
Uyanış seviyeleri 0/1/2/3 için sis başlangıcı 20/16/12/8 m, bitişi
140/115/90/70 m'dir; değişim 3 sn smoothstep ile yapılır.
(`A:15-24`, `AR:182`, `Run/Araf/ArafAtmosphereDirector.cs:75-109`)
Araf kabuğunda 40 adet çarpışmasız kozmetik enkaz (margin 25 m, kalınlık 60 m,
asgari aralık 8 m; bob genliği 1.5 m, hız 0.25, dönüş 4°/sn) salınır.
(`A:26-28`, `AR:156-166`, `Run/Araf/ArafFloatingDebris.cs:49-108`, `Run/Araf/ArafDebrisPlanner.cs:8-45`)

**Meşale:** Gauntlet taban yoğunluğu 35 (betik varsayılanı 1.9), genlik 0.5
(betik varsayılanı 0.45), hız 7.5'tir. SampleScene 1.9 / 0.45 / 7.5 kullanır.
(`G:27525-27527`, `S:168-170`, `Environment/GothicTorchFlicker.cs:14-16`)
İki boyutlu Perlin örnekleri yoğunluğu ve sıcak renk geçişini sürer; kor üretimi
3.5/sn'dir. (`Environment/GothicTorchFlicker.cs:109-123`, `G:27531`, `S:174`)

### Kaynaklardaki niyet

- **EKSİK:** düşük çözünürlüklü ekran/pixel-snap geçişi; 320×240, 480×360 veya
  640×480 hedefleri yalnız niyettir. (niyet, kodda yok)
  (`documentation/retro-fps/EnvironmentAndAudioAtmosphere.md:64-68`, `Core/GameResolutionManager.cs:10-15`)
- Düşük poligonlu modeller ve point-filtered dokular retro yönüdür; mevcut point
  filtreleme, tam ekran downsampling kanıtı değildir. (tam ekran kısmı: niyet, kodda yok)
  (`design/game-brief.md:33-36`, `Environment/GymArenaBuilder.cs:398-402`)
- Yol haritası görsel içerik ve art bible açığını kaydeder; ayrı bir retro render
  geçişinin kuralını tanımlamaz. (eksik render tasarımı: niyet, kodda yok)
  (`production/roadmap.md:42-48`)

## 4. Formulas

- **Can ağırlığı:** `h = current/max`, `w = clamp01((0.30 − h) / (0.30 − 0.12))`.
  Azami can 100 iken 21 can → h=0.21 → w=0.5 hedefi; karışım anlık değildir.
  (`Rendering/PostFx/PostFxMixer.cs:65-66`, `:122-123`, `:152-153`, `C:19-20`, `Graduation Project/Assets/_Project/Prefabs/Player/Player.prefab:915`)
- **Hasar CA tepesi:** `p = lerp(0.25, 0.75, clamp01(d/40))`; d alınan hasardır.
  d=40 → p=0.75. Tam Araf'ta, ScreenEffects=1 ve başka darbe yokken
  `CA = clamp(0.10 + 0.75, 0, 0.9) = 0.85`. (`Rendering/PostFx/PostFxMixer.cs:83-88`, `:157-162`, `C:21-28`, `C:36`)
- **Pozlama:** `EV = clamp(b×r + 0.45×B + 0.60×A + 0.15×K − 0.60×D + p×s, −2, 2)`.
  b parlaklık, r=1 EV aralığı, B/A/K/D katman ağırlıkları, p parry darbesi,
  s ScreenEffects'tir. Sağlıklı Araf'ta b=0, B=A=1, K=D=p=0 → 1.05 EV.
  (`Rendering/PostFx/PostFxMixer.cs:166-171`, `C:38-44`)
- **Meşale:** `I=max(0.5, taban+(2n−1)×genlik)`; n Perlin örneğidir.
  Gauntlet'te n=0.5 → I=35; teorik aralık 34.5–35.5'tir.
  (`Environment/GothicTorchFlicker.cs:109-115`, `G:27525-27526`)
- Düşük çözünürlüklü geçiş formülü: **KARAR BEKLİYOR — kodda yok**.
  (`Core/GameResolutionManager.cs:10-15`, `documentation/retro-fps/EnvironmentAndAudioAtmosphere.md:64-68`)

## 5. Edge Cases

- Max can geçersizse tam can kabul edilir. (`Rendering/PostFx/PostFxMixer.cs:65-66`)
- PostFx config eksikse betik varsayılanlarıyla geçici config kurulur;
  runtime Volume eksikse parametre profili kurulmaz. (`Rendering/PostFx/PostFxDirector.cs:65-83`)
- Araf hedefi boss hedeflerini bastırır; eski boss ağırlığı karışımla azalır.
  (`Rendering/PostFx/PostFxMixer.cs:119-121`, `:148-150`)
- Tekrar darbe, mevcut ve yeni tepeden büyüğünü korur; sönme hızını yeniden hesaplar.
  (`Rendering/PostFx/PostFxMixer.cs:179-187`)
- Araf sis dizisi boşsa 0 döner; sınır dışı seviye son girdiyi kullanır.
  (`Run/Araf/ArafTuning.cs:64-73`)
- Araf'tan kaçış sis karışımını durdurur; bu sınıf eski RenderSettings değerlerini
  geri yüklemez. (`Run/Araf/ArafAtmosphereDirector.cs:69-73`)
- Meşale scaled Time.time kullanır; pause ve hitstop ışık hareketini etkiler.
  ReduceMotion bu sınıfta okunmaz. (`Environment/GothicTorchFlicker.cs:105-123`)

## 6. Dependencies

- **Bağımlı olduğu:** `Oyuncu canı, overheal, ölüm`, `Oyuncu hareketi`, `Karşı Hüküm`, `Koşu yapısı`,
  `Seed'li rastgelelik`, `Boss çerçevesi + Yargıç`, `Oyun hissi`, `Menü, pause, ayarlar, dil` ve
  `Araf labirenti` (uyanış ve tuning verisi); olaylar, rastgelelik ve durum buradan alınır.
  (`Rendering/PostFx/PostFxDirector.cs:89-118`, `:200-201`, `Run/Araf/ArafAtmosphereDirector.cs:27-36`, `:60-66`, `:75-85`)
- **Buna bağımlı:** Oyuncu görüntüsü; prefab kamerasında post-processing açık,
  antialiasing ve dithering kapalıdır. (`Graduation Project/Assets/_Project/Prefabs/Player/Player.prefab:434-443`)
- HUD yerleşimi `design/ux/hud.md` kapsamındadır; burada ekran düzeni tanımlanmaz.

## 7. Tuning Knobs

Aralıklar ÖNERİ'dir: kodda tanımlı değildir, elle test edilmemiştir.

| Değer | Prefab/asset veya sahne | Önerilen aralık | Etkisi / kaynak |
|---|---|---|---|
| Alan karışım hızı | 1.5/sn | 1.2–1.8 | Alan geçişi; `C:15` |
| Düşük can karışımı | 3/sn | 2.5–3.5 | Uyarı gecikmesi; `C:16` |
| Ölüm giriş / çıkış | 1.6 / 4 | 1.3–1.9 / 3.5–4.5 | Durum geçişi; `C:17-18` |
| Düşük can başlangıcı / tam | 0.30 / 0.12 | 0.28–0.32 / 0.10–0.14 | Uyarı eşiği; `C:19-20` |
| Araf / boss faz 2 CA | 0.10 / 0.07 | 0.08–0.12 / 0.05–0.09 | Statik ayrışma; `C:21-22` |
| Araf distortion | −0.05 | −0.06–−0.04 | Alan bozulması; `C:23` |
| Hasar CA alt / üst | 0.25 / 0.75 | 0.20–0.30 / 0.65–0.80 | Darbe şiddeti; `C:24-25` |
| Azami CA hasarı | 40 | 35–45 | Hasar ölçeği; `C:26` |
| Hasar sönmesi | 0.30 sn | 0.25–0.35 | Darbe süresi; `C:27` |
| Hitstop CA tabanı | 0.22 | 0.18–0.25 | Darbe okunurluğu; `C:28` |
| Parry CA / sönme | 0.35 / 0.18 sn | 0.30–0.40 / 0.15–0.21 | Başarı tepkisi; `C:29-30` |
| Parry EV / sönme | 0.25 / 0.14 sn | 0.20–0.30 / 0.12–0.16 | Parlama; `C:31-32` |
| Dash distortion / sönme | −0.16 / 0.28 sn | −0.18–−0.14 / 0.24–0.32 | Hız hissi; `C:33-34` |
| Parry EV aralığı | 0.35 sn | 0.35–0.45 | Parlama sıklığı; `C:35` |
| CA tavanı / distortion tabanı | 0.9 / −0.3 | 0.8–0.9 / −0.3–−0.25 | Birleşik şiddet; `C:36-37` |
| EV alt / üst sınır | −2 / 2 | −2–−1.8 / 1.8–2 | Pozlama sınırı; `C:38-39` |
| Parlaklık EV aralığı | 1 | 0.8–1.0 | Kullanıcı ayarı; `C:40` |
| Ölüm EV | −0.6 | −0.7–−0.5 | Kararma; `C:41` |
| Base / Araf / boss EV | 0.45 / 0.60 / 0.15 | 0.40–0.50 / 0.55–0.65 / 0.10–0.20 | Alan görünürlüğü; `C:42-44` |
| Base / Araf bloom | 0.60 / 0.65 | 0.50–0.65 / 0.55–0.70 | Işıyan hedefler; `P/PostFx_Base.asset:186`, `P/PostFx_Araf.asset:92` |
| Base bloom eşik / scatter | 0.85 / 0.55 | 0.80–0.90 / 0.50–0.60 | Parlak yüzey eşiği/yayılma; `P/PostFx_Base.asset:181-189` |
| Base kontrast / doygunluk / vignette / grain | 6 / −4 / 0.16 / 0.20 | 4–8 / −6–−2 / 0.14–0.18 / 0.15–0.25 | Temel görünüş; `P/PostFx_Base.asset:19-30`, `:50-52`, `:97-99` |
| Araf kontrast / doygunluk / vignette / grain | 8 / 6 / 0.26 / 0.36 | 6–10 / 4–8 / 0.23–0.29 / 0.32–0.40 | Alan ayrımı; `P/PostFx_Araf.asset:22-24`, `:137-139`, `:162-173` |
| Boss kontrast / doygunluk / vignette | 10 / −18 / 0.30 | 8–12 / −20–−16 / 0.27–0.33 | Arena baskısı; `P/PostFx_Boss.asset:41-52`, `:72-74` |
| Faz 2 doygunluk / vignette / grain | −10 / 0.34 / 0.30 | −12–−8 / 0.31–0.37 / 0.27–0.33 | Faz ayrımı; `P/PostFx_BossPhase2.asset:22-24`, `:47-49`, `:97-99` |
| Düşük can doygunluk / vignette | −35 / 0.36 | −40–−30 / 0.33–0.39 | Can uyarısı; `P/PostFx_LowHealth.asset:37-39`, `:71-73` |
| Ölüm doygunluk / kontrast / vignette / grain | −90 / 20 / 0.45 / 0.45 | −95–−85 / 18–22 / 0.42–0.48 / 0.40–0.50 | Ölüm görünüşü; `P/PostFx_Death.asset:22-24`, `:63-74`, `:91-93` |
| Araf sis başlangıç dizisi | 20/16/12/8 m | Her girdi ±1 m | Yakın görüş; `A:15-19` |
| Araf sis bitiş dizisi | 140/115/90/70 m | Her girdi ±5 m | Uzak görüş; `A:20-24` |
| Araf sis geçişi | 3 sn | 2.5–3.5 | Uyanış hissi; `AR:182` |
| Gauntlet meşale tabanı / genlik | 35 / 0.5 (betik varsayılanları 1.9 / 0.45) | 32–38 / 0.4–0.6 | Yerel aydınlık; `G:27525-27526`, `Environment/GothicTorchFlicker.cs:14-15` |
| Meşale hızı / kor üretimi | 7.5 / 3.5 sn⁻¹ | 6.5–8.5 / 3–4 | Canlılık; `G:27527-27531` |

Kodda sabit (ayarlanamıyor): hedef kare hızı 144 (`Core/GameResolutionManager.cs:14`);
meşale yoğunluk tabanı 0.5, konum sapma ölçeği 0.04 m (±0.02 m genlik) (`Environment/GothicTorchFlicker.cs:115-123`).
Düşük çözünürlük ayarı: **KARAR BEKLİYOR — kodda yok**. (`Core/GameResolutionManager.cs:10-15`)

## 8. Acceptance Criteria

- Normal'de 100 azami can / 30 can için LowHealth hedefi 0; 12 can için 1 olur.
  (`Rendering/PostFx/PostFxMixer.cs:65-66`, `:152-153`, `C:19-20`)
- Sağlıklı Araf'ta karışım tamamlanınca Araf=1, Boss=BossPhase2=0;
  varsayılan parlaklıkta pozlama 1.05 EV olur. (`Rendering/PostFx/PostFxMixer.cs:148-171`, `C:42-44`)
- Araf dışında 40 hasarlık tek darbe CA tepesini 0.75 yapar; yeni olay yoksa
  0.30 sn birimsiz zamanda söner. (`Rendering/PostFx/PostFxMixer.cs:83-88`, `:179-187`, `C:24-27`)
- ReduceMotion açılınca parry/dash darbesi oluşmaz; Araf statik CA 0.10 kalır.
  (`Rendering/PostFx/PostFxMixer.cs:147-165`, `C:21`)
- Pause açıkken 1 sn beklemek karışımı ilerletmez; parlaklık değişikliği uygulanır.
  (`Rendering/PostFx/PostFxDirector.cs:142-148`, `:193-201`)
- Araf uyanış 3'e geçince 3 sn scaled zaman sonunda sis 8–70 m olur.
  (`A:19-24`, `AR:182`, `Run/Araf/ArafAtmosphereDirector.cs:101-109`)
- Retro downsampling kabulü: **KARAR BEKLİYOR — kodda yok**; düşük çözünürlük
  görünüşü yalnız niyet ölçütüdür. (niyet; `documentation/retro-fps/EnvironmentAndAudioAtmosphere.md:64-68`)

## Açık Konular

- **Çelişki:** vault Araf'ı kırmızı filtre (1, 0.86, 0.80), kırmızı vignette ve sıcak bloom ile anlatır; asset mor filtre (0.86, 0.82, 1), mor vignette (0.1, 0, 0.16) ve mor bloom (0.85, 0.72, 1) kullanır. (`documentation/retro-fps/PostFxArchitecture.md:31`, `P/PostFx_Araf.asset:18`, `:101`, `:167`)
- **Çelişki:** vault PerlinNoise1D, taban 2.4 ve genlik 0.65 der; kod iki boyutlu PerlinNoise kullanır, Gauntlet 35 / 0.5 serileştirir. (`documentation/retro-fps/EnvironmentAndAudioAtmosphere.md:53-55`, `Environment/GothicTorchFlicker.cs:110-115`, `G:27525-27526`)
- **Çelişki:** vault GameResolutionManager sınıfını yok sayar; sınıf vardır, yalnız ayar yükleme ve FPS hedefi uygular. (`documentation/retro-fps/EnvironmentAndAudioAtmosphere.md:65`, `Core/GameResolutionManager.cs:8-15`)
- **SORU:** Araf'ın son renk yönü mor mu kırmızı mı? Kod ve vault farklı yönler taşır. Seçenekler (kaynaklardan): mevcut mor asset / vault kırmızı tarif. (`P/PostFx_Araf.asset:167`, `documentation/retro-fps/PostFxArchitecture.md:31`)
- **SORU:** Tam ekran retro çözünürlük geçişi kapsamda mı; hangi çözünürlük seçilecek? Kaynak hedefler sunar, çalışan geçiş yoktur. (`documentation/retro-fps/EnvironmentAndAudioAtmosphere.md:64-68`, `Core/GameResolutionManager.cs:10-15`)
- **SORU:** ReduceMotion dünya meşalelerini (ve kamera sarsıntısı/FOV/bob efektlerini) de kapsamalı mı? Menü hareketi ve hasar/PostFx titreşimi durur; dünya meşalesi ayarı okumaz; bkz. [game-feel.md](game-feel.md), [menus-pause-settings.md](menus-pause-settings.md). (`UI/Menu/Views/MenuAmbientMotion.cs:24-39`, `Environment/GothicTorchFlicker.cs:105-123`)
- **SORU:** Araf çıkışında global sisin geri yüklenmesini hangi akış sahipleniyor? Atmosfer sınıfı yalnız karışımı durdurur; bkz. [run-structure.md](run-structure.md). (`Run/Araf/ArafAtmosphereDirector.cs:69-73`)
- **Kural sapması:** 144 FPS, meşale yoğunluk tabanı ve konum genliği kodda sabittir; meşale/kor nesneleri prefab yerine çalışma anında oluşturulur. (`Core/GameResolutionManager.cs:14`, `Environment/GothicTorchFlicker.cs:52-56`, `:115-123`, `Environment/GymArenaBuilder.cs:376-388`)
