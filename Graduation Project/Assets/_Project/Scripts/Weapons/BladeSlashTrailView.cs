using UnityEngine;
using UnityEngine.Rendering;

namespace RetroFPS.Weapons
{
    /// <summary>Palette selected when a blade attack begins.</summary>
    public enum BladeTrailStyle
    {
        /// <summary>Steel light slash.</summary>
        Normal = 0,
        /// <summary>Accelerated ember slash.</summary>
        SpeedEdge = 1,
        /// <summary>Overhead strike.</summary>
        Finisher = 2,
        /// <summary>Forward thrust.</summary>
        Lunge = 3,
        /// <summary>Descending strike.</summary>
        Slam = 4
    }

    /// <summary>Streams blade endpoints into a short ribbon relative to the weapon holder.</summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class BladeSlashTrailView : MonoBehaviour
    {
        [SerializeField] private Vector3 baseLocalOffset = new Vector3(0f, 0f, 0.08147468f);
        [SerializeField] private Vector3 tipLocalOffset = new Vector3(0f, 0f, 0.67814817f);
        [SerializeField, Range(2, 256)] private int maxSamples = 16;
        [SerializeField, Min(0.001f)] private float sampleLifetime = 0.11f;
        [SerializeField, Min(0f)] private float minSampleDistance = 0.015f;
        [SerializeField] private Color normalStartColor = new Color(0.8f, 0.93f, 1f, 0.72f);
        [SerializeField] private Color normalEndColor = new Color(0.25f, 0.36f, 0.48f, 0f);
        [SerializeField] private Color speedEdgeStartColor = new Color(1f, 0.32f, 0.06f, 0.9f);
        [SerializeField] private Color speedEdgeEndColor = new Color(1f, 0.8f, 0.2f, 0f);
        [SerializeField] private Color finisherStartColor = new Color(0.8f, 0.02f, 0.08f, 1f);
        [SerializeField] private Color finisherEndColor = new Color(1f, 0.42f, 0.05f, 0f);
        [SerializeField] private Color lungeStartColor = new Color(1f, 0.73f, 0.61f, 0.85f);
        [SerializeField] private Color lungeEndColor = new Color(0.8f, 0.08f, 0.04f, 0f);
        [SerializeField] private Color slamStartColor = new Color(1f, 0.13f, 0.02f, 1f);
        [SerializeField] private Color slamEndColor = new Color(1f, 0.78f, 0.08f, 0f);
        [SerializeField] private Shader trailShader;

        private struct Sample
        {
            internal Vector3 basePos;
            internal Vector3 tipPos;
            internal float time;
        }

        private Sample[] _samples;
        private Vector3[] _vertices;
        private Vector2[] _uv;
        private Color32[] _colors;
        private int[] _indices;
        private Mesh _mesh;
        private Material _material;
        private Texture2D _texture;
        private GameObject _host;
        private MeshRenderer _renderer;
        private int _first, _sampleCount;
        private float _time, _start, _end;
        private bool _emitting;
        private BladeTrailStyle _currentStyle;
        private Color _head, _tail;

        /// <summary>Whether an emission interval is scheduled or active.</summary>
        public bool IsEmitting => _emitting;
        /// <summary>Number of unexpired endpoint pairs.</summary>
        public int ActiveSampleCount => _sampleCount;
        /// <summary>Palette of the latest attack.</summary>
        public BladeTrailStyle CurrentStyle => _currentStyle;

        private void Awake()
        {
            if (Application.IsPlaying(gameObject)) Initialize();
        }

        private void Initialize()
        {
            if (_mesh != null && _host != null && _renderer != null) return;
            Release(_host);
            Release(_mesh);
            Release(_material);
            Release(_texture);
            _host = null;
            _mesh = null;
            _material = null;
            _texture = null;
            _renderer = null;
            int capacity = Mathf.Clamp(maxSamples, 2, 256);
            _samples = new Sample[capacity];
            _vertices = new Vector3[capacity * 2];
            _uv = new Vector2[capacity * 2];
            _colors = new Color32[capacity * 2];
            _indices = new int[(capacity - 1) * 6];
            for (int i = 0; i < capacity - 1; i++)
            {
                int k = i * 6, v = i * 2;
                _indices[k] = v;
                _indices[k + 1] = _indices[k + 3] = v + 1;
                _indices[k + 2] = _indices[k + 4] = v + 2;
                _indices[k + 5] = v + 3;
            }

            _host = new GameObject("BladeSlashTrail_Mesh")
                { layer = gameObject.layer, hideFlags = HideFlags.HideAndDontSave };
            _host.transform.SetParent(transform.parent, false);
            _mesh = new Mesh { name = "Blade ribbon", hideFlags = HideFlags.HideAndDontSave };
            _mesh.MarkDynamic();
            _host.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = _host.AddComponent<MeshRenderer>();
            _renderer.enabled = false;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            CreateMaterial();
            _renderer.sharedMaterial = _material;
        }

        private void CreateMaterial()
        {
            _texture = new Texture2D(32, 16, TextureFormat.RGBA32, false)
                { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 32; x++)
            {
                float edge = Mathf.Sin(Mathf.PI * y / 15f);
                _texture.SetPixel(x, y, new Color(1f, 1f, 1f, edge * Mathf.SmoothStep(0f, 1f, x / 31f)));
            }
            _texture.Apply(false, true);
            Shader shader = trailShader != null ? trailShader
                : Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            if (shader == null) return;
            _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            _material.mainTexture = _texture;
            _material.SetOverrideTag("RenderType", "Transparent");
            _material.renderQueue = (int)RenderQueue.Transparent;
            if (!_material.HasProperty("_Surface")) return;
            _material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _material.SetFloat("_Surface", 1f);
            if (_material.HasProperty("_Blend")) _material.SetFloat("_Blend", 2f);
            _material.SetFloat("_Cull", 0f);
            _material.SetFloat("_ZWrite", 0f);
            _material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            _material.SetFloat("_DstBlend", (float)BlendMode.One);
        }

        /// <summary>Starts a fresh ribbon after the optional simulation-time delay.</summary>
        public void TriggerTrail(float duration, BladeTrailStyle style, float startDelay = 0f)
        {
            Clear();
            if (_mesh == null || _host == null || _renderer == null) Initialize();
            if (_host != null && _host.transform.parent != transform.parent)
                _host.transform.SetParent(transform.parent, false);
            _currentStyle = style;
            switch (style)
            {
                case BladeTrailStyle.SpeedEdge: _head = speedEdgeStartColor; _tail = speedEdgeEndColor; break;
                case BladeTrailStyle.Finisher: _head = finisherStartColor; _tail = finisherEndColor; break;
                case BladeTrailStyle.Lunge: _head = lungeStartColor; _tail = lungeEndColor; break;
                case BladeTrailStyle.Slam: _head = slamStartColor; _tail = slamEndColor; break;
                default: _head = normalStartColor; _tail = normalEndColor; break;
            }
            _start = Mathf.Max(0f, startDelay);
            _end = _start + duration;
            _emitting = duration > 0f;
        }

        /// <summary>Stops emission and immediately hides all samples.</summary>
        public void Clear()
        {
            _first = _sampleCount = 0;
            _time = 0f;
            _emitting = false;
            if (_renderer != null) _renderer.enabled = false;
        }

        private void LateUpdate()
        {
            if ((!_emitting && _sampleCount == 0) || Pause.GamePause.IsSimulationBlocked) return;
            Advance(Time.deltaTime);
        }

        private void Advance(float dt)
        {
            if (_host == null || _renderer == null) return;
            _time += dt;
            while (_sampleCount > 0 && _time - _samples[_first].time >= sampleLifetime)
            {
                _first = (_first + 1) % _samples.Length;
                _sampleCount--;
            }
            if (_emitting && _time >= _start && _time <= _end) SampleBlade();
            if (_time >= _end) _emitting = false;
            _renderer.enabled = _sampleCount >= 2;
            if (_sampleCount >= 2) Rebuild();
        }

        private void SampleBlade()
        {
            Matrix4x4 local = _host.transform.worldToLocalMatrix * transform.localToWorldMatrix;
            Vector3 a = local.MultiplyPoint3x4(baseLocalOffset);
            Vector3 b = local.MultiplyPoint3x4(tipLocalOffset);
            int next = (_first + _sampleCount) % _samples.Length;
            if (_sampleCount > 0)
            {
                Sample last = _samples[(next + _samples.Length - 1) % _samples.Length];
                float threshold = minSampleDistance * minSampleDistance;
                if ((a - last.basePos).sqrMagnitude < threshold && (b - last.tipPos).sqrMagnitude < threshold) return;
            }
            _samples[next].basePos = a;
            _samples[next].tipPos = b;
            _samples[next].time = _time;
            if (_sampleCount == _samples.Length) _first = (_first + 1) % _samples.Length;
            else _sampleCount++;
        }

        private void Rebuild()
        {
            for (int i = 0; i < _sampleCount; i++)
            {
                Sample s = _samples[(_first + i) % _samples.Length];
                int v = i * 2;
                _vertices[v] = s.basePos;
                _vertices[v + 1] = s.tipPos;
                float age = Mathf.Clamp01((_time - s.time) / Mathf.Max(0.001f, sampleLifetime));
                _uv[v].Set(1f - age, 0f);
                _uv[v + 1].Set(1f - age, 1f);
                _colors[v] = _colors[v + 1] = Color.Lerp(_head, _tail, age);
            }
            int vertCount = _sampleCount * 2;
            _mesh.SetVertices(_vertices, 0, vertCount);
            _mesh.SetUVs(0, _uv, 0, vertCount);
            _mesh.SetColors(_colors, 0, vertCount);
            _mesh.SetTriangles(_indices, 0, (_sampleCount - 1) * 6, 0, true);
        }

        private void OnDisable() => Clear();

        private void OnDestroy()
        {
            Release(_host);
            Release(_mesh);
            Release(_material);
            Release(_texture);
        }

        private static void Release(Object owned)
        {
            if (owned == null) return;
            if (Application.isPlaying) Destroy(owned);
            else DestroyImmediate(owned);
        }
    }
}
