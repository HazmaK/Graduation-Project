using UnityEngine;
using RetroFPS.Weapons;
using RetroFPS.Run.Cards;

namespace RetroFPS.Combat
{
    /// <summary>
    /// Düşmanlara eklenen ve öldüklerinde cephane düşüşünü yöneten modüler bileşen.
    /// - Cephane oranı, silah şansını ve infaz ödüllerini belirler. Kritik vuruş bonus vermez.
    /// - Düşman sınıfı ölüm anında TriggerDrop'u TEK kez çağırır; OnEnemyDeath'e ayrıca abone olunmaz.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyAmmoDropper : MonoBehaviour
    {
        [Header("Düşüş Ayarları")]
        [Tooltip("Silahla öldürmede envantere göre ayarlanan temel olasılık.")]
        [Range(0f, 1f)]
        [SerializeField] private float dropChance = AmmoDropPolicy.DefaultBaseDropChance;

        [Tooltip("Düşüş yüksekliği ofseti")]
        [SerializeField] private float dropHeightOffset = 0.6f;

        [Tooltip("Her zaman cephane bıraksın mı? (Elit düşmanlar için)")]
        [SerializeField] private bool guaranteedDrop = false;

        [Header("Miktarlar (Silahla Öldürme)")]
        [Tooltip("Pompalı atışı 2 fişek harcar → 2 fişek = 1 atış")]
        [SerializeField] private int gunKillShells = 2;
        [Tooltip("Ghoul ~7, Göz ~5 ok ile ölür")]
        [SerializeField] private int gunKillBolts = 4;

        [Header("Miktarlar (İnfaz / Yakın Dövüş Öldürme)")]
        [SerializeField] private int meleeKillShells = 4;
        [SerializeField] private int meleeKillBolts = 10;
        [SerializeField, Min(0f)] private float meleeDropCooldown = AmmoDropPolicy.DefaultMeleeDropCooldown;

        private PlayerAmmoInventory _inventory;
        private float EffectiveDropChance => dropChance * (MechanicalCardEffects.HasBloodTempestCurse ? 0.5f : 1f);

        /// <summary>
        /// Cephane düşüşünü hesaplar ve sahnede oluşturur.
        /// </summary>
        public void TriggerDrop(bool isCriticalKill = false, bool isMeleeKill = false)
        {
            if (_inventory == null) _inventory = FindAnyObjectByType<PlayerAmmoInventory>();
            float shellRatio = _inventory != null ? _inventory.GetAmmoRatio(AmmoType.Shells) : 0.5f;
            float boltRatio = _inventory != null ? _inventory.GetAmmoRatio(AmmoType.Bolts) : 0.5f;
            float minRatio = Mathf.Min(shellRatio, boltRatio);
            float maxRatio = Mathf.Max(shellRatio, boltRatio);
            if (!AmmoDropPolicy.EvaluateGlobalDrop(EffectiveDropChance, minRatio, maxRatio, guaranteedDrop,
                    isMeleeKill, Time.time, Random.value, meleeDropCooldown)) return;

            Vector3 spawnPos = transform.position + Vector3.up * dropHeightOffset;
            AmmoType chosenType = AmmoType.Shells;
            if (_inventory != null)
            {
                if (shellRatio < boltRatio)
                {
                    chosenType = AmmoType.Shells;
                }
                else if (boltRatio < shellRatio)
                {
                    chosenType = AmmoType.Bolts;
                }
                else
                {
                    chosenType = (Random.value > 0.5f) ? AmmoType.Shells : AmmoType.Bolts;
                }
            }

            int amount;
            if (isMeleeKill)
            {
                amount = (chosenType == AmmoType.Shells) ? meleeKillShells : meleeKillBolts;
            }
            else
            {
                amount = (chosenType == AmmoType.Shells) ? gunKillShells : gunKillBolts;
            }

            // Flying or elevated deaths must not leave the box hanging at the death height.
            AmmoPickup pickup = AmmoPickup.CreatePickupGameObject(spawnPos, chosenType, amount);
            if (pickup != null) pickup.DropToGround();
        }
    }
}
