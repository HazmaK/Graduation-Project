#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using RetroFPS.Combat;
using RetroFPS.Meta;
using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Run.Labyrinth;
using RetroFPS.Run.Meta;
using RetroFPS.Run.Tower;
using RetroFPS.Stats;
using RetroFPS.Weapons;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace RetroFPS.Dev
{
    /// <summary>Enemy types supported by the Dev Panel spawner.</summary>
    public enum DevEnemyKind
    {
        Ghoul = 0,
        FlyingEye = 1,
        Penitent = 2
    }

    /// <summary>Discovered teleport destination inside the active scene.</summary>
    public readonly struct DevTeleportTarget
    {
        public readonly string Label;
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;

        public DevTeleportTarget(string label, Vector3 position, Quaternion rotation)
        {
            Label = label;
            Position = position;
            Rotation = rotation;
        }
    }

    /// <summary>
    /// Stateless/testable gameplay action layer invoked by the F9 Developer Panel.
    /// Completely compiled out of Release builds.
    /// </summary>
    public static class DevPanelActions
    {
        private const string CardCatalogAssetPath = "Assets/_Project/Data/Araf/Cards/CardCatalog_Default.asset";
        private const string GhoulPrefabPath = "Assets/_Project/Prefabs/Enemies/Enemy_Ghoul_Stalker.prefab";
        private const string FlyingEyePrefabPath = "Assets/_Project/Prefabs/Enemies/Enemy_FlyingEye_Watcher.prefab";
        private const string PenitentPrefabPath = "Assets/_Project/Prefabs/Enemies/Enemy_Penitent_Kefaretci.prefab";

        private static readonly RaycastHit[] GroundProbeHits = new RaycastHit[8];
        private static CardCatalog _cachedCatalog;
        private static GameObject _cachedGhoulPrefab;
        private static GameObject _cachedEyePrefab;
        private static GameObject _cachedPenitentPrefab;

        // ------------------------------------------------------------------
        // PLAYER ACTIONS
        // ------------------------------------------------------------------

        public static string HealPlayer(float amount, bool allowOverheal = false, float overhealCap = 175f)
        {
            PlayerHealth health = UnityEngine.Object.FindAnyObjectByType<PlayerHealth>();
            if (health == null) return "Oyuncu (PlayerHealth) bulunamadı.";
            if (health.IsDead) return "Oyuncu ölü — önce 'Dirilt (Revive)' kullan.";

            bool healed = health.DevHeal(amount, allowOverheal, overhealCap);
            return healed
                ? $"Can yenilendi: {health.CurrentHealth:0}/{health.MaxHealth:0} HP"
                : $"Can zaten tavanda ({health.CurrentHealth:0}/{health.MaxHealth:0} HP).";
        }

        public static string FullHealPlayer()
        {
            PlayerHealth health = UnityEngine.Object.FindAnyObjectByType<PlayerHealth>();
            if (health == null) return "Oyuncu (PlayerHealth) bulunamadı.";
            if (health.IsDead) return "Oyuncu ölü — önce 'Dirilt (Revive)' kullan.";

            health.DevHeal(9999f, allowOverheal: false);
            return $"Can fullendi: {health.CurrentHealth:0}/{health.MaxHealth:0} HP";
        }

        public static string DamagePlayer(float amount, bool bypassGodMode = false)
        {
            PlayerHealth health = UnityEngine.Object.FindAnyObjectByType<PlayerHealth>();
            if (health == null) return "Oyuncu (PlayerHealth) bulunamadı.";
            if (health.IsDead) return "Oyuncu zaten ölü.";

            health.DevApplyDamage(amount, bypassGodMode);
            return health.IsDead
                ? "Oyuncu öldürüldü."
                : $"Hasar uygulandı (-{amount:0}): {health.CurrentHealth:0}/{health.MaxHealth:0} HP";
        }

        public static string RevivePlayer()
        {
            PlayerHealth health = UnityEngine.Object.FindAnyObjectByType<PlayerHealth>();
            if (health == null) return "Oyuncu (PlayerHealth) bulunamadı.";
            health.Revive(health.transform.position, health.transform.rotation);
            return $"Oyuncu diriltildi ({health.CurrentHealth:0}/{health.MaxHealth:0} HP).";
        }

        public static string RefillAmmo()
        {
            PlayerAmmoInventory ammo = UnityEngine.Object.FindAnyObjectByType<PlayerAmmoInventory>();
            if (ammo == null) return "PlayerAmmoInventory bulunamadı.";

            ammo.AddAmmo(AmmoType.Bolts, ammo.MaxBolts);
            ammo.AddAmmo(AmmoType.Shells, ammo.MaxShells);
            return $"Cephane dolduruldu (Bolts: {ammo.CurrentBolts}/{ammo.MaxBolts}, Shells: {ammo.CurrentShells}/{ammo.MaxShells}).";
        }

        public static string ApplySpeedMultiplier(float multiplier)
        {
            multiplier = Mathf.Clamp(multiplier, 0.5f, 3f);
            DevCheatsState.SpeedMultiplier = multiplier;

            StatSheet sheet = PlayerStats.Current;
            if (sheet != null)
            {
                sheet.BeginBatch();
                try
                {
                    sheet.RemoveSource(DevCheatsState.DevStatSourceId);
                    if (!Mathf.Approximately(multiplier, 1f))
                    {
                        sheet.Add(DevCheatsState.DevStatSourceId,
                            new StatModifier(StatId.MoveSpeed, StatOp.Multiply, multiplier));
                    }
                }
                finally
                {
                    sheet.EndBatch();
                }
            }

            return $"Hareket hızı: {multiplier:0.0}x";
        }

        public static string SetTimeScale(float scale, DevPanelPauseOverlay overlay)
        {
            DevCheatsState.TimeScaleOverride = Mathf.Clamp(scale, 0.05f, 4f);
            if (overlay != null && overlay.IsActive)
            {
                overlay.ApplyEnvironmentState();
            }
            else
            {
                Time.timeScale = DevCheatsState.TimeScaleOverride;
            }
            return $"Zaman hızı: {DevCheatsState.TimeScaleOverride:0.00}x";
        }

        public static string ResetAllCheats(DevPanelPauseOverlay overlay)
        {
            bool wasOpen = DevCheatsState.IsPanelOpen;
            DevCheatsState.ResetAll();
            DevCheatsState.IsPanelOpen = wasOpen;
            ApplySpeedMultiplier(1f);
            if (overlay != null && overlay.IsActive)
            {
                overlay.ApplyEnvironmentState();
            }
            return "Tüm hile bayrakları sıfırlandı.";
        }

        // ------------------------------------------------------------------
        // CARDS ACTIONS
        // ------------------------------------------------------------------

        public static CardCatalog ResolveCardCatalog()
        {
            if (_cachedCatalog != null) return _cachedCatalog;

            if (ArafLabyrinthDirector.Active != null && ArafLabyrinthDirector.Active.DevCardCatalog != null)
            {
                _cachedCatalog = ArafLabyrinthDirector.Active.DevCardCatalog;
                return _cachedCatalog;
            }

#if UNITY_EDITOR
            _cachedCatalog = AssetDatabase.LoadAssetAtPath<CardCatalog>(CardCatalogAssetPath);
            if (_cachedCatalog != null) return _cachedCatalog;
#endif
            return null;
        }

        public static string AddCard(CurseBlessingDefinition card)
        {
            if (card == null) return "Geçersiz kart.";
            if (RunEvents.CurrentRun == null) return "Aktif koşu (RunDirector) yok — oyun sahnesinde dene.";
            if (RunEvents.CurrentRun.Cards.Has(card)) return $"Kart zaten mevcut: {card.Id}";
            if (RunEvents.CurrentRun.Cards.Count >= CardInventory.MaxCards)
                return $"Kart limiti dolu ({CardInventory.MaxCards}/{CardInventory.MaxCards}).";

            bool ok = RunEvents.DevAcquireCard(card);
            return ok
                ? $"Kart eklendi: {card.Id} ({RunEvents.CurrentRun.Cards.Count}/{CardInventory.MaxCards})"
                : $"Kart eklenemedi: {card.Id}";
        }

        public static string RemoveCardAt(int index)
        {
            RunState run = RunEvents.CurrentRun;
            if (run == null) return "Aktif koşu yok.";
            if (index < 0 || index >= run.Cards.Count) return "Geçersiz kart indeksi.";

            string id = run.Cards.Get(index).Id;
            if (run.Cards.DevRemoveAt(index))
            {
                RunEvents.DevNotifyCardsReset();
                return $"Kart kaldırıldı: {id}";
            }
            return "Kart kaldırılamadı.";
        }

        public static string ClearAllCards()
        {
            RunState run = RunEvents.CurrentRun;
            if (run == null) return "Aktif koşu yok.";
            if (run.Cards.Count == 0) return "Zaten hiç kart yok.";

            run.Cards.DevClearAll();
            RunEvents.DevNotifyCardsReset();
            return "Tüm kartlar temizlendi.";
        }

        public static string AddRerolls(int amount)
        {
            RunState run = RunEvents.CurrentRun;
            if (run == null) return "Aktif koşu yok.";
            run.DevAddRerolls(amount);
            return $"+{amount} Reroll eklendi (Toplam: {run.RerollsRemaining}).";
        }

        public static string OpenDevCardOffer(DevPanelPauseOverlay overlay)
        {
            RunState run = RunEvents.CurrentRun;
            if (run == null) return "Aktif koşu yok.";
            if (RunEvents.IsCardOfferOpen) return "Kart teklifi zaten açık.";

            CardCatalog catalog = ResolveCardCatalog();
            if (catalog == null) return "CardCatalog bulunamadı.";

            CardRarityMultipliers rarity = CardRarityMultipliers.One;
            if (!run.CardOffers.TryRollTower(catalog, run.Cards, in rarity, out CardOffer offer))
            {
                return "Sunulacak uygun kart kalmadı.";
            }

            // Close Dev Panel first so CardOfferView cleanly owns the exclusive pause gate.
            overlay?.Close();

            RunEvents.RaiseCardOfferOpened(offer, (out CardOffer next) =>
                run.CardOffers.TryReroll(catalog, run.Cards, in rarity, out next));

            return $"Kart teklifi açıldı ({offer.Count} seçenek).";
        }

        // ------------------------------------------------------------------
        // ENEMY & ENCOUNTER ACTIONS
        // ------------------------------------------------------------------

        public static GameObject ResolveEnemyPrefab(DevEnemyKind kind)
        {
            switch (kind)
            {
                case DevEnemyKind.Ghoul:
                    if (_cachedGhoulPrefab != null) return _cachedGhoulPrefab;
#if UNITY_EDITOR
                    _cachedGhoulPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GhoulPrefabPath);
#endif
                    return _cachedGhoulPrefab;

                case DevEnemyKind.FlyingEye:
                    if (_cachedEyePrefab != null) return _cachedEyePrefab;
#if UNITY_EDITOR
                    _cachedEyePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FlyingEyePrefabPath);
#endif
                    return _cachedEyePrefab;

                case DevEnemyKind.Penitent:
                    if (_cachedPenitentPrefab != null) return _cachedPenitentPrefab;
#if UNITY_EDITOR
                    _cachedPenitentPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PenitentPrefabPath);
#endif
                    return _cachedPenitentPrefab;

                default:
                    return null;
            }
        }

        public static string SpawnEnemy(DevEnemyKind kind, int count = 1)
        {
            GameObject prefab = ResolveEnemyPrefab(kind);
            if (prefab == null) return $"Prefab bulunamadı: {kind}";

            PlayerMovement player = UnityEngine.Object.FindAnyObjectByType<PlayerMovement>();
            if (player == null) return "Oyuncu bulunamadı.";

            Camera cam = Camera.main;
            Vector3 forward = cam != null ? cam.transform.forward : player.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = player.transform.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            int spawned = 0;
            for (int i = 0; i < count; i++)
            {
                float lateralOffset = count > 1 ? (i - (count - 1) * 0.5f) * 2.2f : 0f;
                Vector3 candidate = player.transform.position + forward * 5.5f + right * lateralOffset;

                if (kind == DevEnemyKind.FlyingEye)
                {
                    candidate.y = player.transform.position.y + 2.4f;
                }
                else
                {
                    candidate.y = SampleGroundY(candidate, player.transform.position.y);
                }

                Quaternion rot = Quaternion.LookRotation(-forward, Vector3.up);
                GameObject instance = UnityEngine.Object.Instantiate(prefab, candidate, rot);
                IEncounterEnemy enemy = instance.GetComponent<IEncounterEnemy>();
                enemy?.OnSpawnFromDirector(candidate, rot);
                spawned++;
            }

            return $"{spawned}x {kind} spawn edildi.";
        }

        /// <summary>
        /// Kills only currently spawned, active normal enemies in the scene (Ghoul, Flying Eye, Penitent, etc.).
        /// Excludes bosses (<see cref="JudgeBossAI"/>) and inactive/unspawned enemies.
        /// </summary>
        public static string KillAllEnemies()
        {
            int killed = 0;

            MonoBehaviour[] allBehaviours = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude);
            for (int i = 0; i < allBehaviours.Length; i++)
            {
                MonoBehaviour behaviour = allBehaviours[i];
                if (behaviour == null || !behaviour.isActiveAndEnabled) continue;
                if (behaviour is JudgeBossAI) continue;
                if (!(behaviour is IEncounterEnemy enemy) || !enemy.IsAlive) continue;

                GameObject go = enemy.EnemyGameObject;
                if (go == null || !go.activeInHierarchy) continue;
                if (go.GetComponent<JudgeBossAI>() != null) continue;

                if (behaviour is PenitentAI penitent)
                {
                    penitent.DevForceKill();
                    killed++;
                    continue;
                }

                IDamageable damageable = go.GetComponent<IDamageable>();
                if (damageable != null)
                {
                    Vector3 backDir = enemy.EnemyTransform != null ? -enemy.EnemyTransform.forward : Vector3.up;
                    Vector3 pos = enemy.EnemyTransform != null ? enemy.EnemyTransform.position + backDir : Vector3.zero;
                    damageable.TakeDamage(99999f, pos, backDir, true);
                    killed++;
                }
            }

            return killed > 0
                ? $"{killed} normal düşman öldürüldü (bosslar ve spawn olmamışlar korundu)."
                : "Öldürülecek aktif/spawn olmuş normal düşman bulunamadı.";
        }

        /// <summary>
        /// Kills the active floor boss (<see cref="JudgeBossAI"/>) cleanly.
        /// </summary>
        public static string KillFloorBoss()
        {
            int killed = 0;
            JudgeBossAI[] bosses = UnityEngine.Object.FindObjectsByType<JudgeBossAI>(FindObjectsInactive.Exclude);
            for (int i = 0; i < bosses.Length; i++)
            {
                JudgeBossAI boss = bosses[i];
                if (boss != null && boss.isActiveAndEnabled && boss.gameObject.activeInHierarchy && boss.IsAlive)
                {
                    boss.DevForceKill();
                    killed++;
                }
            }

            return killed > 0
                ? "Kat bossu (The Judge) öldürüldü."
                : "Öldürülecek aktif kat bossu bulunamadı.";
        }

        public static string StunAllEnemies(float duration = 5f)
        {
            int stunned = 0;
            MonoBehaviour[] allBehaviours = UnityEngine.Object.FindObjectsByType<MonoBehaviour>();
            for (int i = 0; i < allBehaviours.Length; i++)
            {
                if (allBehaviours[i] is IStunnable stunnable && allBehaviours[i] is IEncounterEnemy enemy && enemy.IsAlive)
                {
                    stunnable.Stun(duration, Vector3.zero);
                    stunned++;
                }
            }
            return stunned > 0
                ? $"{stunned} düşman {duration:0}s sersemletildi."
                : "Sersemletilecek aktif düşman yok.";
        }

        public static string SkipActiveWave()
        {
            WaveSpawnDirector director = WaveSpawnDirector.ActiveDirector;
            if (director == null) return "Aktif WaveSpawnDirector yok.";
            director.DebugSkipToNextWave();
            return "Aktif dalga atlandı.";
        }

        public static string StartNearestEncounter()
        {
            WaveSpawnDirector director = WaveSpawnDirector.ActiveDirector ?? UnityEngine.Object.FindAnyObjectByType<WaveSpawnDirector>();
            if (director == null) return "Sahnede WaveSpawnDirector yok.";
            director.StartEncounter();
            return $"Encounter başlatıldı: {director.gameObject.name}";
        }

        public static int CountAliveEnemies()
        {
            int count = 0;
            MonoBehaviour[] all = UnityEngine.Object.FindObjectsByType<MonoBehaviour>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is IEncounterEnemy enemy && enemy.IsAlive)
                {
                    count++;
                }
            }
            return count;
        }

        // ------------------------------------------------------------------
        // TELEPORT & RUN FLOW ACTIONS
        // ------------------------------------------------------------------

        public static string TeleportPlayerTo(Vector3 position, Quaternion rotation, string label)
        {
            PlayerMovement movement = UnityEngine.Object.FindAnyObjectByType<PlayerMovement>();
            if (movement == null) return "Oyuncu (PlayerMovement) bulunamadı.";

            movement.TeleportTo(position, rotation);
            return $"Işınlandı -> {label}";
        }

        public static string TeleportToBoss()
        {
            BossEncounter encounter = UnityEngine.Object.FindAnyObjectByType<BossEncounter>();
            if (encounter != null && encounter.DevRetryCheckpoint != null)
            {
                Transform cp = encounter.DevRetryCheckpoint;
                return TeleportPlayerTo(cp.position, Quaternion.Euler(0f, cp.eulerAngles.y, 0f), "Judge Boss Arenası");
            }

            JudgeBossAI boss = UnityEngine.Object.FindAnyObjectByType<JudgeBossAI>();
            if (boss != null)
            {
                Vector3 targetPos = boss.transform.position - boss.transform.forward * 14f;
                targetPos.y = SampleGroundY(targetPos, boss.transform.position.y);
                Quaternion rot = Quaternion.LookRotation(boss.transform.position - targetPos, Vector3.up);
                return TeleportPlayerTo(targetPos, Quaternion.Euler(0f, rot.eulerAngles.y, 0f), "Judge Boss");
            }

            return "Sahnede BossEncounter veya JudgeBossAI bulunamadı.";
        }

        public static string ForceStartBoss()
        {
            BossEncounter encounter = UnityEngine.Object.FindAnyObjectByType<BossEncounter>();
            if (encounter == null) return "BossEncounter bulunamadı.";
            encounter.DevForceBegin();
            return "Judge Boss savaşı başlatıldı.";
        }

        public static string ResetBoss()
        {
            BossEncounter encounter = UnityEngine.Object.FindAnyObjectByType<BossEncounter>();
            if (encounter == null) return "BossEncounter bulunamadı.";
            encounter.DevResetEncounter();
            return "Judge Boss sıfırlandı.";
        }

        public static void CollectRoomCheckpoints(List<DevTeleportTarget> results)
        {
            results.Clear();
            EncounterArea[] areas = UnityEngine.Object.FindObjectsByType<EncounterArea>();
            Array.Sort(areas, (a, b) => string.Compare(a.gameObject.name, b.gameObject.name, StringComparison.Ordinal));
            for (int i = 0; i < areas.Length; i++)
            {
                EncounterArea area = areas[i];
                if (area == null) continue;
                Transform cp = area.transform.Find("RetryCheckpoint");
                Transform target = cp != null ? cp : area.transform;
                results.Add(new DevTeleportTarget(
                    area.gameObject.name,
                    target.position + Vector3.up * 0.2f,
                    Quaternion.Euler(0f, target.eulerAngles.y, 0f)));
            }
        }

        public static string TeleportToKefaretAltar()
        {
            KefaretAltarInteractable altar = UnityEngine.Object.FindAnyObjectByType<KefaretAltarInteractable>();
            if (altar == null) return "Sahnede Kefaret Sunağı bulunamadı.";
            Vector3 pos = altar.transform.position - altar.transform.forward * 2.5f + Vector3.up * 0.2f;
            Quaternion rot = Quaternion.LookRotation(altar.transform.position - pos, Vector3.up);
            return TeleportPlayerTo(pos, Quaternion.Euler(0f, rot.eulerAngles.y, 0f), "Kefaret Sunağı");
        }

        public static string OpenKefaretAltarModal(DevPanelPauseOverlay overlay)
        {
            overlay?.Close();
            RunEvents.RaiseAltarModalOpened();
            return "Kefaret Sunağı menüsü açıldı.";
        }

        /// <summary>Teleports the player in front of an active Purification Shrine in the scene (prefers unspent shrines).</summary>
        public static string TeleportToPurificationShrine()
        {
            PurificationShrineInteractable[] shrines =
                UnityEngine.Object.FindObjectsByType<PurificationShrineInteractable>(FindObjectsInactive.Exclude);
            if (shrines == null || shrines.Length == 0)
                return "Sahnede Arındırma Sunağı bulunamadı.";

            PurificationShrineInteractable target = null;
            for (int i = 0; i < shrines.Length; i++)
            {
                PurificationShrineInteractable candidate = shrines[i];
                if (candidate == null) continue;
                if (target == null || (target.IsSpent && !candidate.IsSpent))
                {
                    target = candidate;
                    if (!target.IsSpent) break;
                }
            }

            if (target == null)
                return "Sahnede Arındırma Sunağı bulunamadı.";

            Vector3 origin = target.transform.position;
            Vector3 offsetDir = FindClearHorizontalDirection(origin, -target.transform.forward, 2.5f);
            Vector3 pos = origin + offsetDir * 2.5f;
            pos.y = SampleGroundY(pos, origin.y + 0.2f);
            Vector3 lookDir = origin - pos;
            lookDir.y = 0f;
            Quaternion rot = lookDir.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(lookDir, Vector3.up)
                : Quaternion.identity;

            string label = target.IsSpent ? "Arındırma Sunağı (Kullanılmış)" : "Arındırma Sunağı";
            return TeleportPlayerTo(pos, Quaternion.Euler(0f, rot.eulerAngles.y, 0f), label);
        }

        public static string EnterAraf(DevPanelPauseOverlay overlay)
        {
            RunDirector director = UnityEngine.Object.FindAnyObjectByType<RunDirector>();
            if (director == null) return "RunDirector bulunamadı.";
            if (director.Phase != RunPhase.Tower) return $"Zaten Tower evresinde değil ({director.Phase}).";

            overlay?.Close();
            bool ok = director.DevForceEnterAraf();
            return ok ? "Araf geçişi başlatıldı..." : "Araf'a girilemedi.";
        }

        public static string CompleteArafSeals()
        {
            if (ArafLabyrinthDirector.Active == null) return "Aktif ArafLabyrinthDirector yok.";
            ArafLabyrinthDirector.Active.DevCompleteAllSealsAndOpenPortal();
            return $"Tüm Araf mühürleri tamamlandı ({ArafLabyrinthDirector.Active.SealsCollected}/{ArafLabyrinthDirector.Active.SealsTotal}), portal açıldı.";
        }

        public static string EscapeAraf(DevPanelPauseOverlay overlay)
        {
            RunDirector director = UnityEngine.Object.FindAnyObjectByType<RunDirector>();
            if (director == null) return "RunDirector bulunamadı.";
            if (director.Phase != RunPhase.InAraf) return $"Araf içinde değil ({director.Phase}).";

            overlay?.Close();
            RunEvents.RaiseEscapePortalReached();
            return "Araf'tan kaçış tetiklendi...";
        }

        public static string RestartRun(DevPanelPauseOverlay overlay)
        {
            overlay?.Close();
            RunDirector director = UnityEngine.Object.FindAnyObjectByType<RunDirector>();
            if (director != null)
            {
                if (director.Phase == RunPhase.TrueDeath)
                {
                    director.RestartRun();
                    return "Koşu yeniden başlatılıyor...";
                }
                if (director.CanRestartRunFromPause)
                {
                    _ = director.RestartRunFromPause();
                    return "Yeni koşu başlatılıyor...";
                }
            }

            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return "Aktif sahne yeniden yükleniyor...";
        }

        /// <summary>Regenerates the active procedural Tower floor with the next seed offset.</summary>
        public static string RegenerateTowerFloor()
        {
            TowerDirector tower = UnityEngine.Object.FindAnyObjectByType<TowerDirector>();
            if (tower == null) return "Bu sahnede TowerDirector bulunamadı (ProceduralTower sahnesinde dene).";

            if (!tower.DevRegenerateCurrentFloor())
                return "Kule katı yeniden üretilemedi.";

            int floor = tower.CurrentFloorIndex + 1;
            int seed = tower.CurrentLayout != null ? tower.CurrentLayout.Seed : 0;
            return $"Kule katı yeniden üretildi (Kat {floor}, Seed: {seed}).";
        }

        /// <summary>Teleports the player directly to the procedural Tower floor boss room.</summary>
        public static string TeleportToTowerBoss()
        {
            TowerDirector tower = UnityEngine.Object.FindAnyObjectByType<TowerDirector>();
            if (tower == null) return "Bu sahnede TowerDirector bulunamadı (ProceduralTower sahnesinde dene).";

            return tower.DevTeleportToBossRoom()
                ? "Kule Boss odasına ışınlandı."
                : "Kule Boss odasına ışınlanamadı (kat henüz üretilmemiş olabilir).";
        }

        // ------------------------------------------------------------------
        // META & SHARDS ACTIONS
        // ------------------------------------------------------------------

        public static string AddSoulShards(int amount)
        {
            MetaRuntime.DevAddShards(amount);
            return $"+{amount} Soul Shards eklendi (Toplam: {MetaRuntime.Profile.SoulShards}).";
        }

        public static string MaxAllMetaUpgrades()
        {
            MetaRuntime.Profile.DevMaxAllUpgrades();
            MetaRuntime.Save();
            SyncMetaToActiveRun();
            return "Tüm Meta yükseltmeleri Max seviyeye (Lv3) çıkarıldı.";
        }

        public static string UnlockAllMetaCards()
        {
            MetaRuntime.Profile.DevUnlockAllCards();
            MetaRuntime.Save();
            return "Tüm kilitli mekanik/relic kartlar açıldı.";
        }

        public static string UnlockAllWeaponRunes()
        {
            MetaRuntime.Profile.DevUnlockAllRunes();
            MetaRuntime.Save();
            return "Tüm 6 silah rünü açıldı.";
        }

        public static string EquipWeaponRune(int weaponSlotIndex, WeaponRuneId rune)
        {
            if (rune != WeaponRuneId.None && !MetaRuntime.Profile.IsRuneUnlocked(rune))
            {
                MetaRuntime.Profile.DevUnlockAllRunes();
            }
            bool ok = MetaRuntime.TryEquipRune(weaponSlotIndex, rune);
            return ok
                ? $"Slot {weaponSlotIndex} rünü kuşandı: {rune}"
                : $"Rün kuşanılamadı: {rune}";
        }

        public static string ResetMetaProfile()
        {
            MetaRuntime.DevResetProfile();
            SyncMetaToActiveRun();
            return "Meta profili sıfırlandı.";
        }

        private static void SyncMetaToActiveRun()
        {
            RunState run = RunEvents.CurrentRun;
            if (run == null) return;
            MetaProfileData profile = MetaRuntime.Profile;
            profile.ApplyStatModifiers(run.Stats);
            run.ConfigureMeta(Mathf.Max(run.RerollsRemaining, profile.RerollsPerRun), profile.CardChoiceCount);
        }

        private static Vector3 FindClearHorizontalDirection(Vector3 origin, Vector3 preferredDir, float distance)
        {
            Vector3 fwd = preferredDir;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.back;
            fwd.Normalize();

            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
            Vector3 probeStart = origin + Vector3.up * 1.0f;
            float probeDist = distance + 0.35f;

            if (IsDirectionClear(probeStart, fwd, probeDist)) return fwd;
            if (IsDirectionClear(probeStart, -fwd, probeDist)) return -fwd;
            if (IsDirectionClear(probeStart, right, probeDist)) return right;
            if (IsDirectionClear(probeStart, -right, probeDist)) return -right;
            return fwd;
        }

        private static bool IsDirectionClear(Vector3 origin, Vector3 direction, float distance)
        {
            int hits = Physics.RaycastNonAlloc(
                origin,
                direction,
                GroundProbeHits,
                distance,
                GameLayers.GroundMask,
                QueryTriggerInteraction.Ignore);
            return hits == 0;
        }

        private static float SampleGroundY(Vector3 position, float fallbackY)
        {
            int hits = Physics.RaycastNonAlloc(
                new Vector3(position.x, position.y + 3f, position.z),
                Vector3.down,
                GroundProbeHits,
                20f,
                GameLayers.GroundMask,
                QueryTriggerInteraction.Ignore);

            float bestY = fallbackY;
            float bestDist = float.PositiveInfinity;
            for (int i = 0; i < hits; i++)
            {
                if (GroundProbeHits[i].distance < bestDist)
                {
                    bestDist = GroundProbeHits[i].distance;
                    bestY = GroundProbeHits[i].point.y + 0.1f;
                }
            }
            return bestY;
        }
    }
}
#endif
