using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using RetroFPS.Combat;
using Object = UnityEngine.Object;

namespace RetroFPS.Editor
{
    public static class GiantSetup
    {
        private const string Dir = "Assets/_Project/Art/Enemies/Penitent/";
        private const string Enemy = "Assets/_Project/Prefabs/Enemies/Enemy_Penitent_Kefaretci.prefab";
        private static readonly string[] Names = { "Block", "Walk", "Impact", "Slam" };

        private static AnimationClip Clip(string name) =>
            AssetDatabase.LoadAllAssetsAtPath(Dir+"Giant.fbx").OfType<AnimationClip>().Single(c=>c.name==name);

        private static Transform Bone(GameObject model, string name) =>
            model.GetComponentsInChildren<Transform>(true).Single(t=>t.name.EndsWith(name,StringComparison.Ordinal));

        private static Material Surface(string name)
        {
            string path = Dir + name + ".png";
            var settings = (TextureImporter)AssetImporter.GetAtPath(path);
            settings.filterMode = FilterMode.Point;
            settings.textureCompression = TextureImporterCompression.Uncompressed;
            settings.mipmapEnabled = false;
            settings.SaveAndReimport();
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Dir+name+".mat");
            if (!mat)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, Dir+name+".mat");
            }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            mat.SetFloat("_Smoothness", .12f);
            mat.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Transform Node(Transform parent, string name, Vector3 position)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent,false);
            node.localPosition = position;
            return node;
        }

        [MenuItem("RetroFPS/Install Giant on Penitent")]
        public static void Install()
        {
            var skin = Surface("Giant_Final");
            var plate = Surface("Giant_Shield_Basecolormap");
            var root = PrefabUtility.LoadPrefabContents(Enemy);
            try
            {
                var art = root.transform.Find("Visual");
                var placeholder = art.Find("Placeholder");
                placeholder.gameObject.SetActive(false);
                var existing = root.GetComponent<PenitentMotion>();
                if (!existing && art.Find("Model")) throw new InvalidOperationException("Custom model already installed");
                if (existing)
                {
                    foreach (string child in new[]{"Model","TowerShield","FaceTarget"})
                        if(art.Find(child)) Object.DestroyImmediate(art.Find(child).gameObject);
                }
                var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Giant.fbx"),art,false);
                model.name = "Model";
                model.transform.localScale = Vector3.one * .19f;
                model.transform.localPosition = new Vector3(0,.02f,0);
                if (!model.TryGetComponent(out Animator rig)) rig = model.AddComponent<Animator>();
                rig.applyRootMotion = false;
                rig.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var body = model.GetComponentInChildren<SkinnedMeshRenderer>();
                body.sharedMaterial = skin;
                body.updateWhenOffscreen = true;
                Clip("Block").SampleAnimation(model,0);
                var head = Bone(model,"Head");
                var wrist = Bone(model,"LeftHand");
                var elbow = Bone(model,"LeftForeArm");
                var centre = art.InverseTransformPoint(Vector3.Lerp(wrist.position,elbow.position,.48f))+Vector3.forward*.205f;
                var shield = Node(art,"TowerShield",centre);
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"TowerShield.fbx").GetComponentInChildren<MeshFilter>();
                var plateMesh = Node(shield,"ShieldMesh",Vector3.zero);
                plateMesh.localRotation = source.transform.rotation;
                plateMesh.localScale = Vector3.one * .88f;
                plateMesh.gameObject.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                var metal = plateMesh.gameObject.AddComponent<MeshRenderer>();
                metal.sharedMaterial = plate;
                var marker = Object.Instantiate(placeholder.Find("Face_Mark"),shield,false);
                marker.name = "Visor";
                marker.localPosition = new Vector3(0,.5f,.14f);
                var face = Node(art,"FaceTarget",art.InverseTransformPoint(marker.position));
                var headPoint = Node(head,"HeadCentre",Vector3.zero);
                headPoint.position = head.position + art.TransformVector(Vector3.up*.14f);
                void Follow(string path,Transform target)
                {
                    var node = root.transform.Find(path);
                    if (!node.TryGetComponent(out SocketFollow follow)) follow = node.gameObject.AddComponent<SocketFollow>();
                    follow.SetTarget(target);
                    node.SetPositionAndRotation(target.position,target.rotation);
                }
                Follow("Hitboxes/Hitbox_Shield",shield);
                Follow("Hitboxes/Hitbox_Head",headPoint);
                Follow("Hitboxes/Hitbox_Face",face);
                Follow("Sockets/Socket_Head",headPoint);
                Follow("Sockets/Socket_ShieldCenter",shield);
                var pieces = root.transform.Find("Hitboxes/Hitbox_Shield");
                void Box(string suffix,float x,float y,float width,float height)
                {
                    var piece = pieces.Find("Shield_Lid"+suffix);
                    piece.localPosition = new Vector3(x,y,.06f);
                    piece.GetComponent<BoxCollider>().size = new Vector3(width,height,.15f);
                }
                Box("",0,-.17f,.72f,1.24f);
                Box("_Top",0,.66f,.76f,.22f);
                Box("_SideL",-.225f,.5f,.31f,.1f);
                Box("_SideR",.225f,.5f,.31f,.1f);
                var view = new SerializedObject(root.GetComponent<PenitentView>());
                view.FindProperty("shieldPivot").objectReferenceValue = shield;
                void Bind(string name, Renderer renderer)
                {
                    var array = view.FindProperty(name);
                    array.arraySize=1;
                    array.GetArrayElementAtIndex(0).objectReferenceValue=renderer;
                }
                Bind("tintRenderers",body);
                Bind("glowRenderers",metal);
                view.ApplyModifiedPropertiesWithoutUndo();
                var motion = new SerializedObject(existing ? existing : root.AddComponent<PenitentMotion>());
                void Set(string field,Object obj) => motion.FindProperty(field).objectReferenceValue = obj;
                Set("owner",root.GetComponent<PenitentAI>());
                Set("rig",rig);
                Set("wrist",wrist);
                Set("elbow",elbow);
                Set("otherHand",Bone(model,"RightHand"));
                Set("head",headPoint);
                Set("face",face);
                Set("marker",marker);
                Set("shield",shield);
                foreach(var name in Names) Set(name.ToLowerInvariant(),Clip(name));
                motion.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root,Enemy,out bool ok);
                if (!ok) throw new InvalidOperationException(Enemy);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssetIfDirty(skin);
            AssetDatabase.SaveAssetIfDirty(plate);
        }
    }
}
