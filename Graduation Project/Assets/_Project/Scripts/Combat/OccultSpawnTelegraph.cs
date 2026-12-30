using UnityEngine;

namespace RetroFPS.Combat
{
    /// <summary>
    /// Dark Fantasy Retro Boomer Shooter Okült Çağırma Telgrafı (Occult Summoning Telegraph).
    /// Oyunun "Kan &amp; Cehennem Koru" pixel-art diline uygun olarak:
    /// - Kara düşmanlarında zeminde 64x64 Bayer-dithered dönen gotik pentagram mührü +
    ///   ince yükselen pixel kor sütunu + yükselen pixel kıvılcımlar;
    /// - Hava düşmanlarında (Flying Eye vb.) havada kamera yüzlü dönen 32x32 okült yarık halkası +
    ///   merkeze çekilen pixel kor kıvılcımları;
    /// - Dinamik nokta ışık darbesi ve 3D okült çağırma sesi üretir.
    /// Tamamen Sıfır GC tahsisli nesne havuzu (Object Pool) ile çalışır.
    /// </summary>
    [DisallowMultipleComponent]
    public class OccultSpawnTelegraph : MonoBehaviour
    {
        [Header("Görsel Ayarlar — Kan & Cehennem Koru")]
        [SerializeField] private Color coreColor = new Color(1.00f, 0.90f, 0.72f, 1.0f);
        [SerializeField] private Color runeColor = new Color(0.92f, 0.11f, 0.12f, 1.0f);
        [SerializeField] private Color edgeColor = new Color(0.34f, 0.02f, 0.05f, 1.0f);
        [SerializeField] private Color flashCoreColor = new Color(1.00f, 0.98f, 0.86f, 1.0f);
        [SerializeField] private Color flashColor = new Color(1.00f, 0.56f, 0.14f, 1.0f);
        [SerializeField] private Color flashEdgeColor = new Color(0.76f, 0.14f, 0.04f, 1.0f);

        [Header("Boyut & Süre")]
        [SerializeField] private float maxDiscRadius = 1.85f;
        [SerializeField] private float columnWidth = 0.72f;
        [SerializeField] private float maxColumnHeight = 2.35f;
        [SerializeField] private float maxAirRiftSize = 1.60f;
        [SerializeField] private float emberEmitRate = 22f;
        [SerializeField] private float lightRange = 4.6f;

        private float _duration = 0.70f;
        private float _timer = 0f;
        private float _emberAccum = 0f;
        private bool _isActive = false;
        private bool _isLingering = false;
        private bool _suppressCompletionBurst = false;
        private System.Action _onCompleteCallback;

        // Director'ın lambda (heap tahsisi) kullanmadan doğuş bağlamını taşıması için yük alanları
        private System.Action<OccultSpawnTelegraph> _onCompleteWithSelf;
        private GameObject _payloadPrefab;
        private int _payloadWaveIndex;
        private int _payloadGeneration;
        private float _payloadThreat;
        private bool _payloadIsAir;
        private AudioSource _cueSource;

        // Görsel alt bileşenler (Awake'te bir kez oluşturulur)
        private Transform _sealTransform;
        private Renderer _sealRenderer;
        private Transform _columnTransform;
        private Renderer _columnRenderer;
        private Transform _airRiftTransform;
        private Renderer _airRiftRenderer;
        private ParticleSystem _emberSystem;
        private Light _spawnLight;

        // Örneğe ait runtime materyaller (OnDestroy'da temizlenir)
        private Material _sealMaterial;
        private Material _columnMaterial;
        private Material _airRiftMaterial;
        private Material _emberMaterial;
        private static Texture2D _sharedEmberAtlas;

        private MaterialPropertyBlock _sealBlock;
        private MaterialPropertyBlock _columnBlock;
        private MaterialPropertyBlock _airRiftBlock;
        private ParticleSystem.EmitParams _emberEmitParams;

        private const int IgnoreRaycastLayer = 2;

