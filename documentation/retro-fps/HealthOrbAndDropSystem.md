---
project: "retro-fps"
type: "CombatSubsystem"
tags:
  - project
  - memory
  - "retro-fps"
  - combat
  - health-orb
  - pickups
  - drop-system
  - balance
---

# HealthOrbAndDropSystem (Can Küresi ve Düşüş Sistemi)

> [!abstract] DOOM ETERNAL & ULTRAKILL STANDARDI PUSH-FORWARD SAVAŞ DENGELEMESİ
> Oyuncunun köşeye saklanıp can yenilenmesini beklemesini engelleyen, agresif savaşı ödüllendiren, adaptif direktör kontrollü ve sıfır GC tahsisli can küresi düşüş mimarisi.

---

## 1. YÜKSEK SEVİYELİ MİMARİ VE ÇAĞRI AKIŞI

```mermaid
flowchart TD
    subgraph ENEMY_LAYER["👹 Düşman Katmanı"]
        Enemy["BasicEnemyAI / FlyingEyeAI\n(IEncounterEnemy)"]
        Dropper["EnemyHealthDropper\n(Modüler Kategori Belirleyici)"]
    end

    subgraph DIRECTOR_LAYER["🧠 Dengeleme & Havuz Yöneticisi"]
        HOM["HealthOrbManager (Singleton)\n- Adaptive Pity Director\n- 24'lük Sıfır GC Havuz"]
    end

    subgraph ENTITY_LAYER["🟢 Varlık & Fizik Katmanı"]
        Orb["HealthOrb (Nesne Havuzu Üyesi)\n- Fırlatma Yayı (Launch Arc)\n- Havada Asılı Kalma (Hover & Bob)\n- Vakum Çekimi (Magnetic Vacuum)\n- Ömür & Uyarı Sönümü (Blink)"]
    end

    subgraph PLAYER_LAYER["🏃 Oyuncu & Geri Bildirim Katmanı"]
        PH["PlayerHealth\n(Heal, Overheal Sönümü)"]
        PDF["PlayerDamageFeedback\n(Zümrüt Yeşili Ekran Flaşı)"]
        DNS["DamageNumberSystem\n(+15 HP Yeşil Sayı)"]
        CA["CombatAudio\n(Sentezlenmiş Kristal Çınlaması)"]
    end

    Enemy -->|Die| Dropper
    Dropper -->|TryDropOrbs| HOM
    HOM -->|Oyuncu Can Oranını Sorgular| PH
    HOM -->|Havuzdan Aktive Eder| Orb
    Orb -->|Manyetik Mesafe Kontrolü| PH
    Orb -->|Heal| PH
    PH -.->|TriggerHealFlash| PDF
    Orb -.->|SpawnHealNumber| DNS
    Orb -.->|PlayHealthPickup| CA
    Orb -->|Geri Dönüş| HOM
```

---

## 2. KAYNAK EKONOMİSİ: KITLIK DENGESİ (2026-11-11 REVİZYONU)

> [!important] Tasarım İlkesi — "Yaşamak için savaş"
> Silahla öldürmek kaynakları **net olarak eritir**; can ve cephane asıl olarak **infaz (Executioner Blade)** ile kazanılır. Bu, Doom Eternal'ın Glory Kill (can) / Chainsaw (cephane) döngüsünün karşılığıdır. Klasik Doom'daki gibi rastgele düşüşler bir can simidi değil, nadir bir bonustur.

### 2.1 Düzeltilen Hatalar (bolluğun asıl nedeni)
1. **Çift zar:** Düşman `Die()` içinde dropper'ı doğrudan çağırıyor, dropper ayrıca `OnEnemyDeath`'e abone olup bir kez daha düşürüyordu. Artık dropper'lar event'e abone **olmaz**, tek çağrı yolu düşman sınıfının `Die()` metodudur.
2. **Sahte melee:** "İnfaz" bilgisi `killingDamage >= 40/35` ile tahmin ediliyordu. Pompalı tek atışta ~324 hasar verdiği için her pompalı öldürmesi infaz sayılıyor ve garantili, bonuslu düşüş üretiyordu. Artık kaynak `MeleeDamageScope` (Core, sıfır GC statik bağlam) ile belirleniyor: `ExecutionerBladeWeapon` tüm `TakeDamage` çağrılarını `Begin/End` arasına alır, düşman `MeleeDamageScope.IsActive` okur.

### 2.2 Can Küresi Direktörü (`HealthOrbManager`, CombatSystems.prefab)

