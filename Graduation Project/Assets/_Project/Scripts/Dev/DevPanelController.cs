#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using RetroFPS.Meta;
using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Run.Labyrinth;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RetroFPS.Dev
{
    /// <summary>
    /// Auto-bootstrapped F9 Developer Panel controller and 1080p-scaled IMGUI view.
    /// Completely compiled out of Release builds and requires zero scene or prefab wiring.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DevPanelController : MonoBehaviour
    {
        private const float RefWidth = 1920f;
        private const float RefHeight = 1080f;
        private const float PanelWidth = 980f;
        private const float PanelHeight = 660f;

        private static readonly string[] TabNames =
        {
            "1. Oyuncu",
            "2. Kartlar",
            "3. Düşmanlar",
            "4. Işınlan & Akış",
            "5. Puan & Meta"
        };

        private static DevPanelController _instance;

        private readonly DevPanelPauseOverlay _pauseOverlay = new DevPanelPauseOverlay();
        private readonly List<DevTeleportTarget> _roomCheckpoints = new List<DevTeleportTarget>(8);

        private int _activeTab;
        private Vector2 _cardScroll;
        private Vector2 _activeCardsScroll;
        private Vector2 _teleportScroll;
        private string _cardFilter = string.Empty;
        private string _statusMessage = "Hazır. F9 ile aç/kapat.";
        private bool _confirmMetaReset;

        private bool _stylesReady;
        private Texture2D _bgTex;
        private Texture2D _headerTex;
        private Texture2D _sectionTex;
        private Texture2D _btnTex;
        private Texture2D _btnActiveTex;
        private Texture2D _dangerBtnTex;
        private GUIStyle _windowStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _sectionStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _mutedStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _activeButtonStyle;
        private GUIStyle _dangerButtonStyle;
        private GUIStyle _statusStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (_instance != null) return;
            GameObject host = new GameObject("[DevPanel_F9]");
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<DevPanelController>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (_pauseOverlay.IsActive)
            {
                _pauseOverlay.Close();
            }
        }

        private void OnDestroy()
        {
            if (_pauseOverlay.IsActive)
            {
                _pauseOverlay.Close();
            }
            if (_instance == this) _instance = null;
            DestroyTexture(ref _bgTex);
            DestroyTexture(ref _headerTex);
            DestroyTexture(ref _sectionTex);
            DestroyTexture(ref _btnTex);
            DestroyTexture(ref _btnActiveTex);
            DestroyTexture(ref _dangerBtnTex);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single && _pauseOverlay.IsActive)
            {
                _pauseOverlay.Close();
            }
            _confirmMetaReset = false;
            DevPanelActions.CollectRoomCheckpoints(_roomCheckpoints);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.f9Key.wasPressedThisFrame)
            {
                TogglePanel();
                return;
            }

            if (_pauseOverlay.IsActive && kb.escapeKey.wasPressedThisFrame)
            {
                ClosePanel();
            }
        }

        private void TogglePanel()
        {
            if (_pauseOverlay.IsActive) ClosePanel();
            else OpenPanel();
        }

        private void OpenPanel()
        {
            _confirmMetaReset = false;
            DevPanelActions.CollectRoomCheckpoints(_roomCheckpoints);
            _pauseOverlay.Open();
        }

        private void ClosePanel()
        {
            _confirmMetaReset = false;
            _pauseOverlay.Close();
        }

        private void OnGUI()
        {
            if (!_pauseOverlay.IsActive) return;

            EnsureStyles();

            Matrix4x4 prevMatrix = GUI.matrix;
            int prevDepth = GUI.depth;
            GUI.depth = -250;

            float scaleX = Screen.width / RefWidth;
            float scaleY = Screen.height / RefHeight;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scaleX, scaleY, 1f));

            float x = (RefWidth - PanelWidth) * 0.5f;
            float y = (RefHeight - PanelHeight) * 0.5f;
            Rect panelRect = new Rect(x, y, PanelWidth, PanelHeight);

            GUI.Box(panelRect, GUIContent.none, _windowStyle);

            GUILayout.BeginArea(new Rect(x + 14f, y + 12f, PanelWidth - 28f, PanelHeight - 24f));
            DrawHeader();
            GUILayout.Space(8f);
            DrawTabBar();
            GUILayout.Space(8f);

            switch (_activeTab)
            {
                case 0: DrawPlayerTab(); break;
                case 1: DrawCardsTab(); break;
                case 2: DrawEnemiesTab(); break;
                case 3: DrawTeleportAndRunTab(); break;
                case 4: DrawMetaTab(); break;
            }

            GUILayout.FlexibleSpace();
            DrawStatusBar();
            GUILayout.EndArea();

            GUI.depth = prevDepth;
            GUI.matrix = prevMatrix;
        }

        private void DrawHeader()
        {
            GUILayout.BeginHorizontal(_headerStyle);
            GUILayout.Label("PURGATOR // DEV PANEL [F9]", _titleStyle, GUILayout.Width(310f));

            // Compact live telemetry
            PlayerHealth health = FindAnyObjectByType<PlayerHealth>();
            RunState run = RunEvents.CurrentRun;
            string hpStr = health != null ? $"{health.CurrentHealth:0}/{health.MaxHealth:0}" : "-";
            string phaseStr = run != null ? run.Phase.ToString() : SceneManager.GetActiveScene().name;
            int cardCount = run != null ? run.Cards.Count : 0;
            int shards = MetaRuntime.Profile.SoulShards;

            GUILayout.Label($"HP: {hpStr}  |  Evre: {phaseStr}  |  Kart: {cardCount}  |  Shards: {shards}",
                _mutedStyle, GUILayout.ExpandWidth(true));

            bool prevFreeze = DevCheatsState.FreezeTimeWhenOpen;
            string freezeLabel = prevFreeze ? "Freeze: AÇIK" : "Freeze: KAPALI";
            if (GUILayout.Button(freezeLabel, prevFreeze ? _activeButtonStyle : _buttonStyle, GUILayout.Width(120f), GUILayout.Height(28f)))
            {
                DevCheatsState.FreezeTimeWhenOpen = !prevFreeze;
                _pauseOverlay.ApplyEnvironmentState();
                _statusMessage = DevCheatsState.FreezeTimeWhenOpen ? "Zaman donduruldu." : "Oyun canlı akıyor.";
            }

            if (GUILayout.Button("Kapat [ESC]", _dangerButtonStyle, GUILayout.Width(105f), GUILayout.Height(28f)))
            {
                ClosePanel();
            }
            GUILayout.EndHorizontal();
        }

        private void DrawTabBar()
        {
            GUILayout.BeginHorizontal();
            for (int i = 0; i < TabNames.Length; i++)
            {
                GUIStyle style = _activeTab == i ? _activeButtonStyle : _buttonStyle;
                if (GUILayout.Button(TabNames[i], style, GUILayout.Height(34f)))
                {
                    _activeTab = i;
                    _confirmMetaReset = false;
                    if (_activeTab == 3)
                    {
                        DevPanelActions.CollectRoomCheckpoints(_roomCheckpoints);
                    }
                }
            }
            GUILayout.EndHorizontal();
        }

        // ------------------------------------------------------------------
        // TAB 1: PLAYER
        // ------------------------------------------------------------------

        private void DrawPlayerTab()
        {
            GUILayout.BeginVertical(_sectionStyle);
            GUILayout.Label("Hile Bayrakları (Toggles)", _labelStyle);
            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            DrawToggleButton("Ölümsüzlük (God Mode)", DevCheatsState.GodMode, v =>
            {
                DevCheatsState.GodMode = v;
                _statusMessage = v ? "Ölümsüzlük AÇIK." : "Ölümsüzlük KAPALI.";
            });
            DrawToggleButton("Sınırsız Cephane", DevCheatsState.InfiniteAmmo, v =>
            {
                DevCheatsState.InfiniteAmmo = v;
                _statusMessage = v ? "Sınırsız Cephane AÇIK." : "Sınırsız Cephane KAPALI.";
            });
            DrawToggleButton("Sınırsız İrade / Dash", DevCheatsState.InstantDash, v =>
            {
                DevCheatsState.InstantDash = v;
                _statusMessage = v ? "Sınırsız İrade / Dash AÇIK." : "Sınırsız İrade / Dash KAPALI.";
            });
            DrawToggleButton("Tek Atış (One-Hit)", DevCheatsState.OneHitKill, v =>
            {
                DevCheatsState.OneHitKill = v;
                _statusMessage = v ? "Tek Atış (9999 Hasar) AÇIK." : "Tek Atış KAPALI.";
            });
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(8f);

            GUILayout.BeginVertical(_sectionStyle);
            GUILayout.Label("Can & Cephane İşlemleri", _labelStyle);
            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+25 HP", _buttonStyle, GUILayout.Height(34f)))
                _statusMessage = DevPanelActions.HealPlayer(25f);
            if (GUILayout.Button("+50 HP", _buttonStyle, GUILayout.Height(34f)))
                _statusMessage = DevPanelActions.HealPlayer(50f);
            if (GUILayout.Button("Full HP", _buttonStyle, GUILayout.Height(34f)))
                _statusMessage = DevPanelActions.FullHealPlayer();
            if (GUILayout.Button("+50 Overheal", _buttonStyle, GUILayout.Height(34f)))
                _statusMessage = DevPanelActions.HealPlayer(50f, allowOverheal: true, overhealCap: 175f);
            if (GUILayout.Button("Cephane Doldur", _buttonStyle, GUILayout.Height(34f)))
                _statusMessage = DevPanelActions.RefillAmmo();
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("-25 HP Hasar Al", _buttonStyle, GUILayout.Height(34f)))
                _statusMessage = DevPanelActions.DamagePlayer(25f, bypassGodMode: true);
            if (GUILayout.Button("Kendini Öldür (Araf / Ölüm Testi)", _dangerButtonStyle, GUILayout.Height(34f)))
                _statusMessage = DevPanelActions.DamagePlayer(9999f, bypassGodMode: true);
            if (GUILayout.Button("Dirilt (Revive)", _buttonStyle, GUILayout.Height(34f)))
                _statusMessage = DevPanelActions.RevivePlayer();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(8f);

            GUILayout.BeginVertical(_sectionStyle);
            GUILayout.Label($"Hareket Hızı Çarpanı: {DevCheatsState.SpeedMultiplier:0.0}x", _labelStyle);
            GUILayout.BeginHorizontal();
            DrawPresetButton("1.0x (Normal)", Mathf.Approximately(DevCheatsState.SpeedMultiplier, 1f),
                () => _statusMessage = DevPanelActions.ApplySpeedMultiplier(1f));
            DrawPresetButton("1.5x", Mathf.Approximately(DevCheatsState.SpeedMultiplier, 1.5f),
                () => _statusMessage = DevPanelActions.ApplySpeedMultiplier(1.5f));
            DrawPresetButton("2.0x", Mathf.Approximately(DevCheatsState.SpeedMultiplier, 2f),
                () => _statusMessage = DevPanelActions.ApplySpeedMultiplier(2f));
            DrawPresetButton("2.5x", Mathf.Approximately(DevCheatsState.SpeedMultiplier, 2.5f),
                () => _statusMessage = DevPanelActions.ApplySpeedMultiplier(2.5f));
            GUILayout.EndHorizontal();

            GUILayout.Space(8f);
            GUILayout.Label($"Zaman Hızı (TimeScale): {DevCheatsState.TimeScaleOverride:0.00}x", _labelStyle);
            GUILayout.BeginHorizontal();
            DrawPresetButton("0.25x", Mathf.Approximately(DevCheatsState.TimeScaleOverride, 0.25f),
                () => _statusMessage = DevPanelActions.SetTimeScale(0.25f, _pauseOverlay));
            DrawPresetButton("0.5x", Mathf.Approximately(DevCheatsState.TimeScaleOverride, 0.5f),
                () => _statusMessage = DevPanelActions.SetTimeScale(0.5f, _pauseOverlay));
            DrawPresetButton("1.0x (Normal)", Mathf.Approximately(DevCheatsState.TimeScaleOverride, 1f),
                () => _statusMessage = DevPanelActions.SetTimeScale(1f, _pauseOverlay));
            DrawPresetButton("1.5x", Mathf.Approximately(DevCheatsState.TimeScaleOverride, 1.5f),
                () => _statusMessage = DevPanelActions.SetTimeScale(1.5f, _pauseOverlay));
            DrawPresetButton("2.0x", Mathf.Approximately(DevCheatsState.TimeScaleOverride, 2f),
                () => _statusMessage = DevPanelActions.SetTimeScale(2f, _pauseOverlay));
            GUILayout.EndHorizontal();

            GUILayout.Space(8f);
            if (GUILayout.Button("Tüm Hileleri Sıfırla", _dangerButtonStyle, GUILayout.Height(30f), GUILayout.Width(200f)))
            {
                _statusMessage = DevPanelActions.ResetAllCheats(_pauseOverlay);
            }
            GUILayout.EndVertical();
        }

        // ------------------------------------------------------------------
        // TAB 2: CARDS
        // ------------------------------------------------------------------

        private void DrawCardsTab()
        {
            RunState run = RunEvents.CurrentRun;
            CardCatalog catalog = DevPanelActions.ResolveCardCatalog();

            GUILayout.BeginHorizontal(_sectionStyle);
            if (GUILayout.Button("Kart Teklifi Aç (Offer)", _buttonStyle, GUILayout.Height(32f)))
                _statusMessage = DevPanelActions.OpenDevCardOffer(_pauseOverlay);
            if (GUILayout.Button("+5 Reroll Ekle", _buttonStyle, GUILayout.Height(32f)))
                _statusMessage = DevPanelActions.AddRerolls(5);
            if (GUILayout.Button("Tüm Kartları Temizle", _dangerButtonStyle, GUILayout.Height(32f)))
                _statusMessage = DevPanelActions.ClearAllCards();
            GUILayout.Label(run != null ? $"Reroll: {run.RerollsRemaining}" : "Aktif Koşu Yok", _mutedStyle, GUILayout.Width(130f));
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);

            GUILayout.BeginHorizontal();

            // Left: Catalog list
            GUILayout.BeginVertical(_sectionStyle, GUILayout.Width(560f), GUILayout.Height(420f));
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Kart Kataloğu ({(catalog != null ? catalog.Count : 0)})", _labelStyle, GUILayout.Width(170f));
            GUILayout.Label("Ara:", _mutedStyle, GUILayout.Width(35f));
            _cardFilter = GUILayout.TextField(_cardFilter ?? string.Empty, GUILayout.ExpandWidth(true));
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);

            _cardScroll = GUILayout.BeginScrollView(_cardScroll);
            if (catalog == null)
            {
                GUILayout.Label("CardCatalog_Default.asset bulunamadı.", _mutedStyle);
            }
            else
            {
                string filter = _cardFilter != null ? _cardFilter.Trim() : string.Empty;
                for (int i = 0; i < catalog.Count; i++)
                {
                    CurseBlessingDefinition card = catalog.Get(i);
                    if (card == null) continue;
                    if (filter.Length > 0 &&
                        card.Id.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) < 0 &&
                        card.name.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    bool owned = run != null && run.Cards.Has(card);
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"[{card.Rarity}] {card.Id}", owned ? _mutedStyle : _labelStyle, GUILayout.ExpandWidth(true));
                    GUI.enabled = !owned && run != null;
                    if (GUILayout.Button(owned ? "Mevcut" : "Ekle", owned ? _activeButtonStyle : _buttonStyle, GUILayout.Width(80f), GUILayout.Height(26f)))
                    {
                        _statusMessage = DevPanelActions.AddCard(card);
                    }
                    GUI.enabled = true;
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            GUILayout.Space(8f);

            // Right: Owned cards
            GUILayout.BeginVertical(_sectionStyle, GUILayout.ExpandWidth(true), GUILayout.Height(420f));
            int ownedCount = run != null ? run.Cards.Count : 0;
            GUILayout.Label($"Aktif Kartlar ({ownedCount}/{CardInventory.MaxCards})", _labelStyle);
            GUILayout.Space(4f);

            _activeCardsScroll = GUILayout.BeginScrollView(_activeCardsScroll);
            if (run == null || ownedCount == 0)
            {
                GUILayout.Label("Henüz kart yok.", _mutedStyle);
            }
            else
            {
                for (int i = 0; i < run.Cards.Count; i++)
                {
                    CurseBlessingDefinition card = run.Cards.Get(i);
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"{i + 1}. {card.Id}", _labelStyle, GUILayout.ExpandWidth(true));
                    if (GUILayout.Button("Sil", _dangerButtonStyle, GUILayout.Width(56f), GUILayout.Height(24f)))
                    {
                        _statusMessage = DevPanelActions.RemoveCardAt(i);
                        break;
                    }
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();
        }

        // ------------------------------------------------------------------
        // TAB 3: ENEMIES & COMBAT
        // ------------------------------------------------------------------

        private void DrawEnemiesTab()
        {
            GUILayout.BeginVertical(_sectionStyle);
            GUILayout.Label("Düşman Spawn Et (Kameranın 5.5m Önüne)", _labelStyle);
            GUILayout.Space(6f);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Ghoul Stalker (x1)", _buttonStyle, GUILayout.Height(36f)))
                _statusMessage = DevPanelActions.SpawnEnemy(DevEnemyKind.Ghoul, 1);
            if (GUILayout.Button("Ghoul Stalker (x3)", _buttonStyle, GUILayout.Height(36f)))
                _statusMessage = DevPanelActions.SpawnEnemy(DevEnemyKind.Ghoul, 3);
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Flying Eye / Bat (x1)", _buttonStyle, GUILayout.Height(36f)))
                _statusMessage = DevPanelActions.SpawnEnemy(DevEnemyKind.FlyingEye, 1);
            if (GUILayout.Button("Flying Eye / Bat (x3)", _buttonStyle, GUILayout.Height(36f)))
                _statusMessage = DevPanelActions.SpawnEnemy(DevEnemyKind.FlyingEye, 3);
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Penitent / Kefaretçi (x1)", _buttonStyle, GUILayout.Height(36f)))
                _statusMessage = DevPanelActions.SpawnEnemy(DevEnemyKind.Penitent, 1);
            if (GUILayout.Button("Penitent / Kefaretçi (x2)", _buttonStyle, GUILayout.Height(36f)))
                _statusMessage = DevPanelActions.SpawnEnemy(DevEnemyKind.Penitent, 2);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(10f);

            GUILayout.BeginVertical(_sectionStyle);
            GUILayout.Label("Savaş & Karşılaşma Kontrolleri", _labelStyle);
            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Normal Düşmanları Öldür", _dangerButtonStyle, GUILayout.Height(40f)))
                _statusMessage = DevPanelActions.KillAllEnemies();
            if (GUILayout.Button("Kat Bossunu Öldür", _dangerButtonStyle, GUILayout.Height(40f)))
                _statusMessage = DevPanelActions.KillFloorBoss();
            if (GUILayout.Button("Tüm Düşmanları Sersemlet (5s)", _buttonStyle, GUILayout.Height(40f)))
                _statusMessage = DevPanelActions.StunAllEnemies(5f);
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Aktif Dalgayı Atla (Skip Wave)", _buttonStyle, GUILayout.Height(36f)))
                _statusMessage = DevPanelActions.SkipActiveWave();
            if (GUILayout.Button("Encounter Başlat", _buttonStyle, GUILayout.Height(36f)))
                _statusMessage = DevPanelActions.StartNearestEncounter();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        // ------------------------------------------------------------------
        // TAB 4: TELEPORT & RUN FLOW
        // ------------------------------------------------------------------

        private void DrawTeleportAndRunTab()
        {
            GUILayout.BeginVertical(_sectionStyle);
            GUILayout.Label("Boss & Sunak Işınlanma", _labelStyle);
            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Boss Arenasına Işınlan", _activeButtonStyle, GUILayout.Height(36f)))
                _statusMessage = DevPanelActions.TeleportToBoss();
            if (GUILayout.Button("Boss'u Başlat", _buttonStyle, GUILayout.Height(36f)))
                _statusMessage = DevPanelActions.ForceStartBoss();
            if (GUILayout.Button("Kat Bossunu Öldür", _dangerButtonStyle, GUILayout.Height(36f)))
                _statusMessage = DevPanelActions.KillFloorBoss();
            if (GUILayout.Button("Boss'u Sıfırla", _buttonStyle, GUILayout.Height(36f)))
                _statusMessage = DevPanelActions.ResetBoss();
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Kefaret Sunağına Işınlan", _buttonStyle, GUILayout.Height(34f)))
                _statusMessage = DevPanelActions.TeleportToKefaretAltar();
            if (GUILayout.Button("Kefaret Sunağı Menüsünü Aç", _buttonStyle, GUILayout.Height(34f)))
                _statusMessage = DevPanelActions.OpenKefaretAltarModal(_pauseOverlay);
            if (GUILayout.Button("Arındırma Sunağına Işınlan", _buttonStyle, GUILayout.Height(34f)))
                _statusMessage = DevPanelActions.TeleportToPurificationShrine();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(8f);

            GUILayout.BeginVertical(_sectionStyle);
            GUILayout.Label("Araf & Koşu Akışı", _labelStyle);
            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Araf'a Gir", _buttonStyle, GUILayout.Height(34f)))
                _statusMessage = DevPanelActions.EnterAraf(_pauseOverlay);
            if (GUILayout.Button("Araf Mühürlerini Tamamla & Portalı Aç", _buttonStyle, GUILayout.Height(34f)))
                _statusMessage = DevPanelActions.CompleteArafSeals();
            if (GUILayout.Button("Araf'tan Kaç (Kuleye Dön)", _buttonStyle, GUILayout.Height(34f)))
                _statusMessage = DevPanelActions.EscapeAraf(_pauseOverlay);
            if (GUILayout.Button("Yeni Koşu (Restart)", _dangerButtonStyle, GUILayout.Height(34f)))
                _statusMessage = DevPanelActions.RestartRun(_pauseOverlay);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(8f);

            GUILayout.BeginVertical(_sectionStyle);
            GUILayout.Label("Procedural Tower", _labelStyle);
            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Regenerate Tower Floor", _buttonStyle, GUILayout.Height(32f)))
            {
                _statusMessage = DevPanelActions.RegenerateTowerFloor();
                DevPanelActions.CollectRoomCheckpoints(_roomCheckpoints);
            }
            if (GUILayout.Button("Skip To Tower Boss", _activeButtonStyle, GUILayout.Height(32f)))
            {
                _statusMessage = DevPanelActions.TeleportToTowerBoss();
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(8f);

            GUILayout.BeginVertical(_sectionStyle, GUILayout.Height(170f));
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Sahne Oda Checkpoint'leri ({_roomCheckpoints.Count})", _labelStyle);
            if (GUILayout.Button("Yenile", _buttonStyle, GUILayout.Width(80f), GUILayout.Height(24f)))
            {
                DevPanelActions.CollectRoomCheckpoints(_roomCheckpoints);
                _statusMessage = $"{_roomCheckpoints.Count} oda checkpoint'i tarandı.";
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);

            _teleportScroll = GUILayout.BeginScrollView(_teleportScroll);
            if (_roomCheckpoints.Count == 0)
            {
                GUILayout.Label("Bu sahnede EncounterArea bulunamadı.", _mutedStyle);
            }
            else
            {
                for (int i = 0; i < _roomCheckpoints.Count; i++)
                {
                    DevTeleportTarget target = _roomCheckpoints[i];
                    if (GUILayout.Button($"Işınlan -> {target.Label}", _buttonStyle, GUILayout.Height(30f)))
                    {
                        _statusMessage = DevPanelActions.TeleportPlayerTo(target.Position, target.Rotation, target.Label);
                    }
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        // ------------------------------------------------------------------
        // TAB 5: SHARDS & META
        // ------------------------------------------------------------------

        private void DrawMetaTab()
        {
            MetaProfileData profile = MetaRuntime.Profile;

            GUILayout.BeginVertical(_sectionStyle);
            GUILayout.Label($"Soul Shards (Puan): {profile.SoulShards}   (Toplam Kazanılan: {profile.TotalSoulShardsEarned})", _labelStyle);
            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+100 Shards", _buttonStyle, GUILayout.Height(36f)))
                _statusMessage = DevPanelActions.AddSoulShards(100);
            if (GUILayout.Button("+500 Shards", _buttonStyle, GUILayout.Height(36f)))
                _statusMessage = DevPanelActions.AddSoulShards(500);
            if (GUILayout.Button("+2000 Shards", _buttonStyle, GUILayout.Height(36f)))
                _statusMessage = DevPanelActions.AddSoulShards(2000);
            if (GUILayout.Button("+10000 Shards", _buttonStyle, GUILayout.Height(36f)))
                _statusMessage = DevPanelActions.AddSoulShards(10000);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(8f);

            GUILayout.BeginVertical(_sectionStyle);
            GUILayout.Label("Toplu Meta Açılışları", _labelStyle);
            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Tüm Yükseltmeleri Maxla (Lv3)", _buttonStyle, GUILayout.Height(36f)))
                _statusMessage = DevPanelActions.MaxAllMetaUpgrades();
            if (GUILayout.Button("Tüm Kilitli Kartları Aç (6)", _buttonStyle, GUILayout.Height(36f)))
                _statusMessage = DevPanelActions.UnlockAllMetaCards();
            if (GUILayout.Button("Tüm Silah Rünlerini Aç (6)", _buttonStyle, GUILayout.Height(36f)))
                _statusMessage = DevPanelActions.UnlockAllWeaponRunes();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(8f);

            GUILayout.BeginVertical(_sectionStyle);
            GUILayout.Label("Hızlı Silah Rünü Kuşanma", _labelStyle);
            GUILayout.Space(4f);
            DrawRuneRow("Arbalest (Slot 0):", 0, WeaponRuneId.ArbalestPiercing, WeaponRuneId.ArbalestEmberFan);
            DrawRuneRow("Blade (Slot 1):", 1, WeaponRuneId.BladeWideSunder, WeaponRuneId.BladeAerialHarvest);
            DrawRuneRow("Shotgun (Slot 2):", 2, WeaponRuneId.ShotgunSunderHook, WeaponRuneId.ShotgunRecoilBoost);
            GUILayout.EndVertical();

            GUILayout.Space(8f);

            GUILayout.BeginHorizontal(_sectionStyle);
            if (!_confirmMetaReset)
            {
                if (GUILayout.Button("Meta Profili Sıfırla", _dangerButtonStyle, GUILayout.Width(200f), GUILayout.Height(32f)))
                {
                    _confirmMetaReset = true;
                    _statusMessage = "Onaylamak için tekrar 'EMİNİM, SIFIRLA' butonuna bas.";
                }
            }
            else
            {
                if (GUILayout.Button("EMİNİM, SIFIRLA", _dangerButtonStyle, GUILayout.Width(170f), GUILayout.Height(32f)))
                {
                    _confirmMetaReset = false;
                    _statusMessage = DevPanelActions.ResetMetaProfile();
                }
                if (GUILayout.Button("İptal", _buttonStyle, GUILayout.Width(90f), GUILayout.Height(32f)))
                {
                    _confirmMetaReset = false;
                    _statusMessage = "Profil sıfırlama iptal edildi.";
                }
            }
            GUILayout.EndHorizontal();
        }

        private void DrawRuneRow(string label, int slot, WeaponRuneId runeA, WeaponRuneId runeB)
        {
            WeaponRuneId equipped = MetaRuntime.Profile.GetEquippedRune(slot);
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _mutedStyle, GUILayout.Width(145f));
            DrawPresetButton("Yok", equipped == WeaponRuneId.None,
                () => _statusMessage = DevPanelActions.EquipWeaponRune(slot, WeaponRuneId.None));
            DrawPresetButton(runeA.ToString(), equipped == runeA,
                () => _statusMessage = DevPanelActions.EquipWeaponRune(slot, runeA));
            DrawPresetButton(runeB.ToString(), equipped == runeB,
                () => _statusMessage = DevPanelActions.EquipWeaponRune(slot, runeB));
            GUILayout.EndHorizontal();
        }

        private void DrawStatusBar()
        {
            GUILayout.BeginHorizontal(_headerStyle);
            GUILayout.Label($"Durum: {_statusMessage}", _statusStyle);
            GUILayout.EndHorizontal();
        }

        private void DrawToggleButton(string label, bool value, System.Action<bool> onChanged)
        {
            string text = value ? $"{label}: AÇIK" : $"{label}: KAPALI";
            if (GUILayout.Button(text, value ? _activeButtonStyle : _buttonStyle, GUILayout.Height(36f)))
            {
                onChanged(!value);
            }
        }

        private void DrawPresetButton(string label, bool active, System.Action onClick)
        {
            if (GUILayout.Button(label, active ? _activeButtonStyle : _buttonStyle, GUILayout.Height(30f)))
            {
                onClick();
            }
        }

        private void EnsureStyles()
        {
            if (_stylesReady) return;

            _bgTex = MakeTex(new Color(0.07f, 0.06f, 0.08f, 0.94f));
            _headerTex = MakeTex(new Color(0.14f, 0.08f, 0.10f, 0.98f));
            _sectionTex = MakeTex(new Color(0.11f, 0.10f, 0.13f, 0.90f));
            _btnTex = MakeTex(new Color(0.20f, 0.18f, 0.23f, 1f));
            _btnActiveTex = MakeTex(new Color(0.55f, 0.18f, 0.22f, 1f));
            _dangerBtnTex = MakeTex(new Color(0.42f, 0.10f, 0.12f, 1f));

            _windowStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _bgTex },
                padding = new RectOffset(8, 8, 8, 8)
            };

            _headerStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _headerTex },
                padding = new RectOffset(10, 10, 6, 6)
            };

            _sectionStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _sectionTex },
                padding = new RectOffset(10, 10, 8, 8)
            };

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.95f, 0.78f, 0.42f, 1f) },
                alignment = TextAnchor.MiddleLeft
            };

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.92f, 0.90f, 0.86f, 1f) },
                alignment = TextAnchor.MiddleLeft
            };

            _mutedStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                normal = { textColor = new Color(0.70f, 0.68f, 0.65f, 1f) },
                alignment = TextAnchor.MiddleLeft
            };

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { background = _btnTex, textColor = Color.white },
                hover = { background = _btnActiveTex, textColor = Color.white },
                active = { background = _btnActiveTex, textColor = Color.white }
            };

            _activeButtonStyle = new GUIStyle(_buttonStyle)
            {
                normal = { background = _btnActiveTex, textColor = new Color(1f, 0.94f, 0.75f, 1f) }
            };

            _dangerButtonStyle = new GUIStyle(_buttonStyle)
            {
                normal = { background = _dangerBtnTex, textColor = new Color(1f, 0.86f, 0.86f, 1f) }
            };

            _statusStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                normal = { textColor = new Color(0.88f, 0.80f, 0.56f, 1f) },
                alignment = TextAnchor.MiddleLeft
            };

            _stylesReady = true;
        }

        private static Texture2D MakeTex(Color color)
        {
            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            tex.SetPixel(0, 0, color);
            tex.Apply();
            return tex;
        }

        private static void DestroyTexture(ref Texture2D tex)
        {
            if (tex != null)
            {
                Destroy(tex);
                tex = null;
            }
        }
    }
}
#endif
