using UnityEngine;
using RetroFPS.Weapons;

namespace RetroFPS.Combat
{
    /// <summary>
    /// Kan lekesi türleri (Darbe, kılıç kesiği, patlama ve damla).
    /// </summary>
    public enum BloodDecalType
    {
        Pool,       // Büyük göllenme / birikinti
        Slash,      // Kılıç savurması çizgisel sıçraması
        Burst,      // Yüksek basınçlı radyal mermi püskürmesi
        Drip,
        Droplet
    }

    /// <summary>Reuses persistent surface marks in a fixed-size ring.</summary>
    [DisallowMultipleComponent]
    public class BloodDecalManager : MonoBehaviour
    {
        private static BloodDecalManager _instance;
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
        public static BloodDecalManager Instance
        {
            get
            {
                if (_isQuitting) return null;
                if (_instance == null)
                {
                    _instance = Object.FindAnyObjectByType<BloodDecalManager>();
                    if (_instance == null)
                    {
                        GameObject go = new GameObject("BloodDecalManager");
                        _instance = go.AddComponent<BloodDecalManager>();
                    }
                }
                return _instance;
            }
        }

        [Header("Havuz Ayarları")]
        [SerializeField, Min(1)] private int maxDecals = 256;
        [SerializeField, Min(0)] private int maxParticleDecalsPerFrame = 8;
        [SerializeField] private LayerMask surfaceLayerMask = ~0;

        [Header("Gotik Kan Renkleri")]
        [SerializeField] private Color darkCrimsonBlood = new Color(0.32f, 0.014f, 0.016f, 0.80f);
        [SerializeField] private Color deepVenousBlood = new Color(0.15f, 0.006f, 0.009f, 0.88f);

        /// <summary>Number of persistent decal slots.</summary>
        public int MaxDecals => maxDecals;
        /// <summary>Next slot to overwrite.</summary>
        public int CurrentIndex => _currentIndex;
        /// <summary>Shared per-frame limit for particle contacts.</summary>
        public int MaxParticleDecalsPerFrame => maxParticleDecalsPerFrame;

        private int _particleFrame = -1;
        private int _particleCount;
        private Texture2D[][] _textures;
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
            GenerateProceduralTextures();
            BuildDecalPool();
        }

