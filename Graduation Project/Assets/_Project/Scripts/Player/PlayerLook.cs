using UnityEngine;
using UnityEngine.InputSystem;
using RetroFPS.Pause;

namespace RetroFPS
{
    /// <summary>
    /// Birinci şahıs kamera kontrolü (Gözden geçirilmiş ve düzeltilmiş versiyon).
    /// - Bağımsız Yaw (Gövde) ve Pitch (Kamera) rotasyonu
    /// - Ters eksen (Invert Y) desteği
    /// - Doğal FOV (Varsayılan 65 dikey = ~95 yatay derece)
    /// - Tıklama ile otomatik imleç kilitleme
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class PlayerLook : MonoBehaviour
    {
        [Header("Referanslar")]
        [Tooltip("Kamerayı taşıyan alt obje (Sadece dikey Pitch yapar).")]
        [SerializeField] private Transform cameraHolder;
        [SerializeField] private Camera playerCamera;

        [Header("Bakış Ayarları")]
        [Tooltip("Fare hassasiyeti (Standart New Input System için 0.08 - 0.15 arası idealdir)")]
        [SerializeField] private float mouseSensitivity = 0.10f;
        [SerializeField] private float sensitivityMinScale = 0.25f;
        [SerializeField] private float sensitivityMaxScale = 4f;
        private float _sensitivityScale = 1f;
        [SerializeField] private bool invertY = false;
        [SerializeField] private float minPitch = -89f;
        [SerializeField] private float maxPitch = 89f;

        [Header("Strafe Kamera Eğimi (Tilt)")]
        [SerializeField] private float tiltAngle = 2.0f;
        [SerializeField] private float tiltSpeed = 10f;
        [SerializeField] private float slideTilt = 4f;

        [Header("Dinamik FOV (Hızlandıkça Hafif Genişleme)")]
        [Tooltip("Standart FOV: 65 (16:9 ekranda ~95 derece yatay genişlik verir, balıkgözü yapmaz)")]
        [SerializeField] private float baseFOV = 65f;
        [SerializeField] private float maxFOV = 78f;
        [SerializeField] private float fovLerpSpeed = 8f;
        [SerializeField] private float fovStartSpeed = 11f;
        [SerializeField] private float fovMaxSpeed = 24f;

        [Header("Ekran Sarsıntısı (Screen Shake / Trauma)")]
        [SerializeField] private float maxShakeAngle = 3.5f;
        [SerializeField] private float shakeFrequency = 24f;
        [SerializeField] private float traumaDecay = 3.5f;
        [SerializeField] private float maxShakeOffset = 0.045f;

        private float _trauma = 0f;
        private float _impactShakeIntensity = 0f;
        private float _impactShakeTimer = 0f;
        private float _impactShakeDuration = 0.28f;
        private float _impactShakeSeed = 0f;
        private Vector3 _directionalFlinch = Vector3.zero;
        private float _flinchRecoverySpeed = 14f;

        private float _yaw = 0f;
        private float _pitch = 0f;
        private float _currentTilt = 0f;
        private PlayerMovement _movement;
        private PlayerCameraFeel _feel;

        public Camera PlayerCam => playerCamera;
        public Transform CameraHolder => cameraHolder;

        private void OnEnable()
        {
            Settings.GameSettings.Changed += CacheSensitivity;
            CacheSensitivity(Settings.GameSettings.Current);
        }

        private void OnDisable() => Settings.GameSettings.Changed -= CacheSensitivity;

        private void CacheSensitivity(Settings.GameSettingsData data) => _sensitivityScale =
            Settings.SensitivityMapping.ToScale(data.MouseSensitivity, sensitivityMinScale, sensitivityMaxScale);

        private void Awake()
        {
            if (GetComponent<Camera>() != null)
            {
                Destroy(this);
                return;
            }

            _movement = GetComponent<PlayerMovement>();
            _feel = GetComponent<PlayerCameraFeel>();
            if (_feel == null) _feel = gameObject.AddComponent<PlayerCameraFeel>();

            // Mevcut gövde rotasyonunu başlangıç yaw değeri olarak al
            _yaw = transform.eulerAngles.y;

            // Kamera ve CameraHolder otomatik tespiti / onarımı
            SetupCameraReferences();

            if (playerCamera != null)
            {
                playerCamera.fieldOfView = baseFOV;
                playerCamera.nearClipPlane = 0.05f; // Karakterin kendi içine girmesini engeller
            }

            // Karakterin kendi kapsül mesh'ini birinci şahısta gizle (görüşü kapatmasın)
            MeshRenderer mesh = GetComponent<MeshRenderer>();
            if (mesh != null)
            {
                mesh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }

            LockCursor();
        }

        /// <summary>
        /// Bakışı verilen yaw ile sıfırlar (pitch, sarsıntı, flinch, ölüm kamera açısı) ve imleci kilitler. Checkpoint retry için.
        /// </summary>
        public void ResetView(float yaw)
        {
            _yaw = yaw;
            _pitch = 0f;
            _currentTilt = 0f;
            _trauma = 0f;
            _impactShakeIntensity = 0f;
            _impactShakeTimer = 0f;
            _shakePitch = 0f;
            _shakeYaw = 0f;
            _shakeRoll = 0f;
            _directionalFlinch = Vector3.zero;
            _dashFovKick = 0f;
            if (_feel != null) _feel.ResetOffsets();
            if (playerCamera != null) playerCamera.fieldOfView = baseFOV;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            if (cameraHolder != null && cameraHolder != transform)
            {
                cameraHolder.localRotation = Quaternion.identity;
                if (_movement != null)
                    cameraHolder.localPosition = new Vector3(0f, _movement.CameraBaseHeight, 0f);
            }

            LockCursor();
        }

        private void SetupCameraReferences()
        {
            if (cameraHolder == null)
            {
                // Eğer CameraHolder adında bir alt obje varsa onu kullan
                Transform holder = transform.Find("CameraHolder");
                if (holder != null)
                {
                    cameraHolder = holder;
                }
                else
                {
                    // Yoksa kamera bul ve ebeveynini kontrol et
                    var cam = GetComponentInChildren<Camera>();
                    if (cam != null)
                    {
                        if (cam.transform.parent != null && cam.transform.parent != transform)
                        {
                            cameraHolder = cam.transform.parent;
                        }
                        else
                        {
                            // Kameranın kendisini holder olarak kullan ama göz hizasına ayarla
                            cameraHolder = cam.transform;
                        }
                    }
                }
            }

            if (playerCamera == null && cameraHolder != null)
            {
                playerCamera = cameraHolder.GetComponentInChildren<Camera>();
                if (playerCamera == null)
                    playerCamera = cameraHolder.GetComponent<Camera>();
            }

            // Başlangıç rotasyonunu ve sarsıntıları sıfırla
            if (cameraHolder != null)
            {
                cameraHolder.localRotation = Quaternion.identity;
                _pitch = 0f;
                _currentTilt = 0f;
                _trauma = 0f;
                _directionalFlinch = Vector3.zero;

                // Göz hizasını 1.55m olarak ayarla (1.80m manken ile tam göz hizası)
                if (cameraHolder != transform)
                {
                    Vector3 pos = cameraHolder.localPosition;
                    pos.y = 1.55f;
                    cameraHolder.localPosition = pos;
                }
            }
        }

        private void Update()
        {
            if (GamePause.IsGameplayInputBlocked) return;
            // Ekrana tıklandığında imleci otomatik kilitle
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                LockCursor();
            }

            HandleLook();
        }

