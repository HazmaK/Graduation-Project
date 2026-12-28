using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using RetroFPS.Combat;
using RetroFPS.Run.Cards;

namespace RetroFPS
{
    public enum WeaponSlot
    {
        RepeaterArbalest = 0, // Slot 1: Hızlı Menzilli Arbalest / Nailgun
        ExecutionerBlade = 1, // Slot 2: Ağır Yakın Dövüş Kılıcı / Cleaver
        GothicShotgun = 2     // Slot 3: Gotik Çift Namlulu Pompalı & Grapple Meat Hook

    }
}

namespace RetroFPS.Weapons
{
    /// <summary>
    /// Silah yuvalarını (Slots), silah değiştirme mantığını ve oyuncu ateş girdilerini yöneten
    /// yüksek seviyeli silah orkestratörü.
    /// Referanslar boş olsa dahi kendini otomatik kurar, atış girdilerini asla yutmaz (Bulletproof).
    /// </summary>
    [RequireComponent(typeof(PlayerLook))]
    [DisallowMultipleComponent]
    public class WeaponController : MonoBehaviour
    {
        [Header("Silah Görsel Objeleri")]
        [SerializeField] private GameObject rangedWeaponVisual;
        [SerializeField] private GameObject meleeWeaponVisual;
        [SerializeField] private GameObject shotgunWeaponVisual;
        [SerializeField] private Transform firePoint;

        [Header("Kayıtlı Silahlar")]
        [SerializeField] private WeaponBase[] registeredWeapons;

        [Header("Counter-Verdict Quick Blade")]
        [SerializeField, Min(0f)] private float quickBladeDuration = 0.25f;

        [Header("Auto-Switch on Empty Ammo")]
        [SerializeField] private bool autoSwitchOnEmpty = true;
        [SerializeField, Min(0f)] private float autoSwitchDelay = 0.2f;

        private static float _timeSinceSwap = 99f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSwapTimer() => _timeSinceSwap = 99f;

        /// <summary>Returns the active run's damage factor for the last real weapon swap.</summary>
        public static float GetBriefEmberMultiplier()
        {
            if (!MechanicalCardEffects.HasBriefEmber) return 1f;
            if (_timeSinceSwap <= 1.5f) return 1.4f;
            if (_timeSinceSwap >= 3f && MechanicalCardEffects.HasBriefEmberCurse) return 0.85f;
            return 1f;
        }

#if UNITY_EDITOR
        /// <summary>Sets elapsed gameplay time for deterministic boundary tests.</summary>
        public static void NotifyWeaponSwitchedForTesting(float elapsed) => _timeSinceSwap = elapsed;
#endif

        private PlayerLook _look;
        private Camera _cam;
        private readonly Dictionary<WeaponSlot, WeaponBase> _weaponMap = new Dictionary<WeaponSlot, WeaponBase>();
        private readonly List<WeaponBase> _tickWeapons = new List<WeaponBase>(3);
        private WeaponBase _activeWeapon;
        private bool _requireFreshFire;
        private float _quickBladeTimer;
        private int _quickBladeStartFrame = -1;
        private bool _isQuickBladeActive;
        private ExecutionerBladeWeapon _quickBladeWeapon;
        private GameObject _quickBladeSourceVisual;
        private GameObject _quickBladeShownVisual;
        private bool _pendingAutoSwitch;
        private float _pendingAutoSwitchTimer;

        /// <summary>Whether the quick blade temporarily owns weapon visuals and fire/switch input.</summary>
        public bool IsQuickBladeActive => _isQuickBladeActive;

        /// <summary>Whether the controller automatically switches away when primary ammo runs out.</summary>
        public bool AutoSwitchOnEmpty => autoSwitchOnEmpty;

        /// <summary>Delay in seconds after firing the last round before auto-switching.</summary>
        public float AutoSwitchDelay => autoSwitchDelay;

        /// <summary>Whether a delayed auto-switch is currently queued.</summary>
        public bool HasPendingAutoSwitch => _pendingAutoSwitch;