        // Shader property ID'leri (Zero GC)
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int CoreColorId = Shader.PropertyToID("_CoreColor");
        private static readonly int MidColorId = Shader.PropertyToID("_MidColor");
        private static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");
        private static readonly int GlowIntensityId = Shader.PropertyToID("_GlowIntensity");
        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        private static readonly int SpinSpeedId = Shader.PropertyToID("_SpinSpeed");
        private static readonly int SpinStepsId = Shader.PropertyToID("_SpinSteps");
        private static readonly int ScrollSpeedYId = Shader.PropertyToID("_ScrollSpeedY");
        private static readonly int VerticalFadeId = Shader.PropertyToID("_VerticalFade");
        private static readonly int ChargeProgressId = Shader.PropertyToID("_ChargeProgress");
        private static readonly int PixelGridSizeId = Shader.PropertyToID("_PixelGridSize");
        private static readonly int RadialRevealId = Shader.PropertyToID("_RadialReveal");
        private static readonly int UsePaletteId = Shader.PropertyToID("_UsePalette");
        private static readonly int FrameCountId = Shader.PropertyToID("_FrameCount");
        private static readonly int FrameRateId = Shader.PropertyToID("_FrameRate");

        public GameObject PayloadPrefab => _payloadPrefab;
        public int PayloadWaveIndex => _payloadWaveIndex;
        public int PayloadGeneration => _payloadGeneration;
        public float PayloadThreat => _payloadThreat;
        public bool PayloadIsAir => _payloadIsAir;

        private void Awake()
        {
            _sealBlock = new MaterialPropertyBlock();
            _columnBlock = new MaterialPropertyBlock();
            _airRiftBlock = new MaterialPropertyBlock();
            EnsureCueSource();
            BuildProceduralTelegraphVisuals();
        }

        private void OnDestroy()
        {
            DestroyRuntimeObject(_sealMaterial);
            DestroyRuntimeObject(_columnMaterial);
            DestroyRuntimeObject(_airRiftMaterial);
            DestroyRuntimeObject(_emberMaterial);
            _sealMaterial = null;
            _columnMaterial = null;
            _airRiftMaterial = null;
            _emberMaterial = null;
        }