        private void GenerateProceduralTextures()
        {
            _textures = new Texture2D[(int)BloodDecalType.Droplet + 1][];
            for (int i = 0; i < _textures.Length; i++)
            {
                var type = (BloodDecalType)i;
                var variants = new Texture2D[type == BloodDecalType.Slash ? 1 : 2];
                _textures[i] = variants;
                for (int j = 0; j < variants.Length; j++)
                    variants[j] = PixelBloodTextureGenerator.CreateDecalTexture(type, j, 173);
            }
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            if (_textures != null)
                foreach (var variants in _textures)
                    if (variants != null)
                        foreach (var texture in variants) Release(texture);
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

            Shader decalShader = Shader.Find("Universal Render Pipeline/Lit")
                              ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                              ?? Shader.Find("Universal Render Pipeline/Unlit")
                              ?? Shader.Find("Sprites/Default")
                              ?? Shader.Find("Unlit/Transparent");

            _sharedDecalMat = new Material(decalShader) { name = "Mat_BloodDecal_Shared" };
            PixelBloodTextureGenerator.ApplyPixelBlendedMaterial(_sharedDecalMat, _textures[0][0], 0.08f,
                (int)UnityEngine.Rendering.RenderQueue.Transparent + 5);
            _quadMesh = CreateQuadMesh();
            GameObject poolRoot = new GameObject("Blood_Decal_Pool");
            poolRoot.transform.SetParent(transform);

            for (int i = 0; i < maxDecals; i++)
            {
                GameObject decal = new GameObject($"Blood_Decal_{i}");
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

        private static Mesh CreateQuadMesh()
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

        /// <summary>
        /// Sadece gerçek statik çevre yüzeylerini (Zemin, Duvar, Sütun) tespit eden filtreli Raycast tarayıcısı.
        /// Karakterleri, düşmanları, uzuvları ve havada uçan gib'leri tamamen yoksayar.
        /// </summary>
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

        /// <summary>
        /// Yüzey normaline ve noktasına kesin temas eden bir kan lekesi damgalar.
        /// Lekenin kenarları çıkıntıdan/rampadan taşacaksa içeri çeker, küçültür veya havada kalmaması için iptal eder.
        /// </summary>
        public void StampDecal(Vector3 position, Vector3 normal, BloodDecalType type, float scaleMultiplier = 1f)
        {
            if (_decalObjects == null || _decalObjects.Length == 0) return;
            if (normal.sqrMagnitude < 0.0001f) return;

            normal.Normalize();

            // Yüzey normaline göre döndür ve rastgele kendi ekseninde çevir
            Quaternion surfaceRot = Quaternion.FromToRotation(Vector3.up, normal);
            Quaternion randomSpin = Quaternion.AngleAxis(Random.Range(0f, 360f), normal);
            Quaternion finalRot = randomSpin * surfaceRot;

            // Boyut ölçeklendirmesi
            float baseSize = (type == BloodDecalType.Pool ? Random.Range(1.1f, 1.8f) :
                              type == BloodDecalType.Slash ? Random.Range(1.3f, 2.2f) :
                              type == BloodDecalType.Burst ? Random.Range(0.85f, 1.4f) :
                              type == BloodDecalType.Droplet ? Random.Range(0.28f, 0.58f) :
                              Random.Range(0.55f, 0.95f)) * scaleMultiplier;

            if (!TryFitDecalOnSurface(ref position, normal, finalRot, ref baseSize)) return;

            int idx = _currentIndex;
            _currentIndex = (_currentIndex + 1) % maxDecals;

            GameObject obj = _decalObjects[idx];
            Transform trans = _decalTransforms[idx];
            Renderer rend = _decalRenderers[idx];

            if (obj == null || trans == null || rend == null) return;

            trans.position = position + normal * (0.003f + (idx % 16) * 0.0004f);
            trans.rotation = finalRot;
            trans.localScale = new Vector3(baseSize, 1f, baseSize);

            Texture2D[] variants = _textures[(int)type];
            Texture2D tex = variants[Random.Range(0, variants.Length)];

            Color bloodColor = Color.Lerp(darkCrimsonBlood, deepVenousBlood, Random.value);
            rend.GetPropertyBlock(_propBlock);
            _propBlock.SetTexture(BaseMapId, tex);
            _propBlock.SetTexture(MainTexId, tex);
            _propBlock.SetColor(BaseColorId, bloodColor);
            _propBlock.SetColor(ColorId, bloodColor);
            rend.SetPropertyBlock(_propBlock);

            obj.SetActive(true);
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
            if (!HasSurfaceSupport(candidatePos + right * shrunkHalf, normal) ||
                !HasSurfaceSupport(candidatePos - right * shrunkHalf, normal) ||
                !HasSurfaceSupport(candidatePos + forward * shrunkHalf, normal) ||
                !HasSurfaceSupport(candidatePos - forward * shrunkHalf, normal))
            {
                return false;
            }

            position = candidatePos;
            baseSize = shrunkSize;
            return true;
        }

        /// <summary>Stamps a floor or wall contact if the shared frame budget allows it.</summary>
        public bool TryStampParticleDroplet(Vector3 position, Vector3 normal, float scaleMultiplier = 1f)
        {
            if (_decalObjects == null || normal.sqrMagnitude < 0.0001f ||
                (normal.y < 0.55f && Mathf.Abs(normal.y) > 0.35f)) return false;
            int frame = Time.frameCount;
            if (_particleFrame != frame)
            {
                _particleFrame = frame;
                _particleCount = 0;
            }
            if (_particleCount >= maxParticleDecalsPerFrame) return false;
            _particleCount++;
            StampDecal(position, normal, BloodDecalType.Droplet, scaleMultiplier);
            return true;
        }

        /// <summary>
        /// Karakterlerin içinden geçip yalnızca gerçek zemin yüzeyine yatay leke bırakır.
        /// </summary>
        public bool TrySplatterGround(Vector3 origin, float maxDistance = 6.0f, BloodDecalType type = BloodDecalType.Pool, float scale = 1f)
        {
            if (RaycastEnvironment(origin, Vector3.down, maxDistance, out RaycastHit hit))
            {
                if (hit.normal.y >= 0.55f)
                {
                    StampDecal(hit.point, hit.normal, type, scale);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Karakterlerin içinden geçip yalnızca arkadaki gerçek duvara dikey leke püskürtür.
        /// Duvar yoksa havada ASLA leke oluşturmaz.
        /// </summary>
        public bool TrySplatterWall(Vector3 origin, Vector3 shootDir, float maxDistance = 5.5f, BloodDecalType type = BloodDecalType.Slash, float scale = 1f)
        {
            if (shootDir.sqrMagnitude < 0.01f) return false;

            if (RaycastEnvironment(origin, shootDir, maxDistance, out RaycastHit hit))
            {
                if (Mathf.Abs(hit.normal.y) <= 0.35f || hit.normal.y >= 0.55f)
                {
                    StampDecal(hit.point, hit.normal, type, scale);
                    return true;
                }
            }
            return false;
        }
    }
}
