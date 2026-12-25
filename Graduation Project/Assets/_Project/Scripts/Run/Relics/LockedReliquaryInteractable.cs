using RetroFPS.Combat;
using UnityEngine;

namespace RetroFPS.Run.Relics
{
    /// <summary>Exchanges one Bone Key for shards, a relic and supplies.</summary>
    public sealed class LockedReliquaryInteractable : ReliquaryInteraction
    {
        protected override string Prompt(RunState run) => run.BoneKeys > 0
            ? "hud.prompt.locked_open" : "hud.prompt.locked_need_key";

        protected override void Interact(RunState run, Transform player)
        {
            if (!run.TryConsumeBoneKey()) return;
            Open(run, 20);
            Vector3 center = transform.position + Vector3.up;
            AmmoPickup.CreatePickupGameObject(center + transform.right, AmmoType.Shells, 8);
            AmmoPickup.CreatePickupGameObject(center - transform.right, AmmoType.Bolts, 10);
            HealthOrbManager manager = HealthOrbManager.Instance;
            if (manager == null) return;
            manager.SpawnOrb(center, manager.StandardOrbHeal);
            manager.SpawnOrb(center, manager.StandardOrbHeal);
        }
    }
}