        private void BuildProceduralTelegraphVisuals()
        {
            if (_sealTransform != null) return;

            Shader sealShader = Shader.Find("RetroFPS/PixelOccultSeal");
            if (sealShader == null) sealShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (sealShader == null) sealShader = Shader.Find("Sprites/Default");

            Shader billboardShader = Shader.Find("RetroFPS/PixelOrbBillboard");
            if (billboardShader == null) billboardShader = sealShader;

            // 1. Zemin 64x64 Gotik Pentagram Mührü (Kara Düşmanları)
            GameObject sealObj = new GameObject("OccultRuneSeal");
            sealObj.layer = IgnoreRaycastLayer;
            sealObj.transform.SetParent(transform, false);
            sealObj.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            sealObj.transform.localScale = Vector3.one * maxDiscRadius;

            MeshFilter sealFilter = sealObj.AddComponent<MeshFilter>();
            sealFilter.sharedMesh = PixelSpawnTelegraphTextures.GroundQuadMesh;

            MeshRenderer sealMr = sealObj.AddComponent<MeshRenderer>();
            sealMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sealMr.receiveShadows = false;
            sealMr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;

            _sealMaterial = new Material(sealShader)
            {
                name = "Mat_OccultSpawn_GroundSeal",
                hideFlags = HideFlags.HideAndDontSave
            };
            if (_sealMaterial.HasProperty(MainTexId)) _sealMaterial.SetTexture(MainTexId, PixelSpawnTelegraphTextures.GroundSealTexture);
            if (_sealMaterial.HasProperty(SpinSpeedId)) _sealMaterial.SetFloat(SpinSpeedId, 2.2f);
            if (_sealMaterial.HasProperty(SpinStepsId)) _sealMaterial.SetFloat(SpinStepsId, 16f);
            if (_sealMaterial.HasProperty(ScrollSpeedYId)) _sealMaterial.SetFloat(ScrollSpeedYId, 0f);
            if (_sealMaterial.HasProperty(VerticalFadeId)) _sealMaterial.SetFloat(VerticalFadeId, 0f);
            if (_sealMaterial.HasProperty(PixelGridSizeId)) _sealMaterial.SetFloat(PixelGridSizeId, PixelSpawnTelegraphTextures.GroundSealSize);
            if (_sealMaterial.HasProperty(RadialRevealId)) _sealMaterial.SetFloat(RadialRevealId, 1f);
            sealMr.sharedMaterial = _sealMaterial;

            _sealTransform = sealObj.transform;
            _sealRenderer = sealMr;

            // 2. İnce Yükselen Pixel Kor Sütunu (Kara Düşmanları)
            GameObject colObj = new GameObject("OccultEmberColumn");
            colObj.layer = IgnoreRaycastLayer;
            colObj.transform.SetParent(transform, false);
            colObj.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            colObj.transform.localScale = new Vector3(columnWidth, maxColumnHeight, columnWidth);

            MeshFilter colFilter = colObj.AddComponent<MeshFilter>();
            colFilter.sharedMesh = PixelSpawnTelegraphTextures.CrossedColumnMesh;

            MeshRenderer colMr = colObj.AddComponent<MeshRenderer>();
            colMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            colMr.receiveShadows = false;
            colMr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;

            _columnMaterial = new Material(sealShader)
            {
                name = "Mat_OccultSpawn_EmberColumn",
                hideFlags = HideFlags.HideAndDontSave
            };
            if (_columnMaterial.HasProperty(MainTexId)) _columnMaterial.SetTexture(MainTexId, PixelSpawnTelegraphTextures.EmberColumnTexture);
            if (_columnMaterial.HasProperty(SpinSpeedId)) _columnMaterial.SetFloat(SpinSpeedId, 0f);
            if (_columnMaterial.HasProperty(ScrollSpeedYId)) _columnMaterial.SetFloat(ScrollSpeedYId, -1.65f);
            if (_columnMaterial.HasProperty(VerticalFadeId)) _columnMaterial.SetFloat(VerticalFadeId, 1f);
            if (_columnMaterial.HasProperty(PixelGridSizeId)) _columnMaterial.SetFloat(PixelGridSizeId, 32f);
            if (_columnMaterial.HasProperty(RadialRevealId)) _columnMaterial.SetFloat(RadialRevealId, 0f);
            colMr.sharedMaterial = _columnMaterial;

            _columnTransform = colObj.transform;
            _columnRenderer = colMr;

            // 3. Havada Dönen 32x32 Okült Yarık Halkası (Hava Düşmanları / Flying Eye)
            GameObject riftObj = new GameObject("OccultAirRift");
            riftObj.layer = IgnoreRaycastLayer;
            riftObj.transform.SetParent(transform, false);
            riftObj.transform.localPosition = Vector3.zero;
            riftObj.transform.localScale = Vector3.one * maxAirRiftSize;

            MeshFilter riftFilter = riftObj.AddComponent<MeshFilter>();
            riftFilter.sharedMesh = PixelSpawnTelegraphTextures.BillboardQuadMesh;

            MeshRenderer riftMr = riftObj.AddComponent<MeshRenderer>();
            riftMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            riftMr.receiveShadows = false;
            riftMr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;

            _airRiftMaterial = new Material(billboardShader)
            {
                name = "Mat_OccultSpawn_AirRift",
                hideFlags = HideFlags.HideAndDontSave
            };
            if (_airRiftMaterial.HasProperty(MainTexId)) _airRiftMaterial.SetTexture(MainTexId, PixelSpawnTelegraphTextures.AirRiftTexture);
            if (_airRiftMaterial.HasProperty(UsePaletteId)) _airRiftMaterial.SetFloat(UsePaletteId, 1f);
            if (_airRiftMaterial.HasProperty(FrameCountId)) _airRiftMaterial.SetFloat(FrameCountId, 1f);
            if (_airRiftMaterial.HasProperty(FrameRateId)) _airRiftMaterial.SetFloat(FrameRateId, 0f);
            if (_airRiftMaterial.HasProperty(SpinSpeedId)) _airRiftMaterial.SetFloat(SpinSpeedId, -3.4f);
            if (_airRiftMaterial.HasProperty(SpinStepsId)) _airRiftMaterial.SetFloat(SpinStepsId, 16f);
            if (_airRiftMaterial.HasProperty(PixelGridSizeId)) _airRiftMaterial.SetFloat(PixelGridSizeId, PixelSpawnTelegraphTextures.AirRiftSize);
            riftMr.sharedMaterial = _airRiftMaterial;

            _airRiftTransform = riftObj.transform;
            _airRiftRenderer = riftMr;

            // 4. Yükselen / İçe Çekilen Pixel Kor Kıvılcımları (Zero-GC Manual Emit)
            BuildEmberParticleSystem();

            // 5. Dinamik Okült Nokta Işığı
            GameObject lightObj = new GameObject("OccultSpawnLight");
            lightObj.transform.SetParent(transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            _spawnLight = lightObj.AddComponent<Light>();
            _spawnLight.type = LightType.Point;
            _spawnLight.shadows = LightShadows.None;
            _spawnLight.range = lightRange;
            _spawnLight.color = runeColor;
            _spawnLight.intensity = 0f;
            _spawnLight.enabled = false;
        }

        private void BuildEmberParticleSystem()
        {
            GameObject psObj = new GameObject("OccultSpawnEmbers");
            psObj.layer = IgnoreRaycastLayer;
            psObj.transform.SetParent(transform, false);
            psObj.transform.localPosition = Vector3.zero;

            _emberSystem = psObj.AddComponent<ParticleSystem>();
            var main = _emberSystem.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 40;
            main.startLifetime = 0.42f;
            main.startSpeed = 0f;
            main.startSize = 0.14f;
            main.gravityModifier = 0f;

            var emission = _emberSystem.emission;
            emission.enabled = false;

            var tsa = _emberSystem.textureSheetAnimation;
            tsa.enabled = true;
            tsa.mode = ParticleSystemAnimationMode.Grid;
            tsa.numTilesX = 4;
            tsa.numTilesY = 1;
            tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f, 1f);
            tsa.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.99f);

