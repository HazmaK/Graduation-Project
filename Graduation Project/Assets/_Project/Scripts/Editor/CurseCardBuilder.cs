using System;
using RetroFPS.Run.Cards;
using RetroFPS.Run.Labyrinth;
using RetroFPS.Stats;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace RetroFPS.Editor
{
    /// <summary>Creates the curse cards, altar prefab and Araf scene references in place.</summary>
    public static class CurseCardBuilder
    {
        private const string CardDir = "Assets/_Project/Data/Araf/Cards";
        private const string CatalogPath = CardDir + "/CardCatalog_Default.asset";
        private const string PrefabPath = "Assets/_Project/Prefabs/Araf/CardAltar.prefab";
        private const string MaterialDir = "Assets/_Project/Art/Materials/Araf";
        private const string ScenePath = "Assets/Scenes/Araf.unity";

        /// <summary>Updates card assets and the altar, then wires the Araf scene.</summary>
        [MenuItem("RetroFPS/Build Curse Cards")]
        public static void BuildAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Build Curse Cards must run outside Play Mode.");
            Material bone = AssetDatabase.LoadAssetAtPath<Material>(MaterialDir + "/Mat_Araf_Bone.mat");
            if (bone == null) throw new InvalidOperationException("Build Araf first: its Bone material is required.");
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("Curse cards require URP Lit.");
            EnsureFolder(CardDir);
            EnsureFolder("Assets/_Project/Prefabs/Araf");

            CurseBlessingDefinition[] cards =
            {
                // Executioner (9: 4 Common, 3 Rare, 2 Relic) — artIndex is 0-based (AbilityNumber - 1)
                Card("brimming_chalice", CardRarity.Common, CardArchetype.Executioner, new Color(0.56f, 0.43f, 0.28f), 6, // #07 Radiant brimming heart
                    new StatModifier(StatId.OverhealCap, StatOp.AddFlat, 40f),
                    new StatModifier(StatId.FireRate, StatOp.AddPercent, 0.25f, StatCondition.Overhealed),
                    new StatModifier(StatId.HealReceived, StatOp.AddPercent, -0.15f, StatCondition.HealthBelowHalf)),
                Card("serrated_edge", CardRarity.Common, CardArchetype.Executioner, new Color(0.68f, 0.24f, 0.22f), 35, // #36 Jagged blade & spikes
                    new StatModifier(StatId.MeleeDamage, StatOp.AddPercent, 0.30f),
                    new StatModifier(StatId.AmmoPickupAmount, StatOp.AddPercent, -0.20f)),
                Card("butchers_apron", CardRarity.Common, CardArchetype.Executioner, new Color(0.62f, 0.20f, 0.20f), 18, // #19 Heavy fiery torso armor
                    new StatModifier(StatId.HarvestHeal, StatOp.Multiply, 1.35f),
                    new StatModifier(StatId.MaxHealth, StatOp.AddFlat, 10f),
                    new StatModifier(StatId.MoveSpeed, StatOp.AddPercent, -0.06f)),
                Card("rusty_cleaver", CardRarity.Common, CardArchetype.Executioner, new Color(0.58f, 0.28f, 0.20f), 4, // #05 Raw steel blade
                    new StatModifier(StatId.MeleeDamage, StatOp.AddPercent, 0.25f),
                    new StatModifier(StatId.OrbDropChance, StatOp.Multiply, 1.20f),
                    new StatModifier(StatId.FireRate, StatOp.AddPercent, -0.15f)),
                Card("starving_steel", CardRarity.Rare, CardArchetype.Executioner, new Color(0.24f, 0.48f, 0.88f), 7, // #08 Blazing blood-hungry sword
                    new StatModifier(StatId.MeleeDamage, StatOp.AddPercent, 0.45f),
                    new StatModifier(StatId.HarvestHeal, StatOp.Multiply, 1.75f),
                    new StatModifier(StatId.OrbDropChance, StatOp.Multiply, 0f)),
                Card("executioners_oath", CardRarity.Rare, CardArchetype.Executioner, new Color(0.78f, 0.12f, 0.22f), 64, // #65 Crimson winged execution blade
                    new StatModifier(StatId.MeleeDamage, StatOp.AddPercent, 0.60f),
                    new StatModifier(StatId.DashRechargeTime, StatOp.Multiply, 0.82f),
                    new StatModifier(StatId.DamageDealt, StatOp.AddPercent, -0.18f)),
                Card("crimson_lunge", CardRarity.Rare, CardArchetype.Executioner, new Color(0.84f, 0.18f, 0.24f), 61, // #62 High-speed lunging blade
                    new StatModifier(StatId.MeleeDamage, StatOp.AddPercent, 0.35f),
                    new StatModifier(StatId.MoveSpeed, StatOp.AddPercent, 0.12f),
                    new StatModifier(StatId.DamageTaken, StatOp.AddPercent, 0.15f)),
                Card("blood_tempest", CardRarity.Relic, CardArchetype.Executioner, new Color(0.82f, 0.09f, 0.22f), true, 32), // #33 Blazing meteors (Meteor Slam)
                Card("red_hour", CardRarity.Relic, CardArchetype.Executioner, new Color(0.88f, 0.66f, 0.3f), 17, // #18 Executioner atop mountain of skulls
                    new StatModifier(StatId.FireRate, StatOp.AddPercent, 0.32f),
                    new StatModifier(StatId.MeleeDamage, StatOp.AddPercent, 0.40f),
                    new StatModifier(StatId.MoveSpeed, StatOp.AddPercent, 0.12f),
                    new StatModifier(StatId.HealReceived, StatOp.AddPercent, -0.22f),
                    new StatModifier(StatId.OrbDropChance, StatOp.Multiply, 0.50f)),

                // Verdict (9: 4 Common, 3 Rare, 2 Relic)
                Card("iron_hide", CardRarity.Common, CardArchetype.Verdict, new Color(0.39f, 0.43f, 0.44f), 22, // #23 Heavy iron plate armor
                    new StatModifier(StatId.DamageTaken, StatOp.AddPercent, -0.20f),
                    new StatModifier(StatId.MaxHealth, StatOp.AddFlat, 10f),
                    new StatModifier(StatId.HealReceived, StatOp.AddPercent, -0.22f)),
                Card("pilgrims_flask", CardRarity.Common, CardArchetype.Verdict, new Color(0.4f, 0.51f, 0.41f), 23, // #24 Sacred glass flask
                    new StatModifier(StatId.HealReceived, StatOp.AddPercent, 0.35f),
                    new StatModifier(StatId.OrbDropChance, StatOp.Multiply, 1.40f),
                    new StatModifier(StatId.DamageDealt, StatOp.AddPercent, -0.10f)),
                Card("cracked_buckler", CardRarity.Common, CardArchetype.Verdict, new Color(0.36f, 0.50f, 0.62f), 9, // #10 Sturdy kite buckler
                    new StatModifier(StatId.DamageTaken, StatOp.AddPercent, -0.14f),
                    new StatModifier(StatId.OverhealCap, StatOp.AddFlat, 20f),
                    new StatModifier(StatId.MoveSpeed, StatOp.AddPercent, -0.08f)),
                Card("penitent_vow", CardRarity.Common, CardArchetype.Verdict, new Color(0.45f, 0.54f, 0.68f), 62, // #63 Translucent ward & penitent statue
                    new StatModifier(StatId.DamageDealt, StatOp.AddPercent, 0.18f),
                    new StatModifier(StatId.DamageTaken, StatOp.AddPercent, -0.08f),
                    new StatModifier(StatId.MaxHealth, StatOp.AddPercent, -0.15f)),
                Card("verdict_echo", CardRarity.Rare, CardArchetype.Verdict, new Color(0.34f, 0.82f, 0.95f), true, 39), // #40 Cyan parry shockwave ring
                Card("broken_seal", CardRarity.Rare, CardArchetype.Verdict, new Color(0.84f, 0.48f, 0.17f), true, 36), // #37 Shattering arcane seal blast
                Card("bell_tower", CardRarity.Rare, CardArchetype.Verdict, new Color(0.22f, 0.58f, 0.79f), 54, // #55 Towering monolithic spire in storm
                    new StatModifier(StatId.FireRate, StatOp.AddPercent, 0.38f),
                    new StatModifier(StatId.DamageTaken, StatOp.AddPercent, -0.14f),
                    new StatModifier(StatId.DashRechargeTime, StatOp.Multiply, 1.22f)),
                Card("judges_scale", CardRarity.Relic, CardArchetype.Verdict, new Color(0.95f, 0.76f, 0.3f), 2, // #03 Balanced sword & twin crescents of justice
                    new StatModifier(StatId.DamageDealt, StatOp.AddPercent, 0.50f),
                    new StatModifier(StatId.DamageTaken, StatOp.AddPercent, 0.32f)),
                Card("death_sentence", CardRarity.Relic, CardArchetype.Verdict, new Color(0.72f, 0.44f, 0.94f), true, 48, // #49 Ancient penned warrant scroll
                    new StatModifier(StatId.MaxHealth, StatOp.AddPercent, -0.15f)),

                // Tempest (9: 4 Common, 3 Rare, 2 Relic)
                Card("bone_wings", CardRarity.Common, CardArchetype.Tempest, new Color(0.64f, 0.6f, 0.48f), 10, // #11 Winged bone skull
                    new StatModifier(StatId.DashRechargeTime, StatOp.Multiply, 0.82f),
                    new StatModifier(StatId.MoveSpeed, StatOp.AddPercent, 0.10f),
                    new StatModifier(StatId.DamageTaken, StatOp.AddPercent, 0.14f)),
                Card("glutton_barrel", CardRarity.Common, CardArchetype.Tempest, new Color(0.6f, 0.34f, 0.24f), 37, // #38 Blazing rapid-fire bolt
                    new StatModifier(StatId.FireRate, StatOp.AddPercent, 0.30f),
                    new StatModifier(StatId.AmmoPickupAmount, StatOp.AddPercent, -0.30f)),
                Card("carrion_crow", CardRarity.Common, CardArchetype.Tempest, new Color(0.34f, 0.32f, 0.4f), 40, // #41 Swooping fiery raptor
                    new StatModifier(StatId.AmmoPickupAmount, StatOp.AddPercent, 0.55f),
                    new StatModifier(StatId.DamageDealt, StatOp.AddPercent, 0.10f),
                    new StatModifier(StatId.OrbDropChance, StatOp.Multiply, 0.75f)),
                Card("quickdraw_spurs", CardRarity.Common, CardArchetype.Tempest, new Color(0.70f, 0.58f, 0.34f), 3, // #04 Blazing golden speed wings
                    new StatModifier(StatId.MoveSpeed, StatOp.AddPercent, 0.12f),
                    new StatModifier(StatId.FireRate, StatOp.AddPercent, 0.15f),
                    new StatModifier(StatId.MaxHealth, StatOp.AddPercent, -0.12f)),
                Card("ash_wake", CardRarity.Rare, CardArchetype.Tempest, new Color(0.91f, 0.32f, 0.12f), true, 30), // #31 Blazing fiery footprint
                Card("gale_quiver", CardRarity.Rare, CardArchetype.Tempest, new Color(0.42f, 0.72f, 0.78f), 42, // #43 Glowing bow with orbiting wind orbs
                    new StatModifier(StatId.FireRate, StatOp.AddPercent, 0.28f),
                    new StatModifier(StatId.AmmoPickupAmount, StatOp.AddPercent, 0.35f),
                    new StatModifier(StatId.DamageTaken, StatOp.AddPercent, 0.18f)),
                Card("mercury_step", CardRarity.Rare, CardArchetype.Tempest, new Color(0.56f, 0.76f, 0.82f), 46, // #47 Quicksilver winged crest
                    new StatModifier(StatId.MaxEnergy, StatOp.AddFlat, 1f),
                    new StatModifier(StatId.MoveSpeed, StatOp.AddPercent, 0.15f),
                    new StatModifier(StatId.HealReceived, StatOp.AddPercent, -0.25f)),
                Card("brief_ember", CardRarity.Relic, CardArchetype.Tempest, new Color(1f, 0.64f, 0.21f), true, 15), // #16 Sudden explosive flame flare
                Card("hollow_saint", CardRarity.Relic, CardArchetype.Tempest, new Color(0.94f, 0.9f, 0.77f), 29, // #30 Hooded hollow skeleton saint
                    new StatModifier(StatId.MaxEnergy, StatOp.AddFlat, 1f),
                    new StatModifier(StatId.DashRechargeTime, StatOp.Multiply, 0.75f),
                    new StatModifier(StatId.MoveSpeed, StatOp.AddPercent, 0.20f),
                    new StatModifier(StatId.MaxHealth, StatOp.AddPercent, -0.20f),
                    new StatModifier(StatId.HealReceived, StatOp.AddPercent, -0.20f)),

                // BloodOath (9: 4 Common, 3 Rare, 2 Relic)
                Card("blood_debt", CardRarity.Common, CardArchetype.BloodOath, new Color(0.44f, 0.22f, 0.24f), 21, // #22 Crimson ritual blood contract circle
                    new StatModifier(StatId.DamageDealt, StatOp.AddPercent, 0.25f),
                    new StatModifier(StatId.MaxHealth, StatOp.AddPercent, -0.18f)),
                Card("ashen_chalice", CardRarity.Common, CardArchetype.BloodOath, new Color(0.58f, 0.26f, 0.34f), 13, // #14 Winged crimson-violet heart
                    new StatModifier(StatId.OverhealCap, StatOp.AddFlat, 30f),
                    new StatModifier(StatId.HealReceived, StatOp.AddPercent, 0.20f),
                    new StatModifier(StatId.DamageTaken, StatOp.AddPercent, 0.12f)),
                Card("thin_skin", CardRarity.Common, CardArchetype.BloodOath, new Color(0.64f, 0.22f, 0.32f), 45, // #46 Unarmored warrior bursting with raw fury
                    new StatModifier(StatId.DamageDealt, StatOp.AddPercent, 0.22f),
                    new StatModifier(StatId.FireRate, StatOp.AddPercent, 0.12f),
                    new StatModifier(StatId.DamageTaken, StatOp.AddPercent, 0.22f)),
                Card("martyrs_coin", CardRarity.Common, CardArchetype.BloodOath, new Color(0.68f, 0.42f, 0.26f), 5, // #06 Glowing golden coin medallion
                    new StatModifier(StatId.DamageDealt, StatOp.AddPercent, 0.30f, StatCondition.HealthBelowHalf),
                    new StatModifier(StatId.OrbDropChance, StatOp.Multiply, 1.30f),
                    new StatModifier(StatId.OverhealCap, StatOp.AddFlat, -20f)),
                Card("last_breath", CardRarity.Rare, CardArchetype.BloodOath, new Color(0.65f, 0.28f, 0.85f), 44, // #45 Skeletal hands cradling final spark
                    new StatModifier(StatId.DamageDealt, StatOp.AddPercent, 0.45f, StatCondition.HealthBelowHalf),
                    new StatModifier(StatId.MoveSpeed, StatOp.AddPercent, 0.18f, StatCondition.HealthBelowHalf),
                    new StatModifier(StatId.HealReceived, StatOp.AddPercent, -0.28f)),
                Card("gilded_vein", CardRarity.Rare, CardArchetype.BloodOath, new Color(0.89f, 0.48f, 0.12f), 52, // #53 Gold-laced obsidian-crimson cuirass
                    new StatModifier(StatId.OverhealCap, StatOp.AddFlat, 65f),
                    new StatModifier(StatId.DamageTaken, StatOp.AddPercent, -0.25f, StatCondition.Overhealed),
                    new StatModifier(StatId.MaxHealth, StatOp.AddPercent, -0.18f)),
                Card("sanguine_pact", CardRarity.Rare, CardArchetype.BloodOath, new Color(0.76f, 0.16f, 0.38f), 12, // #13 Crimson blood-pact grimoire
                    new StatModifier(StatId.DamageDealt, StatOp.AddPercent, 0.30f),
                    new StatModifier(StatId.HarvestHeal, StatOp.Multiply, 1.40f),
                    new StatModifier(StatId.MaxHealth, StatOp.AddPercent, -0.22f)),
                Card("soul_furnace", CardRarity.Relic, CardArchetype.BloodOath, new Color(0.95f, 0.36f, 0.22f), 27, // #28 Blazing ring inside roaring furnace
                    new StatModifier(StatId.OverhealCap, StatOp.AddFlat, 80f),
                    new StatModifier(StatId.DamageDealt, StatOp.AddPercent, 0.35f, StatCondition.Overhealed),
                    new StatModifier(StatId.DamageTaken, StatOp.AddPercent, 0.25f, StatCondition.HealthBelowHalf)),
                Card("undying_ember", CardRarity.Relic, CardArchetype.BloodOath, new Color(0.86f, 0.18f, 0.46f), 0, // #01 Eternal glowing ember rune
                    new StatModifier(StatId.DamageDealt, StatOp.AddPercent, 0.55f, StatCondition.HealthBelowHalf),
                    new StatModifier(StatId.DamageTaken, StatOp.AddPercent, -0.20f, StatCondition.HealthBelowHalf),
                    new StatModifier(StatId.MaxHealth, StatOp.AddPercent, -0.25f))
            };
            CardCatalog catalog = LoadOrCreate<CardCatalog>(CatalogPath);
            catalog.Configure(cards, 10f, 5.5f, 1.8f);
            EditorUtility.SetDirty(catalog);
            Material glow = AssetDatabase.LoadAssetAtPath<Material>(MaterialDir + "/Mat_Araf_CardGlow.mat");
            if (glow == null)
            {
                glow = new Material(shader);
                AssetDatabase.CreateAsset(glow, MaterialDir + "/Mat_Araf_CardGlow.mat");
            }
            glow.shader = shader;
            glow.SetColor("_BaseColor", new Color(0.32f, 0.025f, 0.035f));
            glow.EnableKeyword("_EMISSION");
            glow.SetColor("_EmissionColor", new Color(1.5f, 0.045f, 0.025f));
            // EmissiveIsBlack would let URP validation strip _EMISSION on save.
            glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(glow);

            Scene original = SceneManager.GetActiveScene();
            Scene scratch = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scratch);
                BuildAltar(bone, glow);
            }
            finally
            {
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
                EditorSceneManager.CloseScene(scratch, true);
            }
            AssetDatabase.SaveAssets();
            WireArafScene();
            Debug.Log("[CurseCardBuilder] Updated curse cards, default catalog, altar prefab and Araf wiring.");
        }

        private static CurseBlessingDefinition Card(string id, CardRarity rarity, CardArchetype archetype, Color accent,
            int artIndex, params StatModifier[] modifiers)
            => Card(id, rarity, archetype, accent, false, artIndex, modifiers);

        private static CurseBlessingDefinition Card(string id, CardRarity rarity, CardArchetype archetype, Color accent,
            bool requiresUnlock, int artIndex, params StatModifier[] modifiers)
        {
            CurseBlessingDefinition card = LoadOrCreate<CurseBlessingDefinition>(CardDir + "/Card_" + id + ".asset");
            string key = "hud.card." + id + ".";
            card.Configure(id, key + "name", key + "boon", key + "curse", key + "flavor", accent, modifiers, rarity, requiresUnlock, archetype, artIndex);
            EditorUtility.SetDirty(card);
            return card;
        }

        private static void BuildAltar(Material bone, Material glow)
        {
            GameObject root = new GameObject("CardAltar");
            try
            {
                SphereCollider trigger = root.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = 1.6f;
                trigger.center = Vector3.up;
                ArafCardAltar altar = root.AddComponent<ArafCardAltar>();
                Primitive(root.transform, "BonePedestal", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.5f, 0f), new Vector3(0.85f, 0.5f, 0.85f), bone, true);
                GameObject active = new GameObject("ActiveVisual");
                active.transform.SetParent(root.transform, false);
                GameObject left = Primitive(active.transform, "Card_Left", PrimitiveType.Cube,
                    new Vector3(-0.3f, 1.7f, 0f), new Vector3(0.38f, 0.75f, 0.045f), glow, false);
                left.transform.localRotation = Quaternion.Euler(0f, -20f, -10f);
                GameObject right = Primitive(active.transform, "Card_Right", PrimitiveType.Cube,
                    new Vector3(0.3f, 1.7f, 0f), new Vector3(0.38f, 0.75f, 0.045f), glow, false);
                right.transform.localRotation = Quaternion.Euler(0f, 20f, 10f);
                GameObject lightObject = new GameObject("CardLight");
                lightObject.transform.SetParent(active.transform, false);
                lightObject.transform.localPosition = new Vector3(0f, 2f, 0f);
                Light light = lightObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(0.8f, 0.035f, 0.025f);
                light.intensity = 1.2f;
                light.range = 4f;
                light.shadows = LightShadows.None;
                // The shared bone pedestal remains when the glowing cards and light go out.
                SerializedObject settings = new SerializedObject(altar);
                settings.FindProperty("activeVisual").objectReferenceValue = active;
                settings.FindProperty("spentVisual").objectReferenceValue = null;
                settings.FindProperty("armDelay").floatValue = 0.75f;
                settings.ApplyModifiedPropertiesWithoutUndo();
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool success);
                if (!success || prefab == null) throw new InvalidOperationException("Could not save CardAltar prefab.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject Primitive(Transform parent, string name, PrimitiveType type,
            Vector3 position, Vector3 scale, Material material, bool solid)
        {
            GameObject visual = GameObject.CreatePrimitive(type);
            visual.name = name;
            visual.transform.SetParent(parent, false);
            visual.transform.localPosition = position;
            visual.transform.localScale = scale;
            visual.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Object.DestroyImmediate(visual.GetComponent<Collider>());
            return visual;
        }

        /// <summary>Wires existing card assets into Araf, preserving the previous open scene setup.</summary>
        public static void WireArafScene()
        {
            CardCatalog catalog = AssetDatabase.LoadAssetAtPath<CardCatalog>(CatalogPath);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (catalog == null || prefab == null) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Wire Araf cards must run outside Play Mode.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                Debug.LogError("[CurseCardBuilder] Araf scene not found; build Araf first.");
                return;
            }
            Scene original = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            if (wasLoaded && scene.isDirty)
                throw new InvalidOperationException("Save Araf before wiring curse cards.");
            try
            {
                if (!wasLoaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                ArafLabyrinthDirector director = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    director = root.GetComponentInChildren<ArafLabyrinthDirector>(true);
                    if (director != null) break;
                }
                if (director == null)
                {
                    Debug.LogError("[CurseCardBuilder] ArafLabyrinthDirector not found in Araf.");
                    return;
                }
                SerializedObject settings = new SerializedObject(director);
                settings.FindProperty("cardCatalog").objectReferenceValue = catalog;
                settings.FindProperty("cardAltarPrefab").objectReferenceValue = prefab.GetComponent<ArafCardAltar>();
                settings.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Araf card wiring.");
            }
            finally
            {
                if (!wasLoaded && scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            }
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, path.Substring(slash + 1))))
                throw new InvalidOperationException("Could not create folder: " + path);
        }
    }
}
