using UnityEngine;
using UnityEngine.InputSystem;
using RetroFPS.Stats;
using RetroFPS.Player;
using RetroFPS.Run.Cards;

namespace RetroFPS
{
    /// <summary>
    /// Fast-Paced Retro Boomer Shooter Karakter Kontrolcüsü.
    /// Quake/ULTRAKILL fiziği: İvmelenme, Strafe-Jumping, Bunny-Hop, Slide ve I-Frame Dash içerir.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        [Header("Zemin Hareketi")]
        [SerializeField] private float walkSpeed = 8.0f;
        [SerializeField] private float crouchSpeed = 3.8f;
        [SerializeField] private float groundAcceleration = 18f;
        [SerializeField] private float groundFriction = 8.5f;
        [SerializeField] private float landingFrictionGrace = 0.08f;

        [Header("Hava Hareketi & Bunny Hop (Quake Physics)")]
        [SerializeField] private float airAcceleration = 4.0f;
        [SerializeField] private float airWishSpeed = 3.5f; // Hava yönlendirme hedef hızı
        [SerializeField] private float maxAirSpeed = 11.5f;  // Bunny-hop hız tavanı (Parkur hissini önler, kontrollü hız verir)
        [SerializeField] private float jumpForce = 7.2f;
        [SerializeField] private float gravity = 25f;
        [SerializeField] private float airOverspeedDecay = 2.5f;
        [SerializeField] private float fallGravityMultiplier = 1.3f;

        [Header("Slide (Kayma)")]
        [SerializeField] private float slideBoost = 13.0f;
        [SerializeField] private float slideFriction = 3.2f;
        [SerializeField] private float minSlideSpeed = 4.0f;
        [SerializeField] private float slideHeight = 1.0f;
        [SerializeField] private float normalHeight = 2.0f;
        [SerializeField] private float slideCameraY = 0.65f;
        [SerializeField] private float normalCameraY = 1.55f;
        [SerializeField] private float slideDurationMax = 0.85f;
        [SerializeField] private float slideJumpSpeedBonus = 1.5f;
        [SerializeField] private float cameraHeightLerpSpeed = 14f;

        [Header("Dash (Atılma & I-Frames)")]
        [SerializeField] private float dashSpeed = 30f;
        [SerializeField] private float dashDuration = 0.25f;
        [SerializeField] private int maxDashCharges = 3;
        [SerializeField] private float dashRechargeTime = 1.7f;

        [Header("Lunge feedback")]
        [SerializeField] private float lungeFov = 14f;

        [Header("Referanslar")]
        [SerializeField] private Transform cameraHolder;

        // Bileşenler ve dahili durumlar
        private CharacterController _controller;
        private PlayerLook _look;
        private Vector3 _velocity;
        private Vector2 _inputVector;
        private bool _isGrounded;
        private float _airborneMinVelocityY;
        private float _airborneTime;
        private float _landingFrictionTimer;
        private const float LandingFrictionMinImpactSpeed = 3f;
        private const float LandingFrictionMinAirTime = 0.1f;
        private float _cameraTargetHeight;
        private float _cameraBaseHeight;

        // Slide & Crouch durumları
        private bool _isSliding;
        private bool _isCrouching;
        private bool _crouchHeld;
        private readonly Collider[] _standCheckBuffer = new Collider[8];
        private float _slideTimer;
        private Vector3 _slideDirection;

        // Dash durumları
        private bool _isDashing;
        private float _dashTimer;
        private float _activeDashDuration;
        // A second dash can begin before the first ember detonates.
        private readonly float[] _ashBlastTimers = new float[12];
        private readonly Vector3[] _ashBlastOrigins = new Vector3[12];
        private int _ashBlastCount;
        private Vector3 _dashDirection;
        private PlayerEnergy _energy;
        private bool _isInvincible;

        // Grapple Hook (Kanca ile Çekilme) durumları
        private bool _isGrappling;
        private GrappleMode _grappleMode;
        private GrappleSwingState _swingState;
        private Vector3 _grappleTargetPoint;
        private Transform _grappleTargetTransform;
        private Vector3 _grappleTargetOffset;
        private float _grappleSpeed = 28f;
        private float _grappleTimer;
        private const float GrappleStopDistance = 2.0f;
        private const float GrappleMaxDuration = 1.6f;

        // Cellat Kılıcı Lunge & Meteor Slam Durumları
        private bool _isLunging;
        private float _lungeTimer;
        private float _lungeSpeed;
        private Vector3 _lungeDirection;
        private System.Action _onLungeFinished;

        private bool _isMeteorSlamming;
        private float _meteorSlamSpeed;
        private System.Action _onMeteorLanded;

