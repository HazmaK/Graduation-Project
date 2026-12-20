using System;
using System.Collections.Generic;
using RetroFPS.Run.Labyrinth;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace RetroFPS.Editor
{
    /// <summary>Authors collider-free citadel silhouettes, combined into one mesh per material.</summary>
    public static class ArafDungeonExteriorBuilder
    {
        private const string PrefabRoot = "Assets/_Project/Prefabs/Araf/Dungeon/Exterior";
        private const string MeshRoot = "Assets/_Project/Prefabs/Araf/Dungeon/Meshes/Exterior";
        private const string CatalogPath = "Assets/_Project/Data/Araf/ArafModuleCatalog_Default.asset";
        private const string MaterialRoot = "Assets/_Project/Art/Materials/Araf";
        private const float RoofY = 5.6f;

        [MenuItem("RetroFPS/Araf/Build Exterior Silhouettes (Missing Only)", false, 25)]
        private static void BuildMissing() => BuildDefault(false);

        [MenuItem("RetroFPS/Araf/Rebuild Exterior Silhouettes (Overwrite)", false, 27)]
        private static void RebuildExterior()
        {
            if (EditorUtility.DisplayDialog("Rebuild Araf exterior silhouettes?",
                "Overwrite all nine exterior prefabs and update the default catalog? Room and corridor prefabs will stay unchanged.",
                "Rebuild", "Cancel"))
                BuildDefault(true);
        }

        private static void BuildDefault(bool overwrite)
        {
            Material wall = LoadMaterial("Wall");
            Material pillar = LoadMaterial("Pillar");
            Material stone = LoadMaterial("DoorStone");
            ArafModuleCatalog catalog = AssetDatabase.LoadAssetAtPath<ArafModuleCatalog>(CatalogPath);
            if (catalog == null)
            {
                EnsureFolder("Assets/_Project/Data/Araf");
                catalog = ScriptableObject.CreateInstance<ArafModuleCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            BuildAndWire(catalog, wall, pillar, stone, overwrite);
        }

        /// <summary>Builds missing silhouettes and wires the catalog; overwrite is explicitly opt-in.</summary>
        public static void BuildAndWire(ArafModuleCatalog catalog, Material wall, Material pillar,
            Material stone, bool overwrite = false)
        {
            if (catalog == null || wall == null || pillar == null || stone == null)
                throw new ArgumentException("Exterior generation requires a catalog and all three Araf materials.");
            EnsureFolder(PrefabRoot);
            EnsureFolder(MeshRoot);
            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                Material cliffMaterial = null;
                SerializedObject settings = new SerializedObject(catalog);
                Wire("corridorRoofShortPrefab", "Exterior_Roof_CorridorShort", 0);
                Wire("corridorRoofLongPrefab", "Exterior_Roof_CorridorLong", 1);
                Wire("smallUpperFloorPrefab", "Exterior_Upper_Small_12x12", 2);
                Wire("mediumUpperFloorPrefab", "Exterior_Upper_Medium_18x18", 3);
                Wire("largeUpperFloorPrefab", "Exterior_Upper_Large_24x24", 4);
                Wire("cliffSmallPrefab", "Exterior_Cliff_Small", 5);
                Wire("cliffMediumPrefab", "Exterior_Cliff_Medium", 6);
                Wire("cliffLargePrefab", "Exterior_Cliff_Large", 7);
                Wire("islandMouthArchPrefab", "Exterior_IslandMouth_Arch", 8);
                settings.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);

                void Wire(string propertyName, string id, int design)
                {
                    GameObject prefab = BuildPrefab(id, design, wall, pillar, overwrite, preview, ref cliffMaterial);
                    SerializedProperty property = settings.FindProperty(propertyName);
                    if (overwrite || property.objectReferenceValue == null)
                        property.objectReferenceValue = prefab;
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        private static GameObject BuildPrefab(string id, int design, Material wall, Material pillar,
            bool overwrite, Scene preview, ref Material cliffMaterial)
        {
            string path = PrefabRoot + "/" + id + ".prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!overwrite && existing != null) return existing;

            GameObject root = new GameObject(id) { layer = 2, isStatic = true };
            SceneManager.MoveGameObjectToScene(root, preview);
            try
            {
                Geometry masonry = new Geometry(4.5f);
                Geometry trim = new Geometry(1f);
                bool cliff = design >= 5 && design <= 7;
                if (design <= 1)
                    Parapet(masonry, trim, Vector3.zero, 6f, design == 0 ? 6f : 12f, RoofY, 6.9f);
                else if (design == 2)
                {
                    Parapet(masonry, trim, Vector3.zero, 12f, 12f, RoofY, 7.2f);
                    Hall(masonry, trim, 8.6f, RoofY, 11.6f, 13.2f);
                }
                else if (design == 3)
                {
                    Parapet(masonry, trim, Vector3.zero, 18f, 18f, RoofY, 7.6f);
                    Hall(masonry, trim, 13f, RoofY, 12.6f, 14.2f);
                    Hall(masonry, trim, 8f, 12.6f, 18.6f, 20.2f);
                }
                else if (design == 4)
                {
                    Parapet(masonry, trim, Vector3.zero, 24f, 24f, RoofY, 8f);
                    Hall(masonry, trim, 17.5f, RoofY, 14f, 15.6f);
                    Hall(masonry, trim, 11f, 14f, 21.5f, 23.1f);
                    for (int x = -1; x <= 1; x += 2)
                        for (int z = -1; z <= 1; z += 2)
                        {
                            Vector3 center = new Vector3(x * 10.1f, 0f, z * 10.1f);
                            masonry.Box(center + Vector3.up * 13.75f, new Vector3(2.6f, 16.3f, 2.6f));
                            Parapet(masonry, trim, center, 3.2f, 3.2f, 21.9f, 23.5f);
                        }
                }
                else if (cliff)
                {
                    root.layer = 0;
                    if (cliffMaterial == null) cliffMaterial = ArafPlaceholderTextures.ApplyCliff();
                    string size = design == 5 ? "Small" : design == 6 ? "Medium" : "Large";
                    string modelPath = "Assets/_Project/Art/Models/Araf/Cliffs/Araf_Cliff_" + size + ".fbx";
                    Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(modelPath);
                    if (mesh != null)
                        AttachMesh(root, "Stone", mesh, cliffMaterial, ShadowCastingMode.Off, true);
                    else
                    {
                        if (System.IO.File.Exists(modelPath))
                            throw new InvalidOperationException("No imported cliff mesh in " + modelPath);
                        Geometry rock = new Geometry(2f);
                        Cliff(rock, design - 5);
                        AddMesh(root, id, "Stone", rock, cliffMaterial, ShadowCastingMode.Off, true);
                    }
                }
                else Arch(masonry, trim);

                if (!cliff)
                {
                    AddMesh(root, id, "Wall", masonry, wall, ShadowCastingMode.On);
                    AddMesh(root, id, "Pillar", trim, pillar, ShadowCastingMode.On);
                }
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
                if (!success || prefab == null) throw new InvalidOperationException("Could not save " + path);
                return prefab;
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void Parapet(Geometry wall, Geometry trim, Vector3 offset,
            float width, float depth, float bottom, float top)
        {
            const float thickness = 0.6f;
            float bodyTop = top - 0.55f;
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side < 2;
                float span = alongX ? width : depth;
                float edge = ((alongX ? depth : width) - thickness) * 0.5f * (side % 2 == 0 ? -1f : 1f);
                Vector3 center = offset + (alongX ? new Vector3(0f, 0f, edge) : new Vector3(edge, 0f, 0f));
                Vector3 size = alongX ? new Vector3(span, bodyTop - bottom, thickness)
                    : new Vector3(thickness, bodyTop - bottom, span - thickness * 2f);
                wall.Box(center + Vector3.up * ((bottom + bodyTop) * 0.5f), size);
                size.y = 0.15f;
                trim.Box(center + Vector3.up * (bodyTop - 0.075f), size);
                int count = Mathf.Max(2, Mathf.CeilToInt(span / 2f));
                for (int i = 0; i <= count; i++)
                {
                    float position = Mathf.Lerp(-span * 0.5f + 0.3f, span * 0.5f - 0.3f, (float)i / count);
                    Vector3 merlon = center + Vector3.up * ((bodyTop + top) * 0.5f)
                        + (alongX ? Vector3.right : Vector3.forward) * position;
                    trim.Box(merlon, new Vector3(0.6f, top - bodyTop, 0.6f));
                }
            }
        }

        private static void Hall(Geometry wall, Geometry trim, float width, float bottom, float roof, float crown)
        {
            wall.Box(new Vector3(0f, (bottom + roof) * 0.5f, 0f), new Vector3(width, roof - bottom, width));
            // Recessed tiers, stepped corner buttresses and narrow facade ribs establish the gothic silhouette.
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 center = new Vector3(x * (width * 0.5f - 0.15f), 0f, z * (width * 0.5f - 0.15f));
                    trim.Frustum(center, bottom, roof, 0.7f, 0.42f, false);
                }
            for (int side = 0; side < 4; side++)
                for (int rib = -1; rib <= 1; rib += 2)
                {
                    Vector3 position = side < 2
                        ? new Vector3(rib * width * 0.23f, (bottom + roof) * 0.5f, (side == 0 ? -1f : 1f) * width * 0.5f)
                        : new Vector3((side == 2 ? -1f : 1f) * width * 0.5f, (bottom + roof) * 0.5f, rib * width * 0.23f);
                    trim.Box(position, new Vector3(0.28f, roof - bottom, 0.28f));
                }
            trim.Box(new Vector3(0f, roof - 0.15f, 0f), new Vector3(width + 0.6f, 0.3f, width + 0.6f));
            Parapet(wall, trim, Vector3.zero, width + 0.6f, width + 0.6f, roof, crown);
        }

        private static void Cliff(Geometry stone, int size)
        {
            float half = size == 0 ? 3f : size == 1 ? 6f : 10f;
            float bottom = size == 0 ? -7.5f : size == 1 ? -13f : -19.5f;
            int tiers = size == 0 ? 2 : 3;
            for (int i = 0; i < tiers; i++)
            {
                float t0 = (float)i / tiers;
                float t1 = (float)(i + 1) / tiers;
                // Shared tier boundaries remain closed; offset lower centers give an asymmetric hanging crag.
                stone.Frustum(new Vector3(half * 0.12f * t0, 0f, -half * 0.08f * t0),
                    Mathf.Lerp(-0.55f, bottom, t1), Mathf.Lerp(-0.55f, bottom, t0),
                    half * Mathf.Lerp(1f, 0.12f, t1), half * Mathf.Lerp(1f, 0.12f, t0), true,
                    new Vector2(half * 0.12f / tiers, -half * 0.08f / tiers));
            }
            if (size == 0) return;
            for (int i = 0; i < 4; i++)
            {
                Vector3 center = new Vector3((i < 2 ? -1f : 1f) * half * 0.66f, 0f,
                    (i % 2 == 0 ? -1f : 1f) * half * 0.55f);
                stone.Frustum(center, bottom * 0.6f, -1.5f - i * 0.45f,
                    half * 0.08f, half * 0.34f, true);
            }
        }

        private static void Arch(Geometry wall, Geometry trim)
        {
            for (int sign = -1; sign <= 1; sign += 2)
            {
                trim.Box(new Vector3(sign * 2.7f, 3.1f, 0f), new Vector3(0.6f, 6.2f, 0.8f));
                // All steps extend outward: the central 4.8 x 4.6 m rectangle stays completely clear.
                trim.Box(new Vector3(sign * 2.95f, 0.35f, 0f), new Vector3(1.1f, 0.7f, 1.1f));
                trim.Box(new Vector3(sign * 2.85f, 5.95f, 0f), new Vector3(0.9f, 0.5f, 1f));
                for (int step = 0; step < 6; step++)
                {
                    float x = 2.2f - step * 0.4f;
                    float low = 4.6f + step * 0.4f;
                    wall.Box(new Vector3(sign * x, (low + 7.4f) * 0.5f, 0f), new Vector3(0.4f, 7.4f - low, 0.65f));
                    trim.Box(new Vector3(sign * x, low + 0.1f, 0.05f), new Vector3(0.4f, 0.2f, 0.95f));
                }
            }
            wall.Box(new Vector3(0f, 7.3f, 0f), new Vector3(6f, 0.2f, 0.8f));
            for (int i = -3; i <= 3; i++)
                trim.Box(new Vector3(i * 0.9f, 7.6f, 0f), new Vector3(0.45f, 0.4f, 0.85f));
        }

        private static void AddMesh(GameObject root, string id, string suffix, Geometry geometry,
            Material material, ShadowCastingMode shadows, bool addCollider = false)
        {
            Mesh generated = geometry.ToMesh(id + "_" + suffix);
            string path = MeshRoot + "/" + generated.name + ".asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = generated;
                AssetDatabase.CreateAsset(mesh, path);
            }
            else
            {
                // Keep mesh GUIDs stable when the user explicitly rebuilds a placeholder.
                EditorUtility.CopySerialized(generated, mesh);
                Object.DestroyImmediate(generated);
            }
            AssetDatabase.SaveAssetIfDirty(mesh);
            AttachMesh(root, suffix, mesh, material, shadows, addCollider);
        }

        private static void AttachMesh(GameObject root, string suffix, Mesh mesh, Material material,
            ShadowCastingMode shadows, bool addCollider = false)
        {
            GameObject child = new GameObject(suffix) { layer = addCollider ? 0 : 2, isStatic = true };
            child.transform.SetParent(root.transform, false);
            // Meshes are already combined; exclude BatchingStatic to avoid duplicating them at runtime.
            GameObjectUtility.SetStaticEditorFlags(child, StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows;
            renderer.receiveShadows = true;
            if (addCollider)
            {
                MeshCollider collider = child.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                collider.convex = false;
            }
        }

        private static Material LoadMaterial(string suffix)
        {
            string path = MaterialRoot + "/Mat_Araf_" + suffix + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) throw new InvalidOperationException("Missing exterior material: " + path);
            return material;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }

        /// <summary>Flat-shaded closed solids with face-plane UVs in meters, including sloping rock faces.</summary>
        private sealed class Geometry
        {
            private readonly float tileMeters;
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector3> normals = new List<Vector3>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<int> triangles = new List<int>();

            internal Geometry(float tileMeters) { this.tileMeters = tileMeters; }

            internal void Box(Vector3 center, Vector3 size)
            {
                Vector3 h = size * 0.5f;
                Vector3[] corners =
                {
                    center + new Vector3(-h.x, -h.y, -h.z), center + new Vector3(h.x, -h.y, -h.z),
                    center + new Vector3(h.x, -h.y, h.z), center + new Vector3(-h.x, -h.y, h.z),
                    center + new Vector3(-h.x, h.y, -h.z), center + new Vector3(h.x, h.y, -h.z),
                    center + new Vector3(h.x, h.y, h.z), center + new Vector3(-h.x, h.y, h.z)
                };
                Face(corners[0], corners[1], corners[2], corners[3], center);
                Face(corners[4], corners[5], corners[6], corners[7], center);
                for (int i = 0; i < 4; i++)
                    Face(corners[i], corners[(i + 1) % 4], corners[(i + 1) % 4 + 4], corners[i + 4], center);
            }

            internal void Frustum(Vector3 center, float bottom, float top, float bottomRadius,
                float topRadius, bool craggy, Vector2 bottomShift = default)
            {
                // Beveled, asymmetric octagon; proportional rings keep each side planar and UVs undistorted.
                Vector2[] ring = craggy ? new[]
                {
                    new Vector2(-0.65f, -1f), new Vector2(0.55f, -1f), new Vector2(1f, -0.5f),
                    new Vector2(1f, 0.6f), new Vector2(0.5f, 1f), new Vector2(-0.6f, 1f),
                    new Vector2(-1f, 0.4f), new Vector2(-1f, -0.55f)
                } : new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) };
                Vector3 topCenter = center + Vector3.up * top;
                Vector3 bottomCenter = center + new Vector3(bottomShift.x, bottom, bottomShift.y);
                Vector3 solidCenter = (topCenter + bottomCenter) * 0.5f;
                for (int i = 0; i < ring.Length; i++)
                {
                    Vector2 a = ring[i];
                    Vector2 b = ring[(i + 1) % ring.Length];
                    Vector3 ta = topCenter + new Vector3(a.x, 0f, a.y) * topRadius;
                    Vector3 tb = topCenter + new Vector3(b.x, 0f, b.y) * topRadius;
                    Vector3 ba = bottomCenter + new Vector3(a.x, 0f, a.y) * bottomRadius;
                    Vector3 bb = bottomCenter + new Vector3(b.x, 0f, b.y) * bottomRadius;
                    Face(ta, tb, bb, ba, solidCenter);
                    Triangle(topCenter, ta, tb, solidCenter);
                    Triangle(bottomCenter, bb, ba, solidCenter);
                }
            }

            private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 solidCenter)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(normal, (a + b + c + d) * 0.25f - solidCenter) < 0f)
                {
                    Vector3 swap = b; b = d; d = swap;
                    normal = -normal;
                }
                int start = vertices.Count;
                Vector3 u = (b - a).normalized;
                Vector3 v = Vector3.Cross(normal, u);
                Vertex(a, a, normal, u, v);
                Vertex(b, a, normal, u, v);
                Vertex(c, a, normal, u, v);
                Vertex(d, a, normal, u, v);
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
                triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 3);
            }

            private void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 solidCenter)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(normal, (a + b + c) / 3f - solidCenter) < 0f)
                {
                    Vector3 swap = b; b = c; c = swap;
                    normal = -normal;
                }
                int start = vertices.Count;
                Vector3 u = (b - a).normalized;
                Vector3 v = Vector3.Cross(normal, u);
                Vertex(a, a, normal, u, v);
                Vertex(b, a, normal, u, v);
                Vertex(c, a, normal, u, v);
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
            }

            private void Vertex(Vector3 point, Vector3 origin, Vector3 normal, Vector3 u, Vector3 v)
            {
                vertices.Add(point);
                normals.Add(normal);
                uv.Add(new Vector2(Vector3.Dot(point - origin, u), Vector3.Dot(point - origin, v)) / tileMeters);
            }

            internal Mesh ToMesh(string name)
            {
                Mesh mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
