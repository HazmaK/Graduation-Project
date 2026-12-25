using UnityEngine;
using RetroFPS.Weapons;

namespace RetroFPS.Combat
{
    /// <summary>Places a slam mark on a supporting ground surface.</summary>
    public interface ISlamDecalPlacer
    {
        /// <summary>Returns true if a supported crack was placed.</summary>
        bool TryStampGroundCrack(Vector3 origin, float radius, float intensityT);
    }

    /// <summary>Recycles ground cracks and animates their ember flash and fade.</summary>
    [DisallowMultipleComponent]
    public class SlamDecalManager : MonoBehaviour, ISlamDecalPlacer
    {
        private static SlamDecalManager _instance;
        private static bool _isQuitting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance()
        {
            _instance = null;
            _isQuitting = false;
            Application.quitting -= HandleQuitting;
            Application.quitting += HandleQuitting;
        }

        private static void HandleQuitting() => _isQuitting = true;

        /// <summary>Returns the active pool, creating it on demand outside shutdown.</summary>
        public static SlamDecalManager Instance
        {
            get
            {
                if (_isQuitting) return null;
                if (_instance == null)
                {
                    _instance = Object.FindAnyObjectByType<SlamDecalManager>();
                    if (_instance == null)
                    {
                        GameObject go = new GameObject("SlamDecalManager");
                        _instance = go.AddComponent<SlamDecalManager>();
                    }
                }
                return _instance;
            }
        }

        [SerializeField, Min(1)] private int maxDecals = 24;
        [SerializeField] private LayerMask surfaceLayerMask = ~0;
        [SerializeField] private Texture2D[] crackTextures;
        [SerializeField] private Color baseTint = new Color(0.92f, 0.89f, 0.85f, 0.94f);
        [SerializeField] private Color heavyEmberTint = new Color(0.55f, 0.53f, 0.50f, 0.98f);
        [SerializeField, Min(0.2f)] private float lightSlamScale = 2.6f;
        [SerializeField, Min(0.2f)] private float heavySlamScale = 4.6f;
        [SerializeField, Min(0f)] private float decalLifetime = 24f;
        [SerializeField, Min(0.1f)] private float fadeDuration = 4f;
        [SerializeField, Min(0f)] private float emberFlashDuration = 0.28f;

        /// <summary>Maximum simultaneous ground marks.</summary>
        public int MaxDecals => maxDecals;
        /// <summary>Next slot to overwrite.</summary>
        public int CurrentIndex => _currentIndex;
        /// <summary>Seconds before expiry, or zero for persistent marks.</summary>
        public float DecalLifetime => decalLifetime;
        /// <summary>Number of visible cracks.</summary>
        public int ActiveDecalCount { get; private set; }

        private Texture2D[] _textures;
        private Texture2D _fallbackTexture;
        private Texture2D[] _slotTextures;
        private bool[] _active;
        private float[] _ages;
        private float[] _intensityT;
        private Material _sharedDecalMat;
        private Mesh _quadMesh;
        private GameObject[] _decalObjects;
        private Transform[] _decalTransforms;
        private Renderer[] _decalRenderers;
        private MaterialPropertyBlock _propBlock;
        private int _currentIndex = 0;

        // GC Çöpünü Önlemek İçin Önbelleğe Alınmış Raycast Tamponu
        private static readonly RaycastHit[] HitResults = new RaycastHit[16];
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Release(this);
                return;
            }
            _instance = this;