        private float _effectiveWalkSpeed;
        private bool _inMovementStep;
        private float EffectiveWalkSpeed => _inMovementStep ? _effectiveWalkSpeed : WalkSpeed;

        private float _speedBoostMultiplier = 1.0f;
        private float _speedBoostTimer = 0f;

        // Jump tamponu & Coyote time
        private float _jumpBufferTimer;
        private float _coyoteTimer;
        private const float JumpBufferDuration = 0.15f;
        private const float CoyoteDuration = 0.12f;

        // Dışarıya açık özellikler (Getters) & Olaylar
        public event System.Action OnGrappleEnded;
        public event System.Action OnJumped;
        public event System.Action<float> OnLanded;
        public event System.Action OnDashStarted;
        public event System.Action OnSlideStarted;
        public event System.Action OnSlideEnded;
        public Vector3 Velocity => _velocity;
        public float WalkSpeed => PlayerStats.Get(StatId.MoveSpeed, walkSpeed);
        public float CameraBaseHeight => _cameraBaseHeight;
        public Vector2 InputVector => _inputVector;
        public float CurrentHorizontalSpeed => new Vector3(_velocity.x, 0f, _velocity.z).magnitude;
        public bool IsGrounded => _isGrounded;
        public bool IsSliding => _isSliding;
        public bool IsCrouching => _isCrouching;
        /// <summary>Current capsule height in metres.</summary>
        public float CurrentHeight => _controller != null ? _controller.height : ((_isCrouching || _isSliding) ? slideHeight : normalHeight);
        /// <summary>Enemy aim offset above the player's feet.</summary>
        public float BodyCenterHeight => CurrentHeight * 0.55f;
        /// <summary>Only a non-sliding crouch reduces initial detection range.</summary>
        public bool IsStealthCrouched => _isCrouching && !_isSliding;
        public bool IsDashing => _isDashing;
        public bool IsGrappling => _isGrappling;
        /// <summary>True while swinging from a level anchor.</summary>
        public bool IsSwingGrappling => _isGrappling && _grappleMode == GrappleMode.Swing;
        public bool IsLunging => _isLunging;
        /// <summary>Base FOV kick shared by lunge and its additional chain-reset feedback.</summary>
        public float LungeFov => lungeFov;
        public bool IsMeteorSlamming => _isMeteorSlamming;
        public bool IsInvincible => _isInvincible;
        public int CurrentDashCharges => _energy != null ? _energy.Current : maxDashCharges;
        public int MaxDashCharges => _energy != null ? _energy.Max : maxDashCharges;
        public float DashRechargeNormalized => _energy != null ? _energy.RechargeNormalized : 1f;
        public event System.Action<int, int> OnDashChargesChanged;

        public void RestoreAllDashCharges() => EnsureEnergy().RestoreAll();
        public void RestoreDashCharge(int count = 1) => EnsureEnergy().Restore(count);

        private PlayerEnergy EnsureEnergy()
        {
            if (_energy != null) return _energy;
            _energy = GetComponent<PlayerEnergy>() ?? gameObject.AddComponent<PlayerEnergy>();
            _energy.ConfigureBase(maxDashCharges, dashRechargeTime);
            _energy.OnEnergyChanged -= ForwardEnergyChanged;
            _energy.OnEnergyChanged += ForwardEnergyChanged;
            return _energy;
        }

        private void ForwardEnergyChanged(int current, int max) => OnDashChargesChanged?.Invoke(current, max);

        private void OnDestroy()
        {
            if (_energy != null) _energy.OnEnergyChanged -= ForwardEnergyChanged;
        }

        public Vector3 GrappleTargetPoint => (_grappleTargetTransform != null) ? (_grappleTargetTransform.position + _grappleTargetOffset) : _grappleTargetPoint;

        private void Awake()
        {
            // Eğer bu script yanlışlıkla bir Camera objesine eklendiyse hemen kendini ve CharacterController'ı yok et
            if (GetComponent<Camera>() != null)
            {
                CharacterController camCC = GetComponent<CharacterController>();
                if (camCC != null) Destroy(camCC);
                Destroy(this);
                return;
            }

            _controller = GetComponent<CharacterController>();
            _look = GetComponent<PlayerLook>();
            _controller.height = normalHeight;
            _controller.center = new Vector3(0f, normalHeight * 0.5f, 0f);

            EnsureEnergy();

            if (normalCameraY <= 0f) normalCameraY = 1.55f;
            if (slideCameraY <= 0f) slideCameraY = 0.65f;

            ResolveCameraHolder();
            ApplyCameraHeight(normalCameraY);
            _cameraBaseHeight = _cameraTargetHeight;
        }

        private void Start()
        {
            // Sahne başlangıcında göz hizasını kesin olarak garantiye al
            ApplyCameraHeight(normalCameraY);
        }