Watcher prefabı 1. kademe düşüş zarını kullanır. Kefaretçi 2. kademedir ve ağır küre düşürmesi garantilidir. Bu ayarlar yalnızca `EnemyHealthDropper` için geçerlidir.

| Parametre | Eski | Yeni |
|---|---|---|
| baseDropChance | 0.50 | **0.12** |
| lowHealthThreshold / Bonus | 0.35 / +0.45 | **0.30 / +0.18** |
| highHealthThreshold / Ceza | 0.80 / −0.25 | 0.80 / **−0.12** (→ %0) |
| critKillBonusChance | +0.25 | **+0.08** |
| meleeKillBonusChance | +0.35 | **+0.55** |
| Pity | 2 boş ölüm, +0.20/adım | **4 boş ölüm, +0.08/adım** |
| Clamp | 0.10 – 0.98 | **0.00 – 0.90** |
| standard / heavy heal | 15 / 30 | **10 / 20** |
| Ekstra küre | kritik veya melee | **yalnızca melee** (T1 %50, T2 her zaman 2) |
| Küre ömrü / uyarı | 16 s / 4 s | **10 s / 3 s** |

**Beklenen can/öldürme (Ghoul, orta HP):** silah ≈ **1.2 HP**, headshot ≈ 2 HP, infaz ≈ **~10 HP**. Kritik HP'de silah ≈ 3 HP.
Eski sistemde (çift zar ve sahte melee ile) pompalı öldürmesi başına ≈ 25+ HP düşüyordu. Bir düşman mermisi 18 hasar verir, yani artık yalnızca ateş ederek can toplamak mümkün değil.

### 2.3 Cephane (Seçenek B)
- `AmmoPickup.CreatePickupGameObject` düşen cephane için `Resources/Pickups/Ammo_Bolts` (dört oklu paket) veya `Ammo_Shells` (pompalı kutusu) prefabını seçer. İkisi de `Mat_AmmoDrops` ile 128×128 piksel atlasını kullanır. `preserveMaterialColors` etkin olduğunda tür rengi dokunun üzerine uygulanmaz. Hazır prefab bulunamazsa eski küp kullanılır.
- `MapAmmoPickupBuilder.Place` kule cephaneliği, iki Araf kemiklik odası ve eğitim sahnesinde aynı prefablardan örnekler yerleştirir. Miktar ve ömür yerleşime göre belirlenir. Eğitim sahnesi kendi toplama kutusu boyutlarını korur.
- PlayerAmmoInventory başlangıç / kapasite değerleri 35 / 75 ok ve 10 / 20 fişektir. EnemyAmmoDropper daha düşük doluluk oranına sahip türü seçer.
- AmmoDropPolicy tüm düşmanlar için ortak sayaç ve zamanlayıcı tutar. Silah ödülü 2 fişek veya 4 oktur. %12 taban şans Blood Tempest ile yarıya iner. En düşük doluluk %20 altında çarpan 1,85, %20 ile %70 arasında 1,25’ten 0,45’e doğrusal azalır. %70 ve üzerinde düşüş ve sayaç ilerlemesi durur.
- Uygun 7. silah öldürmesi garantilidir. Her başarılı düşüş sayacı sıfırlar. İnfaz 4 fişek veya 10 ok verir, 4 saniye bekler ve iki havuz da en az %90 doluyken ödül vermez. guaranteedDrop bu sınırları atlar.
- WaveSpawnDirector %25 altında en fazla iki, %25–60 arasında en fazla bir, %60 ve üzerinde sıfır paket verir (2 fişek veya 6 ok). ArenaAmmoCache 32 saniyede yenilenir (4 fişek veya 10 ok).

> [!note] Otomatik can yenilenmesi kapalı
> `PlayerHealth.enableAutoHeal = false`. Saklanıp beklemek can kazandırmaz. Yukarıdaki can/öldürme hesapları oyuncunun **tek** can kaynağını tanımlar.

### 2.4 Ayar Kolları (öncelik sırası)
1. Oyun çok sert gelirse önce `meleeKillBonusChance` ile `meleeKill*` miktarlarını artır. Silah düşüşlerine dokunma, yoksa kıtlık kaybolur.
2. Yeni oyuncu için ayar gerekiyorsa `lowHealthBonusChance` tek kaldıraçtır.
3. Seviyeye elle yerleştirilen can ve cephane paketleri (klasik Doom tarzı) ayrı bir ekonomi katmanıdır, [[WaveAndEncounterArchitecture]] ile birlikte planlanmalı.

