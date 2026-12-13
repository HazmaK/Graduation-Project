# Kalıcı İlerleme ve Ruh Cevheri (Meta Progression and Soul Gems)

> **Durum**: Taslak
> **Kaynak**: koddan tersine belgeleme (2026-11-27)
> **Değerler**: Kalıcı ilerleme prefab/asset'i bulunamadı; koşu içi altyapı
> `Graduation Project/Assets/_Project/Prefabs/Systems/RunDirector.prefab` üzerindedir.
> **Betikler/Yol kökü**: `Graduation Project/Assets/_Project/Scripts/`;
> diğer kaynak yolları proje kökündendir.

## 1. Overview

**EKSİK:** ruh cevheri bakiyesi, kazanımı, harcaması, kalıcı yükseltmeler ve bunların
kaydı. Kod/varlık taramasında SoulGem/SoulShard/MetaProgress karşılığı bulunamadı.
Mevcut stat ve kartlar yeni koşuda yeniden kurulur. (`Run/RunState.cs:78`, `Run/RunDirector.cs:85`)

## 2. Player Fantasy

Oyuncu ailesini kurtarmak için kuleyi tırmanır. Vault niyetinde gerçek ölümden sonra
ruh cevherleri korunur ve kule girişindeki sunakta kalıcı gelişime dönüşür.
(`design/game-brief.md:11`, `documentation/retro-fps/CoreLoopAndPurgatory.md:67`)

## 3. Detailed Rules

### Mevcut parçalar

- `RunDirector.Awake` yeni `RunState` oluşturur ve o koşunun stat tablosunu oyuncuya
  atar; kalıcı profil yüklemez. (`Run/RunDirector.cs:85`)
- Her `RunState` yeni `RunRecord`, `StatSheet`, `CardInventory` ve kart üreticisi
  kurar. Bunlar ruh cevheri bakiyesi taşımaz. (`Run/RunState.cs:78`)
- Stat katmanında `MaxHealth` ve `DashRechargeTime` vardır; parry kabul açısı
  `StatId` içinde yoktur. (`Core/Stats/StatId.cs:15`, `:17`, `:29`)
- `StatSheet` kaynak kimlikli modifier tutar; bu kimlikler kayıtlı yükseltme
  seviyesi değildir. (`Core/Stats/StatSheet.cs:56`)
- Araf sunağı kart teklifi açar; seçme veya reddetmeden sonra harcanmış olur.
  Para almaz ve kalıcı yükseltme satın almaz. (`Run/Cards/ArafCardAltar.cs:57`, `:73`)
- Gerçek ölümden yeniden başlatma kule sahnesini Single yükler; yeni koşu statları
  yeniden oluşur. (`Run/RunDirector.cs:210`, `:85`)
- PlayerPrefs adaptörü ayarlar sistemine aittir. Ayar kaydı ruh cevheri profili
  değildir. (`Core/Settings/UnitySettingsAdapters.cs:15`, `Core/Settings/SettingsService.cs:162`)

### Kaynaklardaki niyet

- Brief kalıcı ilerlemeyi vault'ta bulunan, kodda olmayan ve karar bekleyen
  özellik sayar. (niyet, kodda yok) (`design/game-brief.md:79`)
- Gerçek ölümden sonra yalnız kulede toplanan arındırılmış ruh cevherleri
  korunur. (niyet, kodda yok) (`documentation/retro-fps/CoreLoopAndPurgatory.md:67`)
- Cevherler kule girişindeki gotik sunakta kalıcı stat gelişimleri açar.
  (niyet, kodda yok) (`documentation/retro-fps/CoreLoopAndPurgatory.md:67`)
- Vault örnekleri Taban Can, Dash Dolum Hızı ve Parry Kabul Açısı'dır.
  (niyet, kodda yok) (`documentation/retro-fps/CoreLoopAndPurgatory.md:67`)
- Yol haritası zaman kalırsa can, dash şarjı ve parry açısı yükseltmelerini
  önerir; kapsam henüz karar bekler. (niyet, kodda yok)
  (`production/roadmap.md:119`, `:216`)
- Vault HUD notu ruh cevheri HUD'unun bulunmadığını ayrıca belirtir.
  (`documentation/retro-fps/CombatHudArchitecture.md:111`)

## 4. Formulas

KARAR BEKLİYOR — kodda yok. Cevher kazancı, fiyat, seviye ve kalıcı stat etkisi
formülleri kaynaklarda yoktur; örnek sayı üretilemez.
(`documentation/retro-fps/CoreLoopAndPurgatory.md:67`, `production/roadmap.md:119`)
Mevcut stat hesabı için Stat katmanı GDD'sine bakılır; bu hesap kalıcı ekonomi
tanımlamaz. (`Core/Stats/StatSheet.cs:97`)

