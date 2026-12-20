using System;
using UnityEditor;
using UnityEngine;

namespace RetroFPS.Editor
{
    /// <summary>Binds main-world stone maps to Araf-only URP Lit materials using metric mesh UVs.</summary>
    public static class ArafPlaceholderTextures
    {
        public const string TextureDir = "Assets/_Project/Art/Textures/Environment";
        public const string FloorPath = TextureDir + "/Stone_tiled_bricks_12.png";
        public const string WallPath = TextureDir + "/Stone_tiled_bricks_26.png";
        public const string DoorPath = TextureDir + "/Stone_09.png";

        private const string ShaderName = "Universal Render Pipeline/Lit";
        private const string MatDir = "Assets/_Project/Art/Materials/Araf";

        [MenuItem("RetroFPS/Araf/Apply Placeholder Textures", false, 22)]
        public static void ApplyFromMenu() => ApplyAll();

        /// <summary>Refreshes the Araf masonry and cliff materials.</summary>
        public static void ApplyAll()
        {
            Apply(LoadOrCreate("Mat_Araf_Wall"), LoadOrCreate("Mat_Araf_Floor"), LoadOrCreate("Mat_Araf_DoorStone"));
            Bind(LoadOrCreate("Mat_Araf_Ceiling"), TextureDir + "/Patterned_stone_06.png",
                TextureDir + "/Patterned_stone_06_H.png", new Color(0.70f, 0.69f, 0.73f), 0.04f, Vector2.one);
            Bind(LoadOrCreate("Mat_Araf_Pillar"), TextureDir + "/Patterned_stone_08.png",
                TextureDir + "/Patterned_stone_08_H.png", new Color(0.84f, 0.83f, 0.86f), 0f, Vector2.one);
            ApplyCliff();
        }

        internal static Material ApplyCliff()
        {
            const string path = "Assets/_Project/Art/Textures/Araf/Cliff/Dirt_01.png";
            ConfigureCliffMap(path, TextureImporterType.Default, true);
            Material cliff = LoadOrCreate("Mat_Araf_Cliff");
            if (cliff == null || cliff.name.StartsWith("Mat_L_", StringComparison.Ordinal)) return cliff;
            Texture2D albedo = LoadTexture(path);
            cliff.shader = FindShader();
            SetMap(cliff, "_BaseMap", albedo, Vector2.one);
            cliff.SetTexture("_BumpMap", null);
            cliff.SetTexture("_OcclusionMap", null);
            cliff.SetTexture("_ParallaxMap", null);
            cliff.DisableKeyword("_NORMALMAP");
            cliff.DisableKeyword("_OCCLUSIONMAP");
            cliff.DisableKeyword("_PARALLAXMAP");
            cliff.SetColor("_BaseColor", new Color(0.86f, 0.85f, 0.88f));
            cliff.SetFloat("_Smoothness", 0.05f);
            cliff.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(cliff);
            AssetDatabase.SaveAssetIfDirty(cliff);
            return cliff;
        }

        private static void ConfigureCliffMap(string path, TextureImporterType type, bool srgb)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                throw new InvalidOperationException("Missing cliff texture importer: " + path);
            if (importer.textureType == type && importer.sRGBTexture == srgb &&
                importer.filterMode == FilterMode.Point && importer.wrapModeU == TextureWrapMode.Repeat &&
                importer.wrapModeV == TextureWrapMode.Repeat &&
                importer.textureCompression == TextureImporterCompression.Uncompressed) return;
            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        /// <summary>Updates the supplied Araf materials; null materials and Tower materials are skipped.</summary>
        public static void Apply(Material wall, Material floor, Material doorStone)
        {
            Bind(wall, WallPath, TextureDir + "/Stone_tiled_bricks_26_H.png",
                new Color(0.84f, 0.83f, 0.86f), 0.095f, new Vector2(3f, 3f));
            Bind(floor, FloorPath, TextureDir + "/Stone_tiled_bricks_12_H 1.png",
                new Color(0.74f, 0.73f, 0.77f), 0.02f, new Vector2(3f, 3f), 0.01f);
            Bind(doorStone, DoorPath, TextureDir + "/Stone_09_H.png",
                new Color(0.82f, 0.81f, 0.84f), 0.095f, Vector2.one);
        }

        private static Material LoadOrCreate(string name)
        {
            string path = MatDir + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            EnsureFolder(MatDir);
            material = new Material(FindShader()) { name = name };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Shader FindShader()
        {
            Shader shader = Shader.Find(ShaderName);
            if (shader == null) throw new InvalidOperationException("URP Lit shader is required.");
            return shader;
        }

        private static void Bind(Material material, string basePath, string heightPath, Color tint,
            float smoothness, Vector2 tiling, float parallax = 0.015f, float bumpScale = 1f)
        {
            if (material == null || material.name.StartsWith("Mat_L_", StringComparison.Ordinal)) return;
            string stem = basePath.Substring(0, basePath.Length - ".png".Length);
            Texture2D albedo = LoadTexture(basePath);
            Texture2D normal = LoadTexture(stem + "_n.png");
            Texture2D occlusion = LoadTexture(stem + "_AO.png");
            Texture2D height = LoadTexture(heightPath);
            material.shader = FindShader();
            SetMap(material, "_BaseMap", albedo, tiling);
            SetMap(material, "_BumpMap", normal, tiling);
            SetMap(material, "_OcclusionMap", occlusion, tiling);
            SetMap(material, "_ParallaxMap", height, tiling);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_OCCLUSIONMAP");
            material.EnableKeyword("_PARALLAXMAP");
            material.SetFloat("_Parallax", parallax);
            material.SetFloat("_BumpScale", bumpScale);
            material.SetFloat("_OcclusionStrength", 1f);
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
        }

        private static Texture2D LoadTexture(string path)
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null) throw new InvalidOperationException("Missing main-world stone texture: " + path);
            return texture;
        }

        private static void SetMap(Material material, string property, Texture2D texture, Vector2 tiling)
        {
            material.SetTexture(property, texture);
            material.SetTextureScale(property, tiling);
            material.SetTextureOffset(property, Vector2.zero);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            if (slash < 0) throw new InvalidOperationException("Asset root is missing: " + path);
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, path.Substring(slash + 1))))
                throw new InvalidOperationException("Could not create folder: " + path);
        }
    }
}