        public event Action<bool> OnWeaponHit;
        /// <summary>Returns the actual source for hit listeners, including delayed projectiles.</summary>
        public WeaponBase RegisteredWeapon(WeaponSlot slot) => _weaponMap.TryGetValue(slot, out var weapon) ? weapon : null;
        public event Action<WeaponSlot> OnWeaponSwitched;

        public WeaponSlot CurrentSlot => _activeWeapon != null ? _activeWeapon.Slot : WeaponSlot.RepeaterArbalest;
        public WeaponBase ActiveWeapon => _activeWeapon;

        private int _unlockedSlotsMask = 0b111;
        public bool IsSlotUnlocked(WeaponSlot slot) =>
            (uint)slot < 3 && (_unlockedSlotsMask & (1 << (int)slot)) != 0;

        public void UnlockAllSlots() => _unlockedSlotsMask = 0b111;

        public void SetSlotUnlocked(WeaponSlot slot, bool unlocked)
        {
            if ((uint)slot >= 3 || IsSlotUnlocked(slot) == unlocked) return;
            int bit = 1 << (int)slot;
            if (unlocked)
            {
                _unlockedSlotsMask |= bit;
                return;
            }
            _unlockedSlotsMask &= ~bit;
            RestoreQuickBlade();
            if (_activeWeapon == null || CurrentSlot != slot) return;
            CancelPendingAutoSwitch();
            _activeWeapon.OnUnequip();
            _activeWeapon = null;
            SetWeaponVisuals((WeaponSlot)(-1));
            EquipFirstAvailable();
        }

        private void EquipFirstAvailable()
        {
            for (int i = 0; i < 3 && _activeWeapon == null; i++)
                EquipWeapon((WeaponSlot)i);
        }

        private void Cycle(int direction)
        {
            for (int i = 1; i < 3; i++)
            {
                var slot = (WeaponSlot)(((int)CurrentSlot + i * direction + 6) % 3);
                if (!IsSlotUnlocked(slot) || RegisteredWeapon(slot) == null) continue;
                EquipWeapon(slot);
                return;
            }
        }

        // Room rewards must also work during a parry's temporary blade visual.
        internal void EquipUnlockedReward(WeaponSlot slot)
        {
            SetSlotUnlocked(slot, true);
            RestoreQuickBlade();
            EquipWeapon(slot);
        }

        public event Action<WeaponSlot> OnPrimaryFired;

        private void Awake()
        {
            SetupReferences();
            InitializeWeapons();
            EquipFirstAvailable();
        }

        private void Start()
        {
            SetupReferences();
            if (_activeWeapon == null)
            {
                InitializeWeapons();
                EquipFirstAvailable();
            }
        }

        private void SetupReferences()
        {
            if (_look == null) _look = GetComponent<PlayerLook>();
            if (_cam == null && _look != null) _cam = _look.PlayerCam;
            if (_cam == null) _cam = Camera.main ?? FindAnyObjectByType<Camera>();

            // Eğer görsel referanslar Inspector'da boşsa alt objelerden otomatik bağla
            if (rangedWeaponVisual == null)
            {
                Transform found = FindDeepChild(transform, "Weapon_Crossbow");
                if (found != null) rangedWeaponVisual = found.gameObject;
            }

            if (meleeWeaponVisual == null)
            {
                Transform found = FindDeepChild(transform, "Weapon_Greatsword");
                if (found != null) meleeWeaponVisual = found.gameObject;
            }

            if (shotgunWeaponVisual == null)
            {
                Transform found = FindDeepChild(transform, "Weapon_Shotgun")
                               ?? FindDeepChild(transform, "Weapon_GothicShotgun");
                if (found != null) shotgunWeaponVisual = found.gameObject;
            }

            if (firePoint == null && rangedWeaponVisual != null)
            {
                Transform found = rangedWeaponVisual.transform.Find("FirePoint");
                if (found != null) firePoint = found;
            }
        }