## 5. Edge Cases

- Araf kart sunağını kullanmak kalıcı mağazaya girmek değildir; teklif sonuçlanınca
  tetikleyicisi kapanır. (`Run/Cards/ArafCardAltar.cs:73`)
- Yeni koşuda eski kart/stat nesneleri yüklenmez. (`Run/RunDirector.cs:91`, `Run/RunState.cs:84`)
- Bozuk profil, eksik kayıt, yeniden kurulum ve iade davranışları **EKSİK**;
  mevcut kayıt servisi yalnız ayar verisi işler. (`Core/Settings/SettingsService.cs:162`)

## 6. Dependencies

- **Bağımlı olduğu:** niyet düzeyinde `Koşu yapısı` ve `Stat katmanı`; ölüm sonrası
  koruma ve kalıcı stat açma. (`documentation/retro-fps/CoreLoopAndPurgatory.md:67`)
- **Buna bağımlı:** niyet düzeyinde `Oyuncu canı, overheal, ölüm`, `Oyuncu hareketi` ve `Karşı Hüküm`;
  mevcut kalıcı bağlantı **EKSİK**. (`documentation/retro-fps/CoreLoopAndPurgatory.md:67`)
- `Lanet/lütuf kartları` ayrı koşu içi sistemdir; kalıcı ilerleme uygulaması değildir.
  (`Run/RunState.cs:84`, `Run/Cards/ArafCardAltar.cs:73`)

## 7. Tuning Knobs

KARAR BEKLİYOR — kodda yok. Cevher miktarı, fiyat, yükseltme seviyesi veya kalıcı
çarpan asset'i bulunamadı; güvenli aralık önerisi için mevcut değer yoktur.
(`documentation/retro-fps/CoreLoopAndPurgatory.md:67`)
Kodda sabit (ayarlanamıyor): bu sisteme ait ekonomi sayısı bulunamadı;
mevcut `RunState` yalnız koşu verisi kurar. (`Run/RunState.cs:78`)

## 8. Acceptance Criteria

KARAR BEKLİYOR — kodda yok; aşağıdakiler yalnız vault niyetidir.

- Gerçek ölümden sonra toplanmış ruh cevherleri korunur (niyet).
  (`documentation/retro-fps/CoreLoopAndPurgatory.md:67`)
- Kule girişindeki sunakta cevherle kalıcı stat geliştirmesi açılır (niyet).
  (`documentation/retro-fps/CoreLoopAndPurgatory.md:67`)

## Açık Konular

- **EKSİK:** ekonomi, profil kaydı, mağaza akışı ve ruh cevheri HUD'u.
  (`production/roadmap.md:36`, `documentation/retro-fps/CombatHudArchitecture.md:111`)
- **Çelişki:** vault cevherlerin korunup kalıcı stat açtığını söyler
  (`documentation/retro-fps/CoreLoopAndPurgatory.md:67`); kod yeni koşuda yeni
  stat/kart nesneleri kurar, kalıcı profil uygulamaz. (`Run/RunState.cs:84`, `Run/RunDirector.cs:91`)
- **Çelişki:** vault Parry Kabul Açısı yükseltmesi ister
  (`documentation/retro-fps/CoreLoopAndPurgatory.md:67`); kodun stat listesinde
  bu stat yoktur; bkz. [stat-layer.md](stat-layer.md), [counter-verdict.md](counter-verdict.md). (`Core/Stats/StatId.cs:4`)
- **SORU:** Kalıcı ilerleme bu sürümün kapsamında mı? Seçenekler (kaynaklardan):
  temel döngüye dahil / zaman kalırsa; bkz. [run-structure.md](run-structure.md). (`documentation/retro-fps/CoreLoopAndPurgatory.md:43`, `production/roadmap.md:119`)
- **SORU:** Dash yükseltmesi dolum süresini mi, şarj sayısını mı etkiler?
  Vault dolum hızını, yol haritası şarjı söyler. (`documentation/retro-fps/CoreLoopAndPurgatory.md:67`, `production/roadmap.md:119`)
- **SORU:** Cevher hangi kaynaklardan, ne kadar kazanılır; fiyatlar ve seviye
  sınırları nedir? Kaynak yalnız kulede toplandığını söyler. (`documentation/retro-fps/CoreLoopAndPurgatory.md:67`)
- **SORU:** Satın alma ne zaman açılır; yükseltmeler ne zaman uygulanır ve
  nerede kaydedilir? Sunak niyeti var, işlem akışı yoktur. (`documentation/retro-fps/CoreLoopAndPurgatory.md:67`)
