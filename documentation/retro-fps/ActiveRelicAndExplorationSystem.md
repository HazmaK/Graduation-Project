---
project: "retro-fps"
type: "GameMechanic"
tags:
  - project
  - memory
  - "retro-fps"
  - relics
  - exploration
  - tower
  - hud
---

# ActiveRelicAndExplorationSystem (Aktif Yadigâr ve Keşif Sistemi)

> [!abstract] FAZ A+B: AKTİF YADİGÂR VE KULE KEŞİF ÖDÜLLERİ
> Koşu başına tek aktif yadigâr (`ActiveRelicId`, `[F]` tuşu, öldürme/oda bazlı şarj) ile kule katlarındaki keşif ödüllerini (`BoneKeyPickup`, `RelicPedestalInteractable`, `LockedReliquaryInteractable`, `CursedReliquaryInteractable`) birleştiren sistem.

---

## 1. AKTİF YADİGÂR KATALOĞU (`RetroFPS.Relics`)
- **Tek Aktif Yuva:** Oyuncu koşu boyunca aynı anda tek aktif yadigâr taşır (`ActiveRelicId`); yeni bir yadigâr alındığında takas edilir.
- **Şarj & Kullanım:** `PlayerRelicController` (`Player.prefab` kökü) yadigâr kullanımını (`[F]`) ve şarj akışını yönetir; değişiklikler `RunEvents.OnActiveRelicChanged(id, currentCharge, maxCharge)` ve `RunEvents.OnActiveRelicUsed(id)` üzerinden yayınlanır.

| Yadigâr (`ActiveRelicId`) | Localization Anahtarı | Etki Özeti |
| :--- | :--- | :--- |
| `BellOfPenance` (1) | `hud.relic.bell_of_penance.*` | Yakındaki düşmanları sersemletir ve gard kırar |
| `BloodChalice` (2) | `hud.relic.blood_chalice.*` | Can/fazla can yakar, 4 sn sınırsız İrade verir |
| `CinderFlask` (3) | `hud.relic.cinder_flask.*` | Vurulunca süper patlayan kor çekirdeği atar |
| `PurgatoryMirror` (4) | `hud.relic.purgatory_mirror.*` | İlk darbeyi 3x yansıtır ve +1 İrade verir |
| `BoneMagnet` (5) | `hud.relic.bone_magnet.*` | Tüm küre ve cephaneyi çeker, +35 fazla can verir |

---

## 2. KULE KEŞİF NESNELERİ VE PREFABLAR
`RelicPrefabBuilder` (`RetroFPS/Build Relic & Exploration Prefabs`) tarafından `Assets/_Project/Prefabs/Relics/` altında 4 gotik prefab üretilir:

| Prefab | Bileşen (`RetroFPS.Run.Relics`) | Davranış / Kurulum |
| :--- | :--- | :--- |
| `Relic_Pedestal.prefab` | `RelicPedestalInteractable` | Taş kaide + parlayan küre, `SphereCollider` tetikleyici (`r=3.2`). Yadigâr alma/takas (`[E]`). |
| `Relic_LockedReliquary.prefab` | `LockedReliquaryInteractable` | Demir bantlı kasa + altın kilit amblemi (`r=3.2`). 1 Kemik Anahtarı ile açılır. |
| `Relic_CursedReliquary.prefab` | `CursedReliquaryInteractable` | Kızıl damarlı kemik sandık + kızıl nokta ışığı (`r=3.2`). Pusu düşmanları (`Enemy_Ghoul_Stalker`, `Enemy_FlyingEye_Watcher`) doğurabilir. |
| `Pickup_BoneKey.prefab` | `BoneKeyPickup` | Fildişi-altın anahtar (`r=1.2`, `GameLayers.Pickup` katmanı). `RunEvents.OnBoneKeysChanged` sayacını artırır. |

---

## 3. KULE MODÜL ÇAPALARI VE SAHNE BAĞLANTISI
- **Modül Çapaları (`TowerModule.ConfigureRelicAnchors`):**
  - Cephanelikte üç küçük mühimmat paketi bulunur. Bedava yadigâr verilmez. Yadigâr değişiminde eldeki şarj kaideye aktarılır.
  - TowerClearReward her ödülü ilgili savaşın bitiş olayına bağlar. İlk ana odada ikmal sandığı, ikinci odada yadigâr sandığı, son ana odada lanetli sandık zeminde belirir. Yan sınav bitince çıkışta tek Kemik Anahtar etkinleşir. Kullanılmayan anahtar koşuda saklanır.
  - İkmal sandığı 1 anahtar karşılığında 6 ruh cevheri, 10 fişek, 16 ok ve iki büyük can küresi sunar. Yadigâr sandığı aynı maliyetle 8 ruh cevheri ve bir yadigâr verir.
  - Lanetli sandık anahtar istemez. İki gulyabani ile bir uçan gözün elit sürümleri öldüğünde 14 ruh cevheri ve bir yadigâr verir.
  - Side_EmberVault içindeki BladeSecretWall kılıç sağ tık hamlesi veya havadan yere vuruşla kırılır. Köz çatlağı bulunan duvarın ardındaki sandık o zamana kadar devre dışıdır. Ücretsiz erzak 5 ruh cevheri, 3 fişek, 4 ok ve bir standart can küresidir. Etkileşim ve anahtar çekimi görüş hattı gerektirir.
- **Sahne & Yönetici Bağlantısı:** `TowerSceneBuilder.BuildScene()`, `RelicPrefabBuilder.BuildAll(false)` çağrısının ardından 4 prefabı yükleyip `TowerDirector.Configure(...)` üzerinden aktarır.

---

## 4. HUD VE YERELLEŞTİRME (`RetroFPS.UI.HUD`)
- **`ActiveRelicHudView` (`Scripts/UI/HUD/Views/ActiveRelicHudView.cs`):**
  - **Sıfır GC:** `HudNumberCache` + `char[]` tamponu, önceden önbelleklenen anahtar etiketleri (`0..16`) ve yalnızca istem/dil değişiminde güncellenen `StringBuilder` kullanır; `Update()` içinde tahsis yapmaz.
  - **Bileşenler:** `BottomLeft` içindeki `ActiveRelicPanel` (`RelicPlate` + `BoneKeyBadge`) ve `SafeArea` alt ortadaki `WorldPrompt` (`y=195`). `AbilityHudView.hookCell` dokunulmadan gizli kalır.
  - **Olaylar:** `RunEvents.OnActiveRelicChanged`, `OnActiveRelicUsed`, `OnBoneKeysChanged`, `OnWorldPromptChanged`, `OnRunChanged` ve `GameSettings.Changed`.
- **String Tablosu:** `CombatHudBuilder.PopulateStrings()` ve `StringTable_CombatHud_tr.asset` tüm TR/EN `hud.relic.*` ve `hud.prompt.*` anahtarlarını içerir. `CombatHudBuilder.EnsurePlayerHudWiring` `PlayerRelicController` bileşenini `Player.prefab` köküne ekler.

---

## İlişkiler (Sinaptik Ağ Bağlantıları)
- [[TowerProceduralSystem]] ➔ `spawns_exploration_anchors_in` (`TowerModule`, `TowerDirector`)
- [[CombatHudArchitecture]] ➔ `displays_in` (`ActiveRelicHudView`)
- [[CurseBlessingCards]] ➔ `complements_run_build_with` (`ActiveRelicId`)
- [[ProjectFileMap]] ➔ `documented_in`