        private Transform FindDeepChild(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name) return child;
                Transform result = FindDeepChild(child, name);
                if (result != null) return result;
            }
            return null;
        }

        private void InitializeWeapons()
        {
            _weaponMap.Clear();
            _tickWeapons.Clear();

            // 1. Slot 1: Menzilli Arbalest'i kesin olarak bağla
            RepeaterArbalestWeapon rangedWep = null;
            if (rangedWeaponVisual != null)
            {
                rangedWep = rangedWeaponVisual.GetComponent<RepeaterArbalestWeapon>()
                         ?? rangedWeaponVisual.AddComponent<RepeaterArbalestWeapon>();
            }
            if (rangedWep == null)
            {
                rangedWep = GetComponentInChildren<RepeaterArbalestWeapon>(true)
                         ?? gameObject.AddComponent<RepeaterArbalestWeapon>();
            }
            RegisterWeapon(WeaponSlot.RepeaterArbalest, rangedWep);

            // 2. Slot 2: İnfaz Kılıcını kesin olarak bağla
            ExecutionerBladeWeapon meleeWep = null;
            if (meleeWeaponVisual != null)
            {
                meleeWep = meleeWeaponVisual.GetComponent<ExecutionerBladeWeapon>()
                        ?? meleeWeaponVisual.AddComponent<ExecutionerBladeWeapon>();
            }
            if (meleeWep == null)
            {
                meleeWep = GetComponentInChildren<ExecutionerBladeWeapon>(true)
                        ?? gameObject.AddComponent<ExecutionerBladeWeapon>();
            }
            RegisterWeapon(WeaponSlot.ExecutionerBlade, meleeWep);

            // 3. Slot 3: Gotik Çift Namlulu Pompalı & Grapple Hook'u bağla
            GothicShotgunWeapon shotgunWep = null;
            if (shotgunWeaponVisual != null)
            {
                shotgunWep = shotgunWeaponVisual.GetComponent<GothicShotgunWeapon>()
                          ?? shotgunWeaponVisual.AddComponent<GothicShotgunWeapon>();
            }
            if (shotgunWep == null)
            {
                shotgunWep = GetComponentInChildren<GothicShotgunWeapon>(true);
            }
            if (shotgunWep != null)
            {
                RegisterWeapon(WeaponSlot.GothicShotgun, shotgunWep);
            }

            // 4. Varsa diğer kayıtlı silahları tara
            if (registeredWeapons != null)
            {
                foreach (var wep in registeredWeapons)
                {
                    if (wep != null && !_weaponMap.ContainsKey(wep.Slot))
                    {
                        RegisterWeapon(wep.Slot, wep);
                    }
                }
            }
        }

        private void RegisterWeapon(WeaponSlot slot, WeaponBase weapon)
        {
            if (weapon == null) return;
            weapon.Initialize(_look, _cam);
            weapon.OnHitFeedback -= HandleTargetHit;
            weapon.OnHitFeedback += HandleTargetHit;
            _weaponMap[slot] = weapon;
            _tickWeapons.Add(weapon);
        }

        private void HandleTargetHit(bool isCrit)
        {
            OnWeaponHit?.Invoke(isCrit);
        }

        private void Update()
        {
            if (Pause.GamePause.IsGameplayInputBlocked)
            {
                RestoreQuickBlade();
                _requireFreshFire = true;
                return;
            }
            float deltaTime = Time.deltaTime;
            _timeSinceSwap += deltaTime;
            if (_activeWeapon != null) _activeWeapon.Tick(deltaTime);
            for (int i = 0; i < _tickWeapons.Count; i++)
            {
                WeaponBase weapon = _tickWeapons[i];
                if (weapon != null && weapon != _activeWeapon) weapon.TickHolstered(deltaTime);
            }
            if (_isQuickBladeActive)
            {
                if (Time.frameCount != _quickBladeStartFrame)
                    _quickBladeTimer = Mathf.Max(0f, _quickBladeTimer - deltaTime);
                if (_quickBladeTimer <= 0f) RestoreQuickBlade();
                return;
            }
            TickPendingAutoSwitch(deltaTime);
            HandleWeaponSwitchInput();
            HandleFireInput();
        }

        private void OnDisable()
        {
            CancelPendingAutoSwitch();
            RestoreQuickBlade();
            for (int i = 0; i < _tickWeapons.Count; i++)
            {
                WeaponBase weapon = _tickWeapons[i];
                if (weapon != null) weapon.CancelPendingActions();
            }
            _requireFreshFire = true;
        }

        /// <summary>Strikes with the registered blade, temporarily borrowing its visual from any weapon.</summary>
        /// <returns>False when no Executioner Blade is registered or gameplay input is blocked.</returns>
        public bool TryPlayQuickBlade()
        {
            if (!isActiveAndEnabled || Pause.GamePause.IsGameplayInputBlocked) return false;
            if (!IsSlotUnlocked(WeaponSlot.ExecutionerBlade) || !_weaponMap.TryGetValue(WeaponSlot.ExecutionerBlade, out WeaponBase weapon)
                || !(weapon is ExecutionerBladeWeapon blade) || blade == null) return false;

            if (!_isQuickBladeActive)
            {
                _quickBladeWeapon = blade;
                _isQuickBladeActive = true;
                if (_activeWeapon != blade)
                {
                    _quickBladeSourceVisual = GetWeaponVisual(_activeWeapon);
                    _quickBladeShownVisual = GetWeaponVisual(blade);
                    SetWeaponVisuals(WeaponSlot.ExecutionerBlade);
                    if (_quickBladeSourceVisual != null) _quickBladeSourceVisual.SetActive(false);
                    if (_quickBladeShownVisual != null) _quickBladeShownVisual.SetActive(true);
                }
            }

            // A successful parry can restart the strike before this visual timer expires.
            _quickBladeTimer = Mathf.Max(0f, quickBladeDuration);
            _quickBladeStartFrame = Time.frameCount;
            blade.QuickSwipe();
            if (_quickBladeTimer <= 0f) RestoreQuickBlade();
            return true;
        }

        private GameObject GetWeaponVisual(WeaponBase weapon)
        {
            if (weapon == null) return null;
            if (weapon.WeaponVisual != null) return weapon.WeaponVisual;
            GameObject visual = null;
            switch (weapon.Slot)
            {
                case WeaponSlot.RepeaterArbalest: visual = rangedWeaponVisual; break;
                case WeaponSlot.ExecutionerBlade: visual = meleeWeaponVisual; break;
                case WeaponSlot.GothicShotgun: visual = shotgunWeaponVisual; break;
            }
            if (visual != null) return visual;
            return weapon.gameObject != gameObject ? weapon.gameObject : null;
        }

        private void RestoreQuickBlade()
        {
            if (!_isQuickBladeActive) return;
            _isQuickBladeActive = false;
            _quickBladeTimer = 0f;
            SetWeaponVisuals(CurrentSlot);
            GameObject activeVisual = GetWeaponVisual(_activeWeapon);
            if (_quickBladeShownVisual != null && _activeWeapon != _quickBladeWeapon
                && _quickBladeShownVisual != activeVisual)
                _quickBladeShownVisual.SetActive(false);
            if (_quickBladeSourceVisual != null && _quickBladeSourceVisual == activeVisual)
                _quickBladeSourceVisual.SetActive(true);
            if (activeVisual != null) activeVisual.SetActive(true);
            _quickBladeSourceVisual = null;
            _quickBladeShownVisual = null;
            _quickBladeWeapon = null;
        }

        private void HandleWeaponSwitchInput()
        {
            if (_isQuickBladeActive) return;
            if (Keyboard.current == null) return;

            // 1 Tuşu: Arbalest
            if (Keyboard.current.digit1Key.wasPressedThisFrame && IsSlotUnlocked(WeaponSlot.RepeaterArbalest) && CurrentSlot != WeaponSlot.RepeaterArbalest)
            {
                EquipWeapon(WeaponSlot.RepeaterArbalest);
            }
            // 2 Tuşu: İnfaz Kılıcı
            else if (Keyboard.current.digit2Key.wasPressedThisFrame && IsSlotUnlocked(WeaponSlot.ExecutionerBlade) && CurrentSlot != WeaponSlot.ExecutionerBlade)
            {
                EquipWeapon(WeaponSlot.ExecutionerBlade);
            }
            // 3 Tuşu: Gotik Çift Namlulu Pompalı
            else if (Keyboard.current.digit3Key.wasPressedThisFrame && IsSlotUnlocked(WeaponSlot.GothicShotgun) && CurrentSlot != WeaponSlot.GothicShotgun)
            {
                EquipWeapon(WeaponSlot.GothicShotgun);
            }

            // Fare Tekerleği (Tüm Silahları Sırayla Gez)
            if (Mouse.current != null)
            {
                float scroll = Mouse.current.scroll.ReadValue().y;
                if (scroll > 0.5f)
                {
                    Cycle(1);
                }
                else if (scroll < -0.5f)
                {
                    Cycle(-1);
                }
            }
        }

        /// <summary>Equips a registered weapon; switch attempts during a quick blade strike are ignored.</summary>
        public void EquipWeapon(WeaponSlot slot)
        {
            if (!IsSlotUnlocked(slot) || _isQuickBladeActive) return;
            if (!_weaponMap.TryGetValue(slot, out WeaponBase newWeapon) || newWeapon == null)
            {
                return;
            }

            if (_activeWeapon == newWeapon) return;
            CancelPendingAutoSwitch();
            bool isSwitch = _activeWeapon != null;
            _timeSinceSwap = isSwitch ? 0f : 99f;

            if (_activeWeapon != null)
            {
                _activeWeapon.OnUnequip();
            }

            _activeWeapon = newWeapon;
            _activeWeapon.OnEquip();

            SetWeaponVisuals(slot);

            if (isSwitch && CombatAudio.Instance != null) CombatAudio.Instance.PlayWeaponSwitch();
            OnWeaponSwitched?.Invoke(slot);
        }

        private void SetWeaponVisuals(WeaponSlot slot)
        {
            if (rangedWeaponVisual != null)
            {
                rangedWeaponVisual.SetActive(slot == WeaponSlot.RepeaterArbalest);
            }
            if (meleeWeaponVisual != null)
            {
                meleeWeaponVisual.SetActive(slot == WeaponSlot.ExecutionerBlade);
            }
            if (shotgunWeaponVisual != null)
            {
                shotgunWeaponVisual.SetActive(slot == WeaponSlot.GothicShotgun);
            }
        }

        private void HandleFireInput()
        {
            if (_isQuickBladeActive) return;
            if (Pause.GamePause.IsGameplayInputBlocked) return;
            if (Mouse.current == null) return;

            if (_requireFreshFire)
            {
                if (Mouse.current.leftButton.isPressed || Mouse.current.rightButton.isPressed) return;
                _requireFreshFire = false;
                return;
            }

            // İmleç kilitli değilse, tıklama anında imleci kilitle ancak ATEŞ ETMEYİ ASLA ENGELLEME!
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }

            if (_activeWeapon == null)
            {
                EquipFirstAvailable();
                if (_activeWeapon == null) return;
            }

            // Birincil Atış (Sol Tık)
            bool primaryPressedThisFrame = Mouse.current.leftButton.wasPressedThisFrame;
            bool firePrimary = _activeWeapon.IsFullAuto
                ? Mouse.current.leftButton.isPressed
                : primaryPressedThisFrame;

            if (firePrimary && !HandlePrimaryFireTrigger(primaryPressedThisFrame))
            {
                return;
            }

            // İkincil Atış (Sağ Tık / Alt-Fire)
            if (Mouse.current.rightButton.wasPressedThisFrame && _activeWeapon.CanFireAlt)
            {
                HandleAltFireTrigger();
            }
        }

        internal bool HandlePrimaryFireTrigger(bool pressedThisFrame)
        {
            if (_activeWeapon == null) return true;

            if (autoSwitchOnEmpty && !_activeWeapon.HasPrimaryAmmo)
            {
                if (_pendingAutoSwitch) return true;
                if (pressedThisFrame && TryAutoSwitchFromEmptyWeapon()) return false;
            }

            if (_activeWeapon.CanFirePrimary)
            {
                bool hadPrimaryAmmo = _activeWeapon.HasPrimaryAmmo;
                _activeWeapon.FirePrimary();
                OnPrimaryFired?.Invoke(CurrentSlot);
                EvaluatePostFireAutoSwitch(hadPrimaryAmmo);
            }

            return true;
        }

        internal void HandleAltFireTrigger()
        {
            if (_activeWeapon == null || !_activeWeapon.CanFireAlt) return;

            bool hadPrimaryAmmo = _activeWeapon.HasPrimaryAmmo;
            _activeWeapon.FireAlt();
            EvaluatePostFireAutoSwitch(hadPrimaryAmmo);
        }

        internal void TickPendingAutoSwitch(float deltaTime)
        {
            if (!_pendingAutoSwitch) return;
            if (!autoSwitchOnEmpty || _activeWeapon == null || _activeWeapon.HasPrimaryAmmo)
            {
                CancelPendingAutoSwitch();
                return;
            }

            _pendingAutoSwitchTimer = Mathf.Max(0f, _pendingAutoSwitchTimer - deltaTime);
            if (_pendingAutoSwitchTimer <= 0f)
            {
                TryAutoSwitchFromEmptyWeapon();
            }
        }

        /// <summary>
        /// Selects the best fallback weapon when the active weapon has no primary ammo:
        /// first any other ammo-consuming weapon with enough primary ammo, then any ammo-free weapon.
        /// </summary>
        internal bool TryResolveAutoSwitchTarget(out WeaponSlot targetSlot)
        {
            for (int i = 0; i < _tickWeapons.Count; i++)
            {
                WeaponBase candidate = _tickWeapons[i];
                if (candidate == null || candidate == _activeWeapon || !IsSlotUnlocked(candidate.Slot)) continue;
                if (candidate.RequiredAmmoType != AmmoType.None && candidate.HasPrimaryAmmo)
                {
                    targetSlot = candidate.Slot;
                    return true;
                }
            }

            for (int i = 0; i < _tickWeapons.Count; i++)
            {
                WeaponBase candidate = _tickWeapons[i];
                if (candidate == null || candidate == _activeWeapon || !IsSlotUnlocked(candidate.Slot)) continue;
                if (candidate.RequiredAmmoType == AmmoType.None && candidate.HasPrimaryAmmo)
                {
                    targetSlot = candidate.Slot;
                    return true;
                }
            }

            targetSlot = CurrentSlot;
            return false;
        }

        private void EvaluatePostFireAutoSwitch(bool hadPrimaryAmmoBeforeShot)
        {
            if (!autoSwitchOnEmpty || _activeWeapon == null) return;
            if (!hadPrimaryAmmoBeforeShot || _activeWeapon.HasPrimaryAmmo) return;
            if (!TryResolveAutoSwitchTarget(out _)) return;

            if (autoSwitchDelay <= 0f)
            {
                TryAutoSwitchFromEmptyWeapon();
                return;
            }

            _pendingAutoSwitch = true;
            _pendingAutoSwitchTimer = autoSwitchDelay;
        }

        private bool TryAutoSwitchFromEmptyWeapon()
        {
            if (!TryResolveAutoSwitchTarget(out WeaponSlot targetSlot))
            {
                CancelPendingAutoSwitch();
                return false;
            }

            EquipWeapon(targetSlot);
            return true;
        }

        /// <summary>Restores a weapon without awarding a switch bonus.</summary>
        public void ApplySavedSnapshot(WeaponSlot slot)
        {
            CancelPendingAutoSwitch();
            EquipWeapon(slot);
            _timeSinceSwap = 99f;
        }

        private void CancelPendingAutoSwitch()
        {
            _pendingAutoSwitch = false;
            _pendingAutoSwitchTimer = 0f;
        }
    }
}
