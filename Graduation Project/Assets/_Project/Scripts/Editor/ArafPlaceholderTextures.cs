using System;
using UnityEditor;
using UnityEngine;

namespace RetroFPS.Editor
{
    /// <summary>Binds main-world stone maps to Araf-only URP Lit materials using metric mesh UVs.</summary>
    public static class ArafPlaceholderTextures
    {
        public const string TextureDir = "Assets/_Project/Materials/MaterialTests";
        public const string FloorPath = TextureDir + "/Stone_tiled_bricks_12.png";
        public const string WallPath = TextureDir + "/Stone_tiled_bricks_26.png";
        public const string DoorPath = TextureDir + "/Stone_09.png";

        private const string ShaderName = "Universal Render Pipeline/Lit";
        private const string MatDir = "Assets/_Project/Data/Materials/Araf";

        [MenuItem("RetroFPS/Araf/Apply Placeholder Textures", false, 22)]
        public static void ApplyFromMenu() => ApplyAll();

        /// <summary>Creates missing Araf stone materials and applies all five main-world texture sets.</summary>
        public static void ApplyAll()
        {
            Apply(LoadOrCreate("Mat_Araf_Wall"), LoadOrCreate("Mat_Araf_Floor"), LoadOrCreate("Mat_Araf_DoorStone"));
            Bind(LoadOrCreate("Mat_Araf_Ceiling"), TextureDir + "/Patterned_stone_06.png",
                TextureDir + "/Patterned_stone_06_H.png", new Color(0.66f, 0.62f, 0.76f), 0.04f, Vector2.one);
            Bind(LoadOrCreate("Mat_Araf_Pillar"), TextureDir + "/Patterned_stone_08.png",
                TextureDir + "/Patterned_stone_08_H.png", new Color(0.78f, 0.74f, 0.86f), 0f, Vector2.one);
        }

        /// <summary>Updates the supplied Araf materials; null materials and Tower materials are skipped.</summary>
        public static void Apply(Material wall, Material floor, Material doorStone)
        {
            Bind(wall, WallPath, TextureDir + "/Stone_tiled_bricks_26_H.png",
                new Color(0.78f, 0.74f, 0.86f), 0.095f, new Vector2(3f, 3f));
            Bind(floor, FloorPath, TextureDir + "/Stone_tiled_bricks_12_H 1.png",
                new Color(0.68f, 0.64f, 0.78f), 0.02f, new Vector2(3f, 3f), 0.01f);
            Bind(doorStone, DoorPath, TextureDir + "/Stone_09_H.png",
                new Color(0.80f, 0.76f, 0.88f), 0.095f, Vector2.one);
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
            float smoothness, Vector2 tiling, float parallax = 0.015f)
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
            material.SetFloat("_BumpScale", 1f);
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
