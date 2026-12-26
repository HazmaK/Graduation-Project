using RetroFPS.Combat;
using UnityEngine;

namespace RetroFPS.Run.Relics
{
    /// <summary>One key buys either a relic or a large resupply. Hidden caches need no key.</summary>
    public sealed class LockedReliquaryInteractable : ReliquaryInteraction
    {
        private enum Contents { Relic, Supplies, Secret }
        private Contents _contents;

        /// <summary>Marks a medical cache with a teal beacon and a cross on the lid.</summary>
        public void ConfigureSupplies()
        {
            if (_contents == Contents.Supplies) return;
            _contents = Contents.Supplies;
            Color teal = new Color(.15f, 1f, .72f);
            Light beacon = GetComponentInChildren<Light>(true);
            if (beacon != null) beacon.color = teal;
            Transform crown = transform.Find("Lid/LidCrown");
            if (crown == null || !crown.TryGetComponent(out Renderer bar)) return;
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor", teal);
            tint.SetColor("_EmissionColor", teal);
            crown.localScale = new Vector3(.84f, .1f, .2f);
            bar.SetPropertyBlock(tint);
            Renderer cross = Instantiate(bar, crown.parent, false);
            cross.transform.localScale = new Vector3(.2f, .11f, .84f);
            cross.SetPropertyBlock(tint);
        }

        /// <summary>Exploration already paid the cost of this smaller supply cache.</summary>
        public void ConfigureSecret()
        {
            _contents = Contents.Secret;
            HideLock();
        }

        protected override string Prompt(RunState run)
        {
            if (_contents == Contents.Secret) return "hud.prompt.secret_open";
            if (_contents == Contents.Supplies)
                return run.BoneKeys > 0 ? "hud.prompt.supplies_open" : "hud.prompt.supplies_need_key";
            return run.BoneKeys > 0 ? "hud.prompt.locked_open" : "hud.prompt.locked_need_key";
        }

        protected override void Interact(RunState run, Transform player)
        {
            bool secret = _contents == Contents.Secret;
            if (!secret && !run.TryConsumeBoneKey()) return;
            if (_contents == Contents.Relic)
            {
                Open(run, 8);
                return;
            }
            Open(run, secret ? 5 : 6, false);
            Vector3 center = transform.position + Vector3.up;
            AmmoPickup.CreatePickupGameObject(center + transform.right * .65f, AmmoType.Shells, secret ? 3 : 10)
                .transform.SetParent(transform, true);
            AmmoPickup.CreatePickupGameObject(center - transform.right * .65f, AmmoType.Bolts, secret ? 4 : 16)
                .transform.SetParent(transform, true);
            HealthOrbManager manager = HealthOrbManager.Instance;
            if (manager == null) return;
            manager.SpawnOrb(center, secret ? manager.StandardOrbHeal : manager.HeavyOrbHeal);
            if (!secret) manager.SpawnOrb(center, manager.HeavyOrbHeal);
        }
    }
}
