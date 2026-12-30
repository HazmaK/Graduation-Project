using UnityEngine;

namespace RetroFPS.Combat
{
    /// <summary>
    /// Gib parçasının zeminle temasında kan lekesi ve ses tetikleyen sıfır tahsisli fizik habercisi.
    /// </summary>
    public class GibPhysicsReporter : MonoBehaviour
    {
        private bool _hasSplattered = false;
        private bool _isHead = false;

        /// <summary>Resets contact state for a reused gib.</summary>
        public void Setup(bool isHead)
        {
            _isHead = isHead;
            _hasSplattered = false;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_hasSplattered) return;

            Collider other = collision.collider;
            if (other == null) return;

            // Karakterlere, düşmanlara veya diğer havada uçan gib parçalarına çarpınca leke BIRAKMA!
            if ((GameLayers.GroundMask & (1 << other.gameObject.layer)) == 0) return;
            if (CombatTargetLookup.Get(other).Damageable != null) return;
            // Dynamic fragments and projectiles are never decal surfaces.
            if (collision.rigidbody != null || other is CharacterController) return;

            if (collision.contactCount > 0)
            {
                ContactPoint contact = collision.GetContact(0);

                // Yalnızca gerçek zemine/rampaya veya gerçek duvara çarpınca gerçek yüzey normaline hizalı leke damgala
                if (contact.normal.y >= 0.55f)
                {
                    _hasSplattered = true;
                    if (BloodDecalManager.Instance != null)
                    {
                        BloodDecalType decalType = _isHead ? BloodDecalType.Pool : BloodDecalType.Drip;
                        float scale = _isHead ? 1.3f : Random.Range(0.6f, 0.95f);
                        BloodDecalManager.Instance.StampDecal(contact.point, contact.normal, decalType, scale);
                    }

                    if (CombatAudio.Instance != null)
                    {
                        CombatAudio.Instance.PlayGibBounce(contact.point);
                    }
                }
                else if (Mathf.Abs(contact.normal.y) <= 0.35f)
                {
                    _hasSplattered = true;
                    if (BloodDecalManager.Instance != null)
                    {
                        BloodDecalType decalType = _isHead ? BloodDecalType.Burst : BloodDecalType.Drip;
                        BloodDecalManager.Instance.StampDecal(contact.point, contact.normal, decalType, 0.75f);
                    }

                    if (CombatAudio.Instance != null)
                    {
                        CombatAudio.Instance.PlayGibBounce(contact.point);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Sektör standardı, sıfır GC tahsisli Gelişmiş Dövüş Görsel Efekt Yöneticisi (Combat VFX Manager).
    /// - Şeffaf ve organik kan damlaları (Soft Fluid Droplets)
    /// - Hıza göre uzayan parıltılı kıvılcım iğneleri (Stretched Radiant Sparks)
    /// - Kılıç savurmasında beliren gotik hilal biçme şeridi (Blade Slash Ribbon)
    /// - Okült enerji mermisi patlama ve sis halkası (Occult Energy Burst)
    /// - Anatomik Düşük Poligonlu Et, Kemik ve Kafatası Parçalanması
    /// - Kalıcı Zemin ve Duvar Kan İzi Entegrasyonu
    /// </summary>
    [DisallowMultipleComponent]
    public class CombatVFXManager : MonoBehaviour
    {
        private static CombatVFXManager _instance;
        private static bool _isQuitting;

        /// <summary>
        /// Tembel (lazy) erişim: sahne-yükleme ön ısıtmasından önce (ör. Awake içinde) veya additive
        /// sahnelerde de null dönmez. Sıcak yolda yalnızca tek bir null kontrolü maliyeti vardır.
        /// </summary>
        public static CombatVFXManager Instance
        {
            get
            {
                if (_instance == null && !_isQuitting) EnsureInstance();
                return _instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance()
        {
            _instance = null;
            _isQuitting = false;
            Application.quitting -= HandleQuitting;
            Application.quitting += HandleQuitting;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= EnsureSceneInstance;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += EnsureSceneInstance;
        }

        private static void HandleQuitting() => _isQuitting = true;

        private static void EnsureSceneInstance(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (_instance != null || _isQuitting) return;
            EnsureInstance();
        }

        private static void EnsureInstance()
        {
            _instance = Object.FindAnyObjectByType<CombatVFXManager>();
            if (_instance == null) _instance = new GameObject("CombatVFXManager").AddComponent<CombatVFXManager>();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            Release(_stoneDebrisMaterial);
            Release(_shockwaveMaterial);
            Release(_shockwaveQuadMesh);
            Release(_texStoneDebris);
            Release(_texSparkParticle);
            Release(_texSmokeParticle);
            Release(_texShockwaveRing);
            Release(_bloodMaterial);
            Release(_emberMaterial);
            Release(_explosionMaterial);
            Release(_texBloodParticle);
            Release(_texEmberParticle);
            Release(_texExplosionParticle);
            Release(_tracerSharedMaterial);
            for (int i = 0; i < _ownedMaterials.Count; i++)
            {
                Release(_ownedMaterials[i]);
            }
            _ownedMaterials.Clear();
        }

        private static void Release(Object resource)
        {
            if (resource == null) return;
            if (Application.isPlaying) Destroy(resource);
            else DestroyImmediate(resource);
        }

        [Header("Kan & Et Efektleri")]
        [SerializeField] private bool enableBloodVFX = true;
        [SerializeField] private Color bloodColor = new Color(0.46f, 0.022f, 0.026f, 0.92f);
        [SerializeField] private Color bloodDarkColor = new Color(0.18f, 0.009f, 0.013f, 0.95f);
        [SerializeField] private int bloodDropCount = 24;
        [SerializeField] private int deathBloodBurstCount = 65;

        [Header("Kritik & Kıvılcım Efektleri")]
        [SerializeField] private bool enableCritSparks = true;
        [SerializeField] private Color critSparkColor = new Color(1.0f, 0.68f, 0.18f, 1f);
        [SerializeField] private int critSparkCount = 13;

        [Header("Duvar & Çevre Sekme Efektleri")]
        [SerializeField] private bool enableWallSparks = true;
        [SerializeField] private Color wallSparkColor = new Color(1f, 0.75f, 0.35f, 1f);
        [SerializeField] private Color dustColor = new Color(0.55f, 0.52f, 0.48f, 0.65f);

        [Header("Parçalanma (Gibs & Gore)")]
        [SerializeField] private bool enableFleshGibs = true;
        [SerializeField] private int gibsPerDeath = 6;
        [SerializeField] private float gibExplosionForce = 7.5f;
        [SerializeField, Min(0.05f)] private float customGibScale = 1f;
        [SerializeField] private Mesh[] headGibMeshes;
        [SerializeField] private Mesh[] boneGibMeshes;
        [SerializeField] private Mesh[] fleshGibMeshes;
        [SerializeField] private Material headGibMaterial;
        [SerializeField] private Material boneGibMaterial;
        [SerializeField] private Material fleshGibMaterial;

        // Prosedürel Alfa Maskeli Parçacık Dokuları
        private Texture2D _texBloodParticle;
        private Texture2D _texEmberParticle;
        private Texture2D _texExplosionParticle;
        private Material _bloodMaterial;
        private Material _emberMaterial;
        private Material _explosionMaterial;
        private readonly System.Collections.Generic.List<Material> _ownedMaterials = new System.Collections.Generic.List<Material>(8);
        private ParticleSystem _deathBloodBurstSystem;
        private ParticleSystem _pixelExplosionSystem;
        private ParticleSystem _batImpactPixelSystem;
        private ParticleSystem.EmitParams _explosionEmitParams;
        private Texture2D _texSparkParticle;
        private Texture2D _texSmokeParticle;

        // Havuzlanmış Parçacık Sistemleri
        private ParticleSystem _bloodParticleSystem;
        private ParticleSystem _sparkParticleSystem;
        private ParticleSystem _dustParticleSystem;
        private ParticleSystem _neckFountainSystem;
        private ParticleSystem _muzzleBurstSystem;
        private ParticleSystem.EmitParams _muzzleEmitParams;
        private ParticleSystem.EmitParams _signalEmitParams;

        // Havuzlanmış Anatomik Et ve Kemik Parçaları (Gibs)
        private const int TotalGibs = 36;
        private const int HeadGibsCount = 4;
        private const int BoneGibsCount = 12;

        private readonly GameObject[] _gibPool = new GameObject[TotalGibs];
        private readonly Rigidbody[] _gibBodies = new Rigidbody[TotalGibs];
        private readonly GibPhysicsReporter[] _gibReporters = new GibPhysicsReporter[TotalGibs];
        private readonly float[] _gibDespawnTimers = new float[TotalGibs];
        private int _nextGeneralGibIndex = HeadGibsCount;
        private int _nextHeadGibIndex = 0;

        // Namlu Işığı (Muzzle Light)
        private Light _muzzlePointLight;
        private float _muzzleLightTimer = 0f;
        private float _muzzleLightDuration = 0.04f;

        // Mermi / Saçma İzi Havuzu (Bullet Tracer Pool)
        private const int TracerPoolSize = 12;
        private readonly LineRenderer[] _tracerPool = new LineRenderer[TracerPoolSize];
        private readonly float[] _tracerTimers = new float[TracerPoolSize];
        private Material _tracerSharedMaterial;
        private int _tracerIndex = 0;

        [Header("Kılıç Slam (Yer Çatlağı & Şok Dalgası)")]
        [SerializeField] private bool enableSlamVFX = true;
        [SerializeField] private Texture2D customShockwaveRingTexture;
        [SerializeField] private Color stoneDebrisLightColor = new Color(0.44f, 0.41f, 0.37f, 0.96f);
        [SerializeField] private Color stoneDebrisDarkColor = new Color(0.18f, 0.16f, 0.15f, 0.98f);
        [SerializeField] private Color slamDustColor = new Color(0.56f, 0.52f, 0.46f, 0.88f);
        [SerializeField] private Color shockwaveLightColor = new Color(0.78f, 0.75f, 0.70f, 0.85f);
        [SerializeField] private Color shockwaveHeavyColor = new Color(0.92f, 0.89f, 0.84f, 0.95f);
        [SerializeField, Min(0.05f)] private float shockwaveDuration = 0.22f;

        private Texture2D _texStoneDebris, _texShockwaveRing;
        private Material _stoneDebrisMaterial, _shockwaveMaterial;
        private ParticleSystem _stoneDebrisSystem, _slamDustSystem;
        private ParticleSystem.EmitParams _slamEmitParams;
        private Mesh _shockwaveQuadMesh;
        private MaterialPropertyBlock _ringBlock;
        private const int RingCount = 4;
        private static readonly int RingColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int RingFallbackColorId = Shader.PropertyToID("_Color");
        private readonly GameObject[] _rings = new GameObject[RingCount];
        private readonly Transform[] _ringTransforms = new Transform[RingCount];
        private readonly Renderer[] _ringRenderers = new Renderer[RingCount];
        private readonly float[] _ringTimers = new float[RingCount];
        private readonly float[] _ringDurations = new float[RingCount];
        private readonly float[] _ringStartScales = new float[RingCount];
        private readonly float[] _ringEndScales = new float[RingCount];
        private readonly Color[] _ringColors = new Color[RingCount];
        private int _nextRing;

        private void InitializeSlamPools()
        {
            Shader slamParticleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                                     ?? Shader.Find("Universal Render Pipeline/Unlit")
                                     ?? Shader.Find("Sprites/Default")
                                     ?? Shader.Find("Unlit/Transparent");
            Shader shockwaveShader = Shader.Find("Universal Render Pipeline/Unlit")
                                  ?? Shader.Find("Sprites/Default")
                                  ?? Shader.Find("Unlit/Transparent");
            if (slamParticleShader == null || shockwaveShader == null) return;

            _texStoneDebris = PixelBloodTextureGenerator.CreateStoneDebrisAtlas();
            _stoneDebrisMaterial = new Material(slamParticleShader) { name = "Mat_SlamStoneDebris_Pixel" };
            int queue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            PixelBloodTextureGenerator.ApplyPixelBlendedMaterial(_stoneDebrisMaterial, _texStoneDebris, 0f, queue + 17);
            if (_stoneDebrisMaterial.HasProperty("_ColorMode")) _stoneDebrisMaterial.SetFloat("_ColorMode", 0f);
            _stoneDebrisSystem = CreateSlamParticles("Slam_Stone", false);
            _slamDustSystem = CreateSlamParticles("Slam_Dust", true);

            Texture2D ring = customShockwaveRingTexture;
            if (ring == null)
            {
                _texShockwaveRing = PixelBloodTextureGenerator.CreateShockwaveRingTexture();
                ring = _texShockwaveRing;
            }
            _shockwaveMaterial = new Material(shockwaveShader) { name = "Mat_SlamShockwave_Pixel" };
            PixelBloodTextureGenerator.ApplyPixelBlendedMaterial(_shockwaveMaterial, ring, 0f, queue + 16);
            _shockwaveQuadMesh = SlamDecalManager.CreateQuadMesh();
            _ringBlock = new MaterialPropertyBlock();
            for (int i = 0; i < RingCount; i++)
            {
                GameObject go = new GameObject($"Slam_Ring_{i}") { layer = 2 };
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = _shockwaveQuadMesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _shockwaveMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                _rings[i] = go;
                _ringTransforms[i] = go.transform;
                _ringRenderers[i] = renderer;
                go.SetActive(false);
            }
        }

        private ParticleSystem CreateSlamParticles(string poolName, bool dust)
        {
            GameObject go = new GameObject(poolName);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 160;
            main.gravityModifier = dust ? 0.15f : 2.3f;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Grid;
            sheet.numTilesX = 4;
            sheet.numTilesY = 1;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.frameOverTime = 0f;
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            if (dust)
            {
                var limit = ps.limitVelocityOverLifetime;
                limit.enabled = true;
                limit.drag = 2.5f;
            }
            else
            {
                var collision = ps.collision;
                collision.enabled = true;
                collision.type = ParticleSystemCollisionType.World;
                collision.collidesWith = GameLayers.GroundMask;
                collision.bounce = 0.35f;
                collision.dampen = 0.45f;
            }
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _stoneDebrisMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        internal void TickShockwaves(float deltaTime)
        {
            if (_ringBlock == null) return;
            for (int i = 0; i < RingCount; i++)
            {
                if (_ringDurations[i] <= 0f) continue;
                _ringTimers[i] += deltaTime;
                float u = _ringTimers[i] / _ringDurations[i];
                if (u >= 1f)
                {
                    if (_rings[i] != null) _rings[i].SetActive(false);
                    _ringDurations[i] = 0f;
                }
                else ApplyRing(i, u);
            }
        }

        private void ApplyRing(int i, float u)
        {
            if (_ringTransforms[i] == null || _ringRenderers[i] == null) return;
            float remaining = 1f - u;
            float ease = 1f - remaining * remaining * remaining;
            _ringTransforms[i].localScale = Vector3.one * Mathf.Lerp(_ringStartScales[i], _ringEndScales[i], ease);
            Color tint = _ringColors[i];
            tint.a *= remaining * Mathf.Sqrt(remaining);
            _ringBlock.SetColor(RingColorId, tint);
            _ringBlock.SetColor(RingFallbackColorId, tint);
            _ringRenderers[i].SetPropertyBlock(_ringBlock);
        }

        /// <summary>Stamps the landing and emits a surface-aligned shockwave, rubble and ash.</summary>
        public void SpawnSlamImpact(Vector3 position, Vector3 normal, float radius, float intensityT)
        {
            if (!enableSlamVFX || _ringBlock == null) return;
            normal = normal.sqrMagnitude < 0.0001f ? Vector3.up : normal.normalized;
            float t = Mathf.Clamp01(intensityT);
            float r = Mathf.Max(1f, radius);
            SlamDecalManager decals = SlamDecalManager.Instance;
            if (decals != null && decals.TryStampGroundCrack(position, r, t, out Vector3 groundPoint, out Vector3 groundNormal))
            {
                position = groundPoint;
                normal = groundNormal;
            }

            int i = _nextRing;
            _nextRing = (i + 1) % RingCount;
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, normal);
            if (_rings[i] != null && _ringTransforms[i] != null && _ringRenderers[i] != null)
            {
                _ringTransforms[i].SetPositionAndRotation(position + normal * 0.03f, rotation);
                _ringTimers[i] = 0f;
                _ringDurations[i] = shockwaveDuration;
                _ringStartScales[i] = 0.7f;
                _ringEndScales[i] = r * 2.1f;
                _ringColors[i] = Color.Lerp(shockwaveLightColor, shockwaveHeavyColor, t);
                ApplyRing(i, 0f);
                _rings[i].SetActive(true);
            }

            Vector3 origin = position + normal * 0.1f;
            EmitSlamParticles(origin, rotation, t, false, Mathf.RoundToInt(Mathf.Lerp(14f, 30f, t)));
            EmitSlamParticles(origin, rotation, t, true, Mathf.RoundToInt(Mathf.Lerp(12f, 24f, t)));
        }

        private void EmitSlamParticles(Vector3 origin, Quaternion rotation, float t, bool dust, int count)
        {
            ParticleSystem system = dust ? _slamDustSystem : _stoneDebrisSystem;
            if (system == null) return;
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Random.value) * (2f * Mathf.PI / count);
                Vector3 radial = Vector3.right * Mathf.Cos(angle) + Vector3.forward * Mathf.Sin(angle);
                float speed = dust ? Random.Range(4f, 9f) : Random.Range(1.5f, 4f);
                float lift = dust ? Random.Range(0.25f, 0.5f) : Random.Range(3f, 6f) + t;
                _slamEmitParams.position = origin + rotation * radial * Random.Range(0.1f, 0.6f);
                _slamEmitParams.velocity = rotation * (radial * speed + Vector3.up * lift);
                _slamEmitParams.startColor = dust ? slamDustColor :
                    Color.Lerp(stoneDebrisDarkColor, stoneDebrisLightColor, Random.value);
                _slamEmitParams.startLifetime = dust ? Random.Range(0.2f, 0.42f) : Random.Range(0.55f, 0.9f);
                _slamEmitParams.startSize = dust ? Random.Range(0.08f, 0.23f) : Random.Range(0.15f, 0.38f);
                _slamEmitParams.rotation = Random.Range(0f, 360f);
                system.Emit(_slamEmitParams, 1);
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Release(this);
                return;
            }
            _instance = this;

            GenerateVFXTextures();
            InitializeParticlePools();
            InitializeAnatomicalGibPool();
            InitializeMuzzleLight();
            InitializeTracerPool();
            InitializeSlamPools();
        }

        private void GenerateVFXTextures()
        {
            if (_texBloodParticle == null) _texBloodParticle = PixelBloodTextureGenerator.CreateParticleAtlas();
            if (_texEmberParticle == null) _texEmberParticle = PixelBloodTextureGenerator.CreateEmberAtlas();
            if (_texExplosionParticle == null) _texExplosionParticle = PixelBloodTextureGenerator.CreateExplosionAtlas();
            if (_texSparkParticle == null) _texSparkParticle = CreateGlowSparkTexture();
            if (_texSmokeParticle == null) _texSmokeParticle = CreateSmokePuffTexture();
        }

        private static Texture2D CreateGlowSparkTexture()
        {
            int s = 32;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                name = "Tex_Glow_Spark",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color[] pix = new Color[s * s];
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            float maxR = s * 0.5f;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), c) / maxR;
                    float glow = Mathf.Exp(-dist * 4.2f);
                    pix[y * s + x] = new Color(1f, 1f, 1f, glow);
                }
            }

            tex.SetPixels(pix);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSmokePuffTexture()
        {
            int s = 32;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                name = "Tex_Smoke_Puff",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color[] pix = new Color[s * s];
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            float maxR = s * 0.46f;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), c);
                    float baseMask = dist < maxR ? Mathf.SmoothStep(1f, 0f, dist / maxR) : 0f;
                    float noise = Mathf.PerlinNoise(x * 0.22f, y * 0.22f) * 0.45f + 0.55f;
                    pix[y * s + x] = new Color(1f, 1f, 1f, baseMask * noise);
                }
            }

            tex.SetPixels(pix);
            tex.Apply();
            return tex;
        }

        private Material CreateParticleMaterial(Texture2D tex, Shader shader)
        {
            Material mat = new Material(shader)
            {
                mainTexture = tex,
                renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 15
            };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.color = Color.white;
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0);
            _ownedMaterials.Add(mat);
            return mat;
        }

        private void InitializeParticlePools()
        {
            Shader particleShader = Shader.Find("Universal Render Pipeline/Unlit")
                                 ?? Shader.Find("Sprites/Default")
                                 ?? Shader.Find("Unlit/Transparent");

            // Prewarm the decal ring before any collision messages arrive.
            _ = BloodDecalManager.Instance;
            Shader bloodParticleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                                      ?? Shader.Find("Sprites/Default")
                                      ?? particleShader;
            _bloodMaterial = new Material(bloodParticleShader) { name = "Mat_BloodParticle_Pixel" };
            PixelBloodTextureGenerator.ApplyPixelBlendedMaterial(_bloodMaterial, _texBloodParticle, 0f,
                (int)UnityEngine.Rendering.RenderQueue.Transparent + 10);
            if (_bloodMaterial.HasProperty("_ColorMode")) _bloodMaterial.SetFloat("_ColorMode", 0f);
            _bloodParticleSystem = CreateBloodSystem("VFX_Pool_Blood", 900, 0f, 4.2f, 9.0f, 0.22f, 0.44f, 1.85f);
            _deathBloodBurstSystem = CreateBloodSystem("VFX_Pool_DeathBloodBurst", 1000, 0f, 3.5f, 10.5f, 0.24f, 0.56f, 1.95f);

            // 2. Gotik Piksel-Art Kor ve Kül Kıvılcımları (Pixel Ember & Ash Burst)
            _emberMaterial = new Material(bloodParticleShader) { name = "Mat_EmberParticle_Pixel" };
            PixelBloodTextureGenerator.ApplyPixelBlendedMaterial(_emberMaterial, _texEmberParticle, 0f,
                (int)UnityEngine.Rendering.RenderQueue.Transparent + 12);
            if (_emberMaterial.HasProperty("_ColorMode")) _emberMaterial.SetFloat("_ColorMode", 0f);
            GameObject sparkObj = new GameObject("VFX_Pool_Sparks");
            sparkObj.transform.SetParent(transform);
            _sparkParticleSystem = sparkObj.AddComponent<ParticleSystem>();
            SetupPixelEmberParticleSystem(_sparkParticleSystem, critSparkColor);

            // 2b. Gotik 4-Kare Piksel-Art Patlama Sistemi (Pixel-Art Ember Explosion)
            _explosionMaterial = new Material(bloodParticleShader) { name = "Mat_ExplosionParticle_Pixel" };
            PixelBloodTextureGenerator.ApplyPixelBlendedMaterial(_explosionMaterial, _texExplosionParticle, 0f,
                (int)UnityEngine.Rendering.RenderQueue.Transparent + 14);
            if (_explosionMaterial.HasProperty("_ColorMode")) _explosionMaterial.SetFloat("_ColorMode", 0f);
            GameObject explosionObj = new GameObject("VFX_Pool_PixelExplosion");
            explosionObj.transform.SetParent(transform, false);
            _pixelExplosionSystem = explosionObj.AddComponent<ParticleSystem>();
            SetupPixelExplosionParticleSystem(_pixelExplosionSystem);

            // 2c. Yarasa Saldırı Topu 4-Kare Piksel Çarpışma Patlaması (renk paletini koruyan nötr yaşam eğrisi)
            GameObject batImpactObj = new GameObject("VFX_Pool_BatPixelImpact");
            batImpactObj.transform.SetParent(transform, false);
            _batImpactPixelSystem = batImpactObj.AddComponent<ParticleSystem>();
            SetupBatImpactPixelSystem(_batImpactPixelSystem);

            // 3. Çevre Tozu ve Duman Sistemi (Soft Billowing Smoke)
            GameObject dustObj = new GameObject("VFX_Pool_Dust");
            dustObj.transform.SetParent(transform);
            _dustParticleSystem = dustObj.AddComponent<ParticleSystem>();
            SetupSmokeParticleSystem(_dustParticleSystem, _texSmokeParticle, dustColor, 0.28f, 2.5f, particleShader);

            // 4. Kafa Kopması Boyun Kan Fıskiyesi (Neck Blood Fountain)
            _neckFountainSystem = CreateBloodSystem("VFX_Pool_NeckFountain", 240, 24f, 4.2f, 8.5f, 0.20f, 0.42f, 2.0f);

            GameObject muzzleObj = new GameObject("VFX_Pool_MuzzleBurst");
            muzzleObj.transform.SetParent(transform, false);
            _muzzleBurstSystem = muzzleObj.AddComponent<ParticleSystem>();
            SetupSparkParticleSystem(_muzzleBurstSystem, _texSparkParticle, Color.white, Color.white, 0.12f, 4f, particleShader);
            var main = _muzzleBurstSystem.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.04f, 0.07f);
            main.gravityModifier = 0f;
            main.maxParticles = 64;
            var shape = _muzzleBurstSystem.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.025f;
            var renderer = _muzzleBurstSystem.GetComponent<ParticleSystemRenderer>();
            renderer.lengthScale = 2.2f;
            renderer.velocityScale = 0.05f;
            Material additive = renderer.sharedMaterial;
            additive.SetFloat("_Surface", 1f);
            additive.SetFloat("_Blend", 2f);
            additive.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            additive.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            additive.SetInt("_ZWrite", 0);
            additive.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            additive.SetOverrideTag("RenderType", "Transparent");
            _muzzleEmitParams.applyShapeToPosition = true;
        }

        private ParticleSystem CreateBloodSystem(string poolName, int capacity, float angle,
            float speedMin, float speedMax, float sizeMin, float sizeMax, float gravity)
        {
            var emitter = new GameObject(poolName);
            emitter.transform.SetParent(transform, false);
            var ps = emitter.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.70f, 1.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startRotation = 0f;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = capacity;

            Color midCrimson = Color.Lerp(bloodColor, bloodDarkColor, 0.45f);
            var palette = new Gradient();
            palette.SetKeys(new[]
            {
                new GradientColorKey(bloodColor, 0f),
                new GradientColorKey(midCrimson, 0.55f),
                new GradientColorKey(bloodDarkColor, 1f)
            }, new[]
            {
                new GradientAlphaKey(bloodColor.a, 0f),
                new GradientAlphaKey(bloodDarkColor.a, 1f)
            });
            main.startColor = new ParticleSystem.MinMaxGradient(palette)
            {
                mode = ParticleSystemGradientMode.RandomColor
            };

            var limitVel = ps.limitVelocityOverLifetime;
            limitVel.enabled = true;
            limitVel.limit = speedMax * 0.62f;
            limitVel.dampen = 0.08f;

            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = true;
            if (angle < 0f)
            {
                shape.shapeType = ParticleSystemShapeType.Hemisphere;
                shape.radius = 0.24f;
            }
            else if (angle == 0f)
            {
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.25f;
            }
            else
            {
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.radius = 0.08f;
                shape.angle = angle;
            }

            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Grid;
            sheet.numTilesX = 4;
            sheet.numTilesY = 2;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.timeMode = ParticleSystemAnimationTimeMode.Lifetime;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.72f, 1f), new Keyframe(1f, 0f)));

            var collision = ps.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.collidesWith = GameLayers.GroundMask;
            collision.bounce = 0f;
            collision.dampen = 1f;
            collision.lifetimeLoss = 1f;
            collision.radiusScale = 0.35f;
            collision.sendCollisionMessages = true;
            collision.maxCollisionShapes = 256;
            emitter.AddComponent<BloodParticleSplatterRelay>().Setup(ps, 0.65f, 0.75f, 1.25f);

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = _bloodMaterial;
            return ps;
        }

        private void EmitDeathBlood(Vector3 position, int count)
        {
            if (!enableBloodVFX || _deathBloodBurstSystem == null) return;
            _deathBloodBurstSystem.transform.position = position;
            _deathBloodBurstSystem.Emit(count);
        }

        private void SetupPixelEmberParticleSystem(ParticleSystem ps, Color hotEmberColor)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.48f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.6f, 8.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
            main.startRotation = 0f;
            main.gravityModifier = 0.65f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 500;

            Color deepCoal = new Color(0.92f, 0.26f, 0.06f, 0.98f);
            Color warmAsh = new Color(0.24f, 0.16f, 0.14f, 0.90f);
            var startPalette = new Gradient();
            startPalette.SetKeys(new[]
            {
                new GradientColorKey(hotEmberColor, 0f),
                new GradientColorKey(deepCoal, 0.65f),
                new GradientColorKey(warmAsh, 1f)
            }, new[]
            {
                new GradientAlphaKey(hotEmberColor.a, 0f),
                new GradientAlphaKey(0.88f, 1f)
            });
            main.startColor = new ParticleSystem.MinMaxGradient(startPalette)
            {
                mode = ParticleSystemGradientMode.RandomColor
            };

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.28f;

            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Grid;
            sheet.numTilesX = 4;
            sheet.numTilesY = 1;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.timeMode = ParticleSystemAnimationTimeMode.Lifetime;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);

            var limitVel = ps.limitVelocityOverLifetime;
            limitVel.enabled = true;
            limitVel.limit = 4.2f;
            limitVel.dampen = 0.10f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.65f, 0.82f), new Keyframe(1f, 0f)));

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient coolGrad = new Gradient();
            coolGrad.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(new Color(0.85f, 0.35f, 0.18f), 0.55f),
                    new GradientColorKey(new Color(0.22f, 0.16f, 0.15f), 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.95f, 0.65f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            colorOverLifetime.color = coolGrad;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = _emberMaterial;
        }

        private void SetupPixelExplosionParticleSystem(ParticleSystem ps)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.26f, 0.42f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.70f, 1.20f);
            main.startRotation = 0f;
            main.gravityModifier = -0.12f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 128;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Grid;
            sheet.numTilesX = 4;
            sheet.numTilesY = 1;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.timeMode = ParticleSystemAnimationTimeMode.Lifetime;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 0.999f));
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f);

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.55f), new Keyframe(0.32f, 1.15f), new Keyframe(0.75f, 1.25f), new Keyframe(1f, 0.90f)));

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient blastGrad = new Gradient();
            blastGrad.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(new Color(1f, 0.90f, 0.48f), 0f),
                    new GradientColorKey(new Color(0.95f, 0.34f, 0.08f), 0.30f),
                    new GradientColorKey(new Color(0.42f, 0.09f, 0.05f), 0.65f),
                    new GradientColorKey(new Color(0.14f, 0.11f, 0.10f), 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.96f, 0.50f),
                    new GradientAlphaKey(0.75f, 0.78f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            colorOverLifetime.color = blastGrad;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = _explosionMaterial;
        }

        private void SetupBatImpactPixelSystem(ParticleSystem ps)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.20f, 0.34f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.15f);
            main.startRotation = 0f;
            main.gravityModifier = -0.06f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = false;

            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Grid;
            sheet.numTilesX = 4;
            sheet.numTilesY = 1;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.timeMode = ParticleSystemAnimationTimeMode.Lifetime;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 0.999f));
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f);

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.60f), new Keyframe(0.30f, 1.12f), new Keyframe(0.75f, 1.22f), new Keyframe(1f, 0.88f)));

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient neutralFade = new Gradient();
            neutralFade.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(new Color(0.88f, 0.88f, 0.88f), 0.55f),
                    new GradientColorKey(new Color(0.32f, 0.30f, 0.30f), 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.95f, 0.50f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            colorOverLifetime.color = neutralFade;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = _explosionMaterial;
        }

        private void SetupSparkParticleSystem(ParticleSystem ps, Texture2D tex, Color colorMin, Color colorMax, float startSize, float speed, Shader shader)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.38f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.5f, startSize);
            main.startColor = new ParticleSystem.MinMaxGradient(colorMin, colorMax);
            main.gravityModifier = 2.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 500;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.08f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = grad;

            // Hıza göre uzayan kıvılcım iğneleri (Stretched Billboard)
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2.4f;
            renderer.velocityScale = 0.08f;
            renderer.material = CreateParticleMaterial(tex, shader);
        }

        private void SetupSmokeParticleSystem(ParticleSystem ps, Texture2D tex, Color col, float startSize, float speed, Shader shader)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.7f, startSize * 1.3f);
            main.startColor = col;
            main.gravityModifier = -0.05f; // Hafifçe yukarı yükselme
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.7f, 0.2f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = grad;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.material = CreateParticleMaterial(tex, shader);
        }

        private void InitializeAnatomicalGibPool()
        {
            Shader gibShader = Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                            ?? Shader.Find("Standard");

            Material fleshMat = fleshGibMaterial != null
                ? fleshGibMaterial
                : CreateFallbackGibMaterial(gibShader, "Mat_Gib_Flesh", new Color(0.32f, 0.03f, 0.04f));
            Material boneMat = boneGibMaterial != null
                ? boneGibMaterial
                : CreateFallbackGibMaterial(gibShader, "Mat_Gib_Bone", new Color(0.76f, 0.71f, 0.60f));
            Material skullMat = headGibMaterial != null
                ? headGibMaterial
                : CreateFallbackGibMaterial(gibShader, "Mat_Gib_Skull", new Color(0.22f, 0.18f, 0.19f));

            GameObject gibRoot = new GameObject("VFX_Pool_AnatomicalGibs");
            gibRoot.transform.SetParent(transform);

            for (int i = 0; i < TotalGibs; i++)
            {
                GameObject gib;
                bool isHead = i < HeadGibsCount;
                bool isBone = i >= HeadGibsCount && i < HeadGibsCount + BoneGibsCount;

                if (isHead)
                {
                    Mesh customMesh = PickCustomMesh(headGibMeshes, i);
                    gib = customMesh != null
                        ? CreateCustomGibObject($"Gib_SeveredHead_{i}", customMesh, skullMat, customGibScale)
                        : CreatePrimitiveGibObject($"Gib_SeveredHead_{i}", PrimitiveType.Cube, skullMat, new Vector3(0.32f, 0.32f, 0.35f));
                }
                else if (isBone)
                {
                    Mesh customMesh = PickCustomMesh(boneGibMeshes, i - HeadGibsCount);
                    gib = customMesh != null
                        ? CreateCustomGibObject($"Gib_BoneFragment_{i}", customMesh, boneMat, customGibScale * Random.Range(0.88f, 1.12f))
                        : CreatePrimitiveGibObject($"Gib_BoneFragment_{i}", PrimitiveType.Cylinder, boneMat, new Vector3(0.08f, Random.Range(0.20f, 0.38f), 0.08f));
                }
                else
                {
                    Mesh customMesh = PickCustomMesh(fleshGibMeshes, i - HeadGibsCount - BoneGibsCount);
                    gib = customMesh != null
                        ? CreateCustomGibObject($"Gib_FleshChunk_{i}", customMesh, fleshMat, customGibScale * Random.Range(0.85f, 1.15f))
                        : CreatePrimitiveGibObject($"Gib_FleshChunk_{i}", PrimitiveType.Cube, fleshMat, new Vector3(
                            Random.Range(0.14f, 0.26f),
                            Random.Range(0.10f, 0.18f),
                            Random.Range(0.14f, 0.28f)));
                }

                gib.transform.SetParent(gibRoot.transform);
                gib.layer = 2; // Raycast taramalarından gizle

                Rigidbody rb = gib.AddComponent<Rigidbody>();
                rb.mass = isHead ? 2.5f : (isBone ? 0.8f : 1.2f);
                rb.collisionDetectionMode = CollisionDetectionMode.Discrete;

                GibPhysicsReporter reporter = gib.AddComponent<GibPhysicsReporter>();

                _gibPool[i] = gib;
                _gibBodies[i] = rb;
                _gibReporters[i] = reporter;
                _gibDespawnTimers[i] = 0f;
                gib.SetActive(false);
            }

            // Gib parçalarının havada patlama anında birbirine çarpıp leke oluşturmasını engelle
            for (int a = 0; a < TotalGibs; a++)
            {
                Collider colA = _gibPool[a] != null ? _gibPool[a].GetComponent<Collider>() : null;
                if (colA == null) continue;
                for (int b = a + 1; b < TotalGibs; b++)
                {
                    Collider colB = _gibPool[b] != null ? _gibPool[b].GetComponent<Collider>() : null;
                    if (colB != null) Physics.IgnoreCollision(colA, colB, true);
                }
            }
        }

        private Material CreateFallbackGibMaterial(Shader shader, string matName, Color color)
        {
            Material mat = new Material(shader) { name = matName };
            _ownedMaterials.Add(mat);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.color = color;
            return mat;
        }

        private static Mesh PickCustomMesh(Mesh[] meshes, int slotIndex)
        {
            if (meshes == null || meshes.Length == 0) return null;
            int validCount = 0;
            for (int i = 0; i < meshes.Length; i++)
                if (meshes[i] != null) validCount++;
            if (validCount == 0) return null;

            int target = slotIndex % validCount;
            int seen = 0;
            for (int i = 0; i < meshes.Length; i++)
            {
                if (meshes[i] == null) continue;
                if (seen == target) return meshes[i];
                seen++;
            }
            return null;
        }

        private static GameObject CreateCustomGibObject(string objName, Mesh mesh, Material mat, float scale)
        {
            GameObject gib = new GameObject(objName);
            MeshFilter mf = gib.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = gib.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            BoxCollider col = gib.AddComponent<BoxCollider>();
            Bounds bounds = mesh.bounds;
            col.center = bounds.center;
            col.size = new Vector3(
                Mathf.Max(0.05f, bounds.size.x),
                Mathf.Max(0.05f, bounds.size.y),
                Mathf.Max(0.05f, bounds.size.z));
            gib.transform.localScale = Vector3.one * scale;
            return gib;
        }

        private static GameObject CreatePrimitiveGibObject(string objName, PrimitiveType primitive, Material mat, Vector3 scale)
        {
            GameObject gib = GameObject.CreatePrimitive(primitive);
            gib.name = objName;
            gib.transform.localScale = scale;
            gib.GetComponent<Renderer>().sharedMaterial = mat;
            return gib;
        }

        private void InitializeMuzzleLight()
        {
            GameObject lightObj = new GameObject("VFX_MuzzlePointLight");
            lightObj.transform.SetParent(transform);
            _muzzlePointLight = lightObj.AddComponent<Light>();
            _muzzlePointLight.type = LightType.Point;
            _muzzlePointLight.range = 7f;
            _muzzlePointLight.color = new Color(0.2f, 0.95f, 1f);
            _muzzlePointLight.intensity = 0f;
            _muzzlePointLight.enabled = false;
        }

        private void InitializeTracerPool()
        {
            if (_tracerSharedMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit")
                             ?? Shader.Find("Sprites/Default")
                             ?? Shader.Find("Unlit/Color");
                _tracerSharedMaterial = new Material(shader);
            }

            for (int i = 0; i < TracerPoolSize; i++)
            {
                if (_tracerPool[i] != null) continue;

                GameObject tracerGO = new GameObject($"VFX_BulletTracer_{i}");
                tracerGO.transform.SetParent(transform);
                LineRenderer lr = tracerGO.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.startWidth = 0.035f;
                lr.endWidth = 0.012f;
                lr.positionCount = 2;
                lr.material = _tracerSharedMaterial;
                lr.enabled = false;
                _tracerPool[i] = lr;
            }
        }

        private void Update()
        {
            TickShockwaves(Time.deltaTime);
            if (_muzzleLightTimer > 0f)
            {
                _muzzleLightTimer -= Time.deltaTime;
                if (_muzzleLightTimer <= 0f && _muzzlePointLight != null)
                {
                    _muzzlePointLight.intensity = 0f;
                    _muzzlePointLight.enabled = false;
                }
            }

            for (int i = 0; i < TracerPoolSize; i++)
            {
                if (_tracerTimers[i] > 0f)
                {
                    _tracerTimers[i] -= Time.deltaTime;
                    if (_tracerTimers[i] <= 0f && _tracerPool[i] != null)
                    {
                        _tracerPool[i].enabled = false;
                    }
                }
            }

            for (int i = 0; i < TotalGibs; i++)
            {
                if (_gibDespawnTimers[i] > 0f)
                {
                    _gibDespawnTimers[i] -= Time.deltaTime;
                    if (_gibDespawnTimers[i] <= 0f)
                    {
                        if (_gibPool[i] != null) _gibPool[i].SetActive(false);
                    }
                }
            }
        }

        #region Public VFX & Gore Tetikleyicileri

        /// <summary>
        /// Mermi veya saçma atışlarında anlık yüksek hızlı parlayan iz çizgisi (Bullet Tracer).
        /// </summary>
        public void SpawnBulletTracer(Vector3 start, Vector3 end, Color tracerColor)
        {
            if (_tracerPool[0] == null) return;

            LineRenderer lr = _tracerPool[_tracerIndex];
            if (lr != null)
            {
                lr.startColor = tracerColor;
                lr.endColor = tracerColor * 0.4f;
                lr.SetPosition(0, start);
                lr.SetPosition(1, end);
                lr.enabled = true;
                _tracerTimers[_tracerIndex] = 0.06f;
            }

            _tracerIndex = (_tracerIndex + 1) % TracerPoolSize;
        }

        /// <summary>
        /// Kılıç savurulduğunda kamera önünde beliren hilal şerit efekti (Kullanıcı tercihi doğrultusunda kaldırıldı).
        /// </summary>
        public void SpawnBladeSlashArc(Vector3 position, Quaternion rotation, bool isCrit)
        {
            // Kullanıcı tercihi doğrultusunda ekran önündeki kırmızı görsel efekt devre dışı bırakıldı.
        }

        /// <summary>
        /// Kılıç saplama darbesinde ileriye doğru hafif toz akışı üretir (turuncu kıvılcımlar kaldırıldı).
        /// </summary>
        public void SpawnBladeThrustVFX(Vector3 position, Vector3 forward)
        {
            if (_dustParticleSystem != null)
            {
                _dustParticleSystem.transform.position = position;
                _dustParticleSystem.transform.rotation = Quaternion.LookRotation(forward);
                _dustParticleSystem.Emit(4);
            }
        }

        /// <summary>
        /// Mermi veya kılıç bir hedefe çarptığında kan püskürtür ve çevreye kalıcı kan lekesi damgalar.
        /// </summary>
        public void SpawnHitImpact(Vector3 hitPoint, Vector3 hitNormal, bool isCrit, bool isFlesh = true)
        {
            Quaternion rot = Quaternion.LookRotation(hitNormal.sqrMagnitude > 0.0001f ? hitNormal : Vector3.up);

            if (isFlesh && enableBloodVFX && _bloodParticleSystem != null)
            {
                Vector3 outOffset = hitNormal.sqrMagnitude > 0.0001f ? hitNormal.normalized * 0.35f : Vector3.zero;
                _bloodParticleSystem.transform.position = hitPoint + outOffset + Vector3.up * 0.20f;
                _bloodParticleSystem.transform.rotation = Quaternion.identity;
                int count = isCrit ? Mathf.RoundToInt(bloodDropCount * 1.5f) : bloodDropCount;
                _bloodParticleSystem.Emit(count);

                // Arkadaki duvara veya altındaki zemine kan lekesi damgala
                BloodDecalManager decals = BloodDecalManager.Instance;
                if (decals != null)
                {
                    BloodDecalType decalType = isCrit ? BloodDecalType.Burst : BloodDecalType.Drip;
                    if (!decals.TrySplatterWall(hitPoint, -hitNormal, 4.5f, decalType, isCrit ? 1.3f : 0.9f))
                    {
                        decals.TrySplatterGround(hitPoint, 3.5f, BloodDecalType.Drip, 0.85f);
                    }
                }
            }

            if (!isFlesh && enableWallSparks && _dustParticleSystem != null)
            {
                _dustParticleSystem.transform.position = hitPoint;
                _dustParticleSystem.transform.rotation = rot;
                _dustParticleSystem.Emit(6);
            }
        }

        /// <summary>
        /// Kılıç savurmasında yatay kan çizgisi damgalar ve kan sisi püskürtür.
        /// </summary>
        public void SpawnBladeSlashImpact(Vector3 hitPoint, Vector3 slashDir, bool isCrit)
        {
            // Flesh particles belong to the damaged entity; this adds only the slash decal.

            BloodDecalManager decals = BloodDecalManager.Instance;
            if (decals != null)
            {
                if (!decals.TrySplatterWall(hitPoint, slashDir, 4.5f, BloodDecalType.Slash, isCrit ? 1.5f : 1.1f))
                {
                    decals.TrySplatterGround(hitPoint, 3.5f, BloodDecalType.Slash, 1.2f);
                }
            }
        }

        /// <summary>
        /// Mor/mavi okült enerji patlaması kullanıcı tercihi doğrultusunda tamamen kaldırıldı.
        /// </summary>
        public void SpawnOccultEnergyBurst(Vector3 position, bool isDeflected)
        {
            // Kullanıcı tercihi doğrultusunda mor/mavi enerji patlaması devre dışı bırakıldı.
        }

        /// <summary>
        /// Düşman belirme (spawn) anında oyunun Kan &amp; Cehennem Koru pixel-art diline uygun
        /// 4-kare piksel kor patlaması, kan-kızılı/kemik-altın kıvılcım saçılımı ve anlık darbe ışığı üretir.
        /// </summary>
        public void SpawnEnemySpawnBurst(Vector3 position, bool isAir = false)
        {
            Vector3 center = isAir ? position : position + Vector3.up * 0.90f;
            Color coreColor = PixelSpawnTelegraphTextures.FlashCoreColor;
            Color midColor = PixelSpawnTelegraphTextures.SummonMidColor;
            Color emberColor = PixelSpawnTelegraphTextures.FlashMidColor;
            Color ashColor = PixelSpawnTelegraphTextures.SummonEdgeColor;

            if (_batImpactPixelSystem != null)
            {
                if (!isAir)
                {
                    // Kara düşmanı: yerden göğüs hizasına doğru 3 kademeli 4-kare pixel kor patlaması
                    _explosionEmitParams.position = position + Vector3.up * 0.32f;
                    _explosionEmitParams.velocity = Vector3.up * 1.10f;
                    _explosionEmitParams.startSize = 1.15f;
                    _explosionEmitParams.startLifetime = 0.28f;
                    _explosionEmitParams.startColor = midColor;
                    _batImpactPixelSystem.Emit(_explosionEmitParams, 1);

                    _explosionEmitParams.position = center;
                    _explosionEmitParams.velocity = Vector3.up * 0.75f;
                    _explosionEmitParams.startSize = 1.35f;
                    _explosionEmitParams.startLifetime = 0.30f;
                    _explosionEmitParams.startColor = emberColor;
                    _batImpactPixelSystem.Emit(_explosionEmitParams, 1);

                    _explosionEmitParams.position = position + Vector3.up * 1.48f;
                    _explosionEmitParams.velocity = Vector3.up * 1.45f;
                    _explosionEmitParams.startSize = 0.82f;
                    _explosionEmitParams.startLifetime = 0.24f;
                    _explosionEmitParams.startColor = coreColor;
                    _batImpactPixelSystem.Emit(_explosionEmitParams, 1);
                }
                else
                {
                    // Hava düşmanı: havada kompakt okült yarık patlaması
                    _explosionEmitParams.position = center;
                    _explosionEmitParams.velocity = Vector3.zero;
                    _explosionEmitParams.startSize = 1.25f;
                    _explosionEmitParams.startLifetime = 0.28f;
                    _explosionEmitParams.startColor = midColor;
                    _batImpactPixelSystem.Emit(_explosionEmitParams, 1);

                    _explosionEmitParams.position = center;
                    _explosionEmitParams.velocity = Vector3.up * 0.35f;
                    _explosionEmitParams.startSize = 0.80f;
                    _explosionEmitParams.startLifetime = 0.22f;
                    _explosionEmitParams.startColor = emberColor;
                    _batImpactPixelSystem.Emit(_explosionEmitParams, 1);
                }
            }

            if (_sparkParticleSystem != null)
            {
                _sparkParticleSystem.transform.position = center;
                _sparkParticleSystem.transform.rotation = Quaternion.identity;

                _signalEmitParams.startColor = midColor;
                _signalEmitParams.startLifetime = 0.42f;
                _signalEmitParams.startSize = 0.24f;
                _sparkParticleSystem.Emit(_signalEmitParams, 14);

                _signalEmitParams.startColor = coreColor;
                _signalEmitParams.startLifetime = 0.30f;
                _signalEmitParams.startSize = 0.18f;
                _sparkParticleSystem.Emit(_signalEmitParams, 8);

                _signalEmitParams.startColor = ashColor;
                _signalEmitParams.startLifetime = 0.50f;
                _signalEmitParams.startSize = 0.28f;
                _sparkParticleSystem.Emit(_signalEmitParams, 6);
            }

            if (_muzzlePointLight != null)
            {
                _muzzlePointLight.transform.position = center;
                _muzzlePointLight.color = emberColor;
                _muzzlePointLight.intensity = isAir ? 5.2f : 6.0f;
                _muzzlePointLight.enabled = true;
                _muzzleLightTimer = 0.08f;
            }
        }

        /// <summary>
        /// Yarasa saldırı topu çarpışmasında oyunun Kan &amp; Cehennem Koru piksel diline uygun
        /// 4-kare piksel patlama bulutu, piksel kor/kül kıvılcımları ve anlık darbe ışığı üretir.
        /// </summary>
        public void SpawnBatProjectileImpact(Vector3 position, Vector3 normal, bool isHeavy, bool isDeflected)
        {
            Vector3 safeNormal = normal.sqrMagnitude > 0.0001f ? normal.normalized : Vector3.up;
            Vector3 origin = position + safeNormal * 0.06f;

            Color coreColor = isDeflected
                ? PixelBatAttackTextures.DeflectedCoreColor
                : (isHeavy ? PixelBatAttackTextures.HeavyCoreColor : PixelBatAttackTextures.LightCoreColor);
            Color midColor = isDeflected
                ? PixelBatAttackTextures.DeflectedMidColor
                : (isHeavy ? PixelBatAttackTextures.HeavyMidColor : PixelBatAttackTextures.LightMidColor);
            Color edgeColor = isDeflected
                ? PixelBatAttackTextures.DeflectedEdgeColor
                : (isHeavy ? PixelBatAttackTextures.HeavyEdgeColor : PixelBatAttackTextures.LightEdgeColor);

            if (isHeavy && !isDeflected && _pixelExplosionSystem != null)
            {
                // Ağır Hüküm Koru: 4-kare piksel ateş çekirdeği + çevre kor/is bulutları.
                _explosionEmitParams.position = origin;
                _explosionEmitParams.velocity = safeNormal * 0.45f;
                _explosionEmitParams.startSize = 1.35f;
                _explosionEmitParams.startLifetime = 0.34f;
                _explosionEmitParams.startColor = Color.white;
                _pixelExplosionSystem.Emit(_explosionEmitParams, 1);

                for (int i = 0; i < 4; i++)
                {
                    Vector3 offset = Random.insideUnitSphere * 0.42f;
                    _explosionEmitParams.position = origin + offset;
                    _explosionEmitParams.velocity = (safeNormal * 0.9f + offset.normalized * 1.4f);
                    _explosionEmitParams.startSize = Random.Range(0.65f, 1.05f);
                    _explosionEmitParams.startLifetime = Random.Range(0.22f, 0.36f);
                    _explosionEmitParams.startColor = i % 2 == 0 ? new Color(0.85f, 0.35f, 0.16f, 0.96f) : Color.white;
                    _pixelExplosionSystem.Emit(_explosionEmitParams, 1);
                }
            }
            else if (_batImpactPixelSystem != null)
            {
                // Hafif Kan Kıvılcımı veya Yansıyan Karşı Hüküm: rengini koruyan 4-kare piksel patlama.
                _explosionEmitParams.position = origin;
                _explosionEmitParams.velocity = safeNormal * 0.35f;
                _explosionEmitParams.startSize = isDeflected ? (isHeavy ? 1.45f : 0.95f) : 0.68f;
                _explosionEmitParams.startLifetime = isDeflected ? 0.28f : 0.22f;
                _explosionEmitParams.startColor = midColor;
                _batImpactPixelSystem.Emit(_explosionEmitParams, 1);

                if (isDeflected && isHeavy)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 offset = Random.insideUnitSphere * 0.38f;
                        _explosionEmitParams.position = origin + offset;
                        _explosionEmitParams.velocity = safeNormal * 0.8f + offset.normalized * 1.3f;
                        _explosionEmitParams.startSize = Random.Range(0.60f, 0.92f);
                        _explosionEmitParams.startLifetime = Random.Range(0.20f, 0.30f);
                        _explosionEmitParams.startColor = i == 0 ? coreColor : midColor;
                        _batImpactPixelSystem.Emit(_explosionEmitParams, 1);
                    }
                }
            }

            if (_sparkParticleSystem != null)
            {
                _sparkParticleSystem.transform.position = origin;
                _sparkParticleSystem.transform.rotation = Quaternion.identity;

                int primaryCount = isHeavy ? 14 : 7;
                int hotCount = isHeavy ? 8 : 4;
                int ashCount = isHeavy ? 6 : 3;

                _signalEmitParams.startColor = midColor;
                _signalEmitParams.startLifetime = isHeavy ? 0.38f : 0.26f;
                _signalEmitParams.startSize = isHeavy ? 0.26f : 0.18f;
                _sparkParticleSystem.Emit(_signalEmitParams, primaryCount);

                _signalEmitParams.startColor = coreColor;
                _signalEmitParams.startLifetime = isHeavy ? 0.28f : 0.20f;
                _signalEmitParams.startSize = isHeavy ? 0.20f : 0.14f;
                _sparkParticleSystem.Emit(_signalEmitParams, hotCount);

                _signalEmitParams.startColor = isDeflected ? new Color(1f, 0.86f, 0.30f, 0.95f) : edgeColor;
                _signalEmitParams.startLifetime = isHeavy ? 0.44f : 0.30f;
                _signalEmitParams.startSize = isHeavy ? 0.28f : 0.19f;
                _sparkParticleSystem.Emit(_signalEmitParams, ashCount);
            }

            if (_muzzlePointLight != null)
            {
                _muzzlePointLight.transform.position = origin;
                _muzzlePointLight.color = midColor;
                _muzzlePointLight.intensity = isHeavy ? 6.2f : (isDeflected ? 5.0f : 3.2f);
                _muzzlePointLight.enabled = true;
                _muzzleLightTimer = isHeavy ? 0.06f : 0.04f;
            }
        }

        /// <summary>
        /// Düşman aşırı hasarla patladığında anatomik et, kemik ve kafa parçalarını çevreye fırlatır.
        /// </summary>
        public void SpawnFleshGibs(Vector3 origin, Vector3 impactDir, int count = -1)
        {
            EmitDeathBlood(origin, deathBloodBurstCount);
            if (!enableFleshGibs) return;

            int spawnCount = count > 0 ? count : gibsPerDeath;

            if (BloodDecalManager.Instance != null)
            {
                BloodDecalManager.Instance.TrySplatterGround(origin, 4.0f, BloodDecalType.Pool, 1.45f);
                BloodDecalManager.Instance.TrySplatterWall(origin, impactDir, 5.0f, BloodDecalType.Burst, 1.35f);
            }

            for (int k = 0; k < spawnCount; k++)
            {
                int index = _nextGeneralGibIndex;
                _nextGeneralGibIndex++;
                if (_nextGeneralGibIndex >= TotalGibs) _nextGeneralGibIndex = HeadGibsCount;

                GameObject gib = _gibPool[index];
                Rigidbody rb = _gibBodies[index];
                GibPhysicsReporter reporter = _gibReporters[index];

                if (gib == null || rb == null) continue;

                gib.transform.position = origin + Random.insideUnitSphere * 0.35f;
                gib.transform.rotation = Random.rotation;
                if (reporter != null) reporter.Setup(false);
                gib.SetActive(true);

                Vector3 blastDir = (impactDir.normalized + Random.insideUnitSphere * 0.9f + Vector3.up * 0.85f).normalized;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.AddForce(blastDir * (gibExplosionForce * Random.Range(0.85f, 1.45f)), ForceMode.Impulse);
                rb.AddTorque(Random.insideUnitSphere * 35f, ForceMode.Impulse);

                _gibDespawnTimers[index] = Random.Range(4.5f, 7.0f);
            }
        }

        /// <summary>
        /// Kafa kopması (Decapitation) durumunda kopan kafayı havaya fırlatır.
        /// </summary>
        public void SpawnSeveredHead(Vector3 headPosition, Vector3 impactDir)
        {
            EmitDeathBlood(headPosition, Mathf.Max(18, deathBloodBurstCount / 2));
            if (!enableFleshGibs) return;

            int index = _nextHeadGibIndex;
            _nextHeadGibIndex = (_nextHeadGibIndex + 1) % HeadGibsCount;

            GameObject headGib = _gibPool[index];
            Rigidbody rb = _gibBodies[index];
            GibPhysicsReporter reporter = _gibReporters[index];

            if (headGib == null || rb == null) return;

            headGib.transform.position = headPosition;
            headGib.transform.rotation = Random.rotation;
            if (reporter != null) reporter.Setup(true);
            headGib.SetActive(true);

            Vector3 headLaunch = (impactDir.normalized * 0.8f + Vector3.up * 1.5f).normalized;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.AddForce(headLaunch * Random.Range(6.0f, 8.5f), ForceMode.Impulse);
            rb.AddTorque(new Vector3(Random.Range(20f, 40f), Random.Range(15f, 30f), Random.Range(20f, 40f)), ForceMode.Impulse);

            _gibDespawnTimers[index] = Random.Range(7.0f, 11.0f);

            if (BloodDecalManager.Instance != null)
            {
                BloodDecalManager.Instance.TrySplatterGround(headPosition, 4.0f, BloodDecalType.Pool, 1.1f);
            }
        }

        /// <summary>
        /// Kafa koptuğunda boyundan dikey fışkıran basınçlı kan fıskiyesi (Neck Blood Fountain).
        /// </summary>
        public void SpawnNeckBloodFountain(Vector3 neckPosition)
        {
            if (!enableBloodVFX || _neckFountainSystem == null) return;

            _neckFountainSystem.transform.position = neckPosition;
            _neckFountainSystem.transform.rotation = Quaternion.LookRotation(Vector3.up);
            _neckFountainSystem.Emit(36);
        }

        /// <summary>
        /// Gotik İs ve Kor temasına uygun 4-kare piksel-art patlama bulutu, piksel kor/kül kıvılcımları ve anlık ateş ışığı üretir.
        /// </summary>
        public void SpawnEmberExplosion(Vector3 position, bool isSuper)
        {
            if (_pixelExplosionSystem != null)
            {
                _pixelExplosionSystem.transform.position = position;
                _pixelExplosionSystem.transform.rotation = Quaternion.identity;

                // Merkez piksel ateş çekirdeği
                _explosionEmitParams.position = position;
                _explosionEmitParams.velocity = Vector3.up * 0.4f;
                _explosionEmitParams.startSize = isSuper ? 1.55f : 1.05f;
                _explosionEmitParams.startLifetime = isSuper ? 0.38f : 0.28f;
                _explosionEmitParams.startColor = Color.white;
                _pixelExplosionSystem.Emit(_explosionEmitParams, 1);

                // Çevreye yayılan piksel ateş / is bulutları
                int puffCount = isSuper ? 9 : 4;
                float spread = isSuper ? 0.85f : 0.45f;
                for (int i = 0; i < puffCount; i++)
                {
                    Vector3 offset = Random.insideUnitSphere * spread;
                    _explosionEmitParams.position = position + offset;
                    _explosionEmitParams.velocity = offset.normalized * Random.Range(0.8f, isSuper ? 2.6f : 1.5f) + Vector3.up * 0.5f;
                    _explosionEmitParams.startSize = Random.Range(isSuper ? 0.85f : 0.55f, isSuper ? 1.35f : 0.90f);
                    _explosionEmitParams.startLifetime = Random.Range(0.24f, isSuper ? 0.44f : 0.34f);
                    _explosionEmitParams.startColor = i % 3 == 0
                        ? new Color(0.75f, 0.32f, 0.16f, 0.95f)
                        : Color.white;
                    _pixelExplosionSystem.Emit(_explosionEmitParams, 1);
                }
            }

            if (_sparkParticleSystem != null)
            {
                _sparkParticleSystem.transform.position = position;
                _sparkParticleSystem.transform.rotation = Quaternion.identity;

                // Kızıl-turuncu piksel korlar
                _signalEmitParams.startColor = isSuper
                    ? new Color(0.95f, 0.24f, 0.06f, 1f)
                    : new Color(0.95f, 0.38f, 0.09f, 1f);
                _signalEmitParams.startLifetime = isSuper ? 0.44f : 0.32f;
                _signalEmitParams.startSize = isSuper ? 0.32f : 0.24f;
                _sparkParticleSystem.Emit(_signalEmitParams, isSuper ? 26 : 14);

                // Parlak altın-kor piksel kıvılcımlar
                _signalEmitParams.startColor = isSuper
                    ? new Color(1f, 0.72f, 0.20f, 1f)
                    : new Color(1f, 0.74f, 0.28f, 1f);
                _signalEmitParams.startLifetime = isSuper ? 0.32f : 0.24f;
                _signalEmitParams.startSize = isSuper ? 0.24f : 0.18f;
                _sparkParticleSystem.Emit(_signalEmitParams, isSuper ? 16 : 8);

                // Koyu piksel kül/is parçaları (bulanık duman yerine!)
                _signalEmitParams.startColor = new Color(0.18f, 0.13f, 0.12f, 0.92f);
                _signalEmitParams.startLifetime = isSuper ? 0.55f : 0.40f;
                _signalEmitParams.startSize = isSuper ? 0.36f : 0.26f;
                _sparkParticleSystem.Emit(_signalEmitParams, isSuper ? 14 : 7);
            }

            // Yalnızca anlık sıcak ateş ışığı (bulanık muzzle partikülü yok)
            if (_muzzlePointLight != null)
            {
                _muzzlePointLight.transform.position = position;
                _muzzlePointLight.color = isSuper
                    ? new Color(1f, 0.35f, 0.08f, 1f)
                    : new Color(0.95f, 0.42f, 0.10f, 1f);
                _muzzlePointLight.intensity = isSuper ? 8.0f : 4.5f;
                _muzzlePointLight.enabled = true;
                _muzzleLightTimer = isSuper ? 0.07f : 0.045f;
            }
        }

        /// <summary>
        /// Namlu ucunda anlık parlayan ışık darbesi (Muzzle Flash).
        /// </summary>
        internal void SpawnSignalBurst(Vector3 position, Color color, int count)
        {
            if (_sparkParticleSystem == null) return;
            _sparkParticleSystem.transform.position = position;
            _signalEmitParams.startColor = color;
            _signalEmitParams.startLifetime = 0.2f;
            _signalEmitParams.startSize = 0.1f;
            _sparkParticleSystem.Emit(_signalEmitParams, count);
        }

        /// <summary>Flashes the pooled muzzle light at the firing position.</summary>
        public void TriggerMuzzleFlash(Vector3 position, Color flashColor, float intensity = 3.2f)
        {
            if (_muzzleBurstSystem != null)
            {
                _muzzleBurstSystem.transform.position = position;
                _muzzleEmitParams.startColor = flashColor;
                _muzzleEmitParams.startSize = 0.07f * Mathf.Sqrt(Mathf.Max(0f, intensity));
                _muzzleBurstSystem.Emit(_muzzleEmitParams, Random.Range(4, 7));
            }
            if (_muzzlePointLight == null) return;

            _muzzlePointLight.transform.position = position;
            _muzzlePointLight.color = flashColor;
            _muzzlePointLight.intensity = intensity;
            _muzzlePointLight.enabled = true;
            _muzzleLightTimer = _muzzleLightDuration;
        }

        #endregion
    }
}