        private void OnDisable()
        {
            // Player death disables movement; never retain a landing callback across revival.
            _ashBlastCount = 0;
            _isMeteorSlamming = false;
            _onMeteorLanded = null;
        }

        private void ResolveCameraHolder()
        {
            if (cameraHolder == null)
            {
                Transform holder = transform.Find("CameraHolder");
                if (holder != null)
                {
                    cameraHolder = holder;
                }
                else
                {
                    var cam = GetComponentInChildren<Camera>();
                    if (cam != null)
                    {
                        cameraHolder = (cam.transform.parent != null && cam.transform.parent != transform)
                            ? cam.transform.parent
                            : cam.transform;
                    }
                }
            }
        }

        /// <summary>
        /// Oyuncuyu güvenle ışınlar ve tüm hareket durumlarını (dash, slide, kanca, lunge, slam) sıfırlar. Checkpoint retry için.
        /// </summary>
        public void TeleportTo(Vector3 position, Quaternion rotation)
        {
            if (_isSliding) StopSlide();
            ClearGrapple();
            _isLunging = false;
            _onLungeFinished = null;
            _isMeteorSlamming = false;
            _onMeteorLanded = null;
            _isDashing = false;
            _ashBlastCount = 0;
            _isInvincible = false;
            _isSliding = false;
            _isCrouching = false;
            _velocity = Vector3.zero;
            _speedBoostMultiplier = 1f;
            _speedBoostTimer = 0f;
            RestoreAllDashCharges();
            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
            _isGrounded = false;
            _airborneMinVelocityY = 0f;
            _airborneTime = 0f;
            _landingFrictionTimer = 0f;

            if (_controller != null)
            {
                bool wasEnabled = _controller.enabled;
                _controller.enabled = false; // CharacterController aktifken transform ataması ezilir
                _controller.height = normalHeight;
                _controller.center = new Vector3(0f, normalHeight * 0.5f, 0f);
                transform.SetPositionAndRotation(position, rotation);
                _controller.enabled = wasEnabled;
            }
            else
            {
                transform.SetPositionAndRotation(position, rotation);
            }

            ApplyCameraHeight(normalCameraY);
            _cameraBaseHeight = _cameraTargetHeight;
        }

        private void ApplyCameraHeight(float heightY)
        {
            _cameraTargetHeight = heightY;
        }

        /// <summary>Replaces vertical momentum and adds the pad's horizontal boost.</summary>
        public void Launch(Vector3 worldVelocity)
        {
            if (_isSliding) StopSlide(false);
            if (_isCrouching) StopCrouch();
            if (_isGrappling) StopGrapple();
            _isDashing = false;
            _isLunging = false;
            _isInvincible = false;
            _onLungeFinished = null;
            _isMeteorSlamming = false;
            _onMeteorLanded = null;
            _isGrounded = false;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            _velocity = new Vector3(_velocity.x + worldVelocity.x, worldVelocity.y, _velocity.z + worldVelocity.z);
        }

        /// <summary>Adds an external velocity impulse; optionally cancels downward fall speed before an upward launch.</summary>
        public void AddImpulse(Vector3 worldVelocity, bool cancelDownwardVelocity = false)
        {
            if (_isDashing || _isGrappling || _isLunging || _isMeteorSlamming) return;
            if (_isSliding) StopSlide(false);
            if (_isCrouching) StopCrouch();

            // Ground adhesion or downward fall speed should not swallow an intentional upward launch.
            if (worldVelocity.y > 0f && _velocity.y < 0f && (_isGrounded || cancelDownwardVelocity))
                _velocity.y = 0f;
            _velocity += worldVelocity;
            if (_isGrounded && worldVelocity.y > 0f)
            {
                _isGrounded = false;
                _coyoteTimer = 0f;
            }
        }