            maxDecals = Mathf.Max(1, maxDecals);
            _propBlock = new MaterialPropertyBlock();
            ResolveTextures();
            BuildDecalPool();
        }

        private void ResolveTextures()
        {
            var textures = new System.Collections.Generic.List<Texture2D>();
            if (crackTextures != null)
                foreach (Texture2D texture in crackTextures)
                    if (texture != null) textures.Add(texture);
            if (textures.Count == 0)
            {
                Texture2D texture = Resources.Load<Texture2D>("VFX/Slum_Cracks");
                if (texture == null)
                {
                    _fallbackTexture = PixelBloodTextureGenerator.CreateSlamCrackFallbackTexture();
                    texture = _fallbackTexture;
                }
                textures.Add(texture);
            }
            _textures = textures.ToArray();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            Release(_fallbackTexture);
            Release(_sharedDecalMat);
            Release(_quadMesh);
        }

        private static void Release(Object resource)
        {
            if (resource == null) return;
            if (Application.isPlaying) Destroy(resource);
            else DestroyImmediate(resource);
        }

        private void BuildDecalPool()
        {
            _decalObjects = new GameObject[maxDecals];
            _decalTransforms = new Transform[maxDecals];
            _decalRenderers = new Renderer[maxDecals];

            _active = new bool[maxDecals];
            _ages = new float[maxDecals];
            _intensityT = new float[maxDecals];
            _slotTextures = new Texture2D[maxDecals];
            Shader decalShader = Shader.Find("Universal Render Pipeline/Lit")
                              ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                              ?? Shader.Find("Universal Render Pipeline/Unlit")
                              ?? Shader.Find("Sprites/Default")
                              ?? Shader.Find("Unlit/Transparent");
            if (decalShader == null) return;

            _sharedDecalMat = new Material(decalShader) { name = "Mat_SlamDecal_Shared" };
            PixelBloodTextureGenerator.ApplyPixelBlendedMaterial(_sharedDecalMat, _textures[0], 0.04f,
                (int)UnityEngine.Rendering.RenderQueue.Transparent + 4);
            _quadMesh = CreateQuadMesh();
            GameObject poolRoot = new GameObject("Slam_Decal_Pool");
            poolRoot.transform.SetParent(transform);

            for (int i = 0; i < maxDecals; i++)
            {
                GameObject decal = new GameObject($"Slam_Decal_{i}");
                decal.transform.SetParent(poolRoot.transform);

                // Raycast'lerin kendi decal'lerine çarpmasını engelle (Layer 2 = Ignore Raycast)
                decal.layer = 2;

                MeshFilter mf = decal.AddComponent<MeshFilter>();
                mf.sharedMesh = _quadMesh;

                MeshRenderer mr = decal.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _sharedDecalMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = true;
                mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
                mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

                _decalObjects[i] = decal;
                _decalTransforms[i] = decal.transform;
                _decalRenderers[i] = mr;

                decal.SetActive(false);
            }
        }

        internal static Mesh CreateQuadMesh()
        {
            Mesh mesh = new Mesh { name = "Decal_Quad_Mesh" };
            mesh.vertices = new Vector3[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, -0.5f),
                new Vector3(-0.5f, 0f, 0.5f),
                new Vector3(0.5f, 0f, 0.5f)
            };
            mesh.uv = new Vector2[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f)
            };
            mesh.normals = new Vector3[]
            {
                Vector3.up,
                Vector3.up,
                Vector3.up,
                Vector3.up
            };
            mesh.triangles = new int[] { 0, 2, 1, 2, 3, 1 };
            return mesh;
        }

        private bool RaycastEnvironment(Vector3 origin, Vector3 direction, float maxDistance, out RaycastHit bestHit)
        {
            bestHit = default;
            int count = Physics.RaycastNonAlloc(origin, direction.normalized, HitResults, maxDistance, surfaceLayerMask.value & GameLayers.GroundMask, QueryTriggerInteraction.Ignore);
            if (count == 0) return false;

            float closestDist = float.MaxValue;
            bool found = false;

            for (int i = 0; i < count; i++)
            {
                RaycastHit h = HitResults[i];
                Collider col = h.collider;
                if (col == null || (GameLayers.GroundMask & (1 << col.gameObject.layer)) == 0) continue;
                if (col is CharacterController || col.attachedRigidbody != null ||
                    CombatTargetLookup.Get(col).Damageable != null) continue;

                if (h.distance < closestDist && h.distance > 0.005f)
                {
                    closestDist = h.distance;
                    bestHit = h;
                    found = true;
                }
            }

            return found;
        }

        /// <summary>Projects a crack down onto static, walkable ground.</summary>
        public bool TryStampGroundCrack(Vector3 origin, float radius, float intensityT)
        {
            return TryStampGroundCrack(origin, radius, intensityT, out _, out _);
        }

        /// <summary>Projects a crack down onto static, walkable ground and returns the resolved contact point and normal.</summary>
        public bool TryStampGroundCrack(Vector3 origin, float radius, float intensityT, out Vector3 groundPoint, out Vector3 groundNormal)
        {
            if (RaycastEnvironment(origin + Vector3.up * 0.45f, Vector3.down, 2.5f, out RaycastHit hit)
                && hit.normal.y >= 0.55f)
            {
                groundPoint = hit.point;
                groundNormal = hit.normal;
                return StampCrack(hit.point, hit.normal, radius, intensityT);
            }

            groundPoint = origin;
            groundNormal = Vector3.up;
            return false;
        }

        /// <summary>Fits and stamps a crack at a known contact point.</summary>
        public bool StampCrack(Vector3 position, Vector3 normal, float radius, float intensityT)
        {
            if (_active == null || _decalObjects == null || _textures == null || _textures.Length == 0 || normal.sqrMagnitude < 0.0001f) return false;
            normal.Normalize();
            float t = Mathf.Clamp01(intensityT);
            float size = Mathf.Lerp(lightSlamScale, heavySlamScale, t);
            size *= Mathf.Clamp(radius / 3f, 0.65f, 1.25f);
            Quaternion spin = Quaternion.AngleAxis(Random.Range(0f, 360f), normal)
                * Quaternion.FromToRotation(Vector3.up, normal);
            if (!TryFitDecalOnSurface(ref position, normal, spin, ref size)) return false;

            int i = _currentIndex;
            _currentIndex = (i + 1) % _active.Length;
            if (_decalObjects[i] == null || _decalTransforms[i] == null || _decalRenderers[i] == null) return false;
            _decalTransforms[i].SetPositionAndRotation(position + normal * (0.0025f + i % 16 * 0.0003f), spin);
            _decalTransforms[i].localScale = Vector3.one * size;
            _slotTextures[i] = _textures[Random.Range(0, _textures.Length)];
            _ages[i] = 0f;
            _intensityT[i] = t;
            if (!_active[i]) ActiveDecalCount++;
            _active[i] = true;
            ApplyTint(i);
            _decalObjects[i].SetActive(true);
            return true;
        }

        private void ApplyTint(int i)
        {
            if (_decalRenderers[i] == null) return;
            float age = _ages[i];
            float flash = _intensityT[i] >= 0.45f && emberFlashDuration > 0f && age < emberFlashDuration
                ? _intensityT[i] * (1f - age / emberFlashDuration) : 0f;
            Color tint = Color.Lerp(baseTint, heavyEmberTint, flash);
            if (decalLifetime > 0f)
            {
                float fadeWindow = Mathf.Max(0.01f, Mathf.Min(fadeDuration, decalLifetime));
                tint.a *= Mathf.Clamp01((decalLifetime - age) / fadeWindow);
            }
            _propBlock.SetTexture(BaseMapId, _slotTextures[i]);
            _propBlock.SetTexture(MainTexId, _slotTextures[i]);
            _propBlock.SetColor(BaseColorId, tint);
            _propBlock.SetColor(ColorId, tint);
            _decalRenderers[i].SetPropertyBlock(_propBlock);
        }

        private void Update() => TickDecals(Time.deltaTime);

        internal void TickDecals(float deltaTime)
        {
            if (ActiveDecalCount == 0 || _active == null) return;
            for (int i = 0; i < _active.Length; i++)
            {
                if (!_active[i]) continue;
                float previous = _ages[i];
                _ages[i] += deltaTime;
                if (decalLifetime > 0f && _ages[i] >= decalLifetime)
                {
                    _active[i] = false;
                    ActiveDecalCount--;
                    if (_decalObjects[i] != null) _decalObjects[i].SetActive(false);
                }
                else if (previous < emberFlashDuration ||
                         (decalLifetime > 0f && _ages[i] > decalLifetime - fadeDuration))
                    ApplyTint(i);
            }
        }

        private bool HasSurfaceSupport(Vector3 samplePos, Vector3 normal)
        {
            return RaycastEnvironment(samplePos + normal * 0.12f, -normal, 0.26f, out RaycastHit hit)
                && Vector3.Dot(hit.normal, normal) >= 0.85f;
        }

        private bool TryFitDecalOnSurface(ref Vector3 position, Vector3 normal, Quaternion rotation, ref float baseSize)
        {
            // Boş sahne / EditMode testlerinde (merkez altında çarpıştırıcı yokken) kontrolden muaf tut.
            if (!RaycastEnvironment(position + normal * 0.12f, -normal, 0.26f, out _)) return true;

            Vector3 right = rotation * Vector3.right;
            Vector3 forward = rotation * Vector3.forward;
            float half = baseSize * 0.44f;

            bool sPosX = HasSurfaceSupport(position + right * half, normal);
            bool sNegX = HasSurfaceSupport(position - right * half, normal);
            bool sPosZ = HasSurfaceSupport(position + forward * half, normal);
            bool sNegZ = HasSurfaceSupport(position - forward * half, normal);

            if (sPosX && sNegX && sPosZ && sNegZ) return true;

            // Kenarlardan en az biri boşluğa veya farklı açıdaki yüzeye taşıyor: içeri kaydır ve küçült.
            Vector3 nudge = Vector3.zero;
            if (!sPosX && sNegX) nudge -= right;
            else if (!sNegX && sPosX) nudge += right;
            if (!sPosZ && sNegZ) nudge -= forward;
            else if (!sNegZ && sPosZ) nudge += forward;

            float shrunkSize = baseSize * 0.58f;
            Vector3 candidatePos = nudge.sqrMagnitude > 0.001f
                ? position + nudge.normalized * (shrunkSize * 0.40f)
                : position;

            if (!RaycastEnvironment(candidatePos + normal * 0.12f, -normal, 0.26f, out RaycastHit centerHit) ||
                Vector3.Dot(centerHit.normal, normal) < 0.85f)
            {
                return false;
            }

            candidatePos = centerHit.point;
            float shrunkHalf = shrunkSize * 0.44f;
            if (HasSurfaceSupport(candidatePos + right * shrunkHalf, normal) &&
                HasSurfaceSupport(candidatePos - right * shrunkHalf, normal) &&
                HasSurfaceSupport(candidatePos + forward * shrunkHalf, normal) &&
                HasSurfaceSupport(candidatePos - forward * shrunkHalf, normal))
            {
                position = candidatePos;
                baseSize = shrunkSize;
                return true;
            }

            // Dar koridor veya duvar/basamak dibinde çatlağı tamamen silmek yerine daha kompakt ölçekle dene.
            float compactSize = Mathf.Min(shrunkSize * 0.62f, lightSlamScale * 0.55f);
            float compactHalf = compactSize * 0.44f;
            if (HasSurfaceSupport(candidatePos + right * compactHalf, normal) &&
                HasSurfaceSupport(candidatePos - right * compactHalf, normal) &&
                HasSurfaceSupport(candidatePos + forward * compactHalf, normal) &&
                HasSurfaceSupport(candidatePos - forward * compactHalf, normal))
            {
                position = candidatePos;
                baseSize = compactSize;
                return true;
            }

            return false;
        }

    }
}
