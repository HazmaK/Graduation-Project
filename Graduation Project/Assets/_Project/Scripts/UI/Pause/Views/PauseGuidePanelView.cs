using System;
using RetroFPS.Settings;
using RetroFPS.UI.Menu;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RetroFPS.Pause
{
    /// <summary>3-tab Pause reference panel for Controls, Weapons, and Abilities (strictly no dev tools).</summary>
    public sealed class PauseGuidePanelView : MonoBehaviour
    {
        private static readonly Color ActiveTabInk = new Color(0.10f, 0.06f, 0.05f, 1f);
        private static readonly Color InactiveTabInk = new Color(0.96f, 0.91f, 0.82f, 1f);

        [SerializeField] private MenuTheme theme;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private CanvasGroup panelGroup;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Button[] tabButtons;
        [SerializeField] private Image[] tabBackgrounds;
        [SerializeField] private TMP_Text[] tabLabels;
        [SerializeField] private GameObject[] tabPages;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text backLabel;

        [Header("Dynamic Bilingual Entries")]
        [SerializeField] private TMP_Text[] controlKeyTexts;
        [SerializeField] private TMP_Text[] controlDescTexts;
        [SerializeField] private TMP_Text[] weaponTitleTexts;
        [SerializeField] private TMP_Text[] weaponDescTexts;
        [SerializeField] private TMP_Text[] abilityTitleTexts;
        [SerializeField] private TMP_Text[] abilityDescTexts;

        private bool isOpen;
        private bool bound;
        private int activeTab;
        private Action onClosed;

        /// <summary>Whether the guide panel is currently visible.</summary>
        public bool IsOpen => isOpen;

        private void Awake()
        {
            BindButtons();
            if (panelRoot != null && !isOpen) panelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            GameSettings.Changed += HandleSettingsChanged;
        }

        private void OnDisable()
        {
            GameSettings.Changed -= HandleSettingsChanged;
            if (isOpen) Close(notify: false);
        }

        private void OnDestroy()
        {
            UnbindButtons();
        }

        private void BindButtons()
        {
            if (bound) return;
            bound = true;
            if (backButton != null) backButton.onClick.AddListener(CloseFromButton);
            if (tabButtons != null)
            {
                for (int i = 0; i < tabButtons.Length; i++)
                {
                    int idx = i;
                    if (tabButtons[i] != null) tabButtons[i].onClick.AddListener(() => SelectTab(idx));
                }
            }
        }

        private void UnbindButtons()
        {
            if (!bound) return;
            bound = false;
            if (backButton != null) backButton.onClick.RemoveListener(CloseFromButton);
            if (tabButtons != null)
            {
                for (int i = 0; i < tabButtons.Length; i++)
                    if (tabButtons[i] != null) tabButtons[i].onClick.RemoveAllListeners();
            }
        }

        /// <summary>Opens the guide panel at the requested tab (0=Controls, 1=Weapons, 2=Abilities).</summary>
        public void Open(int tabIndex = 0, Action onClosedCallback = null)
        {
            BindButtons();
            if (panelRoot == null) return;
            onClosed = onClosedCallback;
            isOpen = true;
            RetroFPS.Tutorial.TutorialEvents.SetControlsGuideOpen(true);
            panelRoot.SetActive(true);
            if (panelGroup != null)
            {
                panelGroup.alpha = 1f;
                panelGroup.interactable = true;
                panelGroup.blocksRaycasts = true;
            }
            SelectTab(tabIndex);
            RefreshCopy(GameSettings.Current.Language);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        /// <summary>Closes the guide panel and optionally invokes the caller's close callback.</summary>
        public void Close(bool notify = true)
        {
            if (!isOpen) return;
            isOpen = false;
            RetroFPS.Tutorial.TutorialEvents.SetControlsGuideOpen(false);
            if (panelGroup != null)
            {
                panelGroup.alpha = 0f;
                panelGroup.interactable = false;
                panelGroup.blocksRaycasts = false;
            }
            if (panelRoot != null) panelRoot.SetActive(false);
            Action cb = onClosed;
            onClosed = null;
            if (notify) cb?.Invoke();
        }

        private void CloseFromButton()
        {
            MenuEvents.RaiseUiAudio(UiAudioEventType.Back);
            Close(notify: true);
        }

        /// <summary>Switches between Controls (0), Weapons (1), and Abilities (2) tabs.</summary>
        public void SelectTab(int index)
        {
            int count = tabPages != null ? tabPages.Length : 3;
            activeTab = Mathf.Clamp(index, 0, Mathf.Max(0, count - 1));
            UiSkinCatalog skin = theme != null ? theme.Skin : null;
            for (int i = 0; i < count; i++)
            {
                bool active = i == activeTab;
                if (tabPages != null && i < tabPages.Length && tabPages[i] != null)
                    tabPages[i].SetActive(active);
                if (tabBackgrounds != null && i < tabBackgrounds.Length && tabBackgrounds[i] != null)
                {
                    if (skin != null && skin.ButtonTabActive != null && skin.ButtonTabIdle != null)
                        tabBackgrounds[i].sprite = active ? skin.ButtonTabActive : skin.ButtonTabIdle;
                    tabBackgrounds[i].color = Color.white;
                }
                if (tabLabels != null && i < tabLabels.Length && tabLabels[i] != null)
                    tabLabels[i].color = active ? ActiveTabInk : InactiveTabInk;
            }
        }

        private void Update()
        {
            if (!isOpen) return;
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                CloseFromButton();
                return;
            }
            if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)
                SelectTab((activeTab + 2) % 3);
            else if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
                SelectTab((activeTab + 1) % 3);
        }

        private void HandleSettingsChanged(GameSettingsData data)
        {
            if (isOpen) RefreshCopy(data.Language);
        }

        private void RefreshCopy(LanguageSetting lang)
        {
            bool tr = lang == LanguageSetting.Turkish;
            if (titleText != null) titleText.text = tr ? "KONTROLLER & REHBER" : "CONTROLS & GUIDE";
            if (backLabel != null) backLabel.text = tr ? "GER\u0130" : "BACK";
            if (tabLabels != null && tabLabels.Length >= 3)
            {
                if (tabLabels[0] != null) tabLabels[0].text = tr ? "KONTROLLER" : "CONTROLS";
                if (tabLabels[1] != null) tabLabels[1].text = tr ? "S\u0130LAHLAR" : "WEAPONS";
                if (tabLabels[2] != null) tabLabels[2].text = tr ? "YETENEKLER" : "ABILITIES";
            }

            // 11 core player controls (strictly zero dev keys F2-F9).
            string[] keys = tr
                ? new[] { "W / A / S / D", "SPACE", "SHIFT", "CTRL / C", "SOL TIK", "SA\u011e TIK", "Q / ORTA TIK", "1 / 2 / 3", "E", "F", "ESC" }
                : new[] { "W / A / S / D", "SPACE", "SHIFT", "CTRL / C", "LEFT CLICK", "RIGHT CLICK", "Q / MIDDLE CLICK", "1 / 2 / 3", "E", "F", "ESC" };
            string[] descs = tr
                ? new[]
                {
                    "Hareket et",
                    "Z\u0131pla",
                    "At\u0131lma / Dash (1 \u0130rade harcar, anl\u0131k ka\u00e7\u0131\u015f)",
                    "Kayma & \u00c7\u00f6melme (h\u0131z\u0131n\u0131 koruyarak kayar)",
                    "Birincil Ate\u015f / B\u0131\u00e7ak Kombo Sald\u0131r\u0131s\u0131",
                    "Alternatif Ate\u015f (Et Kancas\u0131 / K\u0131z\u0131l Hamle / Meteor Slam)",
                    "Kar\u015f\u0131 H\u00fck\u00fcm (Parry \u2014 sald\u0131r\u0131y\u0131 kar\u015f\u0131la ve mermi yans\u0131t)",
                    "Silah De\u011fi\u015ftir (1: Arbalet, 2: B\u0131\u00e7ak, 3: Pompal\u0131)",
                    "Etkile\u015fim (Sunak, Ar\u0131nma, Kap\u0131, Portal)",
                    "Aktif Yadig\u00e2r\u0131 Kullan (\u015farj doldu\u011funda)",
                    "Duraklatma Men\u00fcs\u00fc / Geri"
                }
                : new[]
                {
                    "Move",
                    "Jump",
                    "Dash (costs 1 Will, brief invulnerability)",
                    "Slide & Crouch (preserves momentum while moving)",
                    "Primary Fire / Blade 3-Hit Combo",
                    "Alt-Fire (Meat Hook / Blade Lunge / Meteor Slam)",
                    "Counter-Verdict (Parry melee & reflect projectiles)",
                    "Switch Weapon (1: Arbalest, 2: Blade, 3: Shotgun)",
                    "Interact (Altar, Shrine, Door, Portal)",
                    "Activate Equipped Relic (when fully charged)",
                    "Pause Menu / Back"
                };

            ApplyPairs(controlKeyTexts, controlDescTexts, keys, descs);

            string[] wTitles = tr
                ? new[] { "[1] SER\u0130 ARBALET", "[2] CELLAT BI\u00c7A\u011eI", "[3] GOT\u0130K POMPALI" }
                : new[] { "[1] REPEATER ARBALEST", "[2] EXECUTIONER BLADE", "[3] GOTHIC SHOTGUN" };
            string[] wDescs = tr
                ? new[]
                {
                    "SOL TIK: H\u0131zl\u0131 ve isabetli seri ok at\u0131\u015f\u0131. Uzak ve u\u00e7an d\u00fc\u015fmanlara kar\u015f\u0131 kesintisiz bask\u0131 kurar.\nSA\u011e TIK: Kor Kaz\u0131\u011f\u0131 (1 \u0130rade) \u2014 hedefe saplan\u0131p patlar; okla vurursan S\u00fcper Patlama (+kalkan k\u0131rma, +3 ok).",
                    "SOL TIK: 3 vuru\u015fluk kombo; son darbe YARIK (+%25 silah hasar\u0131) b\u0131rak\u0131r. Sersemlemi\u015f hedefe Kan Hasad\u0131 ile can yeniler.\nSA\u011e TIK: Yerde K\u0131z\u0131l Hamle (mermi keser, \u00f6ld\u00fcrmede s\u0131f\u0131rlan\u0131r); havada Meteor Slam (alan hasar\u0131 + kalkan k\u0131rma).",
                    "SOL TIK: Yak\u0131n mesafede y\u0131k\u0131c\u0131 sa\u00e7ma patlamas\u0131. Yar\u0131kl\u0131 veya sersemlemi\u015f hedefleri tek seferde da\u011f\u0131t\u0131r.\nSA\u011e TIK: Et Kancas\u0131 (1 \u0130rade) \u2014 d\u00fc\u015fmana kanca at\u0131p seni do\u011frudan hedefe \u00e7eker."
                }
                : new[]
                {
                    "LEFT CLICK: Rapid, accurate bolt fire built for sustained pressure against ranged and flying foes.\nRIGHT CLICK: Impaler Stake (1 Will) \u2014 sticks and detonates; shoot it to trigger Super Blast (guard break + 3 bolts).",
                    "LEFT CLICK: 3-hit melee combo; finisher applies SUNDER (+25% gun damage). Striking stunned foes triggers Blood Harvest heal.\nRIGHT CLICK: Ground = Lunge (cuts projectiles, resets on kill); Airborne = Meteor Slam (height-scaled AoE + guard break).",
                    "LEFT CLICK: Devastating close-range pellet blast that shreds Sundered or stunned enemies.\nRIGHT CLICK: Meat Hook (1 Will) \u2014 latches onto an enemy and pulls you straight into point-blank range."
                };

            ApplyPairs(weaponTitleTexts, weaponDescTexts, wTitles, wDescs);

            string[] aTitles = tr
                ? new[] { "\u0130RADE (WILL)", "KAR\u015eI H\u00dcK\u00dcM (PARRY)", "ATILMA & KAYMA", "AKT\u0130F YAD\u0130G\u00c2R", "ARAF & M\u00dcH\u00dcRLER" }
                : new[] { "WILL ENERGY", "COUNTER-VERDICT (PARRY)", "DASH & SLIDE", "ACTIVE RELIC", "PURGATORY & SEALS" };
            string[] aDescs = tr
                ? new[]
                {
                    "At\u0131lma (SHIFT), Et Kancas\u0131 (Pompal\u0131 SA\u011e TIK) ve Kor Kaz\u0131\u011f\u0131 (Arbalet SA\u011e TIK) taraf\u0131ndan payla\u015f\u0131lan enerji puan\u0131d\u0131r; zamanla otomatik dolar.",
                    "Q veya Orta T\u0131k: Yak\u0131n sald\u0131r\u0131lar\u0131 sersemletir, mermileri ni\u015fan ald\u0131\u011f\u0131n y\u00f6ne 2.5x hasarla geri yans\u0131t\u0131r ve +8 Fazla Can verir.",
                    "SHIFT ile k\u0131sa s\u00fcreli dokunulmazl\u0131kla at\u0131l\u0131rs\u0131n; hareket halindeyken CTRL/C basmak h\u0131z\u0131n\u0131 koruyan kayma ba\u015flat\u0131r.",
                    "D\u00fc\u015fman \u00f6ld\u00fcrmeleri (+1) ve Parry (+2) ile \u015farj olur. Doldu\u011funda F tu\u015fu ile donan\u0131ml\u0131 yadig\u00e2r\u0131n g\u00fcc\u00fcn\u00fc tetikler.",
                    "\u0130lk \u00f6l\u00fcmde Araf'a d\u00fc\u015fersin. 3 M\u00fchr\u00fc toplay\u0131p ka\u00e7\u0131\u015f portal\u0131ndan Kule'ye d\u00f6nebilirsin; ikinci \u00f6l\u00fcm Ger\u00e7ek \u00d6l\u00fcmd\u00fcr."
                }
                : new[]
                {
                    "Shared energy pool consumed by Dash (SHIFT), Meat Hook (Shotgun RMB), and Impaler Stake (Arbalest RMB); recharges over time.",
                    "Q or Middle Click: Stuns melee attackers, reflects enemy projectiles toward your aim for 2.5x damage, and grants +8 Overheal.",
                    "SHIFT dashes with brief invulnerability; holding CTRL/C while moving initiates a momentum-preserving Slide.",
                    "Charges on kills (+1) and successful Parries (+2). Press F when full to unleash your equipped relic's active power.",
                    "Your first death casts you into Purgatory. Collect 3 Seals and escape through the portal to survive; a second death is True Death."
                };

            ApplyPairs(abilityTitleTexts, abilityDescTexts, aTitles, aDescs);
        }

        private static void ApplyPairs(TMP_Text[] titles, TMP_Text[] descs, string[] titleValues, string[] descValues)
        {
            if (titles != null)
            {
                for (int i = 0; i < titles.Length && i < titleValues.Length; i++)
                    if (titles[i] != null) titles[i].text = titleValues[i];
            }
            if (descs != null)
            {
                for (int i = 0; i < descs.Length && i < descValues.Length; i++)
                    if (descs[i] != null) descs[i].text = descValues[i];
            }
        }
    }
}