        private void Update()
        {
            if (Pause.GamePause.IsGameplayInputBlocked)
            {
                _inputVector = Vector2.zero;
                _jumpBufferTimer = 0f;
                return;
            }
            if (_ashBlastCount > 0) TickAshBlasts(Time.deltaTime);
            _effectiveWalkSpeed = WalkSpeed;
            _inMovementStep = true;
            _landingFrictionTimer = Mathf.Max(0f, _landingFrictionTimer - Time.deltaTime);
            CheckGround();
            ReadInput();

            // Adrenalin hız bonusu sayacı
            if (_speedBoostTimer > 0f)
            {
                _speedBoostTimer -= Time.deltaTime;
                if (_speedBoostTimer <= 0f)
                {
                    _speedBoostMultiplier = 1.0f;
                }
            }

            // Hareket durum makineleri
            if (_isDashing)
            {
                ExecuteDash();
            }
            else if (_isGrappling)
            {
                ExecuteGrapple();
            }
            else if (_isLunging)
            {
                ExecuteLunge();
            }
            else if (_isMeteorSlamming)
            {
                ExecuteMeteorSlam();
            }
            else
            {
                _coyoteTimer = _isGrounded ? CoyoteDuration : _coyoteTimer - Time.deltaTime;
                bool jumped = HandleJump();
                if (!jumped && _isGrounded)
                {
                    if (_isSliding)
                    {
                        ExecuteSlide();
                    }
                    else
                    {
                        ExecuteGroundMove();
                    }
                }
                else if (!jumped)
                {
                    if (_isSliding) StopSlide(_crouchHeld);
                    ExecuteAirMove();
                }

                // Yerçekimi
                ApplyGravity();
            }

            // Nihai hareketi uygula
            if (!_isGrounded)
            {
                _airborneMinVelocityY = Mathf.Min(_airborneMinVelocityY, _velocity.y);
                _airborneTime += Time.deltaTime;
            }
            _controller.Move(_velocity * Time.deltaTime);
            CheckGround();
            _cameraBaseHeight = Mathf.Lerp(_cameraBaseHeight, _cameraTargetHeight,
                1f - Mathf.Exp(-cameraHeightLerpSpeed * Time.deltaTime));

            // Zemin Güvenlik Ağı: Karakterin zemin altına gömülmesini veya düşmesini kesin olarak engeller
            if (transform.position.y < 0f)
            {
                _controller.enabled = false;
                Vector3 safePos = transform.position;
                safePos.y = 0.05f;
                transform.position = safePos;
                _controller.enabled = true;
                _velocity.y = 0f;
            }
            _inMovementStep = false;
        }

        #region Girdi Okuma
        private void ReadInput()
        {
            _crouchHeld = false;
            if (Keyboard.current == null) return;

            // WASD Hareketi
            float x = 0f;
            float z = 0f;
            if (Keyboard.current.wKey.isPressed) z += 1f;
            if (Keyboard.current.sKey.isPressed) z -= 1f;
            if (Keyboard.current.dKey.isPressed) x += 1f;
            if (Keyboard.current.aKey.isPressed) x -= 1f;

            _inputVector = new Vector2(x, z).normalized;

            // Zıplama tamponu
            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                _jumpBufferTimer = JumpBufferDuration;
            }
            else
            {
                _jumpBufferTimer -= Time.deltaTime;
            }

            // Dash tetikleme (Sol Shift)
            if (Keyboard.current.leftShiftKey.wasPressedThisFrame)
            {
                TryDash();
            }

            // Crouch ve Slide girdi kontrolleri
            _crouchHeld = Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.cKey.isPressed;
            bool crouchJustPressed = Keyboard.current.leftCtrlKey.wasPressedThisFrame || Keyboard.current.cKey.wasPressedThisFrame;

            if (_isDashing || _isGrappling || _isLunging || _isMeteorSlamming) return;