            var sizeOverLifetime = _emberSystem.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.7f),
                new Keyframe(0.25f, 1.0f),
                new Keyframe(1f, 0.1f)));

            ParticleSystemRenderer psr = psObj.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psr.receiveShadows = false;

            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (particleShader == null) particleShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (particleShader == null) particleShader = Shader.Find("Sprites/Default");

            if (_sharedEmberAtlas == null)
            {
                _sharedEmberAtlas = PixelBloodTextureGenerator.CreateEmberAtlas();
            }

            _emberMaterial = new Material(particleShader)
            {
                name = "Mat_OccultSpawn_Embers",
                hideFlags = HideFlags.HideAndDontSave
            };
            PixelBloodTextureGenerator.ApplyPixelBlendedMaterial(_emberMaterial, _sharedEmberAtlas, 0f, 3025);
            psr.sharedMaterial = _emberMaterial;
        }

        /// <summary>
        /// Telgraf tamamlandığında doğurulacak düşman bağlamını (prefab, dalga, nesil, tehdit, hava/zemin) telgrafa iliştirir.
        /// </summary>
        public void SetPayload(GameObject prefab, int waveIndex, int generation, float threat = 1f, bool isAir = false)
        {
            _payloadPrefab = prefab;
            _payloadWaveIndex = waveIndex;
            _payloadGeneration = generation;
            _payloadThreat = threat;
            _payloadIsAir = isAir;
        }

        /// <summary>
        /// ArafArena gibi harici dalga yöneticileri için yalnızca görsel + ses telgrafını başlatır.
        /// </summary>
        public void ActivateVisualOnly(Vector3 position, Quaternion rotation, float duration, bool isAir, AudioClip overrideClip = null)
        {
            _payloadPrefab = null;
            _payloadWaveIndex = 0;
            _payloadGeneration = 0;
            _payloadThreat = 1f;
            _payloadIsAir = isAir;
            _suppressCompletionBurst = true;
            _onCompleteCallback = null;
            _onCompleteWithSelf = null;
            BeginActivation(position, rotation, duration);
            PlayCue(overrideClip);
        }

        /// <summary>
        /// Çağırma sesini telgrafın konumunda 3D olarak çalar (oyuncu arkasındaki doğuşu yönüyle duyar).
        /// Klip atanmamışsa CombatAudio'daki prosedürel okült çağırma sesine düşer.
        /// </summary>
        public void PlayCue(AudioClip clip)
        {
            AudioClip resolved = clip;
            if (resolved == null && CombatAudio.Instance != null)
            {
                resolved = CombatAudio.Instance.SummonTelegraphClip;
            }
            if (resolved == null) return;

            EnsureCueSource();
            _cueSource.pitch = _payloadIsAir ? Random.Range(1.06f, 1.16f) : Random.Range(0.92f, 1.04f);
            _cueSource.PlayOneShot(resolved, 0.85f);
        }

        private void EnsureCueSource()
        {
            if (_cueSource != null) return;
            _cueSource = gameObject.AddComponent<AudioSource>();
            _cueSource.playOnAwake = false;
            _cueSource.spatialBlend = 1f;
            _cueSource.rolloffMode = AudioRolloffMode.Linear;
            _cueSource.minDistance = 4f;
            _cueSource.maxDistance = 45f;
        }

        /// <summary>
        /// Telgrafı havuzdan belirli bir konumda başlatır.
        /// </summary>
        public void Activate(Vector3 position, Quaternion rotation, float duration, System.Action onComplete)
        {
            _suppressCompletionBurst = false;
            _onCompleteWithSelf = null;
            _onCompleteCallback = onComplete;
            BeginActivation(position, rotation, duration);
        }

        /// <summary>
        /// Sıfır GC varyantı: tamamlandığında telgrafın kendisini parametre olarak veren önbellekli delegeyi çağırır.
        /// </summary>
        public void Activate(Vector3 position, Quaternion rotation, float duration, System.Action<OccultSpawnTelegraph> onCompleteWithSelf)
        {
            _suppressCompletionBurst = false;
            _onCompleteCallback = null;
            _onCompleteWithSelf = onCompleteWithSelf;
            BeginActivation(position, rotation, duration);
        }

        /// <summary>
        /// Çalışan telgrafı callback çağırmadan iptal eder ve havuza döndürür.
        /// </summary>
        public void Cancel()
        {
            _isActive = false;
            _isLingering = false;
            _suppressCompletionBurst = false;
            _onCompleteCallback = null;
            _onCompleteWithSelf = null;
            if (_cueSource != null) _cueSource.Stop();
            if (_emberSystem != null) _emberSystem.Clear();
            SetVisualsVisible(false, false);
            gameObject.SetActive(false);
        }

        private void BeginActivation(Vector3 position, Quaternion rotation, float duration)
        {
            transform.position = position;
            transform.rotation = rotation;
            _duration = duration > 0.1f ? duration : 0.70f;
            _timer = 0f;
            _emberAccum = 0f;
            _isActive = true;
            _isLingering = false;
            gameObject.SetActive(true);

            SetVisualsVisible(!_payloadIsAir, _payloadIsAir);
            if (_spawnLight != null)
            {
                _spawnLight.transform.localPosition = _payloadIsAir ? Vector3.zero : new Vector3(0f, 0.65f, 0f);
                _spawnLight.enabled = true;
                _spawnLight.intensity = 0.6f;
                _spawnLight.color = runeColor;
            }

            ApplyProgressVisuals(0f);
        }

        private void SetVisualsVisible(bool showGround, bool showAir)
        {
            if (_sealRenderer != null) _sealRenderer.enabled = showGround;
            if (_columnRenderer != null) _columnRenderer.enabled = showGround;
            if (_airRiftRenderer != null) _airRiftRenderer.enabled = showAir;
            if (_spawnLight != null && !showGround && !showAir) _spawnLight.enabled = false;
        }

        private void Update()
        {
            if (_isLingering)
            {
                bool audioPlaying = _cueSource != null && _cueSource.isPlaying;
                bool embersAlive = _emberSystem != null && _emberSystem.particleCount > 0;
                if (!audioPlaying && !embersAlive)
                {
                    _isLingering = false;
                    gameObject.SetActive(false);
                }
                return;
            }

            if (!_isActive) return;

            float dt = Time.deltaTime;
            _timer += dt;
            float progress = Mathf.Clamp01(_timer / _duration);

            ApplyProgressVisuals(progress);
            EmitTelegraphEmbers(dt, progress);

            if (_timer >= _duration)
            {
                _isActive = false;

                if (!_suppressCompletionBurst)
                {
                    if (CombatVFXManager.Instance != null)
                    {
                        CombatVFXManager.Instance.SpawnEnemySpawnBurst(transform.position, _payloadIsAir);
                    }
                    if (CombatAudio.Instance != null)
                    {
                        CombatAudio.Instance.PlayEnemySpawnBurst(transform.position, _payloadIsAir);
                    }
                }

                System.Action callback = _onCompleteCallback;
                System.Action<OccultSpawnTelegraph> callbackWithSelf = _onCompleteWithSelf;
                _onCompleteCallback = null;
                _onCompleteWithSelf = null;

                SetVisualsVisible(false, false);

                bool keepLingering = (_cueSource != null && _cueSource.isPlaying)
                    || (_emberSystem != null && _emberSystem.particleCount > 0);
                if (keepLingering)
                {
                    _isLingering = true;
                }
                else
                {
                    gameObject.SetActive(false);
                }

                callback?.Invoke();
                callbackWithSelf?.Invoke(this);
            }
        }

        private void ApplyProgressVisuals(float progress)
        {
            float flashT = progress > 0.82f ? Mathf.Clamp01((progress - 0.82f) / 0.18f) : 0f;
            Color curCore = Color.Lerp(coreColor, flashCoreColor, flashT);
            Color curMid = Color.Lerp(runeColor, flashColor, flashT);
            Color curEdge = Color.Lerp(edgeColor, flashEdgeColor, flashT);
            float pulse = 0.88f + 0.12f * Mathf.Sin(progress * Mathf.PI * 6f);
            float glow = Mathf.Lerp(1.8f, 3.6f, flashT) * pulse;

            if (!_payloadIsAir)
            {
                // Zemin mührü: hızla genişler, Bayer dither ile belirir, son %18'de kemik-altın parlar.
                if (_sealTransform != null && _sealRenderer != null)
                {
                    float easeOut = 1f - (1f - progress) * (1f - progress);
                    float scale = Mathf.Lerp(maxDiscRadius * 0.38f, maxDiscRadius, easeOut);
                    _sealTransform.localScale = new Vector3(scale, 1f, scale);

                    _sealRenderer.GetPropertyBlock(_sealBlock);
                    _sealBlock.SetColor(CoreColorId, curCore);
                    _sealBlock.SetColor(MidColorId, curMid);
                    _sealBlock.SetColor(EdgeColorId, curEdge);
                    _sealBlock.SetColor(BaseColorId, curMid);
                    _sealBlock.SetFloat(GlowIntensityId, glow);
                    _sealBlock.SetFloat(AlphaId, 1f);
                    _sealBlock.SetFloat(ChargeProgressId, Mathf.Clamp01(progress * 1.45f));
                    _sealRenderer.SetPropertyBlock(_sealBlock);
                }

                // İnce yükselen kor sütunu: yükselir ve doğuş anında incelip odaklanır.
                if (_columnTransform != null && _columnRenderer != null)
                {
                    float height = Mathf.Lerp(0.45f, maxColumnHeight, Mathf.Sqrt(progress));
                    float widthScale = columnWidth * Mathf.Lerp(1.10f, 0.72f, flashT);
                    _columnTransform.localScale = new Vector3(widthScale, height, widthScale);

                    _columnRenderer.GetPropertyBlock(_columnBlock);
                    _columnBlock.SetColor(CoreColorId, curCore);
                    _columnBlock.SetColor(MidColorId, curMid);
                    _columnBlock.SetColor(EdgeColorId, curEdge);
                    _columnBlock.SetColor(BaseColorId, curMid);
                    _columnBlock.SetFloat(GlowIntensityId, glow * 0.92f);
                    _columnBlock.SetFloat(AlphaId, Mathf.Lerp(0.55f, 0.95f, progress));
                    _columnBlock.SetFloat(ChargeProgressId, Mathf.Clamp01(progress * 1.35f));
                    _columnRenderer.SetPropertyBlock(_columnBlock);
                }
            }
            else if (_airRiftTransform != null && _airRiftRenderer != null)
            {
                // Havada dönen okült yarık halkası (Flying Eye vb.)
                float easeOut = 1f - (1f - progress) * (1f - progress);
                float riftScale = Mathf.Lerp(maxAirRiftSize * 0.32f, maxAirRiftSize, easeOut)
                    * Mathf.Lerp(1f, 1.15f, flashT);
                _airRiftTransform.localScale = Vector3.one * riftScale;

                _airRiftRenderer.GetPropertyBlock(_airRiftBlock);
                _airRiftBlock.SetColor(CoreColorId, curCore);
                _airRiftBlock.SetColor(MidColorId, curMid);
                _airRiftBlock.SetColor(EdgeColorId, curEdge);
                _airRiftBlock.SetColor(BaseColorId, curMid);
                _airRiftBlock.SetFloat(GlowIntensityId, glow * 1.05f);
                _airRiftBlock.SetFloat(ChargeProgressId, Mathf.Clamp01(progress * 1.45f));
                _airRiftRenderer.SetPropertyBlock(_airRiftBlock);
            }

            if (_spawnLight != null)
            {
                _spawnLight.color = curMid;
                _spawnLight.intensity = Mathf.Lerp(0.8f, 3.8f, progress) + flashT * 2.2f;
            }
        }

        private void EmitTelegraphEmbers(float dt, float progress)
        {
            if (_emberSystem == null || emberEmitRate <= 0f) return;

            _emberAccum += dt * emberEmitRate * Mathf.Lerp(0.75f, 1.6f, progress);
            int emitCount = Mathf.FloorToInt(_emberAccum);
            if (emitCount <= 0) return;
            _emberAccum -= emitCount;
            if (emitCount > 4) emitCount = 4;

            Vector3 origin = transform.position;
            bool isFlash = progress > 0.82f;

            for (int i = 0; i < emitCount; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                if (!_payloadIsAir)
                {
                    float radius = Random.Range(0.12f, maxDiscRadius * 0.45f);
                    Vector3 offset = new Vector3(Mathf.Cos(angle) * radius, 0.08f, Mathf.Sin(angle) * radius);
                    _emberEmitParams.position = origin + offset;
                    _emberEmitParams.velocity = new Vector3(
                        -offset.x * 0.35f,
                        Random.Range(2.4f, 4.4f),
                        -offset.z * 0.35f);
                }
                else
                {
                    // Hava yarığına doğru içe çekilen kor kıvılcımları
                    Vector3 dir = Random.onUnitSphere;
                    float dist = Random.Range(maxAirRiftSize * 0.55f, maxAirRiftSize * 1.05f);
                    _emberEmitParams.position = origin + dir * dist;
                    _emberEmitParams.velocity = -dir * (dist / 0.32f);
                }

                _emberEmitParams.startSize = Random.Range(0.09f, 0.17f);
                _emberEmitParams.startLifetime = Random.Range(0.24f, 0.40f);
                _emberEmitParams.startColor = isFlash || (i & 1) == 0 ? flashCoreColor : runeColor;
                _emberSystem.Emit(_emberEmitParams, 1);
            }
        }

        private static void DestroyRuntimeObject(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
