using System.Collections.Generic;
using RetroFPS.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace RetroFPS
{
    /// <summary>Persistent pool of Bat/Eye pixel orbs sharing single billboard, trail and ember materials.</summary>
    public static class EyeProjectilePool
    {
        private const string PixelOrbShaderName = "RetroFPS/PixelOrbBillboard";
        private static readonly List<EnemyProjectile> Orbs = new List<EnemyProjectile>(128);
        private static GameObject _root;
        private static Mesh _quadMesh;
        private static Texture2D _lightOrbTexture;
        private static Texture2D _heavyOrbTexture;
        private static Texture2D _runeRingTexture;
        private static Texture2D _trailTexture;
        private static Texture2D _emberTexture;
        private static Material _orbMaterial;
        private static Material _trailMaterial;
        private static Material _emberMaterial;
        private static int _launchCounter;

        internal static Material SharedTrailMaterial
        {
            get
            {
                EnsureMaterials();
                return _trailMaterial;
            }
        }

        internal static Texture2D SharedLightOrbTexture
        {
            get
            {
                EnsureMaterials();
                return _lightOrbTexture;
            }
        }

        internal static Texture2D SharedHeavyOrbTexture
        {
            get
            {
                EnsureMaterials();
                return _heavyOrbTexture;
            }
        }

        internal static Texture2D SharedRuneRingTexture
        {
            get
            {
                EnsureMaterials();
                return _runeRingTexture;
            }
        }

        /// <summary>Takes or creates an orb, applies launch settings and activates it without reuse allocations.</summary>
        public static EnemyProjectile Launch(Transform shooter, Vector3 position, Vector3 direction,
            in EnemyProjectileSettings settings)
        {
            EnsureRoot();
            EnemyProjectile orb = null;
            for (int i = Orbs.Count - 1; i >= 0; i--)
            {
                EnemyProjectile candidate = Orbs[i];
                if (candidate == null)
                {
                    Orbs.RemoveAt(i);
                    continue;
                }
                if (!candidate.gameObject.activeSelf)
                {
                    orb = candidate;
                    break;
                }
            }
            if (orb == null) orb = CreateOrb();
            orb.transform.SetPositionAndRotation(position,
                Quaternion.LookRotation(direction.sqrMagnitude > 0f ? direction : Vector3.forward));
            float phaseOffset = (_launchCounter++ % 16) / 16f;
            orb.InitializePooled(shooter, in settings, phaseOffset);
            orb.gameObject.SetActive(true);
            return orb;
        }

        /// <summary>Ensures at least count inactive orbs exist, warming launch caches during initialization.</summary>
        public static void Prewarm(int count)
        {
            EnsureRoot();
            int inactive = 0;
            for (int i = Orbs.Count - 1; i >= 0; i--)
            {
                if (Orbs[i] == null) Orbs.RemoveAt(i);
                else if (!Orbs[i].gameObject.activeSelf) inactive++;
            }
            int additional = Mathf.Max(0, count - inactive);
            int capacity = Orbs.Count + additional;
            if (Orbs.Capacity < capacity) Orbs.Capacity = capacity;
            EnemyProjectile.WarmLaunchCaches(capacity + EnemyProjectile.ActiveProjectiles.Count);
            for (int i = 0; i < additional; i++) CreateOrb();
        }

        private static EnemyProjectile CreateOrb()
        {
            var orb = new GameObject("Flying Eye Orb");
            orb.SetActive(false);
            orb.transform.SetParent(_root.transform, false);
            orb.layer = GameLayers.Projectile;

            SphereCollider collider = orb.AddComponent<SphereCollider>();
            collider.radius = 0.5f;
            collider.isTrigger = true;

            MeshFilter filter = orb.AddComponent<MeshFilter>();
            filter.sharedMesh = _quadMesh;
            MeshRenderer renderer = orb.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _orbMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

            TrailRenderer trail = orb.AddComponent<TrailRenderer>();
            trail.sharedMaterial = _trailMaterial;
            trail.textureMode = LineTextureMode.Stretch;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;

            // Secondary pixel occult rune halo rendered behind Heavy and Deflected orbs.
            var haloObj = new GameObject("PixelHalo");
            haloObj.layer = GameLayers.Projectile;
            haloObj.transform.SetParent(orb.transform, false);
            haloObj.transform.localPosition = Vector3.zero;
            haloObj.transform.localRotation = Quaternion.identity;
            haloObj.transform.localScale = Vector3.one * 1.48f;
            haloObj.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            MeshRenderer haloRenderer = haloObj.AddComponent<MeshRenderer>();
            haloRenderer.sharedMaterial = _orbMaterial;
            haloRenderer.shadowCastingMode = ShadowCastingMode.Off;
            haloRenderer.receiveShadows = false;
            haloRenderer.lightProbeUsage = LightProbeUsage.Off;
            haloRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            haloObj.SetActive(false);

            // Lightweight world-space pixel ember/ash shedding system (zero GC manual Emit).
            var emberObj = new GameObject("PixelEmberTrail");
            emberObj.layer = GameLayers.Projectile;
            emberObj.transform.SetParent(orb.transform, false);
            emberObj.transform.localPosition = Vector3.zero;
            ParticleSystem emberTrail = ConfigureEmberTrailSystem(emberObj);

            EnemyProjectile projectile = orb.AddComponent<EnemyProjectile>();
            projectile.PrepareForPool(renderer, trail, haloObj.transform, haloRenderer, emberTrail);
            Orbs.Add(projectile);
            return projectile;
        }

        private static ParticleSystem ConfigureEmberTrailSystem(GameObject host)
        {
            ParticleSystem ps = host.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = 0.26f;
            main.startSpeed = 0f;
            main.startSize = 0.11f;
            main.gravityModifier = 0.12f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 28;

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
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.65f, 0.72f), new Keyframe(1f, 0f)));

            var renderer = host.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = _emberMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        private static void EnsureRoot()
        {
            if (_root != null) return;
            EnsureMaterials();
            _root = new GameObject("Eye Projectile Pool");
            _root.hideFlags = HideFlags.HideInHierarchy;
            if (Application.isPlaying) Object.DontDestroyOnLoad(_root);
        }

        private static void EnsureMaterials()
        {
            if (_quadMesh == null) _quadMesh = PixelBatAttackTextures.CreateBillboardQuadMesh();
            if (_lightOrbTexture == null) _lightOrbTexture = PixelBatAttackTextures.CreateLightOrbSheet();
            if (_heavyOrbTexture == null) _heavyOrbTexture = PixelBatAttackTextures.CreateHeavyOrbSheet();
            if (_runeRingTexture == null) _runeRingTexture = PixelBatAttackTextures.CreateOccultRuneRingTexture();
            if (_trailTexture == null) _trailTexture = PixelBatAttackTextures.CreatePixelTrailTexture();
            if (_emberTexture == null) _emberTexture = PixelBloodTextureGenerator.CreateEmberAtlas();

            if (_orbMaterial == null)
            {
                Shader orbShader = Shader.Find(PixelOrbShaderName)
                                ?? Shader.Find("Universal Render Pipeline/Particles/Unlit")
                                ?? Shader.Find("Universal Render Pipeline/Unlit")
                                ?? Shader.Find("Sprites/Default");
                if (orbShader != null)
                {
                    _orbMaterial = new Material(orbShader) { name = "Eye Pixel Orb (Shared)" };
                    if (_orbMaterial.HasProperty("_MainTex")) _orbMaterial.SetTexture("_MainTex", _lightOrbTexture);
                    if (_orbMaterial.HasProperty("_BaseMap")) _orbMaterial.SetTexture("_BaseMap", _lightOrbTexture);
                    if (_orbMaterial.HasProperty("_UsePalette")) _orbMaterial.SetFloat("_UsePalette", 1f);
                }
            }

            if (_trailMaterial == null)
            {
                Shader trailShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                                  ?? Shader.Find("Sprites/Default")
                                  ?? Shader.Find("Universal Render Pipeline/Unlit");
                if (trailShader != null)
                {
                    _trailMaterial = new Material(trailShader) { name = "Eye Pixel Trail (Shared)" };
                    PixelBloodTextureGenerator.ApplyPixelBlendedMaterial(_trailMaterial, _trailTexture, 0f,
                        (int)RenderQueue.Transparent + 18);
                    if (_trailMaterial.HasProperty("_ColorMode")) _trailMaterial.SetFloat("_ColorMode", 0f);
                }
            }

            if (_emberMaterial == null)
            {
                Shader emberShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                                  ?? Shader.Find("Sprites/Default")
                                  ?? Shader.Find("Universal Render Pipeline/Unlit");
                if (emberShader != null)
                {
                    _emberMaterial = new Material(emberShader) { name = "Eye Pixel Embers (Shared)" };
                    PixelBloodTextureGenerator.ApplyPixelBlendedMaterial(_emberMaterial, _emberTexture, 0f,
                        (int)RenderQueue.Transparent + 21);
                    if (_emberMaterial.HasProperty("_ColorMode")) _emberMaterial.SetFloat("_ColorMode", 0f);
                }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // Also handles entering Play Mode with domain and scene reload disabled.
            if (_root != null) _root.SetActive(false);
            DestroyResource(_root);
            DestroyResource(_quadMesh);
            DestroyResource(_lightOrbTexture);
            DestroyResource(_heavyOrbTexture);
            DestroyResource(_runeRingTexture);
            DestroyResource(_trailTexture);
            DestroyResource(_emberTexture);
            DestroyResource(_orbMaterial);
            DestroyResource(_trailMaterial);
            DestroyResource(_emberMaterial);
            _root = null;
            _quadMesh = null;
            _lightOrbTexture = null;
            _heavyOrbTexture = null;
            _runeRingTexture = null;
            _trailTexture = null;
            _emberTexture = null;
            _orbMaterial = null;
            _trailMaterial = null;
            _emberMaterial = null;
            _launchCounter = 0;
            Orbs.Clear();
        }

        private static void DestroyResource(Object resource)
        {
            if (resource == null) return;
            if (Application.isPlaying) Object.Destroy(resource);
            else Object.DestroyImmediate(resource);
        }
    }
}