            // 1. Slide: YALNIZCA tuşa basıldığı o ilk karede ve yeterli hız varsa tetiklenir
            if (crouchJustPressed && !_isSliding && _isGrounded && CurrentHorizontalSpeed > minSlideSpeed)
            {
                StartSlide();
            }
            // 2. Normal çömel (Crouch): Yavaşken basıldığında veya Ctrl basılı tutulup yere inildiğinde/yetenek bitince
            else if (_crouchHeld && !_isSliding && !_isCrouching && _isGrounded)
            {
                StartCrouch();
            }
            // 3. Normal çömelmede tuş bırakıldığında ayağa kalk (Slide sürerken asla yarıda kesilmez)
            else if (!_crouchHeld && _isCrouching && !_isSliding)
            {
                StopCrouch();
            }
        }
        #endregion

        #region Zemin Kontrolü & Sürtünme
        private void CheckGround()
        {
            bool wasGrounded = _isGrounded;
            // A controller can report its previous ground contact during an upward launch.
            _isGrounded = _controller.isGrounded && _velocity.y <= 0f;
            if (!_isGrounded)
            {
                _airborneMinVelocityY = Mathf.Min(_airborneMinVelocityY, _velocity.y);
            }
            else if (!wasGrounded)
            {
                float impactSpeed = -Mathf.Min(_airborneMinVelocityY, _velocity.y);
                float airTime = _airborneTime;
                _airborneMinVelocityY = 0f;
                _airborneTime = 0f;
                // Merdiven/rampa titremesinde (kısa zemin kaybı) sürtünme muafiyeti verme; sadece gerçek inişler.
                if (impactSpeed > LandingFrictionMinImpactSpeed || airTime > LandingFrictionMinAirTime)
                {
                    _landingFrictionTimer = landingFrictionGrace;
                }
                OnLanded?.Invoke(Mathf.Max(0f, impactSpeed));
            }

            // KarakterController zemin kontrolü dik inişlerde bazen titreme yapabilir;
            // Velocity y negatifken küçük bir değerde tutarak zemine yapışmasını sağlarız.
            if (_isGrounded && _velocity.y < 0f)
            {
                _velocity.y = -2f;
            }
        }

        private void ApplyFriction(float frictionFactor)
        {
            Vector3 horizontalVelocity = new Vector3(_velocity.x, 0f, _velocity.z);
            float speed = horizontalVelocity.magnitude;

            if (speed < 0.001f)
            {
                _velocity.x = 0f;
                _velocity.z = 0f;
                return;
            }

            float drop = speed * frictionFactor * Time.deltaTime;
            float newSpeed = Mathf.Max(speed - drop, 0f);

            horizontalVelocity = horizontalVelocity * (newSpeed / speed);
            _velocity.x = horizontalVelocity.x;
            _velocity.z = horizontalVelocity.z;
        }
        #endregion

        #region Zemin & Hava Fiziği (Quake Accelerate)
        private void ExecuteGroundMove()
        {
            Vector3 wishDir = transform.right * _inputVector.x + transform.forward * _inputVector.y;
            wishDir.Normalize();

            if (_landingFrictionTimer <= 0f) ApplyFriction(groundFriction);
            float targetSpeed = _isCrouching ? crouchSpeed : (EffectiveWalkSpeed * _speedBoostMultiplier);
            Accelerate(wishDir, targetSpeed, groundAcceleration);
        }

        private void ExecuteAirMove()
        {
            Vector3 wishDir = transform.right * _inputVector.x + transform.forward * _inputVector.y;
            wishDir.Normalize();

            float previousSpeed = CurrentHorizontalSpeed;
            // Keep Quake steering, but input cannot increase existing overspeed.
            Accelerate(wishDir, airWishSpeed * _speedBoostMultiplier, airAcceleration);

            Vector3 horizontalVel = new Vector3(_velocity.x, 0f, _velocity.z);
            float currentAirCap = maxAirSpeed * _speedBoostMultiplier;
            float allowedSpeed = previousSpeed > currentAirCap
                ? Mathf.MoveTowards(previousSpeed, currentAirCap, airOverspeedDecay * Time.deltaTime)
                : currentAirCap;
            if (horizontalVel.magnitude > allowedSpeed)
            {
                horizontalVel = horizontalVel.normalized * allowedSpeed;
                _velocity.x = horizontalVel.x;
                _velocity.z = horizontalVel.z;
            }
        }

        private void Accelerate(Vector3 wishDir, float targetSpeed, float accel)
        {
            if (wishDir.sqrMagnitude < 0.001f) return;

            // Mevcut hızın gitmek istenen yöndeki izdüşümü
            float currentSpeedInWishDir = Vector3.Dot(_velocity, wishDir);
            float speedToAdd = targetSpeed - currentSpeedInWishDir;

            if (speedToAdd <= 0f) return;

            float accelSpeed = accel * targetSpeed * Time.deltaTime;
            accelSpeed = Mathf.Min(accelSpeed, speedToAdd);

            _velocity += wishDir * accelSpeed;
        }

        private void ApplyGravity()
        {
            float multiplier = !_isGrounded && _velocity.y < 0f ? fallGravityMultiplier : 1f;
            _velocity.y -= gravity * multiplier * Time.deltaTime;
        }
        #endregion

        #region Zıplama & Bunny Hop
        private bool HandleJump()
        {
            // Zıplama şartı: Tampon süresi içinde basıldıysa ve (yerdeysek veya coyote time aktifse)
            if (_jumpBufferTimer > 0f && (_isGrounded || _coyoteTimer > 0f))
            {
                if (_isSliding)
                {
                    StopSlide();
                    Vector3 horizontal = new Vector3(_velocity.x, 0f, _velocity.z);
                    float speed = horizontal.magnitude;
                    float bonus = Mathf.Min(slideJumpSpeedBonus, Mathf.Max(0f, maxAirSpeed + 4f - speed));
                    if (speed > 0.001f) _velocity += horizontal * (bonus / speed);
                }
                if (_isCrouching) StopCrouch();
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                _velocity.y = jumpForce;
                _isGrounded = false;
                _airborneMinVelocityY = 0f;
                _airborneTime = 0f;
                OnJumped?.Invoke();
                return true;
            }
            return false;
        }
        #endregion

        #region Slide (Kayma) & Crouch (Çömelme) Mekaniği
        private void StartSlide()
        {
            _isSliding = true;
            _isCrouching = false;
            _slideTimer = slideDurationMax;

            // Kayma yönü mevcut yatay hareket yönüdür
            Vector3 hVel = new Vector3(_velocity.x, 0f, _velocity.z);
            _slideDirection = hVel.sqrMagnitude > 1f ? hVel.normalized : transform.forward;

            // Hız patlaması ekle
            _velocity = _slideDirection * Mathf.Max(hVel.magnitude, slideBoost);

            // Kapsülü ve kamerayı küçült
            SetPlayerHeight(slideHeight, slideCameraY);
            OnSlideStarted?.Invoke();
        }

        private void ExecuteSlide()
        {
            _slideTimer -= Time.deltaTime;

            // Sürtünme ile hızın dengeli sönümlenmesi
            ApplyFriction(slideFriction);

            // Slide süresi tamamen dolana kadar karakter ayağa kalkamaz
            if (_slideTimer <= 0f)
            {
                StopSlide(_crouchHeld);
            }
        }

        private void StopSlide(bool transitionToCrouch = false)
        {
            if (!_isSliding) return;
            if (!transitionToCrouch && !CanStandUp()) transitionToCrouch = true;
            _isSliding = false;

            if (transitionToCrouch)
            {
                _isCrouching = true;
                SetPlayerHeight(slideHeight, slideCameraY);
            }
            else
            {
                _isCrouching = false;
                SetPlayerHeight(normalHeight, normalCameraY);
            }
            OnSlideEnded?.Invoke();
        }

        private void StartCrouch()
        {
            _isCrouching = true;
            SetPlayerHeight(slideHeight, slideCameraY);
        }

        /// <summary>Checks whether the standing capsule fits without overlapping external geometry.</summary>
        public bool CanStandUp()
        {
            if (_controller == null) return true;
            float radius = Mathf.Max(0.05f, _controller.radius - 0.04f);
            float bottomY = radius + 0.05f;
            float topY = Mathf.Max(bottomY, normalHeight - radius - 0.02f);
            Vector3 feet = transform.position;
            int count = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * bottomY, feet + Vector3.up * topY,
                radius, _standCheckBuffer, GameLayers.GroundMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = _standCheckBuffer[i];
                if (hit != _controller && !hit.transform.IsChildOf(transform)) return false;
            }
            return true;
        }

        private void StopCrouch()
        {
            if (!CanStandUp()) return;
            _isCrouching = false;
            SetPlayerHeight(normalHeight, normalCameraY);
        }

        private void SetPlayerHeight(float height, float cameraY)
        {
            _controller.height = height;
            _controller.center = new Vector3(0f, height * 0.5f, 0f);

            ApplyCameraHeight(cameraY);
        }
        #endregion

        #region Dash (Atılma & I-Frames)
        private void TickAshBlasts(float deltaTime)
        {
            for (int i = _ashBlastCount - 1; i >= 0; i--)
            {
                _ashBlastTimers[i] -= deltaTime;
                if (_ashBlastTimers[i] > 0f) continue;
                Vector3 origin = _ashBlastOrigins[i];
                int last = --_ashBlastCount;
                _ashBlastTimers[i] = _ashBlastTimers[last];
                _ashBlastOrigins[i] = _ashBlastOrigins[last];
                MechanicalCardEffects.TriggerAoEBlast(origin, 3.5f, 55f, 0f, 0f, transform.root);
            }
        }

        private void TryDash()
        {
            if (_isDashing || !EnsureEnergy().TryConsume(1)) return;
            if (_isSliding) StopSlide(false);
            if (_isCrouching) StopCrouch();
            _isDashing = true;
            _isInvincible = true; // Hasar almama penceresi (I-Frame)
            bool ashWake = MechanicalCardEffects.HasAshWake;
            bool ashWakeCurse = MechanicalCardEffects.HasAshWakeCurse;
            _activeDashDuration = Mathf.Max(0.05f, dashDuration - (ashWakeCurse ? 0.04f : 0f));
            _dashTimer = _activeDashDuration;
            if (ashWake && _ashBlastCount < _ashBlastTimers.Length)
            {
                _ashBlastTimers[_ashBlastCount] = 0.6f;
                _ashBlastOrigins[_ashBlastCount++] = transform.position;
            }

            // Dash yönü: Girdi varsa o yöne, yoksa baktığı yöne
            Vector3 inputDir = transform.right * _inputVector.x + transform.forward * _inputVector.y;
            _dashDirection = inputDir.sqrMagnitude > 0.01f ? inputDir.normalized : transform.forward;

            // Dash sırasında dikey yerçekimini sıfırla, ani patlama hızını ver
            _velocity = _dashDirection * dashSpeed;
            _velocity.y = 0f;
            OnDashStarted?.Invoke();

            // Kameraya hissedilir ve tatmin edici FOV şoku ver (Warp darbesi)
            if (_look != null)
            {
                _look.DoFovKick(16f);
            }
        }

        private void ExecuteDash()
        {
            _dashTimer -= Time.deltaTime;

            // Dinamik Easing Out: İlk anlarda yüksek hız korunarak belirgin bir mesafe (~7 metre) kat edilir
            float t = 1f - Mathf.Clamp01(_dashTimer / _activeDashDuration);
            float currentSpeed = Mathf.Lerp(dashSpeed, EffectiveWalkSpeed * 1.25f, Mathf.Pow(t, 1.5f));
            _velocity = _dashDirection * currentSpeed;

            if (_dashTimer <= 0f)
            {
                _isDashing = false;
                _isInvincible = false;
                _velocity = _dashDirection * EffectiveWalkSpeed;
            }
        }
        #endregion

        #region Grapple Hook (Kanca ile Çekilme)
        /// <summary>
        /// Starts an enemy pull or a steerable level-anchor swing.
        /// </summary>
        public void StartGrapple(Vector3 targetPoint, float speed = 28f, Transform targetTransform = null,
            GrappleMode mode = GrappleMode.Pull)
        {
            _isMeteorSlamming = false;
            _onMeteorLanded = null;
            _isGrappling = true;
            _grappleMode = mode;
            _grappleTargetPoint = targetPoint;
            _grappleTargetTransform = targetTransform;
            _grappleTargetOffset = (targetTransform != null) ? (targetPoint - targetTransform.position) : Vector3.zero;
            _grappleSpeed = Mathf.Max(speed, 16f);
            _grappleTimer = 0f;

            if (_isSliding) StopSlide(false);
            if (_isCrouching) StopCrouch();
            _isDashing = false;

            if (mode == GrappleMode.Swing)
            {
                _isGrounded = false;
                _coyoteTimer = 0f;
                _jumpBufferTimer = 0f;
                _swingState = GrappleSwingSolver.Begin(transform.position + Vector3.up, targetPoint,
                    SwingCameraForward, _velocity, GrappleSwingConfig.Default, out _velocity);
            }
            if (_look != null) _look.DoFovKick(10f);
        }

        /// <summary>
        /// Kanca çekilmesini sonlandırır. keepMomentum true ise kazanılan kinetik hız korunur.
        /// </summary>
        public void StopGrapple(bool keepMomentum = true)
        {
            if (!_isGrappling) return;

            bool wasSwing = IsSwingGrappling;
            ClearGrapple();

            if (!keepMomentum)
            {
                _velocity = Vector3.zero;
            }
            else if (wasSwing)
            {
                _velocity = GrappleSwingSolver.ComputeManualReleaseVelocity(_velocity, GrappleSwingConfig.Default);
            }
            else
            {
                Vector3 horiz = new Vector3(_velocity.x, 0f, _velocity.z);
                if (horiz.magnitude > EffectiveWalkSpeed * 1.4f)
                {
                    _velocity = horiz.normalized * (EffectiveWalkSpeed * 1.55f) + Vector3.up * Mathf.Max(_velocity.y, 3.2f);
                }
            }

            OnGrappleEnded?.Invoke();
        }

        private void ClearGrapple()
        {
            _isGrappling = false;
            _grappleTargetTransform = null;
            _grappleTargetOffset = Vector3.zero;
            _grappleMode = GrappleMode.Pull;
        }

        private Vector3 SwingCameraForward => _look != null && _look.PlayerCam != null
            ? _look.PlayerCam.transform.forward : transform.forward;

        private void ExecuteSwingGrapple()
        {
            Vector3 forward = SwingCameraForward;
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                Vector3 launch = GrappleSwingSolver.ComputeJumpCancelVelocity(_velocity, forward,
                    _swingState.SwingForward, jumpForce, GrappleSwingConfig.Default);
                _jumpBufferTimer = 0f;
                ClearGrapple();
                _velocity = launch;
                OnGrappleEnded?.Invoke();
                OnJumped?.Invoke();
                if (_look != null) _look.DoFovKick(14f);
                return;
            }

            forward.y = 0f;
            forward = forward.sqrMagnitude > 0.0001f ? forward.normalized : _swingState.SwingForward;
            Vector3 steer = _inputVector.sqrMagnitude > 0.01f
                ? forward * _inputVector.y + Vector3.Cross(Vector3.up, forward) * _inputVector.x
                : forward;
            GrappleSwingStepResult result = GrappleSwingSolver.Step(ref _swingState, transform.position + Vector3.up,
                GrappleTargetPoint, _velocity, steer, Time.deltaTime, GrappleSwingConfig.Default);
            if (result.ShouldAutoRelease)
            {
                ClearGrapple();
                _velocity = result.AutoReleaseVelocity;
                OnGrappleEnded?.Invoke();
                if (_look != null) _look.DoFovKick(12f);
                return;
            }
            _velocity = result.Velocity;
        }

        private void ExecuteGrapple()
        {
            if (_grappleMode == GrappleMode.Swing)
            {
                ExecuteSwingGrapple();
                return;
            }
            _grappleTimer += Time.deltaTime;

            Vector3 currentTarget = GrappleTargetPoint;
            Vector3 playerCenter = transform.position + Vector3.up * 1.0f;
            Vector3 toTarget = currentTarget - playerCenter;
            float distance = toTarget.magnitude;

            // 1. Slingshot Jump Cancel: Space'e basılırsa kanca kopar ve ileri fırlar
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                Vector3 launchDir = (_look != null && _look.PlayerCam != null) ? _look.PlayerCam.transform.forward : toTarget.normalized;
                _velocity = launchDir * (_grappleSpeed * 0.95f) + Vector3.up * jumpForce * 1.2f;
                StopGrapple(true);
                OnJumped?.Invoke();
                if (_look != null) _look.DoFovKick(14f);
                return;
            }

            // 2. Hedefe temas veya zaman aşımı
            if (distance <= GrappleStopDistance || _grappleTimer >= GrappleMaxDuration)
            {
                StopGrapple(true);
                return;
            }

            // 3. Hedefe doğru ivmeli çekilme
            Vector3 pullDir = toTarget.normalized;
            _velocity = pullDir * _grappleSpeed;
        }
        #endregion

        #region Cellat Kılıcı Hareket Entegrasyonu (Lunge, Slam & Adrenalin)
        /// <summary>
        /// Kılıçla ileriye doğru sert ve ivmeli bir infaz atılması (Lunge) gerçekleştirir.
        /// </summary>
        public void StartLunge(Vector3 direction, float speed = 28f, float duration = 0.22f,
            System.Action onFinished = null, bool invulnerable = true)
        {
            _isLunging = true;
            _isInvincible = invulnerable;
            _lungeDirection = direction.sqrMagnitude > 0.01f ? direction.normalized : transform.forward;
            _lungeSpeed = speed;
            _lungeTimer = duration;
            _onLungeFinished = onFinished;

            if (_isSliding) StopSlide(false);
            if (_isCrouching) StopCrouch();
            _isDashing = false;
            ClearGrapple();
            _isMeteorSlamming = false;
            _onMeteorLanded = null;

            _velocity = _lungeDirection * _lungeSpeed;

            if (_look != null)
            {
                _look.DoFovKick(lungeFov);
            }
        }

        public void StopLunge()
        {
            if (!_isLunging) return;
            _isLunging = false;
            _isInvincible = false;
            _velocity = _lungeDirection * (EffectiveWalkSpeed * 1.35f);
            var cb = _onLungeFinished;
            _onLungeFinished = null;
            cb?.Invoke();
        }

        private void ExecuteLunge()
        {
            _lungeTimer -= Time.deltaTime;
            _velocity = _lungeDirection * _lungeSpeed;

            if (_lungeTimer <= 0f)
            {
                StopLunge();
            }
        }

        /// <summary>
        /// Havada iken kılıçla yere dikey/sert çakılma (Meteor Slam) başlatır.
        /// </summary>
        public void StartMeteorSlam(float downwardSpeed = 34f, System.Action onLanded = null)
        {
            _isMeteorSlamming = true;
            _meteorSlamSpeed = downwardSpeed;
            _onMeteorLanded = onLanded;

            if (_isSliding) StopSlide(false);
            if (_isCrouching) StopCrouch();
            _isDashing = false;
            ClearGrapple();
            _isLunging = false;
            _isInvincible = false;
            _onLungeFinished = null;

            _velocity = new Vector3(_velocity.x * 0.25f, -_meteorSlamSpeed, _velocity.z * 0.25f);

            if (_look != null)
            {
                _look.DoFovKick(14f);
            }
        }

        private void ExecuteMeteorSlam()
        {
            _velocity = new Vector3(_velocity.x * 0.85f, -_meteorSlamSpeed, _velocity.z * 0.85f);

            if (_isGrounded)
            {
                _isMeteorSlamming = false;
                _velocity = Vector3.zero;
                var cb = _onMeteorLanded;
                _onMeteorLanded = null;
                cb?.Invoke();

                // The blade supplies height-scaled landing feedback when it owns the slam.
                if (_look != null && cb == null)
                {
                    _look.AddTrauma(0.42f);
                }
            }
        }

        /// <summary>
        /// İnfaz gerçekleştiğinde geçici adrenalin hız patlaması uygular.
        /// </summary>
        public void ApplySpeedBoost(float multiplier = 1.35f, float duration = 1.2f)
        {
            _speedBoostMultiplier = Mathf.Max(_speedBoostMultiplier, multiplier);
            _speedBoostTimer = Mathf.Max(_speedBoostTimer, duration);
        }
        #endregion
    }
}