        private void HandleLook()
        {
            if (GamePause.IsGameplayInputBlocked) return;
            if (Cursor.lockState != CursorLockMode.Locked) return;
            if (Mouse.current == null) return;

            Vector2 mouseDelta = Mouse.current.delta.ReadValue() * (mouseSensitivity * _sensitivityScale);

            _yaw += mouseDelta.x;
            float pitchDelta = invertY ? mouseDelta.y : -mouseDelta.y;
            _pitch = Mathf.Clamp(_pitch + pitchDelta, minPitch, maxPitch);

            // 1. Yatay dönüş (Yaw): Karakterin gövdesini sağa/sola döndür
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);

            // Pitch'i bu karede hemen uygula: Update'te ateş eden silahlar güncel bakışı kullansın.
            // LateUpdate yine nihai pozu (sarsıntı/feel dahil) yazar.
            ApplyCameraHolderRotation();
        }

        private void LateUpdate()
        {
            if (GamePause.IsSimulationBlocked) return;
            HandleTilt();
            HandleDynamicFOV();

            // 2. Dikey bakış (Pitch) ve Prosedürel Ekran Sarsıntısı (Screen Shake)
            float shakePitch = 0f;
            float shakeYaw = 0f;
            float shakeRoll = 0f;
            Vector3 shakePosition = Vector3.zero;

            if (_trauma > 0.001f)
            {
                _trauma = Mathf.Max(0f, _trauma - GamePause.UnscaledDeltaTime * traumaDecay);
                float shake = _trauma * _trauma;
                float time = GamePause.UnscaledTime * shakeFrequency;
                shakePitch = (Mathf.PerlinNoise(time, 0f) * 2f - 1f) * maxShakeAngle * shake;
                shakeYaw = (Mathf.PerlinNoise(0f, time) * 2f - 1f) * maxShakeAngle * shake;
                shakeRoll = (Mathf.PerlinNoise(time, time) * 2f - 1f) * (maxShakeAngle * 0.6f) * shake;
                shakePosition.x = (Mathf.PerlinNoise(time, 31.7f) * 2f - 1f) * maxShakeOffset * shake;
                shakePosition.y = (Mathf.PerlinNoise(73.1f, time) * 2f - 1f) * maxShakeOffset * shake;
            }

            if (_impactShakeTimer > 0f && _impactShakeDuration > 0.001f)
            {
                _impactShakeTimer = Mathf.Max(0f, _impactShakeTimer - GamePause.UnscaledDeltaTime);
                float u = 1f - (_impactShakeTimer / _impactShakeDuration);
                float decay = (1f - u) * (1f - u);
                float amp = _impactShakeIntensity * decay;
                float elapsed = (_impactShakeDuration - _impactShakeTimer) + _impactShakeSeed;
                shakePitch += Mathf.Sin(elapsed * 52f) * 2.4f * amp;
                shakeYaw += Mathf.Cos(elapsed * 41f) * 1.4f * amp;
                shakeRoll += Mathf.Sin(elapsed * 37f + 1.1f) * 2.2f * amp;
                shakePosition.x += Mathf.Cos(elapsed * 47f) * 0.045f * amp;
                shakePosition.y += Mathf.Sin(elapsed * 60f) * 0.085f * amp;
            }

            // Hasar yönü yaylanması (Directional Flinch Recovery)
            if (_directionalFlinch.sqrMagnitude > 0.001f)
            {
                _directionalFlinch = Vector3.Lerp(_directionalFlinch, Vector3.zero,
                    1f - Mathf.Exp(-GamePause.UnscaledDeltaTime * _flinchRecoverySpeed));
            }
            else
            {
                _directionalFlinch = Vector3.zero;
            }

            _shakePitch = shakePitch;
            _shakeYaw = shakeYaw;
            _shakeRoll = shakeRoll;

            if (cameraHolder != null && cameraHolder != transform)
            {
                Vector3 feelPosition = _feel != null ? _feel.PositionOffset : Vector3.zero;
                float baseHeight = _movement != null ? _movement.CameraBaseHeight : 1.55f;
                cameraHolder.localPosition = new Vector3(0f, baseHeight, 0f) + feelPosition + shakePosition;
                ApplyCameraHolderRotation();
            }
        }

        // Last frame's shake components, so Update can re-compose the pose with the fresh pitch
        // (weapons fire in Update along cam.forward) without double-applying any offset.
        private float _shakePitch;
        private float _shakeYaw;
        private float _shakeRoll;

        private void ApplyCameraHolderRotation()
        {
            if (cameraHolder == null || cameraHolder == transform) return;

            Vector3 feelRotation = _feel != null ? _feel.RotationOffset : Vector3.zero;
            cameraHolder.localRotation = Quaternion.Euler(
                _pitch + _shakePitch + _directionalFlinch.x - feelRotation.x,
                _shakeYaw + _directionalFlinch.y + feelRotation.y,
                _currentTilt + _shakeRoll + _directionalFlinch.z + feelRotation.z
            );
        }

        private void HandleTilt()
        {
            if (_movement == null || cameraHolder == null) return;

            float lateralVelocity = Vector3.Dot(transform.right, _movement.Velocity);
            float targetTilt = Mathf.Clamp(-lateralVelocity / Mathf.Max(0.01f, _movement.WalkSpeed) * tiltAngle,
                -tiltAngle * 1.5f, tiltAngle * 1.5f);
            if (_movement.IsSliding) targetTilt += slideTilt;
            _currentTilt = Mathf.Lerp(_currentTilt, targetTilt, Time.deltaTime * tiltSpeed);
        }

        private float _dashFovKick = 0f;

        /// <summary>
        /// Dash veya ani patlamalarda kameraya görsel bir FOV şoku / warp hissi verir.
        /// </summary>
        public void DoFovKick(float amount)
        {
            if (amount * _dashFovKick > 0f)
            {
                if (Mathf.Abs(amount) > Mathf.Abs(_dashFovKick)) _dashFovKick = amount;
            }
            else
            {
                _dashFovKick = amount;
            }
            _dashFovKick = Mathf.Clamp(_dashFovKick, -12f, 22f);
        }

        public void AddViewPunch(float pitchDegrees, float yawDegrees)
        {
            if (_feel != null) _feel.AddViewPunch(pitchDegrees, yawDegrees);
        }

        /// <summary>Forwards a three-axis camera impulse in degrees.</summary>
        public void AddViewPunch(float pitchDegrees, float yawDegrees, float rollDegrees)
        {
            if (_feel != null) _feel.AddViewPunch(pitchDegrees, yawDegrees, rollDegrees);
        }

        /// <summary>
        /// Hasar alındığında kamerayı darbenin geldiği yönün tersine doğru fiziksel olarak sarsar.
        /// </summary>
        public void AddDirectionalFlinch(Vector3 localHitDir, float intensity = 1.0f)
        {
            float pitchFlinch = -localHitDir.z * 5.0f * intensity;
            float yawFlinch = localHitDir.x * 4.0f * intensity;
            float rollFlinch = -localHitDir.x * 6.0f * intensity;

            _directionalFlinch += new Vector3(pitchFlinch, yawFlinch, rollFlinch);
            DoFovKick(2.5f * intensity);
            AddTrauma(0.40f * intensity);
        }

        /// <summary>
        /// Silah ateşlendiğinde veya ağır darbe vuruşlarında kameraya tok bir sarsıntı (trauma) ekler.
        /// </summary>
        public void AddTrauma(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        /// <summary>
        /// Yere sert çarpma (Meteor Slam vb.) anında net, sönümlü dikey/dönel kamera sarsıntısı tetikler.
        /// </summary>
        public void AddImpactShake(float intensity, float duration = 0.28f)
        {
            float clampedIntensity = Mathf.Clamp(intensity, 0f, 2f);
            if (clampedIntensity <= 0.001f) return;
            _impactShakeIntensity = _impactShakeTimer > 0f
                ? Mathf.Max(_impactShakeIntensity, clampedIntensity)
                : clampedIntensity;
            _impactShakeDuration = Mathf.Max(0.08f, duration);
            _impactShakeTimer = _impactShakeDuration;
            _impactShakeSeed = Random.Range(0f, 1.5f);
        }

        private void HandleDynamicFOV()
        {
            float kick = _dashFovKick;
            _dashFovKick = Mathf.Lerp(_dashFovKick, 0f, 1f - Mathf.Exp(-GamePause.UnscaledDeltaTime * 6f));
            if (playerCamera == null || _movement == null) return;

            float horizontalSpeed = _movement.CurrentHorizontalSpeed;
            float speedRatio = Mathf.InverseLerp(fovStartSpeed, fovMaxSpeed, horizontalSpeed);
            float targetFOV = Mathf.Lerp(baseFOV, maxFOV, speedRatio) + kick;
            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFOV,
                1f - Mathf.Exp(-GamePause.UnscaledDeltaTime * fovLerpSpeed));
        }

        public void LockCursor()
        {
            if (GamePause.IsGameplayInputBlocked) return;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