---

## 3. MANYETİK VAKUM VE AKILLI TOPLAMA KURALLARI

1. **Geçici can ve israf önleme**
   - Normal küre eksik canı maksimuma kadar tamamlar. Toplama anında can zaten doluysa küre değerinin %40'ını geçici cana dönüştürür. `fullHealthOverhealRatio = 0` bu dönüşümü kapatır. `allowOverheal` açıkken küre tam değerini kullanır.
   - Başarılı yakın dövüş ve mermi savuşturmaları `PlayerParryController` üzerinden 8 can verir. Küre ve savuşturma için temel tavan 125'tir. Etkin tavan, maksimum can ile `StatId.OverhealCap` değerinin büyüğüdür.
   - Tavandaki oyuncuya küre çekilmez. Oyuncu uçuş sırasında tavana ulaşırsa küre tüketilmeden `Hovering` durumuna döner.
2. **Fırlatma ve Zemin Tespiti (Launch Arc):**
   - Düşman parçalandığında küre doğrudan düşmanın içinde kalmaz; yukarı ve hafif yatay bir yay çizerek fırlar, Raycast ile zemini bulur ve zemin üzerinde (0.55m) hover moduna geçer.
3. **Dinamik Vakum (Magnetic Acceleration):**
   - Can ve cephane için normal çekim yarıçapı 4,5 metredir. Ok paketi ve pompalı kutusunun görsel ölçeği toplama alanından bağımsızdır.
   - Oyuncu **Dash** atarken canın çekim yarıçapı 1,6 katına çıkar ve 7,2 metre olur. Cephanenin çekim yarıçapı değişmez.
4. **Görsel Ömür ve Yanıp Sönme (Telegraphing):**
   - Küreler sahnede 10 saniye kalır; savaş ortasında alınmazsa kaybolur.
   - Son 3 saniyede yanıp sönme frekansı artarak oyuncuyu uyarır.

---

## 4. BİLEŞENLER VE API SÖZLEŞMESİ

### `HealthOrb.cs`
- **Konum:** `Assets/_Project/Scripts/Combat/HealthOrb.cs`
- **Sorumluluk:** Havuzlanabilir varlık; fırlama, salınım, vakum takibi, can verme ve geri dönüş.
- **Görsel:** Projede harici prefab olmasa dahi URP Lit zümrüt emisyonlu küre modelini prosedürel olarak üretir.

### `HealthOrbManager.cs`
- **Konum:** `Assets/_Project/Scripts/Combat/HealthOrbManager.cs`
- **Sorumluluk:** Tekil havuz orkestratörü (`Instance`), dinamik dengeleme hesabı.
- **Metotlar:** `TryDropOrbs(position, tier, isCritical, isMelee)`, `SpawnOrb(position, amount)`.

### `EnemyHealthDropper.cs`
- **Konum:** `Assets/_Project/Scripts/Combat/EnemyHealthDropper.cs`
- **Sorumluluk:** Düşman prefablarına eklenen modüler tetikleyici. Düşman `Die()` içinde `TriggerDrop(isCritical, MeleeDamageScope.IsActive)` ile **tek kez** çağırır; `OnEnemyDeath`'e abone olmaz.

### `EnemyAmmoDropper.cs`
- **Konum:** `Assets/_Project/Scripts/Combat/EnemyAmmoDropper.cs`
- **Sorumluluk:** Cephane düşüşü. Silahla öldürmede şansa bağlıdır, infazda ortak bekleme süresine ve doluluğa bağlıdır. En düşük orandaki cephane türünü seçer.

### `MeleeDamageScope.cs`
- **Konum:** `Assets/_Project/Scripts/Core/MeleeDamageScope.cs`
- **Sorumluluk:** `IDamageable` imzasını değiştirmeden hasarın yakın dövüşten gelip gelmediğini bildiren sıfır GC statik bağlam. Yeni yakın dövüş silahları da `TakeDamage` çağrısını `Begin/End` (try/finally) arasına almalıdır.

---

## İlişkiler (Sinaptik Ağ Bağlantıları)
- [[CodebaseDependencyGraph]] ➔ `integrates_with_combat_graph`
- [[PlayerSubsystemArchitecture]] ➔ `feeds_player_health`
- [[EnemyAIAndCombatFeel]] ➔ `rewards_enemy_defeat`
- [[HitstopAndAudioFeedback]] ➔ `triggers_audio_and_popups`
