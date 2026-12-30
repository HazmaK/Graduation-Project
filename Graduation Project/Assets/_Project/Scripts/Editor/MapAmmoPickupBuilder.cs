using RetroFPS.Combat;
using UnityEditor;
using UnityEngine;

namespace RetroFPS.Editor
{
    internal static class MapAmmoPickupBuilder
    {
        internal static void Place(Transform parent, string name, Vector3 position, AmmoType type,
            int amount, float lifetime, Vector3? triggerSize = null)
        {
            string path = $"Assets/_Project/Resources/Pickups/Ammo_{type}.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null || !prefab.TryGetComponent(out AmmoPickup pickup) || pickup.Type != type)
                throw new System.InvalidOperationException($"Invalid ammo pickup prefab at {path}");

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = name;
            instance.transform.localPosition = position;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);

            var settings = new SerializedObject(instance.GetComponent<AmmoPickup>());
            settings.FindProperty("ammoAmount").intValue = amount;
            settings.FindProperty("lifetime").floatValue = lifetime;
            settings.ApplyModifiedPropertiesWithoutUndo();
            if (!triggerSize.HasValue) return;

            BoxCollider trigger = instance.GetComponent<BoxCollider>();
            trigger.size = triggerSize.Value;
            PrefabUtility.RecordPrefabInstancePropertyModifications(trigger);
        }
    }
}
